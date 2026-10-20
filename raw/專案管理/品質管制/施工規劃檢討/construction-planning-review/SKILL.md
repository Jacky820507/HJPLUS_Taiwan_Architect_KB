---
type: Skill
name: construction-planning-review
description: "This skill should be used when reviewing Taiwan architectural construction planning before construction release: coordinate construction drawings, structural drawings, vendor shop drawings, 1FL elevations, basement/above-grade formwork, facade tile planning, interior details, accessibility checks, and building-code dimension risks."
license: CC-BY-SA-4.0
compatibility: claude-code,opencode,agent-skills
sources:
  - id: nlma-building-design-construction
    resource: https://www.nlma.gov.tw/ch/legislation/law%26regusw/6175
    title: "建築技術規則建築設計施工編"
    last_modified: 2026-08-13
  - id: nlma-accessibility-design-standard
    resource: https://www.nlma.gov.tw/ch/legislation/law%26regusw/927
    title: "建築物無障礙設施設計規範"
    last_modified: 2020-05-11
  - id: nlma-fire-rescue-space-guideline
    resource: https://www.nlma.gov.tw/ch/legislation/regsearch/193
    title: "劃設消防車輛救災活動空間指導原則"
    last_modified: 2013-07-22
  - id: nlma-green-base-technical-standard
    resource: https://www.nlma.gov.tw/ch/legislation/regsearch/976
    title: "建築基地綠化設計技術規範"
    last_modified: 2019-12-31
  - id: nlma-plumbing-drainage-design-standard
    resource: https://www.nlma.gov.tw/ch/legislation/regsearch/1487
    title: "建築物給水排水設備設計技術規範"
    last_modified: 2022-12-29
metadata:
  audience: architects
  region: taiwan
  class: C
  status: unverified
  data-currency: "2026-08-18"
---

# Construction Planning Review

## Overview

Use this skill to turn construction-stage architectural drawing questions into a coordinated review workflow. It covers raft-foundation drawings, basement and above-grade formwork drawings, 1FL/base elevation planning, interior detail drawings, facade tile planning, accessibility/code dimension issue spotting, and vendor/shop-drawing coordination.

This is a coordination checklist and issue-routing framework. It combines official code baselines with project, company, and vendor coordination items. Do not quote any numeric dimension, slope, height, clearance, percentage, or legal threshold as a verified requirement unless you independently confirm it from the current official source and add the article number plus verification date.

## Verified Code Baselines

The following baselines were checked against the official sources on 2026-08-18. They are bounded by the cited article, use category, exception, local review practice, and measurement face. Do not generalize them to every project:

- Common-use stair/elevator lobby net depth is at least 2 m only within the Building Technical Regulations Article 162 floor-area calculation context. Article 162 does not make every smoke lobby a universally 2 m clear-width space.[^nlma-building-design-construction]
- Building Technical Regulations Article 61 caps an automobile ramp slope at 1:6; Article 62 requires parking-level clear height of at least 2.1 m. Motorcycle 1:8, bicycle 1:10, and utility-room 2.5 m values remain unverified project or review values.
- Article 57 gives a 1:40 drainage slope for designated arcades or uncovered sidewalks. The accessibility standard uses 1:100 to 1:50 for exterior accessible-path drainage; these are different scopes.
- The official fire-rescue-space guideline requires ladder-truck operation space slope at or below 5%, equivalent to at most 1:20. The source card's `greater than 1:20` direction is incorrect.[^nlma-fire-rescue-space-guideline]
- Article 76 requires a fire-door leaf at least 75 cm wide and 180 cm high; a normally closed fire door leaf may not exceed 3 m2.
- Article 46-3 gives an RC elevator-shaft/adjacent-room partition option with total plastered thickness at least 20 cm. Article 46-6 contains the 15 cm slab, 0.8 cm resilient layer, and 5 cm or 6 cm finish combinations only when the listed construction and material conditions are met.
- The current plumbing and drainage standard Section 3.2.2 requires a receiving-tank wall/top to be separated from other structures, with at least 60 cm maintenance space, reducible to at least 45 cm beside a structural column, at least 60 cm above a manhole, and at least 20 cm below a concrete tank where cleaning and inspection remain possible. The tank type, local water-supplier rules, and whether a value is a receiving tank, roof tank, or water tower must still be identified.[^nlma-plumbing-drainage-design-standard]
- The current accessibility standard confirms, among other items: 150 cm turning diameter, 80 cm horizontal-sliding accessible door clear width, 190/200 cm indoor/outdoor clear height, maximum ramp slopes of 1:12 and 1:15, 16/26 cm accessible stair riser/tread limits, and 90/80 cm accessible elevator-door exceptions.[^nlma-accessibility-design-standard]
- Article 227 defines a high-rise building as 50 m or 16 floors or more. Article 243 contains the high-rise gas-equipment separation rule. Article 259 requires a 40 m2 disaster-prevention center with 2-hour fire separation.[^nlma-building-design-construction]
- Article 321 uses 60% indoor and 20% outdoor green-material ratios. Planting soil depth and tree-pit values must instead be read from the current Green Base Technical Standard Table 1 by planting class; do not use the card's single 1.5 m value as a universal rule.[^nlma-green-base-technical-standard]

## Execution Steps

1. Identify the review scope:
   - Raft foundation, basement formwork, 1FL elevation, above-grade formwork, interior detail, facade tile, accessibility, building-code dimensions, or a combination.
2. Collect drawings and approvals before judging:
   - Permit drawings, architectural construction drawings, structural drawings.
   - Urban design or building-permit preliminary review report.
   - MEP review drawings and vendor drawings.
   - Landscape drawings, green-building reports, stormwater or water-agency review drawings.
   - Boundary survey, site staking plan, surrounding elevation survey.
   - Interior drawings, material confirmation tables, sales-stage furniture layouts.
3. Overlay drawings by decision layer:
   - Approved/legal layer: permit, urban design, accessibility, fire/code, water/stormwater.
   - Contract/design layer: architectural, structural, MEP, landscape, interior.
   - Construction/vendor layer: elevator, doors, windows, shutters, tiles, stone, metal panels, BMU, shoring, formwork.
4. Produce an issue table:
   - Item, affected location, source drawings, conflict, likely impact, decision owner, required confirmation, and status.
5. Separate verified requirements from unresolved values:
   - Verified code values: article number + official source + verification date.
   - Secondary values: company standard, vendor data, internal training note, or project coordination note.
   - Unverified values: any number without traceable source.

## Review Checklist

### Raft Foundation

- Confirm tank/cistern layouts across architectural, structural, water/stormwater, safety-shoring, and elevator drawings.
- Check whether structural standard details require column footing enlargements that affect tank volume.
- Confirm opening rules for ground beams, slab openings, temporary demolding openings, and permanent openings.
- Confirm net-depth needs for sewage, rainwater reuse, fire-water, and other tank types.
- Confirm FS-slab wall dowel needs, sump pit drops, and whether FS slab thickness remains continuous.
- Treat edge-beam drop `[Unverified] 5 cm`, bar anchorage greater than `[Unverified] 1/2 beam width`, elevator/stair finish drop `[Unverified] 5 cm`, demolding opening `[Unverified] 100 x 65 cm`, and independent demolding opening `[Unverified] 65 x 65 cm` as unresolved until source-confirmed.

### Basement Formwork

- Compare permit, architectural, structural, MEP, shutter, elevator, and interior finish drawings.
- Check area, location, parking count, ramp geometry, water tank dimensions, machine-room constraints, pipe-shaft access, and fire-door standing/operation direction.
- Confirm whether elevator openings and stair/lobby dimensions are measured from structure face or finish face.
- Treat common-use lobby net depth `[Verified 2026-08-18; Building Technical Regulations Article 162(1)(1)] at least 2 m` as a floor-area calculation rule, not a universal smoke-lobby clear-width rule. Water-tank maintenance clearances are `[Verified 2026-08-18; Plumbing and Drainage Standard Section 3.2.2]` 60 cm generally, 45 cm beside structural columns, 60 cm above manholes, and 20 cm below concrete tanks where maintainable. Motorcycle/bicycle slopes `[Unverified] 1/8, 1/10` and utility-room clear height `[Unverified] 2.5 m` remain unresolved. Automobile ramp slope is `[Verified 2026-08-18; Articles 61-62]` at most 1/6 and parking-level clear height is at least 2.1 m.

### 1FL And Site Elevation

- Require a surrounding elevation survey that includes road centerline, public drain cover, drain invert, drain flow direction, curb, sidewalk at boundary line, neighboring connection elevations, and the survey-defined GL+0.
- Decide whether the project uses existing public sidewalk elevation or a road-centerline-derived curb assumption.
- Review entrances, shopfronts, stair exits, fire rescue operation space, driveway flood gates, site drains, exterior exposed slabs, paving, planting depth, and water/stormwater facilities together.
- For designated arcades or uncovered sidewalks, Article 57 gives `[Verified 2026-08-18]` a 1:40 drainage slope. Exterior accessible paths use `[Verified 2026-08-18]` 1:100 to 1:50 drainage under accessibility standard 203.2.4. The official fire-rescue-space guideline gives `[Verified 2026-08-18]` a maximum 5% slope, or at most 1:20; the checklist's greater-than direction is wrong. Keep local review and site-specific elevation coordination as a separate check.

### Above-Grade Formwork

- Coordinate architectural, structural, elevator, window, metal-door, interior, metal-panel, stone, BMU, and facade-tile drawings.
- Check balcony, canopy, planter, terrace, roof, roof-structure, elevator OH, elevator machine room, water tank, pipe-shaft, and acoustic wall constraints.
- Treat common-use lobby net depth `[Verified 2026-08-18; Article 162(1)(1)]` as at least 2 m only in its cited floor-area context. An elevator-shaft/adjacent-room RC acoustic partition may use `[Verified 2026-08-18; Article 46-3]` at least 20 cm total plastered thickness, subject to the article's alternative constructions. Canopy/balcony and planter values are calculation thresholds under Articles 1(3) and 162(1)(1), not universal depth caps. Roof-structure slab offset `[Unverified] 30 cm` remains a project or vendor value. Water-tank maintenance clearances are verified in Plumbing and Drainage Standard Section 3.2.2, subject to tank type, local water-supplier rules, and the approved MEP/shop drawings. Parapet, roof-tank, and roof-projection height conditions are verified in Article 1(9) but must not be generalized beyond height calculation.

### Interior Detail Drawings

- Confirm brick, light-partition, metal-door, aluminum-window, wood-door, kitchen, bathroom, ceiling-concealed equipment, furniture, and finish-material data before drawing.
- Check partition thickness, door opening relation, furniture conflicts, tile-over-slab policy, interior floor material transitions, kitchen and bathroom equipment dimensions, ceiling height, embedded panels, access panels, and fire-door concealed-wall build-up.
- Treat polished tile offset `[Unverified] 0.5 cm` and all bathroom minimum equipment clearances as project-standard or vendor values until confirmed. No national code basis for these card values was located on 2026-08-18.

### Accessibility And Code Dimensions

- Apply Building Technical Regulations Article 167 to determine whether the accessibility standard applies before using a dimension as a compliance conclusion.
- Verified on 2026-08-18: turning diameter at least 150 cm (203.2.8, 204.2.4; selected H-2 exterior-path exception 120 cm); horizontal-sliding accessible-door clear width at least 80 cm (205.2.3); indoor/outdoor clear heights at least 190/200 cm (204.2.3, 203.2.6); ramp slopes at most 1:12 and exterior accessible-path slopes generally at most 1:15 (206.2.3, 203.2.2); accessible stair riser/tread at most 16 cm and at least 26 cm (304.1); accessible elevator clear door width at least 90 cm, or 80 cm for the H-2 residential exception (406.1); single/double handrails 75-85 cm and 65/85 cm (207.3.3); stair warning strip depth 30-60 cm located 30 cm from the stair end (306.1); accessible car stalls 350 x 600 cm or shared 550 x 600 cm, including a 150 cm alighting zone, and motorcycle stalls 225 x 220 cm (804.1, 804.2, 805.1).[^nlma-accessibility-design-standard]
- General stair dimensions, outdoor safety-stair opening area, arcade width, parking/ramp dimensions, fire doors, smoke-lobby scope, high-rise disaster-prevention center, green-material percentage, planter/canopy calculation, and acoustic floor/wall construction must be checked under their own cited articles and conditions. Do not treat the source card as a single accessibility standard.

### Facade Tile Planning

- Confirm tile size, joint method, joint width, tile module alignment, whole-tile/cut-tile rule, corner treatment, floor joint, material transitions, drip edge, window datum, balcony/terrace drops, bathroom window sill height, and relation to interior partitions.
- Treat tile joint width `[Unverified] 8 mm` for raked joints, `[Unverified] 2 mm` for flush joints, tile module alignment, window sill suggestions `[Unverified] 140 cm / 110 cm`, and bedroom wall distance from opening `[Unverified] 5 cm` as company or vendor values pending source confirmation. No general national building-code basis for these card values was located on 2026-08-18. Building Technical Regulations Article 45-5's 110/120 cm openable-window sill rule has a narrower use-category scope and is not a substitute for the toilet-window note.

## AI Design Check Table

| Check | Condition | AI Action |
|---|---|---|
| Missing drawing layer | A review answer uses only one drawing type where other approval/vendor layers are relevant | WARNING: request or list the missing drawings before judging |
| Unverified number | A dimension, slope, clearance, ratio, height, or percentage has no article/source/date | WARNING: label `[Unverified]`; do not call it a legal requirement |
| Conflicting slope rule | A checklist item and the official fire-rescue or drainage rule point in different directions or have different scopes | WARNING: cite the governing source, correct the direction, and keep site-specific elevation coordination separate |
| Face basis ambiguity | A clear width/opening/height may be measured from structure face or finish face | WARNING: state both possibilities and require basis confirmation |
| Determinate verified violation | A checked condition conflicts with an independently verified article | ERROR: cite article number, source, and verification date |
| Coordination issue | Drawings conflict but no verified legal violation is established | INFO/WARNING: create an issue-table item with decision owner and affected drawings |

## Common Pitfalls

### Pitfall: Treating internal checklist values as code

- **Severity**: High review risk
- **When it bites**: permit review, construction review, or owner/contractor dispute
- **Wrong**: "The regulation requires every smoke lobby to have 2 m clear width" without article, scope, or date.
- **Right**: "Article 162(1)(1), checked 2026-08-18, requires a common-use stair/elevator lobby net depth of at least 2 m in its floor-area calculation context; verify smoke-lobby use, finish-face basis, and local review separately."

### Pitfall: Ignoring finish-face versus structure-face basis

- **Severity**: High rework risk
- **When it bites**: elevator opening, smoke lobby, stair width, water tank, fire door, parking, and ramp checks
- **Wrong**: Compare structural dimensions directly to legal clear dimensions.
- **Right**: identify material build-up, plaster, tile, stone, panels, and door frames before checking clear dimensions.

### Pitfall: Reviewing 1FL elevation in isolation

- **Severity**: High construction conflict risk
- **When it bites**: entrances, site drainage, fire rescue operation space, flood gate, sidewalk, and neighbor tie-in
- **Wrong**: Set 1FL from interior finish alone.
- **Right**: coordinate road, sidewalk, drain, boundary, fire rescue space, site paving, waterproofing, and GL+0 assumptions together.

## Data Currency

- Source: Official regulations and guidance listed in the frontmatter, plus project coordination checklist items.
- Reviewed: 2026-08-18.
- Trust tier: Mixed. The Verified Code Baselines section contains official values independently checked on 2026-08-18. Project, company, vendor, and unresolved coordination values remain unverified.
- Volatility: High for code dimensions and local review practice; medium for company/vendor coordination checklists.
- Limitation: some 1FL elevation and construction-planning items remain incomplete and require drawing-level confirmation.

## To Verify

- [ ] Confirm company or project sources for beam drops, bar anchorage, polished-tile offsets, demolding openings, tile joint widths, tile module rules, sill heights, and partition/opening offsets.
- [ ] Confirm tank type, local water-supplier requirements, and the approved MEP/shop drawings for the water-tank clearance application; the general national values are already recorded above. Also confirm utility-room clear height, motorcycle/bicycle ramp slopes, and other values not located in a generally applicable national code.
- [ ] Review each smoke-lobby case for Article 162 floor-area treatment, applicable smoke-control provisions, finish-face measurement basis, and local review requirements.
- [ ] Confirm the actual acoustic-floor materials and construction against Article 46-6 before replacing the remaining `[Unverified]` label with a project conclusion.
- [ ] Complete the remaining 1FL elevation and construction-planning checklist items.

## Related Skills

- [uncertainty-and-source-control](../../../../建築顧問方法論/不確定性標示與來源管控/uncertainty-and-source-control/SKILL.md) — apply certainty labels before quoting any numeric value.
- [regulation-currency-check](../../../../建築顧問方法論/法規時效性查證/regulation-currency-check/SKILL.md) — use this to upgrade unverified code values into verified values.
- [consultation-workflow](../../../../建築顧問方法論/顧問諮詢工作流程/consultation-workflow/SKILL.md) — route construction-planning questions through related code and coordination skill clusters.

[^nlma-building-design-construction]: National Land Management Agency, current Building Technical Regulations, checked 2026-08-18: https://www.nlma.gov.tw/ch/legislation/law%26regusw/6175
[^nlma-accessibility-design-standard]: National Land Management Agency, current Accessibility Design Standard page and latest PDF, checked 2026-08-18: https://www.nlma.gov.tw/ch/legislation/law%26regusw/927
[^nlma-fire-rescue-space-guideline]: National Land Management Agency, Fire Vehicle Disaster-Rescue Operation Space Guideline, revised 2013-07-22 and checked 2026-08-18: https://www.nlma.gov.tw/ch/legislation/regsearch/193
[^nlma-green-base-technical-standard]: National Land Management Agency, Green Base Design Technical Standard, effective 2021-01-01 and checked 2026-08-18: https://www.nlma.gov.tw/ch/legislation/regsearch/976
[^nlma-plumbing-drainage-design-standard]: National Land Management Agency, current Technical Code for Building Plumbing and Drainage Equipment Design, checked 2026-08-18: https://www.nlma.gov.tw/ch/legislation/regsearch/1487
