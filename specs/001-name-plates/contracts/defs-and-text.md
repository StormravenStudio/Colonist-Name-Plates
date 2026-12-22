# Contract: defs, textures and text

## Defs

defNames are saved in games and must not change after release.

| | `CNP_NameSign` | `CNP_NameMarking` |
|---|---|---|
| Label | name sign | name marking |
| Class | `Building_NameSign` | `Building_NameMarking` |
| Menu | Furniture, no research | Furniture, no research |
| Cost | 5 WoodLog | 2 WoodLog |
| Size | 1x1, rotatable | 2x1, not rotatable |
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
| `NameSign_north` | wall is above the sign on screen: board faces the player on the wall's front |
| `NameSign_south` | wall is below the sign on screen: board faces the player above the wall |
| `NameSign_east`, `NameSign_west` | wall is to the right or left: bracket from that side, board facing the player |
| `NameMarking` | 2:1; outline at the very edge of both tiles, dark see-through backing inside |
| `Skills/<defName>` | 12 white icons on transparent, clear at 10 pixels |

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
