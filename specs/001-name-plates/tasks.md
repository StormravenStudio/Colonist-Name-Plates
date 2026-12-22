# Tasks: Colonist Name Plates v1

**Input**: `specs/001-name-plates/` (plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md)

**Tests**: required by the constitution (principle VI). The QA Analyst writes the scenarios before any
code; each phase then builds the custom steps its scenarios need.

**Format**: `[ID] [P?] [Story] Description`. [P] = can run in parallel (different files, nothing
unfinished needed). [Story] = the user story in spec.md. "R1" and so on are decisions in research.md.

## Before code: scenarios

- [x] T001 Write the scenarios from spec.md and quickstart.md in `Pickle/Features/wall-sign.feature`, `skills.feature`, `floor-marking.feature`, `away-and-gone.feature`, `several-signs.feature`, plus `performance.feature`, `loads-cleanly.feature` and `looks.feature`, with coverage and the custom steps needed, listed in contracts/test-steps.md (QA Analyst)

## Phase 1: Setup

- [x] T002 Create `Source/ColonistNamePlates.csproj` as in plan.md: net10.0, output to `Assemblies/`, Krafs reference, Harmony compile-time only, copy to the `Mods` folder without `Pickle/Steps`. Add `Pickle/Fixtures/`, `Assemblies/*.pdb`, `Assemblies/*.deps.json` and the same two under `Pickle/Assemblies/` to `.gitignore`
- [x] T003 [P] Create `Source/Startup.cs` (entry point, no patches) and `Source/SignConstants.cs` (30-tick check, 0.5 s paused refresh, 10 px smallest font, 30% fade, width limits from R8)
- [x] T004 [P] Check there is a texture at every path in contracts/defs-and-text.md under `Textures/ColonistNamePlates/`. The first round of art is already there, uncommitted: build with it, but leave it out of every commit until the customer approves it (T044)
- [x] T005 [P] Create `Languages/English/Keyed/ColonistNamePlates.xml` with every key in contracts/defs-and-text.md
- [x] T006 Create `Pickle/Steps/ColonistNamePlates.Steps.csproj` and `Pickle/Steps/CommonSteps.cs`: build and load a small test save with floor, walls both ways, wood and several colonists (R12), plus the save-and-reload and tick steps. The map is described at the top of `wall-sign.feature`; the steps are in contracts/test-steps.md

## Phase 2: Foundation and risks

**Goal**: both signs can be built and the three unproven points in R12 are settled. Phase 3 may start with only T011b open (see Dependencies).

- [x] T007 Create both defs from contracts/defs-and-text.md in `Defs/ThingDefs_Buildings/NameSigns.xml`, with `Source/SignDefOf.cs` and board rectangles per direction in `Source/Signs/SignExtension.cs`
- [x] T008 Create `Source/Signs/CompNameSign.cs`: subclass of `CompAssignableToPawn` with candidates, replace on assign, no unassign on despawn or map swap (R3); implements `Sign.Colonist` as defined in data-model.md
- [x] T009 Create `Source/Signs/Building_NameSign.cs` and `Source/Signs/Building_NameMarking.cs`, registering with `Source/Map/MapComponent_NameSigns.cs` on spawn and despawn; `BoardRect` from the extension. The map component already refreshes contents every 30 ticks here, since names and levels depend on it before T035 adds the states
- [x] T010 Create first versions of `Source/Drawing/SignContents.cs` and `Source/Drawing/SignPainter.cs`: name only, font scaled by zoom, smallest size, growth past the board (R7, R8), and `DrawnContents` for the tests (contracts/test-hooks.md)
- [x] T011 Settle the click and height risks in game and write the results into research.md: the click arrives before the selector acts (R1); the board is above walls in all four directions while a bench on the same tile still gets its own clicks (R2). Back-to-back signs on an up-down wall overlapped, so east and west boards now hang out from the wall
- [x] T011b A name reads at camera size 24 (R8), seen in a real screenshot: it does (research.md; `Pickle/Features/readability.feature`)
- [x] T012 `loads-cleanly` passes with the base game only and with all DLCs

**Checkpoint**: push the branch, open the draft PR.

## Phase 3: User Story 1, wall sign, assign, click (P1)

**Goal**: hang a sign, assign a colonist, select them with one click, camera still.

**Independent test**: spec.md, User Story 1.

- [x] T013 [P] [US1] Steps for placing, building by a real colonist, assigning and clicking in `Pickle/Steps/SignSteps.cs`, recording the camera before and after
- [x] T014 [US1] Create `Source/Map/SignClicks.cs`: hit test (R2) and the click table for blank and normal signs (R1), with the hooks in contracts/test-hooks.md
- [x] T015 [US1] Handle clicks and double-clicks in `MapComponentOnGUI` in `Source/Map/MapComponent_NameSigns.cs` (R1)
- [x] T016 [US1] Add the assign and unassign buttons and the inspect text in `Source/Signs/CompNameSign.cs`
- [x] T017 [US1] Add the hover tooltip in `Source/Map/MapComponent_NameSigns.cs`: full name, shown over the board, not through windows
- [x] T018 [US1] Follow name changes, and shrink then cut long names, in `Source/Drawing/SignContents.cs`
- [x] T019 [US1] `wall-sign.feature` passes

**Checkpoint**: usable on its own (MVP).

## Phase 4: User Story 2, one skill (P2)

**Goal**: icon, level and flames that keep up with the colonist.

**Independent test**: spec.md, User Story 2.

- [x] T020 [P] [US2] Steps for skills, passions, disabled skills and a test-only modded skill in `Pickle/Steps/SkillSteps.cs`
- [x] T021 [P] [US2] Create `Source/Drawing/SkillIcons.cs`: 12 icons by defName, short label for any other skill (R9)
- [x] T022 [US2] Add the skill and its menu to `Source/Signs/CompNameSign.cs`; implements `Sign.Skill` as defined in data-model.md
- [x] T023 [US2] Add icon, level, dash and flames to `Source/Drawing/SignContents.cs` and `Source/Drawing/SignPainter.cs`
- [x] T024 [US2] Add the skill's name to the tooltip in `Source/Signs/CompNameSign.cs`
- [x] T025 [US2] `skills.feature` passes

## Phase 5: User Story 3, floor marking (P2)

**Goal**: a marking you can walk over, build over and delete in one press.

**Independent test**: spec.md, User Story 3.

- [x] T026 [P] [US3] Steps for ordering, cancelling and finishing buildings and floors over a marking, reusing the real-colonist building step of T013, in `Pickle/Steps/MarkingSteps.cs`
- [x] T027 [P] [US3] Create `Source/Signs/PlaceWorker_NameMarking.cs`: refuse tiles with a building on them, built or ordered (R6)
- [x] T028 [US3] Add the delete button and the remembered terrain to `Source/Signs/Building_NameMarking.cs` (R5)
- [x] T029 [US3] Listen to `BuildingSpawned` and `TerrainChanged` in `Source/Map/MapComponent_NameSigns.cs`: remove markings built over, with the exceptions in R5, and cancel unfinished marking orders
- [x] T030 [US3] Draw outlines above the ghost while something is being placed, in `Source/Map/MapComponent_NameSigns.cs` (R7)
- [x] T031 [US3] Marking clicks in `Source/Map/SignClicks.cs`: a pawn or item on it wins; fade the contents under a pawn in `Source/Drawing/SignPainter.cs`
- [x] T032 [US3] `floor-marking.feature` passes, including no sowing and floor removed or burned

## Phase 6: User Story 4, away and gone (P2)

**Goal**: grey while away, blank when gone, within one second.

**Independent test**: spec.md, User Story 4.

- [x] T033 [P] [US4] Steps for caravans, a second map, death, banishing, kidnapping, prison and edited saves in `Pickle/Steps/WhereaboutsSteps.cs`
- [x] T034 [P] [US4] Create `Source/Signs/ColonistWhereabouts.cs` with the checks of R4 in that order; implements `Sign.State` as defined in data-model.md
- [x] T035 [US4] Add the state checks to the 30-tick refresh, and in real time while paused, in `Source/Map/MapComponent_NameSigns.cs`; implements `Sign.Suspected gone` as defined in data-model.md
- [x] T036 [US4] Draw everything grey in `Source/Drawing/SignPainter.cs`; grey click and away note in `Source/Map/SignClicks.cs`
- [x] T037 [US4] Make loading in `Source/Signs/CompNameSign.cs` tolerate a missing colonist or an unknown skill without errors
- [x] T038 [US4] `away-and-gone.feature` passes

## Phase 7: User Story 5, several signs (P3)

**Goal**: any number of signs, none overlapping.

**Independent test**: spec.md, User Story 5.

- [x] T039 [P] [US5] Steps for rows of signs and overlap checks in `Pickle/Steps/SeveralSignsSteps.cs`
- [x] T040 [US5] Limit the width by the nearest sign in the row in `Source/Drawing/SignContents.cs`, measured between board centres so back-to-back signs count, updated when signs come and go (R8)
- [x] T041 [US5] `several-signs.feature` passes

## Phase 8: Finish

- [x] T042 [P] Two behaviours no scenario covers yet: an unfinished marking order is cancelled when a building finishes over it (R5), and signs keep their colonist when the map is swapped (R3). Add a scenario where Pickle can do it, otherwise a manual check. Same for the marking outlines while something is being placed (T030), the fade under a pawn (T031) and removing a layered floor (R5)
- [x] T043 [P] `performance.feature` passes: 100-sign frame time compared with none, steps in `Pickle/Steps/PerformanceSteps.cs` (SC-006, R10)
- [x] T044 Replace the placeholders in `Textures/ColonistNamePlates/` with the art the customer approved (Artist, then Developer)
- [x] T045 Code review and security review, findings fixed
- [x] T045a Art round 1 changes (R13): scenarios (QA Analyst), the wall-below picture with chains (Artist), then the board's position and the shared-piece rule in `Defs/ThingDefs_Buildings/NameSigns.xml`, `Source/Signs/Building_NameSign.cs`, `Source/Signs/SignExtension.cs` and `Source/Map/MapComponent_NameSigns.cs` (Developer). Reviewed, fixes in 5e3464e; all 187 scenarios passed on it (2026-12-22)
- [x] T045b Art round 2 changes (R14), scenarios: update `wall-sign.feature`, `several-signs.feature` and `looks.feature`, and contracts/test-steps.md (QA Analyst)
- [x] T045c [P] Four new wall sign pictures to the measurements in contracts/defs-and-text.md; marking and icons stay as they are (Artist)
- [x] T045d Build R14: picture size, offsets, board rectangle per direction and menu icon in `Defs/ThingDefs_Buildings/NameSigns.xml` and `Source/Signs/SignExtension.cs`; sharing rules, brackets and pawn fade in `Source/Signs/Building_NameSign.cs` and `Source/Map/MapComponent_NameSigns.cs`; wooden plate and top-edge writing in `Source/Drawing/SignPainter.cs` and `Source/Drawing/SignContents.cs`; new steps (Developer)
- [x] T045e Game pictures checked against R14, readability on up-down walls included, then art round 3 to the customer. Found and fixed: the wood backing sampled the wrong part of the sign picture (2df22e7); wall-sign 49/49 and @looks 50/50 after it. Round 3 sent 2026-12-22, approved the same day with shorter names asked for (T045g)
- [x] T045f Code review and security review of T045d, findings fixed (no code changes needed; the size-24 writing checks still have to run, in T045e)
- [x] T045g Change C1, wall signs only: a name too long for the board is cut to its first 4 letters and "…" (further only where the room beside is too small) in `Source/Drawing/SignContents.cs`; new name steps (Developer). wall-sign 52/52 and several-signs 11/11; @looks not rerun
- [x] T046 Full test run passes, then merge. 2026-12-22: 201 of 204 in the full run; the 3 failures fell in about a minute when the game drew blank frames, and passed on rerun (several-signs 11/11, performance 1/1). The frame-time comparison is unreliable here (vsync stays on), so M5 is still a check by eye; painting 100 signs took 0.175 ms a frame. Some @looks screenshots from the blank minute are white: T047 takes them again
- [x] T047 Look check of every state in quickstart.md against the approved art, at camera sizes 11 and 24. Look check: 96 screenshots from 51 `@looks` scenarios, all match the approved art (`_pickle-reports/ColonistNamePlates/2026-12-22_172818`)
- [x] T048 Progress update in `docs/updates/`, playtest build and instructions, with manual checks M1 to M5 and the points below. Playtest uploaded 2026-12-22 (item 3861361526)

**Tell the customer in the playtest instructions**: names on directly adjacent signs are cut at the
starting zoom, and a shown skill stacks its icon, level and flames on separate lines there; a blank marking shows only its outline; the marking can't be rotated; a new marking
replaces one it overlaps; removing a floor leaves the marking; items, dirt, zones, conduits and a wall
sign above it don't remove it; where it can't go.

## Dependencies

- T001 comes before all code. Phase 1, then Phase 2, then the stories.
- Phase 2 blocks everything, with one exception decided on 2026-12-22: Phase 3 may start before T011b.
  Clicking, assigning and tooltips don't depend on how the text is laid out. T018 and T019 can't be
  finished, and Phase 4 can't start, until T011b is done, because the skill icon and level share that
  layout.
- US2, US3 and US4 each need US1 (clicking and assigning). They don't need each other, but share
  files, so they are built one after another.
- US5 needs US1. Its overlap check is most useful after US2, when signs show more.
- T044 needs the art approved. The art can start now, alongside the build.

## Parallel examples

- Phase 1: T003, T004 and T005 together.
- US1: T013 next to T014. US2: T020 and T021. US3: T026 and T027. US4: T033 and T034.
- Finish: T042 and T043.

## Strategy

MVP is Phases 1 to 3: a wall sign that selects its colonist. Each later phase adds one story and leaves
the mod working. During the build, run only the current phase's feature file plus `loads-cleanly`; the
whole suite runs once, before the merge.
