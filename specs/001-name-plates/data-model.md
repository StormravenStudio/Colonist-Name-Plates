# Data model: Colonist Name Plates

## Sign (`CompNameSign`, on both buildings)

| Field | Saved | Rules |
|---|---|---|
| Colonist | yes, pawn reference | none or one; a missing pawn loads as none |
| Skill | yes, defName string | none or one; starts as none; an unknown name counts as none, without an error |
| State | no | worked out from the colonist (below) |
| Contents | no | cached for drawing (below) |
| Suspected gone | no | true after one "other world pawn" check (R4) |

A marking also keeps the top, foundation, temporary and under-layer terrain of its two tiles, so that
removing a top floor isn't read as laying a new one. Not saved: read again when it spawns.

## States

| State | When | Looks | Click |
|---|---|---|---|
| Blank | no colonist | empty board, or outline only for a marking | selects the sign |
| Normal | colonist is on the sign's map, or inside something on it | full colours | selects the colonist, then the sign |
| Grey | colonist belongs to the colony but is elsewhere | everything grey | shows the note, selects the sign |

```text
Blank  --assign-->              Normal or Grey
Normal --leaves the map-->      Grey
Grey   --comes back-->          Normal
Normal/Grey --gone, unassign--> Blank   (skill kept)
Normal/Grey --reassign-->       Normal or Grey, new colonist, same skill
```

"Gone" is: dead, destroyed, no longer of the player's faction, a prisoner, turned into a ghoul,
kidnapped, or left behind for good. The order of checks is in research R4.

Changing between free colonist and slave changes nothing. A blank sign never fills itself again.

## Contents (cached per sign)

| Field | From |
|---|---|
| Short name, full name | pawn |
| Skill icon or short label | `SkillIcons` |
| Level text | `GetLevel()`, or "-" when totally disabled |
| Flames | 0, 1 or 2 |
| Grey | state |
| Layout | font size, cut name and rectangles for the current zoom step and free width |

Values are compared on each state check. The layout is rebuilt only when a value, the zoom step or the
free width changes.

## Map register (`MapComponent_NameSigns`, one per map)

All spawned signs on the map, filled by the buildings as they spawn and despawn, never saved. Used for
state checks, hit tests, neighbour gaps, outlines and finding markings on a tile.
