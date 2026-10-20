---
type: Skill
name: fire-rated-opening-knowledge-packaging
description: "This skill should be used when structuring Taiwan fire-rated door/window knowledge, converting office checklists or schedules into source-controlled rule packs, or preparing a room/boundary-to-opening data contract for BIM, Revit, or RevitMCP. It does not replace smoke-exhaust or accessible-door checks."
license: CC-BY-SA-4.0
compatibility: claude-code,opencode,agent-skills
status: draft
sources:
  - id: btr-official-history
    resource: https://www.nlma.gov.tw/ch/legislation/regsearch/6260
    title: "內政部國土管理署：建築技術規則與法規沿革"
    last_modified: 2026-02-23
  - id: nlma-1080816001
    resource: https://www.nlma.gov.tw/ch/titlelist/interpcomp/17651
    title: "內政部 108.09.19 內授營建管字第1080816001號函：昇降機間、昇降機道及管道間維修門遮煙性能"
    last_modified: 2019-09-19
  - id: user-fire-opening-checklist-2021
    resource: assets/fire-door-window-checklist-2021-05-29.png
    title: "使用者提供：防火門窗檢核表（歷史工作底稿）"
    last_modified: 2021-05-29
metadata:
  audience: architects
  region: taiwan
  class: C
  status: unverified
  data-currency: "2026-08-25"
---

# Fire-Rated Opening Knowledge Packaging

## Overview

Use this skill to turn repeated fire-rated door/window decisions into a reusable, source-controlled knowledge package. It covers the regulatory-to-BIM boundary: source inventory, opening-context ontology, requirement atoms, evidence, and a RevitMCP-ready contract.

This skill does not calculate smoke-exhaust window area; load `smoke-exhaust-review` for that. It does not decide accessible clear width; load `accessible-door-clear-width` for that. Hardware compatibility, material details, product certification, and cost data are separate packages.

The bundled 2021 checklist is a historical secondary source, not law.[^user-fire-opening-checklist-2021] The official regulation history shows later amendments, so re-check the governing text before promoting any row to an executable rule.[^btr-official-history]

## Non-Negotiable Model

An opening is an edge between spaces or between a space and another context. Do not map a room name directly to a door family.

```text
Project + Building + Level + Space pair + Boundary + Existing opening
  → ModelFacts
  → applicable reviewed rules
  → OpeningRequirement
  → candidate types
  → preview and human decision
  → Revit transaction
```

Keep these layers separate:

1. `SourceSnapshot`: faithful source cells, including blanks and visual marks.
2. `RequirementRule`: normalized predicates, outcomes, and official evidence.
3. `ModelFacts`: facts observed or explicitly classified in the BIM model.
4. `EvaluationResult`: applicable, not applicable, unresolved, or conflicting.
5. `PlacementCandidate`: Revit family/type mapping; never part of the legal rule.

## Source Gate

- Treat user tables, images, CAD notes, catalogs, schedules, and office conventions as `[Secondary]` or `[Unverified]` seeds.
- Do not interpret a blank or merged cell as false or not applicable unless the source legend says so. For the bundled 2021 checklist only, the source owner clarified on 2026-08-25 that diagonal cells mean "none"; keep that meaning limited to the snapshot until current clauses are checked.
- Do not infer that `60A`, `60B`, `30A`, or `30B` are interchangeable. Preserve the source label until fire resistance, insulation, smoke, and operation requirements are independently transcribed.
- A rule becomes `reviewed` only when every load-bearing predicate and numeric outcome has the official instrument, article/paragraph/item, applicable version, quoted source fragment, check date, and reviewer identity.
- Unverified rules may produce a `WARNING` or preview candidate, never a compliance `ERROR` or Revit write.
- An official interpretation can materially change a table-shaped rule; the pipe/elevator-room example is a concrete reason to preserve exception logic and source identity.[^nlma-1080816001]

## Routing to Supporting Resources

- Read [source-snapshot.md](references/source-snapshot.md) when inspecting or retranscribing the user-provided table.
- Read [current-law-crosswalk-2026-08-25.md](references/current-law-crosswalk-2026-08-25.md) when comparing a snapshot row with current clauses; it is a first-pass audit, not a legal approval or an automation unlock.
- Read [rule-contract.md](references/rule-contract.md) when designing database tables, rule evaluation, Revit parameters, API DTOs, preview output, or write transactions.
- Use [fire-opening-rule-pack.schema.json](references/fire-opening-rule-pack.schema.json) as the field contract. The bundled validator enforces its safety-critical subset; it is not a complete JSON Schema engine.
- Treat [fire-opening-rule-pack.snapshot-2021.json](references/fire-opening-rule-pack.snapshot-2021.json) as reference-only input.

## Workflow

### 1. State the repeated decision

Write the decision independently of software. A useful form is:

> Given a project version and an opening context, determine the required opening performance set, the supporting sources, and any unresolved facts.

Do not start with “place a door in every stair room”; that has already collapsed legal classification, boundary reasoning, type matching, and model writing into one unsafe action.

### 2. Inventory sources by responsibility

Separate sources that define:

- applicability and legal performance;
- interpretations and exceptions;
- hardware function and compatibility;
- material and installation details;
- certified products;
- bill-of-quantities and cost mapping.

Record source identity and version before extracting values.

### 3. Extract decision axes

At minimum distinguish:

- jurisdiction and `code_as_of`;
- building use, height/storey, construction, and special scopes;
- level role;
- `from_space_role` and `to_space_role`;
- boundary role and fire-compartment relationship;
- circulation role;
- opening category and existing geometry;
- fire resistance, insulation, smoke control, operation, self-closing, and clear-width basis;
- evidence and verification state.

Room names may seed classification but cannot serve as verified facts.

### 4. Build requirement atoms

Each atom must contain one applicability expression, one outcome set, provenance, and lifecycle state. Do not store a family name as the outcome. If one article contains alternatives or exceptions, represent separate branches rather than flattening them into a row with ambiguous blanks.

### 5. Evaluate with four-valued outcomes

Use:

- `applicable`: all predicates resolved true;
- `not_applicable`: at least one required predicate resolved false;
- `unresolved`: required model facts or verified sources are missing;
- `conflict`: two reviewed sources or rules cannot be reconciled mechanically.

Do not coerce `unresolved` into false.

### 6. Merge requirements without erasing evidence

Merge compatible requirements field by field and keep every contributing `rule_id` and `source_ref`. If two requirements conflict, return `conflict`; do not silently pick the stricter one unless an independently verified hierarchy rule authorizes that resolution.

### 7. Match Revit candidates separately

Compare the resulting `OpeningRequirement` with explicit family/type metadata. A type-name substring is not performance evidence. Return candidates with match reasons, missing metadata, and element/type identifiers.

### 8. Use progressive automation

Default to read-only audit. Then allow annotation and preview. Only after reviewed/approved rules, classified model facts, candidate confirmation, and an explicit user-approved change set may RevitMCP create or replace elements.

The write operation must be idempotent, transaction-scoped, and able to report the exact before/after type, rule ids, source versions, and override reason.

## Required Output

For a project evaluation, return a record shaped like:

```json
{
  "opening_context_id": "boundary-or-opening-id",
  "status": "applicable | not_applicable | unresolved | conflict",
  "requirement": null,
  "matched_rule_ids": [],
  "source_refs": [],
  "missing_facts": [],
  "conflicts": [],
  "candidate_type_ids": [],
  "write_eligible": false
}
```

Every non-empty requirement must retain evidence. Every unresolved result must say what is missing and where to obtain it.

## Worked Example: Missing Classification Is a Valid Result

Input:

- an existing door between rooms named “梯間” and “走廊”;
- door and adjacent room element ids;
- no classified stair type, level role, fire-compartment relationship, `code_as_of`, or reviewed rule pack.

Evaluation:

1. Names are hints, not verified `space_role` values.
2. Required predicates are missing.
3. The bundled 2021 source is `secondary-unverified`.

Output:

```text
WARNING — unresolved
missing_facts: stair_type, level_role, boundary_role,
               fire_compartment_relation, code_as_of
write_eligible: false
next_action: show the opening in classification preview
```

No family is selected and no model change is made.

## AI Design Check Table

| Check | Condition | AI action |
|---|---|---|
| Historical source promoted | Snapshot row is used as current law | ERROR: block promotion; retrieve official clause and version |
| Ambiguous source cell | Blank/merged cell has been converted to false, or a 2021 diagonal-as-none value is promoted as current law | ERROR: restore raw state and add To Verify |
| Room-name shortcut | Room text directly selects a family | WARNING: classify space pair and boundary first |
| Missing evidence | Requirement lacks source/version/reviewer | WARNING: evaluation may remain preview-only |
| Unverified compliance result | Draft rule emits PASS/FAIL or Revit write | ERROR: downgrade to unresolved/WARNING and block write |
| Type-name evidence | Family type name is the only proof of performance | WARNING: require structured type metadata |
| Non-idempotent write | Rerun would duplicate or repeatedly replace an opening | ERROR: add stable context/rule mapping before write |

## Validation

After editing the bundled rule pack, run this from the skill directory:

```powershell
python scripts/validate_rule_pack.py
```

This checks JSON readability, the schema document's readability, required snapshot fields, unique ids, source-image hash, Markdown/JSON row parity, and the invariant that a historical/unverified pack cannot enable compliance decisions or Revit writes. It does not implement every JSON Schema Draft 2020-12 keyword and does not verify law.

## Data Currency

- The source image visibly states revision date 2021-05-29.
- Official source inventory was revisited 2026-08-25.
- `metadata.status` remains `unverified` because the complete table has not been transcribed clause by clause.
- Re-check official law and applicable interpretations whenever a rule is used for permit-facing work or Revit automation.

## To Verify

- [x] Complete a first-pass map of every snapshot row to current article, paragraph/item, effective version, and official source; see [current-law-crosswalk-2026-08-25.md](references/current-law-crosswalk-2026-08-25.md).
- [ ] Replace first-pass mappings with clause-level quotations and project-specific applicability review before promoting any rule to `automation_eligible=true`.
- [x] Record the source owner's 2026-08-25 clarification that bundled 2021 diagonal cells mean "none"; keep blank and merged cells unresolved unless separately confirmed.
- [ ] Verify operation, smoke-control, and self-closing as separate attributes.
- [ ] Resolve the official Taipower source behind `台電新配5`.
- [ ] Define project-specific Revit shared parameters or external storage only after the RevitMCP repository and existing parameter conventions are inspected.

## Related Skills

- [smoke-exhaust-review](../../排煙窗法規檢討/smoke-exhaust-review/SKILL.md) — smoke-exhaust triggers and effective-area calculations.
- [accessible-door-clear-width](../../../無障礙設計/無障礙出入口門淨寬實務陷阱/accessible-door-clear-width/SKILL.md) — the separate accessible clear-width track.
- [uncertainty-and-source-control](../../../../建築顧問方法論/不確定性標示與來源管控/uncertainty-and-source-control/SKILL.md) — certainty labels and ERROR/WARNING discipline.

[^btr-official-history]: See source `btr-official-history` in frontmatter.
[^nlma-1080816001]: See source `nlma-1080816001` in frontmatter.
[^user-fire-opening-checklist-2021]: See source `user-fire-opening-checklist-2021` in frontmatter.
