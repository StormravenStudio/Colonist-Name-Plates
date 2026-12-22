# Contract: custom Pickle steps

The steps the scenarios in `Pickle/Features/` need beyond Pickle's own, by step file. The exact wording
is in the feature files. Build only the ones the current phase's feature file uses.

Notes for all of them:

- All game access goes inside `OnMain`. If a built-in camera, screenshot, window or close-dialog step
  fails off the main thread after a save loads, write an `OnMain` version.
- Pawns are looked up by the name the scenario first gave them, also after a rename.
- `(x, z)` stands for `({int}, {int})`. `...` repeats the start of the step before it.
- A step is listed under the first phase that needs it, so some sit in an earlier file than their
  subject suggests.

## CommonSteps (Phase 1)

Same approach as Animal Gacha Machine's master save.

- `the master test save {string} is up to date`: build or rebuild it, trial-load it, refresh Pickle's
  fixture list. That refresh uses reflection, so a Pickle update could break it.
- `the loaded map matches the master test map definition`: check the map and load log, quiet the
  storyteller. The map is described at the top of `wall-sign.feature`.
- `the master test save {string} was not changed`: compare hash and write time.
- `I save and reload the game`: a scenario save; fails on logged errors or our warnings.
- `the game runs for {int} ticks`: ticks even while paused, unlike the built-in wait.
- `the texture {string} exists`, `the text key {string} exists`
- `no warnings involving Colonist Name Plates were logged while the game started`
- `I set the camera size to {int}`: the exact camera size
- `the camera has not moved or zoomed`: compared with what the last click step noted

## SignSteps (Phase 3)

**Clicks.** Each notes the camera first, calls `SignClicks.Click` and keeps the result.

- `I click sign {string}` (the board; a marking's west tile), `I click the tile of sign {string}`,
  `I click the cell (x, z)` (the cell's centre), `I click sign {string} holding add-to-selection`
- `I double-click sign {string}`: click, then again only if `SwallowsDoubleClick` is false
- `the click was taken by a sign`, `the click was left to the game`
- `the game would select the {string} first at (x, z)`: what the game's own selection finds first at
  the cell's centre (`GenUI.ThingsUnderMouse`), since a click left to the game selects nothing in a test
- `the boards of signs {string} do not overlap`: compare `Building_NameSign.BoardRect`, each pair
- `the board of sign {string} lies wholly on the tile (x, z)`: all of `BoardRect` is inside that
  tile's square (edges may touch)
- `the board of sign {string} reaches past the tile (x, z)`: some of `BoardRect` is outside that
  tile's square

**Art round 2 (T045b), new**

- `I click the cell (x, z) off centre by ({int}, {int}) hundredths`: `SignClicks.Click` at the cell's
  centre moved that many hundredths of a tile east and north (negative: west and south). Notes the
  camera and keeps the result, as the other click steps do. No clamping or snapping to the cell centre
- `the board of sign {string} spans {int} to {int} across and {int} to {int} up, in hundredths of a tile
  from the centre of (x, z)`: `BoardRect` xMin, xMax, yMin, yMax minus the cell's centre, each within
  0.02 of a tile of the number given (negative numbers must match)
- `sign {string} draws its writing with no backing`, `sign {string} draws its writing on a {word}
  backing` (`wood` or `grey`): wait some frames, then `DrawnContents.Backing` is exactly that. Fails
  when the sign has nothing drawn, has no name drawn, or was last painted more than 2 frames ago
  (`DrawnContents.Frame`)
- Every step above and below that reads a drawing this way, when the backing is `wood`, also requires
  the picture really drawn into `DrawnContents.Rect` to be the plank of the sign's direction, each edge
  within 1.5 pixels of the rectangles in [defs-and-text.md](./defs-and-text.md). A test-only Harmony
  postfix records the texture coordinates of each draw of a sign picture, on
  `GUI.DrawTextureWithTexCoordsImpl` in the game's `UnityStubs.dll`, to which every overload of
  `GUI.DrawTextureWithTexCoords` forwards (`Widgets.DrawTexturePart` flips y and calls one of them).
  Fails when no such draw was recorded in the last 2 frames
- `the writing on sign {string} starts at the top of its board`: wait some frames; freshness as above.
  Project `BoardRect` to the screen (`MapToUIPosition`). First require `DrawnContents.Rect.height` to be
  more than 3 pixels over the board's height (fail otherwise: the case isn't being tested), then
  `Rect.yMin` is within 1.5 pixels of the board's top edge on screen
- `the writing on sign {string} is centred on its board`: the same, but `Rect.center.y` is within 1.5
  pixels of the board's centre on screen
- For both placement steps: the 3 pixels are twice the 1.5 pixel tolerance, because top-edge and centred
  writing differ by half the height over the board. Don't lower one without the other. Use them at camera
  size 24. At 11 the writing (name and one skill line) is only about 2.5 pixels taller than the board
  (24 against 21.6 at 1280x720, 35 against 32.4 at 1920x1080), too little to tell the two apart
- `the writing on sign {string} is between {int} and {int} hundredths of a tile wide`: wait some frames;
  freshness as above. `DrawnContents.Rect.width / Find.CameraDriver.CellSizePixels * 100` is in that
  range, ends included
- `the menu icon of def {string} is the texture {string}`: the def's `uiIcon` is the very texture
  `ContentFinder<Texture2D>` returns for that path; fail when the path has no texture

The existing `sign {string} is painted at full strength` / `painted faded` now also serve wall signs,
and `a finished {string} is put at (x, z)` with `Wall` makes the facing wall of a one-tile passage.

**Placing and building**

- `a name sign {string} hangs on the wall {word} of (x, z)`: spawn, remember the letter
- `a name sign can be placed on the wall {word} of (x, z)`
- `a name sign cannot be placed at (x, z) in any direction, and a reason is given`
- `I order a name sign on the wall {word} of (x, z)`, `the sign at (x, z) is called {string}`
- `a {string} can be ordered at (x, z)`, `I order a {string} at (x, z)`
- `the colonist {string} builds the order at (x, z)`: a real frame, materials delivered, finished by
  that colonist's work
- `the colonist {string} deconstructs sign {string}`
- `a finished {string} is put at (x, z)`: must not wipe signs or markings already there
- `the cell (x, z) holds a {string}`, `... holds no {string}`,
  `... is standable with no added walking cost`
- `the wall at (x, z) is destroyed`
- `the wall from (x, z) to (x, z) is made of {string}`: replaces the test map's wooden wall pieces
  with that stuff (for example `BlocksGranite`); use before hanging signs
- `I note the wood on the map`, `exactly {int} wood has been used up`
- `the build menu tab {string} offers {string}`, `def {string} needs no research`,
  `def {string} costs exactly {int} {string}` (and nothing else),
  `def {string} gives no beauty and no stat bonus`

**Assigning, selecting, reading**

- `I assign {string} to sign {string}`: `TryAssignPawn`
- `the assign list of sign {string} offers {string}`, `... does not offer {string}`
- `I select sign {string}`, `I select the colonists {string} and {string}`
- `only the colonist {string} is selected`, `only sign {string} is selected`, `nothing is selected`,
  `the selection is exactly {string}`
- `sign {string} offers the button {string}`, `I press the button {string} on sign {string}`: the real
  gizmo, found by label
- `sign {string} is assigned to {string}`, `sign {string} is blank`,
  `sign {string} shows the name {string}`, `sign {string} shows no name`
- `the inspect text of sign {string} says {string}`,
  `the tooltip of sign {string} shows the full name of {string}`
- `sign {string} is drawn with the texture {string}`
- `sign {string} draws the name uncut`: wait some frames, then read `DrawnContents`. Fails when the
  sign has nothing drawn (`DrawnContents` null or empty, or no name in it)
- `sign {string} draws the name {string}`: wait some frames; freshness as above. `DrawnContents.Name`
  equals the text exactly
- `sign {string} draws fewer than {int} letters of the name before the ellipsis`: the same, but the
  drawn name ends in "…" and the part before it is a start of the colonist's short name, at least one
  character long and shorter than the number given

**Damage and pawns**

- `sign {string} is flammable`, `sign {string} takes {int} damage`, `sign {string} has lost hit points`,
  `sign {string} is destroyed by damage`
- `the colonist {string} is renamed with the nickname {string}`
- `the colonist {string} stands at (x, z)`: moves an existing colonist
- `a prisoner {string} is held at (x, z)`; `a visitor`, `a colony animal`, `a slave` `{string} stands at
  (x, z)`: each makes a new pawn

## SkillSteps (Phase 4)

- `{string} has {string} at level {int} with {int} flames`, `{string} is incapable of the skill {string}`
- `{string} learns enough to reach level {int} in {string}`: through real XP
- `I open the skill list of sign {string}`, `the open list offers the skill {string}`,
  `I choose the skill {string} from the open list`, `I choose {string} from the open list`,
  `I choose the test skill from the open list`
- `I set sign {string} to show {string}`, `... to show the test skill`: `SetSkill`
- `sign {string} shows no skill`, `... shows the icon of {string}`, `... shows level {string}`,
  `... shows {int} flames`, `... shows the short name {string} in place of an icon, ignoring case`
- `the tooltip of sign {string} shows the full name of {string} and nothing else`,
  `... and the skill {string}`, `... and the test skill`
- `a test skill from another mod labelled {string} exists`: added at runtime with skill records,
  removed after the scenario
- `{string} has the test skill at level {int} with {int} flames`
- `a child colonist {string} stands at (x, z)`, `a baby colonist {string} lies at (x, z)`

## MarkingSteps (Phase 5)

- `a name marking {string} lies at (x, z)`, `I order a name marking at (x, z)`
- `a name marking can be placed at (x, z)`, `a name marking cannot be placed at (x, z), and a reason is given`
- `the floor from (x, z) to (x, z) is {string}` sets it; `the floor at (x, z) is {string}` checks it
- `I order {string} flooring at (x, z)`, `{string} flooring can be ordered at (x, z)`
- `I cancel the order at (x, z)`, `the order at (x, z) becomes a part-built frame`,
  `nothing is designated or ordered at (x, z)`
- `the floor at (x, z) is removed`, `the floor at (x, z) burns`
- `I note the walking cost from (x, z) to (x, z)`, `the walking cost from (x, z) to (x, z) is unchanged`
- `the colonist {string} can walk from (x, z) to (x, z) straight across sign {string}`
- `a stack of {string} lies at (x, z)`, `dirt lies at (x, z)`,
  `a stockpile zone covers (x, z) to (x, z)`, `a growing zone covers (x, z) to (x, z)`
- `sowing is refused at (x, z)`, `sowing is offered at (x, z)`
- `I note the messages shown`, `no new message or letter has appeared`
- `the wood used up is only what the {string} costs`, `the wood on the map is unchanged`
- `sign {string} is not flammable`, `sign {string} cannot be damaged`
- `I hold a {string} ready to place over (x, z)`: the build menu's own tool, selected. Its ghost
  follows the real mouse, so a second ghost is drawn over the tile until the scenario ends
- `the floor from (x, z) to (x, z) has {string} lying under it`: sets the under-floor, the top stays
  (Phase 8)

## PaintSteps (Phase 8)

Test-only Harmony postfixes on `SignPainter.Paint` and `GenDraw.DrawFieldEdges`; the mod has no hooks
for these.

- `sign {string} is painted at full strength`, `sign {string} is painted faded`: the opacity it was
  last painted with; fails when it is not being painted now
- `I note how wide sign {string} is painted`, `sign {string} is painted narrower than noted`,
  `... as wide as noted`: the width of `DrawnContents.Rect`, within one pixel
- `the outline of sign {string} is drawn on top`, `... is not drawn on top`: whether the game was
  asked to draw the edges of exactly its cells in the last frames

## WhereaboutsSteps (Phase 6)

- `{string} leaves the map in a caravan`, `{string} comes home from the caravan`
- `a second colony map exists`, `{string} moves to the second colony map`,
  `{string} comes back to the first map`
- `signs {string} are carried to the second colony map as a gravship carries them` (Phase 8):
  `PreSwapMap`, despawn, spawn there, `PostSwapMap`; a wall sign gets a new wall there
- `{string} leaves on a quest that brings them back`
- `{string} is put into a cryptosleep casket at (x, z)`
- `{string} dies`, `... is resurrected`, `... is banished`, `... is left behind for good`,
  `... is kidnapped`, `... is returned to the colony`, `... is taken prisoner by the colony`,
  `... is enslaved by the colony`, `... is freed from slavery`
- `a temporary colonist {string} joins on a quest at (x, z)`, `the temporary colonist {string} leaves`
- `{string} dies and the game runs for {int} ticks in the same frame`
- `sign {string} is grey`, `sign {string} is in full colour`
- `the away note for {string} is shown, pointing nowhere`,
  `only the casket holding {string} is selected`
- `I note what every sign holds`, `every sign holds what was noted`
- `I save and reload the game with the saved skill of sign {string} changed to {string}`,
  `... with the saved colonist of sign {string} changed to a missing pawn`

## SeveralSignsSteps (Phase 7)

- `the drawn contents of signs {string} do not overlap`: wait frames, then compare `DrawnContents.Rect`,
  not the boards. Fails when any listed sign has nothing drawn (`DrawnContents` null or empty)
- `{int} more name signs hang side by side on the wall north, starting at (x, z)`,
  `{int} more name markings lie side by side, starting at (x, z)`,
  `the map has {int} name signs and markings`
- `the cells from (x, z) to (x, z) are roofed`, `{int} extra colonists stand in the test area`
- `a colonist {string} stands at (x, z)`: makes a new colonist
- For `looks.feature`: `twelve name signs, one for each base skill, hang on the wall north, every 3
  tiles from (x, z), each assigned to {string}`; `twelve name markings, one for each base skill, lie in
  3 rows of 4 around (x, z), each assigned to {string}`; `signs {string} are assigned to {string} and
  show {string}`

## PerformanceSteps (Phase 8)

- `the walls for 50 name signs stand around (x, z)`
- `I measure the average frame time over {int} frames at normal speed as the baseline`
- `50 name signs and 50 name markings are built there, each assigned and showing a skill`
- `all 100 signs are in view`
- `the average frame time over {int} frames at normal speed is at most {int} percent above the baseline`:
  asserts on the time from frame to frame. Also attaches how long painting the signs took per frame,
  and warns when vertical sync can't be turned off (then the assertion hides small costs)
