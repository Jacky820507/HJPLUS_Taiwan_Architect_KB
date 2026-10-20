#!/usr/bin/env python3
# Licensed under the Apache License, Version 2.0.
"""Validate the bundled fire-opening source snapshot and safety gates.

This validator parses the JSON Schema document and enforces the contract's
safety-critical subset without implementing a complete JSON Schema engine. It
does not verify regulations, interpretations, or image-cell semantics.
"""

from __future__ import annotations

import hashlib
import json
import re
import sys
from pathlib import Path


SCRIPT_DIR = Path(__file__).resolve().parent
DEFAULT_PACK = SCRIPT_DIR.parent / "references" / "fire-opening-rule-pack.snapshot-2021.json"
CELL_NAMES = {
    "equipment",
    "performance_grade",
    "fire_resistance_hours",
    "insulation_hours",
    "smoke_mark",
    "minimum_door_width_cm",
    "operation_mark",
    "legal_basis",
    "notes",
}
REFERENCE_ONLY_STATUSES = {"historical-secondary", "draft-unverified"}


def load_json(path: Path, errors: list[str]) -> object | None:
    try:
        return json.loads(path.read_text(encoding="utf-8"))
    except FileNotFoundError:
        errors.append(f"missing file: {path}")
    except json.JSONDecodeError as exc:
        errors.append(f"invalid JSON in {path}: {exc}")
    return None


def validate(pack_path: Path) -> list[str]:
    errors: list[str] = []
    data = load_json(pack_path, errors)
    if not isinstance(data, dict):
        return errors or ["pack root must be an object"]

    schema_path = pack_path.parent / "fire-opening-rule-pack.schema.json"
    schema = load_json(schema_path, errors)
    if not isinstance(schema, dict):
        errors.append("schema root must be an object")

    if data.get("schema_version") != "0.1.0":
        errors.append("schema_version must be 0.1.0")

    pack_status = data.get("pack_status")
    automation = data.get("automation")
    if not isinstance(automation, dict):
        errors.append("automation must be an object")
    elif pack_status in REFERENCE_ONLY_STATUSES:
        if automation.get("compliance_decision_enabled") is not False:
            errors.append("reference-only pack must disable compliance decisions")
        if automation.get("revit_write_enabled") is not False:
            errors.append("reference-only pack must disable Revit writes")
        reasons = automation.get("block_reasons")
        if not isinstance(reasons, list) or not reasons:
            errors.append("reference-only pack must state at least one block reason")

    source_image = data.get("source_image")
    if not isinstance(source_image, dict):
        errors.append("source_image must be an object")
    else:
        if pack_status == "historical-secondary" and source_image.get("legal_authority") is not False:
            errors.append("historical source image must declare legal_authority=false")
        image_rel = source_image.get("path")
        expected_hash = source_image.get("sha256")
        if isinstance(image_rel, str):
            image_path = (pack_path.parent / image_rel).resolve()
            if not image_path.is_file():
                errors.append(f"source image not found: {image_path}")
            elif isinstance(expected_hash, str):
                actual_hash = hashlib.sha256(image_path.read_bytes()).hexdigest().upper()
                if actual_hash != expected_hash.upper():
                    errors.append(
                        f"source image SHA256 mismatch: expected {expected_hash}, got {actual_hash}"
                    )
        else:
            errors.append("source_image.path must be a string")

    rules = data.get("rules")
    if not isinstance(rules, list) or not rules:
        errors.append("rules must be a non-empty array")
        return errors

    seen_ids: set[str] = set()
    for index, rule in enumerate(rules, start=1):
        prefix = f"rules[{index - 1}]"
        if not isinstance(rule, dict):
            errors.append(f"{prefix} must be an object")
            continue

        rule_id = rule.get("id")
        if not isinstance(rule_id, str) or not re.fullmatch(r"S\d{2}", rule_id):
            errors.append(f"{prefix}.id must match SNN")
        elif rule_id in seen_ids:
            errors.append(f"duplicate rule id: {rule_id}")
        else:
            seen_ids.add(rule_id)

        cells = rule.get("source_cells")
        if not isinstance(cells, dict):
            errors.append(f"{prefix}.source_cells must be an object")
            continue
        missing = CELL_NAMES - set(cells)
        extra = set(cells) - CELL_NAMES
        if missing:
            errors.append(f"{prefix}.source_cells missing: {sorted(missing)}")
        if extra:
            errors.append(f"{prefix}.source_cells unknown keys: {sorted(extra)}")

        for field_list in ("diagonal_fields", "unclear_fields"):
            fields = rule.get(field_list)
            if not isinstance(fields, list):
                errors.append(f"{prefix}.{field_list} must be an array")
                continue
            unknown = set(fields) - CELL_NAMES
            if unknown:
                errors.append(f"{prefix}.{field_list} unknown fields: {sorted(unknown)}")
            if field_list == "diagonal_fields":
                for field in fields:
                    if cells.get(field) is not None:
                        errors.append(
                            f"{prefix}.{field} is marked diagonal but also has a value"
                        )

        if pack_status in REFERENCE_ONLY_STATUSES:
            if rule.get("automation_eligible") is not False:
                errors.append(f"{prefix} must set automation_eligible=false")
            if rule.get("certainty") != "secondary-unverified":
                errors.append(f"{prefix} must remain secondary-unverified")
            if rule.get("verification_status") != "not-clause-checked":
                errors.append(f"{prefix} must remain not-clause-checked")

    snapshot_doc = pack_path.parent / "source-snapshot.md"
    if not snapshot_doc.is_file():
        errors.append(f"human-readable snapshot not found: {snapshot_doc}")
    else:
        markdown_ids = re.findall(
            r"^\|\s*(S\d{2})\s*\|", snapshot_doc.read_text(encoding="utf-8"), re.MULTILINE
        )
        if len(markdown_ids) != len(set(markdown_ids)):
            errors.append("human-readable snapshot contains duplicate source row ids")
        if set(markdown_ids) != seen_ids:
            missing_in_markdown = sorted(seen_ids - set(markdown_ids))
            missing_in_json = sorted(set(markdown_ids) - seen_ids)
            if missing_in_markdown:
                errors.append(f"source rows missing in Markdown: {missing_in_markdown}")
            if missing_in_json:
                errors.append(f"source rows missing in JSON: {missing_in_json}")

    return errors


def main() -> int:
    pack_path = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else DEFAULT_PACK
    errors = validate(pack_path)
    if errors:
        print(f"ERROR: {len(errors)} rule-pack validation issue(s)")
        for error in errors:
            print(f"- {error}")
        return 1

    rule_count = len(json.loads(pack_path.read_text(encoding="utf-8"))["rules"])
    print(
        f"OK: {rule_count} source rows; structure valid; "
        "compliance decisions and Revit writes remain blocked."
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
