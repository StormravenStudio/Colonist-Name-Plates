# Quickstart: checking Colonist Name Plates

## Needs

- RimWorld 1.7, the Harmony mod, Pickle, .NET 10 SDK.
- The test save, which the steps build themselves when it's missing or out of date.

## Run

1. Build: `dotnet build` in `Source/`, and in `Pickle/Steps/` for the test steps. The build copies the
   mod to the game's `Mods` folder.
2. While building a phase: `run-tests.ps1 -Mod ColonistNamePlates -Filter <feature file or line>`,
   plus `loads-cleanly`.
3. Before merging: `run-tests.ps1 -Mod ColonistNamePlates`, every scenario.
4. Look check: `run-tests.ps1 -Mod ColonistNamePlates -Filter @looks`.

Expected: exit code 0, and no errors or warnings in the log from our mod.

## Where each scenario is checked

| Spec scenario | How |
|---|---|
| 1.1, 3.1 menu, cost, no research | Pickle |
| 1.2, 1.3 walls in both directions, both sides | Pickle: placement. `@looks`: writing |
| 1.4, 1.5 bench beneath, no wall | Pickle |
| 1.6 to 1.12 buttons, list, assigning, clicking | Pickle through the hooks. Manual M1: real mouse |
| 2.1 to 2.6, 2.9 skill, level, flames, none, dash | Pickle. `@looks`: all 12 icons |
| 2.7, 2.8 tooltip | Pickle: text. Manual M1: appears on hover |
| 2.10 skill from another mod | Pickle with a test-only skill |
| 3.2, 3.5 outline, while placing | `@looks`. Manual M2 |
| 3.3 walking over | Pickle: path cost and speed |
| 3.4 marking behaves like a sign | Pickle: Story 1 and 2 scenarios on a marking |
| 3.6 to 3.8 ordered, cancelled, finished over | Pickle: bench, wall, floor, second marking |
| 3.9 delete button | Pickle |
| 3.10, SC-004 readable on any floor | `@looks` on light, dark and patterned floors. Manual M3 |
| 4.1 to 4.4 away and back, away click | Pickle: caravan and second map |
| 4.5 to 4.8 death, banished, kidnapped, prisoner | Pickle |
| 4.9 skill kept for the next colonist | Pickle |
| 4.10 save and load | Pickle |
| 5.1 to 5.4 several signs | Pickle: independence, overlap. `@looks`: three in a row |
| Edge: wall removed, fire, renamed, long names | Pickle |
| Edge: pawn or item on a marking, add to selection, double-click, inside a casket | Pickle through the hooks. Manual M1 |
| Edge: drag box, placing or targeting over a sign | Manual M1 |
| Edge: slave freed, temporary colonist, quest absence, dies while away, child, resurrected | Pickle where the state can be set; the rest in M4 |
| Edge: conduits, items, dirt, zones, wall sign above don't remove a marking | Pickle |
| Edge: floor removed or burned under a marking | Pickle: marking stays |
| Edge: no sowing, places it can't go | Pickle |
| Edge: skill's mod removed | Pickle: unknown skill name in the save |
| Edge: added to an existing save | Manual M4 |
| FR-025 no DLC | `loads-cleanly` with the base game only (T012) |
| SC-006 100 signs | Pickle (`performance.feature`): frame time at most 10% above the same map without signs. Manual M5 |

## Manual checks

- **M1** With the mouse: click a sign, click it again, double-click it, hold shift and click it, drag a
  box over it, and click it while placing a building. Then click a bench with a sign above it: the
  bench is selected as usual. Hover for the tooltip. On an up-down wall, drag the deconstruct tool over a
  sign and watch a pawn take it down: note where the highlight sits and which way the pawn faces (R14).
- **M2** Pick a workbench to build and move it over a marking: the outline stays clear.
- **M3** At the zoom a new game starts with, read signs on both wall directions and markings on
  several floors. Try three signs on adjacent tiles, then with a tile between them.
- **M4** On an existing save: add signs, send someone out on a caravan or quest, bring them back.
- **M5** In a big colony, put many signs in view: no slowdown.

## Look states for `@looks`

At camera sizes 11 and 24: the wall sign in each of the four directions; the marking on light, dark
and patterned floor; for both, blank, name only, name with skill (no flame, one, two), dash, grey; all
12 icons; a long name; three signs in a row, adjacent and spaced; two signs back to back on an up-down
wall, with furniture under one, and on a left-right wall; a pawn under a sign on an up-down wall; two
signs over one tile, from facing walls; a marking while a bench is being placed over
it. On granite walls with granite floor around them: a sign alone on each of the four sides, signs back
to back on both walls, and blank signs on a left-right wall. Markings on eight floors in one scene
(wood planks, red carpet, concrete, paved tile, marble, sandstone, sterile tile, metal tile).
