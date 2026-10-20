---
type: Reference
title: "Fire-Rated Opening Rule and RevitMCP Contract"
---

# Fire-Rated Opening Rule and RevitMCP Contract

## Purpose

This contract separates legal knowledge from Revit implementation. RevitMCP produces model facts and consumes reviewed requirements; it must not parse legal prose, source images, or room-name conventions during a write transaction.

## Core Entities

### SourceRecord

```json
{
  "source_id": "btr-design-construction-article-item-version",
  "instrument": "建築技術規則建築設計施工編",
  "article": null,
  "paragraph": null,
  "item": null,
  "effective_from": null,
  "effective_to": null,
  "official_url": null,
  "quoted_fragment": null,
  "checked_at": null,
  "checked_by": null,
  "status": "indexed | transcribed | reviewed | superseded"
}
```

`indexed` proves only that a candidate source was found. Numeric rules require `reviewed` evidence.

### ModelFacts

```json
{
  "project": {
    "jurisdiction": null,
    "code_as_of": null,
    "building_use_groups": [],
    "is_high_rise_scope": null
  },
  "level": {
    "revit_level_id": null,
    "role": "refuge | non_refuge | underground | roof | unknown"
  },
  "boundary": {
    "context_id": null,
    "from_space_id": null,
    "to_space_id": null,
    "from_space_role": null,
    "to_space_role": null,
    "role": null,
    "is_exterior": null,
    "separates_fire_compartments": null,
    "distance_facts_mm": {}
  },
  "opening": {
    "revit_element_id": null,
    "category": "door | window | opening | none",
    "clear_width_mm": null,
    "operation_mode": null,
    "existing_type_id": null,
    "declared_performance": {}
  },
  "classification": {
    "status": "classified | partial | unknown",
    "evidence": [],
    "approved_by": null
  }
}
```

Use Revit ids only as model references. Stable domain values belong in controlled vocabularies, not localized room names.

### RequirementRule

```json
{
  "rule_id": "tw.fire-opening.example",
  "rule_version": "1.0.0",
  "lifecycle": "draft | extracted | reviewed | approved | superseded",
  "when": {
    "all": [
      {"fact": "boundary.role", "op": "eq", "value": "example"}
    ]
  },
  "requires": {
    "opening_category": null,
    "fire_rating_minutes": null,
    "insulation_minutes": null,
    "smoke_control": "required | not_required | unspecified",
    "operation_mode": "normally_open | normally_closed | unspecified",
    "self_closing": "required | not_required | unspecified",
    "clear_width_mm": null,
    "measurement_basis": null
  },
  "source_refs": [],
  "exceptions": [],
  "review": {
    "reviewed_by": null,
    "reviewed_at": null
  }
}
```

Allowed predicate operators should stay small and deterministic: `eq`, `neq`, `in`, `not_in`, `lt`, `lte`, `gt`, `gte`, `exists`. Support `all`, `any`, and `not`; avoid executable code inside data.

### EvaluationResult

```json
{
  "opening_context_id": null,
  "status": "applicable | not_applicable | unresolved | conflict",
  "requirement": null,
  "matched_rule_ids": [],
  "source_refs": [],
  "missing_facts": [],
  "conflicts": [],
  "trace": [],
  "write_eligible": false
}
```

The trace should state which predicates were true, false, or unknown. This makes classification and rule defects distinguishable.

### PlacementCandidate

```json
{
  "opening_context_id": null,
  "revit_family_id": null,
  "revit_type_id": null,
  "match_status": "meets | fails | metadata_missing | geometry_incompatible",
  "matched_fields": [],
  "missing_metadata": [],
  "proposed_action": "none | annotate | place | replace",
  "proposed_by_rule_ids": []
}
```

Do not use the family/type name as the only performance field.

## Suggested Revit Storage Mapping

Choose shared parameters, Extensible Storage, or an external database only after inspecting RevitMCP's current architecture. Preserve these semantics even if names change:

| Semantic value | Possible Revit location | Notes |
|---|---|---|
| Space role | Room shared parameter or external classification table | Human-reviewable controlled value |
| Fire/smoke compartment ids | Room/Area parameter or external graph | Keep systems separate |
| Boundary context id | External graph or Extensible Storage | A door is an edge, not owned by one room |
| Declared type performance | Door/Window Type parameters | Structured numeric/enumerated fields |
| Applied rule ids | Instance parameter or Extensible Storage | Multi-value provenance |
| Rule-pack version | Project information or external run record | Required for reproducibility |
| Override reason | Instance/run record | Never hide overrides in type names |

## Read Pipeline

1. Collect project, level, room/space, wall, door, and window ids.
2. Resolve `FromRoom`/`ToRoom` where reliable; supplement with boundary geometry for missing or phase-dependent relations.
3. Normalize units at the adapter boundary. Store domain dimensions in millimetres and areas in square metres unless a verified rule explicitly needs another basis.
4. Classify space and boundary roles. Keep `unknown` distinct from false.
5. Evaluate only rule packs compatible with project jurisdiction and `code_as_of`.
6. Emit a traceable preview.

## Requirement Merge

Combine requirements field by field only when their semantics agree. Preserve all contributing rule ids. A conflict is a first-class output, not a reason to choose a value silently.

Examples of values that must remain separate:

- fire resistance vs insulation;
- smoke control vs normal operation mode;
- normal operation mode vs self-closing behavior;
- nominal opening width vs effective clear width and its measurement basis;
- opening requirement vs certified family/type evidence.

## Write Gate

A proposed Revit mutation is eligible only when all conditions are true:

- rule pack and contributing atoms are `reviewed` or `approved`;
- project jurisdiction and `code_as_of` are known;
- required model facts are classified;
- evaluation is `applicable`, not unresolved or conflicting;
- selected family/type has structured evidence for each required performance field;
- host, geometry, phase, design option, level, and room relation are valid;
- the user has reviewed the before/after change set;
- the operation has a stable idempotency key.

Execute one bounded Revit transaction per confirmed change set. On failure, roll back and return complete errors with element ids; do not leave partially placed elements.

## Idempotency

Use a stable key derived from project identity, opening context, approved rule-pack version, and intended action. Before placement, search for an element or run record carrying the key. A repeated run must update the preview or no-op, not duplicate an opening.

## API Surface Recommendation

Keep commands separated by side effect:

```text
classify_fire_opening_contexts      # read-only
evaluate_fire_opening_requirements  # read-only
match_fire_opening_types            # read-only
preview_fire_opening_changes        # read-only
apply_fire_opening_changes          # write; explicit confirmation required
```

This separation makes read-only planning useful before legal rules are complete and prevents a convenient query command from unexpectedly writing the model.

## Versioning

- Schema changes use semantic versioning.
- Rule packs state jurisdiction, applicable law date, and rule-pack version.
- Source records are append-only; supersede rather than overwrite reviewed evidence.
- Revit run records retain the exact rule-pack hash.
- Product/family mappings version independently from legal rules.

## To Verify Before RevitMCP Implementation

- [ ] Inspect existing RevitMCP DTO, transaction, unit, shared-parameter, and Extensible Storage conventions.
- [ ] Decide whether boundary contexts are persisted in Revit or in an external project database.
- [ ] Define phase/design-option handling for `FromRoom`/`ToRoom`.
- [ ] Define family certification evidence and the human approval interface.
