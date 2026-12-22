# Implementation Plan: Colonist Name Plates v1

**Branch**: `001-name-plates` | **Date**: 2026-12-21 | **Spec**: [spec.md](./spec.md)

**Input**: `specs/001-name-plates/spec.md`, built from `docs/PRD.md` (approved by the customer on
2026-12-21; scenarios reviewed 2026-12-21).

## Summary

Two buildings, a wall sign and a floor marking, share one component that holds a colonist and an
optional skill. The component extends the game's own assign-to-pawn component, so the assign list is
the vanilla dialog. One map component per map handles clicks, tooltips, state checks and removing
markings that get built over. Boards are ordinary printed graphics; names, icons, levels and flames
are drawn in the game's overlay layer, where text stays sharp.

**No Harmony patches.** Clicks, building over a marking and blocking crops can all be done from the
game's own hooks (research R1, R5, R6).

## Technical Context

**Language/Version**: C# (LangVersion latest), `net10.0`

**Primary Dependencies**: `Krafs.Rimworld.Ref` 1.7.4984-unstable; Harmony 3.0, compile-time only. No patches in v1.

**Storage**: the game's save. Each sign saves its colonist as a reference and its skill as a defName.

**Testing**: Pickle, run by `_studio/scripts/run-tests.ps1`, with custom steps in `Pickle/Steps/`. Manual checks for the real mouse and readability.

**Target Platform**: RimWorld 1.7. Base game only is enough; all DLCs supported.

**Project Type**: RimWorld mod with one C# project, plus a separate steps project.

**Performance Goals**: no noticeable slowdown with 100 signs in view (SC-006). Nothing rebuilt per frame when nothing changed (R10).

**Constraints**: no console errors or warnings with or without DLCs; safe to add to an existing save; no change to clicking, selecting or building for anything else (FR-021).

**Scale/Scope**: 2 building defs, about 14 C# files, 1 Keyed file, 17 textures (wall sign in 4 directions, marking, 12 skill icons).

## Constitution Check

*Checked before research and again after design.*

| Principle | Assessment |
|---|---|
| I. RimWorld 1.7 Only | **PASS**: 1.7 only, net10.0, `Assemblies/`, no version folders. |
| II. Content First, Patch Last | **PASS**: Defs, a `ThingComp`, `Building` subclasses, a `PlaceWorker`, a `MapComponent` and map events. Zero patches. |
| III. Faithful to the Approved PRD | **PASS**: behaviour as approved. Cutting names on directly adjacent signs at starting zoom (R8) follows the spec's long-name rule; the playtest notes point it out. |
| IV. Readable and Truthful at a Glance | **PASS, with a risk**: state is checked every half second. Readability at starting zoom is the main risk (R8), so it is built and looked at first. |
| V. Save-Safe, Quiet and Cheap to Draw | **PASS**: a missing colonist or skill clears silently. Only signs in view are drawn, from cached layouts. |
| VI. Tested In Game | **PASS (planned)**: quickstart.md maps every scenario to Pickle or a manual check. Tests are written before code. |

No violations, before or after design.

## Project Structure

### Documentation (this feature)

```text
specs/001-name-plates/
├── spec.md
├── plan.md               # this file
├── research.md           # decisions R1 to R12
├── data-model.md         # sign, states, cached contents
├── quickstart.md         # how to verify, scenario map
├── contracts/
│   ├── defs-and-text.md  # defs, texture paths, text
│   └── test-hooks.md     # what the Pickle steps may call
└── tasks.md              # /speckit.tasks
```

### Source Code (repository root)

```text
Defs/ThingDefs_Buildings/NameSigns.xml       # CNP_NameSign, CNP_NameMarking
Languages/English/Keyed/ColonistNamePlates.xml
Textures/ColonistNamePlates/                 # NameSign_*, NameMarking, Skills/*
Source/
├── ColonistNamePlates.csproj
├── Startup.cs                               # [StaticConstructorOnStartup] entry point
├── SignConstants.cs                         # intervals, font limits, colours
├── SignDefOf.cs
├── Signs/
│   ├── CompNameSign.cs                      # colonist, skill, gizmos, save
│   ├── SignExtension.cs                     # board rectangle per direction (DefModExtension)
│   ├── Building_NameSign.cs                 # register, overlay, board rectangle
│   ├── Building_NameMarking.cs              # delete button, remembered terrain
│   ├── PlaceWorker_NameMarking.cs
│   └── ColonistWhereabouts.cs               # Here / Away / Gone
├── Map/
│   ├── MapComponent_NameSigns.cs            # register, state checks, map events, outlines, tooltips
│   └── SignClicks.cs                        # hit test and what a click does
└── Drawing/
    ├── SignContents.cs                      # cached name, level, passion, layout
    ├── SignPainter.cs                       # draws contents
    └── SkillIcons.cs                        # icon or short name
Pickle/
├── Features/                                # QA Analyst
├── Steps/                                   # custom steps, output ../Assemblies/
└── Fixtures/                                # test save, built by the steps, not committed
```

**Structure Decision**: one mod project in the scaffold the repo already has. The steps project is
separate, so the shipped DLL has no test code.

## Build order (input for /speckit.tasks)

1. **Setup and risks**: project, both defs with placeholder textures, loads cleanly. Then the three
   unproven points: click order, board height over walls, text at camera size 24.
2. **Story 1**: assign, name, click rules, tooltip.
3. **Story 2**: skill choice, icons, level, flames, short names.
4. **Story 3**: the marking: outline, delete, built over, placement, no sowing.
5. **Story 4**: here, away, gone, grey, save and load.
6. **Story 5 and finish**: neighbours, 100-sign performance, edge cases, `@looks`, art swap.

Art can start as soon as tasks exist; the texture paths are in `contracts/defs-and-text.md`.

## Complexity Tracking

*No entries: the Constitution Check found no violations.*

## Changes after planning

- 2026-12-22, art round 2: a different wall sign on each kind of wall (research R14, tasks T045b to
  T045f). Same classes, defs and texture paths; no patches; the Constitution Check still passes.
