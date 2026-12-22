# Contract: test hooks

What the Pickle steps may call. These are `public` in the mod assembly and are what the game path uses
too, so tests don't exercise a copy.

| Hook | Use |
|---|---|
| `CompNameSign.Colonist`, `.Skill`, `.State`, `.Contents` | read what a sign holds and shows |
| `CompNameSign.TryAssignPawn(pawn)`, `.Unassign()`, `.SetSkill(def or null)` | what the dialog and buttons call |
| `CompNameSign.AssigningCandidates` | who the list offers |
| `CompNameSign.TipText` | tooltip text |
| `MapComponent_NameSigns.RefreshNow()` | run a state check without waiting |
| `MapComponent_NameSigns.Signs` | all signs on the map |
| `SignClicks.SignAt(map, mapPosition)` | hit test |
| `SignClicks.Click(map, mapPosition, addToSelection)` | one click; returns false when the click isn't ours |
| `SignClicks.SwallowsDoubleClick(map, mapPosition)` | whether a second quick click is ignored |
| `Building_NameMarking.DeleteNow()` | the delete button |
| `Building_NameSign.BoardRect` | the board on the map, for hit tests |
| `CompNameSign.DrawnContents` | what was last painted, on both versions: `Rect` (all of it, including any part past the board), `Name` (as cut), `Icon` or `ShortLabel`, `Level`, `Flames`, `Grey`, `Backing` (none, grey or wood). Which part of the picture a wood backing showed is not reported by the mod: the steps watch the draw itself |

Rules for the steps:

- Timing scenarios (SC-003) wait 60 ticks instead of calling `RefreshNow`.
- Building over a marking uses a real frame completed by a colonist at least once per kind (building,
  floor), not only `GenSpawn`.
- Click scenarios record the camera position and size before and after.
- Overlap and cut-name checks read `DrawnContents`, since contents may grow past the board (R8).
- The steps the scenarios need are listed in [test-steps.md](./test-steps.md).
- The real mouse path (`MapComponentOnGUI`) is manual check M1.
