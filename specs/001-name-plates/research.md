# Research: Colonist Name Plates

Checked against the RimWorld 1.7.5041 game code and Core Defs. Points that need the running game are
marked **check in game**; their results are in the first section.

## Results of the in-game check (T011)

Run on RimWorld 1.7.5041, which runs on the game's new engine (Waylith, .NET 10) with a stand-in for
Unity. The desktop was locked, so the engine dispatched no `OnGUI` (0 calls over 31 frames) and
screenshots came out blank. The probe therefore called the game's own `UIRootOnGUI` with events it
made, and rendered the game camera into a texture. The probe code was temporary and is not committed.

| Risk | Result |
|---|---|
| R1, the click arrives before the selector acts | **Holds** (hand-made events, real game methods; a real mouse is still manual check M1) |
| R2, board above walls in four directions, bench keeps its clicks | **Holds**. One finding, back-to-back signs on an up-down wall overlapped, is settled below |
| R8, a name reads at camera size 24 | **Holds**. Seen 2026-12-22 at 1920x1080: "Ada", "Bram" and "Sparks" are legible at the 10-pixel smallest size, about as small as pawn labels |

**R1.** `MapComponentOnGUI` runs before `Selector.SelectorOnGUI` for both mouse-down and mouse-up.
On a wall sign's board, the game alone selects the wall. With a throwaway handler that set
`dragBox.active = false` on the mouse-up, only the colonist was selected. The second mouse-down of a
double-click also reaches the map component first, unused, with `clickCount == 2`.

The selector tests the mouse-up with `Event.current.rawType`, not `type`. The click handler (T015)
must do the same, or it can disagree with the selector about which events are mouse-ups.

**R2.** Camera renders show the board on top of the wall for north, south, east and west. Clicking a
bench or chair on a sign's own tile selects the bench or chair; an empty sign tile gives the sign.

Finding: a sign on tile (124, z) and one on (126, z) hang on the same wall tile from either side. With
the picture moved 0.9 of a tile onto the wall, as the game does with its own wall attachments, their
boards had 0.66 of a tile in common. Signs back to back on a left-right wall had 0.05 of a tile in
common with the picture moved 0.9; code review (2026-12-22) changed north and south to 0.87, which
leaves their boards just apart. Their writing is taller than the boards and is moved apart (R8).

**Superseded by R14.**

**Decision** (2026-12-22): east and west pictures move only 0.5 of a tile, so the sign hangs out from
the wall on its own side, as its bracket art shows. The boards then span x 124.57 to 125.43 and 125.57
to 126.43. These spans are worked out from the def; the look is still to be seen in game (T047).

- The board covers part of the sign's own tile. A click on the board is the sign; a click on the rest
  of the tile, its centre included, goes to whatever stands there.
- By the game's drawing heights, the board is drawn over furniture on that tile, and under items and
  pawns.
- Considered: moving one board up and one down on the wall (the upper board covers the lower sign's
  bracket), and refusing the second sign (breaks "either side of a wall").

**R8, numbers only** (1920x1080, taken from `DrawnContents`): at camera size 24 a tile is 22 pixels,
the font is 10, a wall board is about 20 pixels wide, and the painted widths are 23 for "Ada", 28 for
"Bram" and 36 for "Sparks". So even short names are slightly wider than a wall board at the starting
zoom and get the dark backing. A later screenshot with the desktop unlocked shows
they read.

## R1. Clicking a sign

**Decision**: a `MapComponent` handles clicks in `MapComponentOnGUI`. No Harmony patch.

The game calls `MapComponentOnGUI` before `Selector.SelectorOnGUI` in the same GUI event. A plain
click on the map is a mouse-up while `Find.Selector.dragBox.active` is true and `dragBox.IsValid` is
false. When that happens over a sign, our component:

1. sets `dragBox.active = false`, so the selector does nothing with this click;
2. does the selection itself (table below).

It doesn't call `Event.Use()` on the mouse-up, so everything else that watches it still sees it.

`dragBox.active` is only set by a mouse-down that nothing else took. While the player is placing a
building or picking a target, those tools use the mouse-down first, so our code never runs. That
covers "another action is in progress" with no special case. A dragged box has `IsValid` true and is
left to the game.

| Sign | Plain click | With add-to-selection held |
|---|---|---|
| Blank | select the sign | add the sign |
| Colonist here, not selected | select only the colonist | add the colonist |
| Colonist here, already selected | select only the sign | add the sign |
| Grey | select the sign, show the note | add the sign, show the note |

"The colonist" means `pawn.SpawnedParentOrMe`: the pawn, or the casket or carrier holding them.
`Selector.Select` never moves the camera when the thing is on the current map.

**Double-click**: the second mouse-down arrives with `clickCount == 2`, and the game would then select
everything matching on screen. If the click before it was on this same sign, just now and at about the
same screen position, we call `Event.Use()` on that mouse-down. The drag box never starts, so its
mouse-up does nothing either. Our handler runs before windows, buttons, designators and the targeter,
so it leaves the event alone when the pointer is on the interface, a designator is selected or the
targeter is busy.

**Alternatives considered**
- Harmony prefix on `Selector.SelectUnderMouse`: works, but the constitution puts patches last and
  many mods patch this class.
- `CompSelectProxy` (the game's own redirect): the selection is cleared before it is consulted, so it
  can't tell a first click from a second. It would also redirect drag boxes, the mouseover readout
  and right-click menus.

## R2. What counts as clicking the sign

**Decision**: test the pointer against the drawn board, not only the tile.

A wall attachment occupies the tile in front of the wall. On a left-right wall it is drawn on the wall,
so going by tiles alone, clicking the visible board could select the wall. On an up-down wall it hangs
over its own tile (R14).

- **Wall sign**: the pointer is on the board's rectangle. Its own tile also counts when nothing else
  selectable is there.
- **Floor marking**: the pointer is on its two tiles and `GenUI.ThingsUnderMouse` returns the marking
  first, so a pawn or item on it wins.
- A pawn within the game's 0.4-tile click radius wins over either version.
- A pointer over the colonist bar is never a sign click.

The sign's `altitudeLayer` is `DoorMoveable`, just under `Building`, because the game sorts things
under the mouse by it. Clicking a bench's own tile, outside the board, then gives the bench, as if the
sign weren't there (FR-021). The board is still drawn above the wall through the height part of the draw offsets.

## R3. Assigning

**Decision**: subclass `CompAssignableToPawn` and use the game's own assign dialog.

- Candidates: living humanlikes of the player's faction on all maps, in caravans and in transporters,
  leaving out prisoners and subhumans (ghouls). `FreeColonists` can't be used: it leaves slaves out.
- `TryAssignPawn` replaces the current colonist, since the base version would keep both.
- `PostDeSpawn` and `PostSwapMap` do nothing. The base versions unassign, which would clear signs on
  a gravship.
- `drawAssignmentOverlay` is off; we draw the name.
- Pawn ownership isn't touched, so one colonist can have any number of signs.

## R4. Here, away or gone

**Decision**: work the state out from the pawn, in this order.

| Check | State |
|---|---|
| null, destroyed, dead, not of the player's faction, or a prisoner | Gone: clear the colonist, keep the skill |
| kidnapped (`PawnUtility.IsKidnappedPawn`) | Gone. They keep the player's faction at first, so this needs its own check |
| `MapHeld` is the sign's map | Here |
| `MapHeld` is another map | Away |
| world pawn in a caravan, transporter, quest, on loan or teleporting (`WorldPawns.GetSituation`) | Away |
| any other world pawn (left behind on a closed map, for example) | Gone, once seen on two checks in a row |
| not a world pawn and on no map (in transit) | Away |

The two-in-a-row rule guards against a pawn caught halfway through a move.

**When**: every 30 ticks on every map with signs, half a second at normal speed. Two checks fit the
one second in SC-003. While paused, the current map also refreshes every 0.5 s of real time, so a
rename shows at once.

**Alternative considered**: patching death, kidnapping, faction and caravan code. Many patches for a
result that polling gives cheaply.

## R5. Building over a marking

**Decision**: listen to `map.events.BuildingSpawned` and `map.events.TerrainChanged`. No patch.

- The marking is a non-edifice building, so the game lets buildings and floors be ordered over it and
  doesn't make builders clear it first.
- **Building finished** on any of its tiles: destroy the marking. Ignored: frames, conduits
  (`isPowerConduit` or the `Conduits` layer, which covers other mods' pipes), attachments, and the
  marking itself. A finished marking therefore replaces an older one it overlaps.
- **Floor finished**: `TerrainChanged` also fires when floors are removed, burned or flooded. The
  marking remembers the top, foundation and temporary terrain of its tiles, and goes only when one of
  them changed to something the player can build (`BuildableByPlayer`). Removing or burning a floor
  leaves the marking.
- If the building finishes while the marking is still a blueprint or frame, that order is cancelled.
- We subscribe in `FinalizeInit`, after loading, so loading a save never removes a marking.

The game refuses the same marking in exactly the same spot ("identical thing exists"). Overlapping by
one tile works. A same-spot replacement would change nothing, so this stays.

## R6. The marking's Def

- `blockPlants` stops sowing (`ThingDef.BlocksPlanting`).
- `useHitPoints` false and flammability 0: it can't be damaged or burn.
- `pathCost` 0, `Standable`, beauty 0.
- `terrainAffordanceNeeded` Light refuses deep water.
- `rotatable` false.
- `building.deconstructible` false: the delete button is the only way to remove it, and nothing
  returns the wood.
- A small `PlaceWorker` refuses tiles with a wall, furniture or other building on them, built or
  ordered. The game would allow a non-edifice under furniture.

The wall sign follows the vanilla wall lamp: `isAttachment`, `Placeworker_AttachedToWall`, not an
edifice, no terrain need. The game already destroys attachments with their wall.

## R7. Drawing

**Decision**: board, marking backing and outline are ordinary printed graphics. Name, icon, level and
flames are drawn in `DrawGUIOverlay`.

- Printed graphics are part of the map mesh and cost nothing per frame.
- `DrawGUIOverlay` is only called for things in view and out of fog, on repaint.
- `GUIStyle.fontSize` takes any size in 1.7, so text stays sharp at every zoom.
- `TextMesh` is an empty class in the 1.7 engine and draws nothing. `TextMeshPro` renders, but through
  a shader made for the planet view and an atlas that has to be tracked.

A GUI overlay is drawn over pawns, so contents fade to 30% while a pawn stands on a marking.

While a `Designator_Place` is active, the outlines of markings in view are also drawn with
`GenDraw.DrawFieldEdges`, above the placement ghost (FR-006).

## R8. Being readable at normal zoom

This is the main design risk. The game starts at camera size 24. On a 1080-pixel-high screen that is
**22 pixels per tile**, and 49 fully zoomed in. A six-letter name squeezed into one tile at 22 pixels
can't be read.

**Decision**: text scales with zoom but never goes below 10 pixels. When the name no longer fits the
board, the contents may grow past it, on a backing of their own (dark like the one under pawn names for
a marking, wooden for a wall sign, R14), up to:

- two tiles in total for a wall sign and three for a marking; and
- half the gap to the nearest sign in the same row on each side, so neighbours never overlap. The gap
  is measured between board centres, not tiles: signs back to back on an up-down wall are one tile
  apart, like signs on adjacent tiles.

A marking's name grows like this, and if it still doesn't fit, it is cut with "…". A wall sign's name
never widens the sign to be written whole (change C1): one that doesn't fit the board at the smallest
font is cut to its first 4 letters and "…", with the font as large as fits that cut, and the sign grows
past the board only for the cut. It is left whole if the cut would be no narrower, and cut further,
down to one letter, only where the room beside the sign is too small. This is judged per zoom step.
The tooltip has the full name. The skill row
is not cut to fit: at the smallest font the level and flames move onto further lines, and only in very
narrow spaces does an icon shrink or a short skill label get cut. "Same row" means board centres less
than 0.75 of a tile apart in height and at least 0.25 of a tile apart sideways. Blank signs limit
their neighbours too. At the two
furthest zoom levels the contents are hidden, as the game does with its own labels.

**Above and below** (code review, 2026-12-22): at starting zoom a name with a skill is more than a
tile high, so signs back to back on a left-right wall, a wall sign over a marking, and signs or
markings in consecutive rows would write over each other. Nothing is cut or shrunk for this. Contents
that share screen columns are moved apart vertically, only as far as needed: the two of a pair give
way equally, and in a longer stack the rest goes upwards (`SignStacking`). Moved contents get the
dark backing. Boards and click areas stay where they are. The limit of this: in a tall stack (several
consecutive rows with skills, far zoomed out) the writing drifts off its own sign, by about a quarter
of a tile per extra row at the starting zoom; the order is kept, and zooming in puts it back.

**Turned marking** (same review): a gravship landing turns what it carries, rotatable or not. The
marking is laid two wide again, on the free place at or beside its turned tiles. A place holding
another marking is never free. With none free it takes the first place without a marking, whatever
else is there, and replaces a marking only when every place holds one. Known limit (not seen in
game): a wall or furniture carried by the same ship and set down after the marking, onto the place
chosen, removes the marking and its assignment.

**Consequence to tell the customer**: signs on directly adjacent tiles have about 22 pixels each at
starting zoom, so names are cut there and read in full when zoomed in. Leaving a tile between signs
avoids it. The look check covers both cases at camera sizes 11 and 24.

## R9. Contents

- Level: `SkillRecord.GetLevel()`, the number the skill list shows. `TotallyDisabled` gives a dash
  and no flames.
- Flames: the game's own `PassionMinorIcon` and `PassionMajorIcon`. An unknown passion from another
  mod shows none.
- Icons: a `SkillDef` to texture lookup by defName, for the 12 base skills. Any other skill shows the
  first four letters of its label.
- The chosen skill is saved as a defName string. Saving it as a Def would log an error when the mod
  that added it is gone.
- Name: the pawn's short name.

## R10. Performance (SC-006)

The customer asked about this directly.

| Work | Cost |
|---|---|
| Boards, outlines | map mesh, none per frame |
| Contents | per sign in view: a few cached rects, strings and textures |
| Layout (font size, cutting, neighbours) | only when contents, zoom step or nearby signs change |
| State check | every 30 ticks per sign: a few field reads |
| Clicks | only on mouse events over the map |
| Remembering a skill on a blank sign | one string, nothing per frame |

Checked with 100 signs in view against the same colony without them.

## R11. Harmony

No patches. Harmony stays a listed dependency, as the PRD says, and the entry point stays ready. If a
playtest shows a click conflict that can't be solved from outside, R1's prefix is the fallback, and
the plan is updated first.

## R13. Where the board sits (art round 1, 2026-12-22)

**Replaced by R14**, except the rule for north and south signs on the same wall piece.

The customer wants the board on the wall, not over the floor. A look at the game showed two causes: the
round 1 mock-up drew the sign half a tile too low, and in game the board also reached about 0.1 of a
tile over the floor, because the def's board rectangle was about 0.06 of a tile higher than the painted
board.

**Decision**: the picture is centred on the wall piece in all four directions, so the whole sign lies
within that tile. Positions below are the picture's centre from the wall piece's centre, in tiles.

| Sign | Alone on its wall piece | Sharing it |
|---|---|---|
| wall above (north) | (0, -0.01) | the same |
| wall below (south) | (0, -0.01) | (0, 0.62) when a north sign is opposite |
| wall right (east) | (0, 0) | (-0.5, 0) with any other sign on that piece |
| wall left (west) | (0, 0) | (0.5, 0) with any other sign on that piece |

- The painted board is at the same place in all four pictures: 122 by 76 of 128 pixels, its centre
  0.18 of a tile below the picture's centre. North and south are the same picture.
- With north and south opposite each other, the south board covers the north sign's beam, so they look
  like two boards under one beam. The south sign is printed a little higher so it always wins.
- The position is worked out when a sign on that piece is put up or taken down, and kept. Those signs
  are then printed again. Drawing, clicks and the writing's layout all use the same position. Nothing is
  added per frame.
- Known limit: on a wall corner or a single wall piece, a north or south sign and an east or west one
  still overlap by half. Both can be seen and clicked.

**Alternatives considered**
- Always half out on up-down walls, as before: the board is over the floor, which the customer doesn't want.
- Fixed positions, all on the wall: two signs on the same piece cover each other.
- Refusing the second sign: breaks "either side of a wall".

## R14. Two kinds of wall sign (art round 2, 2026-12-22)

The customer wants the sign on an up-down wall to stick out sideways under an arm, and the one on a
left-right wall to be a plain wide plank. This **replaces R13**, except for the rule for north and south
signs on the same wall piece.

**Decision**: all four pictures are square, 1.25 tiles across (`drawSize` 1.25), and show the same
plank, 0.92 by 0.66 of a tile. Only its place in the picture and the arm differ. In tiles:

| Sign | Picture's centre | Board's centre in the picture | Where the board ends up |
|---|---|---|---|
| wall above (north) | wall piece (0, 0) | (0, -0.11) | on the wall piece, z -0.44 to 0.22 |
| wall below (south) | wall piece (0, 0); (0, 0.68) when a north sign is opposite | (0, -0.11) | the same, or just above the north board |
| wall right (east) | own tile (0.06, 0) | (-0.10, -0.11) | on its own tile, x -0.50 to 0.42 |
| wall left (west) | own tile (-0.06, 0) | (0.10, -0.11) | mirrored |

- **Arm** (east; west is mirrored): from x -0.50 to 0.66, so it ends 0.16 of a tile over the wall, z
  0.36 to 0.48, with two short hangers down to the board.
- **Signs on both sides of an up-down wall** have board centres about 2.1 tiles apart. Nothing moves, and
  neither limits the other's writing. `SideSharedShiftTiles` goes. R13's known limit on
  wall corners goes too, since only north and south boards are on the wall.
- **East and west signs on one tile** (a passage one tile wide): the east one moves up 0.35 and the west
  one down 0.35. That the game allows two attachments on one tile is assumed (**check in game**). The register works this out by the sign's own tile, as it does north and south by wall
  piece. Known limit: the lower one's arm crosses the upper board, and signs on the next tiles along may
  touch them.
- **Clicks**: unchanged code. The board is the sign, and now covers its own tile's centre. The rest of the
  tile, under and beside the arm included, goes to what stands there, or to the sign when nothing does.
  With two signs on one tile, that empty part may give either. A pawn within 0.4 of a tile still wins.
- **Pawn on the tile**: an east or west sign's contents fade to 30%, with the marking's rule.
- **Selection brackets** go round the wall piece for north and south, and round the sign's own tile for
  east and west.
- **Menu icon**: `NameSign_east`, as the plank alone doesn't read as a sign.

**Writing.** Font sizes, the 10-pixel minimum, the width limits, flames and cutting (R8) don't change with R14, so
an up-down sign should read as well as a left-right one (**check in game**). Two changes:

1. *Wooden plate.* With a skill, the writing is bigger than the board even fully zoomed in (roughly 60 by
   36 pixels against 45 by 32, an estimate), so R8's grey backing would hide a plain plank completely. A
   wall sign's backing is now the plank itself: the board's part of the sign's own texture, stretched over
   the contents' rectangle (`GUI.DrawTextureWithTexCoords`, or the game's equivalent if the 1.7 engine
   lacks it; **check in game**). No extra texture. Its place comes from the def's board rectangle and
   `drawSize`. It is opaque, apart from the pawn fade. Markings keep the grey backing. The art must be
   dark and even enough for white text: contrast at least 4.5 to 1 against the plank's average colour.
2. *East and west writing starts at the board's top edge* and grows downwards when it is taller than the
   board, so the arm stays visible. Writing no taller than the board stays centred. `SignStacking` gets the rectangles with this already applied. North
   and south stay centred.

**Known limit** (T045f review): an east or west sign is drawn on its own tile, but some of the game's
overlays expect an attachment's picture to lean towards its wall. The drag highlight (for example while
marking for deconstruction) straddles the sign's tile and the tile beyond it, and a pawn working on the
sign from its own tile may face away from the wall. One drawing position can't satisfy both uses, so no
patch. Check both in game (quickstart M1).

**Alternatives considered**
- Smaller writing that fits the board: near the 10-pixel minimum when fully zoomed in, and still too wide
  at the starting zoom. The customer's concern is whether it can be read.
- Losing the flames or the free tile, which the customer allows: neither makes the name easier to read.
- A plank wider than a tile on left-right walls: it would overlap signs on adjacent tiles.
- Signs on left-right walls only, the customer's fallback: not needed unless the game pictures show that
  up-down signs can't be read.

## R12. Testing

- Pickle steps build their own small test save, as in Animal Gacha Machine, so the owner needn't make
  one by hand.
- Click logic takes a map position, the modifier state and the click count, so steps call it
  directly. The real mouse path is a manual check.
- **Check in game early**: event order for clicks (R1), board height over walls (R2), text at camera
  size 24 (R8).
