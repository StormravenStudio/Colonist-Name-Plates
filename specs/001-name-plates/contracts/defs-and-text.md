# Contract: defs, textures and text

## Defs

defNames are saved in games and must not change after release.

| | `CNP_NameSign` | `CNP_NameMarking` |
|---|---|---|
| Label | name sign | name marking |
| Class | `Building_NameSign` | `Building_NameMarking` |
| Menu | Furniture, no research | Furniture, no research |
| Cost | 5 WoodLog | 2 WoodLog |
| Size | 1x1, rotatable; picture 1.25x1.25 (R14) | 2x1, not rotatable |
| Placement | `Placeworker_AttachedToWall` | `PlaceWorker_NameMarking`, Light affordance |
| Building | not an edifice, `isAttachment` | not an edifice, not deconstructible |
| Altitude layer | `DoorMoveable`, drawn above walls by offset (R2) | `FloorEmplacement` |
| Damage | hit points, flammable | none |
| Movement | Standable, path cost 0 | Standable, path cost 0 |
| Plants | no effect | `blockPlants` |
| Beauty | 0 | 0 |
| Drawing | map mesh plus GUI overlay | map mesh plus GUI overlay |

Neither can be minified. Both use `CompNameSign` with one slot.

## Textures (`Textures/ColonistNamePlates/`)

| Path | What |
|---|---|
| `NameSign_north` | wall is above the sign on screen: a plain wide plank, nothing else |
| `NameSign_south` | wall is below the sign on screen: the same picture as `NameSign_north` |
| `NameSign_east`, `NameSign_west` | wall is to the right or left: the same plank under an arm fixed to that side; mirror images |
| `NameMarking` | 2:1; outline at the very edge of both tiles, dark see-through backing inside |
| `Skills/<defName>` | 12 white icons on transparent, clear at 10 pixels |

The four wall signs are 256x256 for 1.25 tiles (204.8 pixels per tile). Pixels from the top left:

| | Plank | Arm |
|---|---|---|
| north, south | x 34 to 222, y 83 to 218 | none |
| east | x 13 to 201, y 83 to 218 | x 13 to 251, y 30 to 54, wall edge at x 218, two hangers down to the plank |
| west | mirrored | mirrored |

The plank fills its rectangle to the edges, because the game stretches exactly that part behind longer
writing (R14). It is dark and even enough for white text (contrast at least 4.5 to 1).

Skill defNames: Shooting, Melee, Construction, Mining, Cooking, Plants, Animals, Crafting, Artistic,
Medicine, Social, Intellectual. Pictures as listed in FR-015.

The writing area of every board is empty: names and icons are drawn by the game. Passion flames and
the assign button use the base game's textures.

## Text (Keyed, prefix `CNP_`)

| Key | English |
|---|---|
| `CNP_Assign`, `CNP_AssignDesc` | Assign colonist / Choose whose name this sign shows. |
| `CNP_Unassign`, `CNP_UnassignDesc` | Unassign / Leave this sign blank. |
| `CNP_Skill`, `CNP_SkillDesc` | Skill: {0} / Choose a skill to show, or none. |
| `CNP_NoSkill` | No skill |
| `CNP_Delete`, `CNP_DeleteDesc` | Delete marking / Remove this marking now. No work needed. The wood is not returned. |
| `CNP_Away` | {0} is away. |
| `CNP_TipName`, `CNP_TipNameSkill` | {0} / {0}, {1} |
| `CNP_InspectBlank`, `CNP_InspectAssigned`, `CNP_InspectAway` | Nobody assigned / Assigned to {0} / Assigned to {0} (away) |
| `CNP_TileTaken` | There is already a building here. |

The away note is a silent message (`RejectInput` style, not saved to history) that doesn't move the
camera when clicked.
