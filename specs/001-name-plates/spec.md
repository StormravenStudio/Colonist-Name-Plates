# Feature Specification: Colonist Name Plates

**Feature Branch**: `001-name-plates`

**Created**: 2026-12-21

**Status**: Scenarios reviewed by the customer (2026-12-21); ready to plan

**Input**: `docs/PRD.md` (Approved by the customer on 2026-12-21): signs you assign to a colonist, as a hanging wall sign or a floor marking, that show their name and optionally one skill, and select that colonist when clicked without moving the camera.

In this document, "sign" means either version. "Wall sign" and "floor marking" mean that version only. "Colonist" includes slaves unless it says otherwise.

## Clarifications

### Session 2026-12-21

Settled by the dev side:

- Q: What does a quick double-click on a sign do, since a second click selects the sign itself? → A: It counts as one click: the colonist is selected and the sign is not.
- Q: What does dragging a selection box over signs do? → A: Whatever the game normally does with a box; it never selects a sign's colonist through the sign.
- Q: Does an away colonist's sign react if they die or are lost while away? → A: Yes, it goes blank, the same as at home.
- Q: Can babies and children of the colony be assigned? → A: Yes, they are colonists; a skill they can't do shows a dash.

Settled by the dev side while the tests were written:

- Q: A colonist has two signs and is already selected. What does clicking their other sign do? → A: It selects that sign, as FR-019 says: what matters is whether the colonist is selected, not which sign was clicked before.
- Q: Can a skill be chosen while a sign is blank? → A: Yes. FR-014 covers each sign, so a blank one offers the skill choice too and shows it once someone is assigned.
- Q: What counts as "no noticeable slowdown" (SC-006) in a test? → A: Average frame time with 100 signs in view is at most 10% above the same map without them.

Settled by the dev side during the build (2026-12-22):

- Q: Two wall signs hang back to back on the same piece of an up-down wall. Where do their boards go? → A: Each hangs out on its own side, half over the wall and half over the tile beside it, so the two never overlap. That tile stays free to build on and walk through (FR-004). Clicking the board is a click on the sign; clicking the rest of the tile selects what stands there, as FR-021 says. (Replaced after art rounds 1 and 2; see below.)

Art round 1 (2026-12-22). The customer asked that the sign sit on the wall and not reach down over the floor, and that the sign with the wall below it hang on chains like the others, without posts. Settled by the dev side from that (for up-down walls and the chains, replaced by art round 2 below):

- Q: Where does a wall sign's board go? → A: Wholly on the wall piece it hangs from, on all four sides. The sign with the wall below it uses the same picture as the one with the wall above it.
- Q: And when signs hang on both sides of the same wall piece? → A: Only then do they make room. On an up-down wall both hang out half a tile, each on its own side. On a left-right wall the one above moves up, partly over the tile behind the wall, and the other stays. When one of them is taken down, the other goes back onto the wall.

Art round 2 (2026-12-22). The customer asked for a different wall sign on each kind of wall, which replaces round 1's position and chains. They approved the floor marking and the icons. Settled by the dev side from that (research R14):

- Q: What does the sign on an up-down wall look like, and where is it? → A: It sticks out sideways from the wall under a wooden arm, over the tile beside the wall. Signs on both sides of one wall piece each hang over their own tile, so they never meet.
- Q: What does the sign on a left-right wall look like? → A: A plain, wide plank flat on the wall, with no arm, chains or posts. With a sign on both sides of the same wall piece, the upper one still moves up.
- Q: The customer accepts losing the free tile under the sign and the passion flames, if needed. Are they lost? → A: No, both stay. But on an up-down wall the board covers most of the tile beside the wall, so it hides much of anything placed there, and a click on the board is a click on the sign. Clicking the uncovered part of the tile, or dragging a box, still selects what stands there.
- Q: What if a colonist walks under a sign on an up-down wall? → A: The writing fades while they are there, as on a floor marking, and clicking them selects them.
- Q: The writing is often bigger than the board, and used to hide it behind a grey patch. Now that the plank is the whole sign, what happens? → A: The patch becomes the same wooden plank, stretched to fit, so a sign looks like a wooden sign at every zoom. The writing stays as big as it was.
- Q: Two signs hang from facing walls over the same tile, in a passage one tile wide? → A: One moves up and the other down, so their boards don't overlap.

Art round 3 (2026-12-22). The customer approved both wall signs and the size of the writing, and asked for shorter names on wall signs (change request C1). The floor marking's names stay as they were:

- Q: What does a wall sign do with a long name? → A: A name that fits the normal board (shrunk down to the smallest size if need be) is written whole. A longer one is cut to its first 4 letters and "…", so the board keeps its normal width. Hovering still shows the full name.
- Q: Is that judged per zoom level? → A: Yes. Zoomed out, more names are cut; zoomed in, they are written whole. Where even the cut name is wider than the board, the wooden backing stretches to hold it.
- Q: When is the cut left out, or cut further? → A: A name is left whole if the cut version would be no narrower. Where a neighbouring sign leaves less room than 4 letters need, it is cut further, as before.

Answered by the customer:

- Q: How does the player reach a sign that already has a colonist, to change or remove it? → A: The first click selects the colonist; clicking the same sign again selects the sign itself. A quick double-click still just selects the colonist.
- Q: How big is the floor marking? → A: Two tiles wide and one tile high.

Scenario review by the customer: nothing was named as missing or wrong, and these choices were confirmed:

- Q: What do the signs cost? → A: 5 wood for the wall sign, 2 wood for the floor marking.
- Q: Does a sign that goes blank remember its skill? → A: Yes. They asked whether this affects performance; it shouldn't, and SC-006 sets the performance goal for signs overall.
- Q: Is the wood returned when a floor marking is deleted or built over? → A: No.
- Q: Are crops sown on the tiles a floor marking covers? → A: No.
- Q: What does clicking someone who is standing on a floor marking do? → A: It selects them, not the marking's colonist.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Hang a sign, assign a colonist, click to select them (Priority: P1)

The player hangs a wooden sign on the workshop wall above a bench, picks their best crafter from a list, and the sign shows that colonist's name. From then on, one click on the sign selects the crafter, ready for orders, and the view stays where it was.

**Why this priority**: This is the reason the mod exists. With only this story, the player can already find a colonist in one click.

**Independent Test**: Build one wall sign in a new colony, assign a colonist, move the view so the colonist is off screen, click the sign, and check who is selected and that the view didn't move.

**Acceptance Scenarios**:

1. **Given** a new colony with no research done, **When** the player opens the Furniture tab of the build menu, **Then** the name sign is available and costs 5 wood.
2. **Given** a wall running left-right, **When** a name sign is built on it, **Then** the sign hangs on the wall with its board facing the player, and the tile beneath it is still free.
3. **Given** a wall running up-down, **When** a name sign is built on either side of it, **Then** the sign hangs out from that wall under an arm, over the tile beside it, and its writing is upright and readable.
4. **Given** a built wall sign, **When** the player orders a workbench on the tile beneath it, **Then** the workbench can be built there and the sign stays.
5. **Given** a tile with no wall next to it, **When** the player tries to place a wall sign there, **Then** placement is refused with a reason.
6. **Given** a blank sign, **When** the player clicks it, **Then** the sign itself is selected and offers a button to assign a colonist.
7. **Given** a selected sign, **When** the player opens the assign list, **Then** it lists the colony's colonists and slaves, and no prisoners, visitors or animals.
8. **Given** a selected sign, **When** the player picks a colonist from the list, **Then** the sign shows that colonist's name.
9. **Given** a sign with a colonist who is on the same map, **When** the player clicks the sign, **Then** that colonist is the only thing selected and the camera has not moved or zoomed.
10. **Given** a sign whose colonist is already selected, **When** the player clicks the sign again, **Then** the sign itself is selected, so it can be changed or removed.
11. **Given** a sign assigned to one colonist, **When** the player assigns a different one, **Then** the sign shows only the new colonist.
12. **Given** a selected sign with a colonist, **When** the player chooses to unassign, **Then** the sign goes blank.

---

### User Story 2 - Show one skill (Priority: P2)

The player adds the Crafting skill to the workshop sign. It now also shows an anvil, the colonist's crafting level and their passion flames, and keeps up as they improve. A sign for a hauler stays name-only.

**Why this priority**: Seeing who is good at what is the second main goal, but signs are useful without it.

**Independent Test**: On an assigned sign, choose a skill, check the icon, level and flames against the colonist's own skill list, raise the skill, check again, then take the skill off.

**Acceptance Scenarios**:

1. **Given** a newly built sign, **When** a colonist is assigned, **Then** it shows only their name, with no skill.
2. **Given** an assigned sign, **When** the player chooses Crafting, **Then** it shows the name, the anvil icon, the colonist's Crafting level and their passion for it (no flame, one flame or two flames).
3. **Given** each of the twelve skills in the base game, **When** it is chosen on a sign, **Then** the sign shows that skill's icon as listed in FR-015.
4. **Given** a sign showing a skill at level 7, **When** the colonist reaches level 8, **Then** the sign shows 8 without the player doing anything.
5. **Given** a sign showing Crafting, **When** the player changes it to Cooking, **Then** it shows the chef's hat and the Cooking level and passion.
6. **Given** a sign showing a skill, **When** the player chooses "no skill", **Then** it shows only the name, and clicking it still selects the colonist.
7. **Given** a sign with a colonist and a skill, **When** the player hovers over it, **Then** a tooltip shows the colonist's full name and the skill's name in words.
8. **Given** a name-only sign, **When** the player hovers over it, **Then** the tooltip shows the colonist's full name and mentions no skill.
9. **Given** a colonist who can't do the chosen skill at all, **When** the sign shows it, **Then** a dash appears in place of the level, with no flames.
10. **Given** another mod has added a skill, **When** the player opens the skill list, **Then** that skill can be chosen, and the sign shows a short version of its name where the icon would be.

---

### User Story 3 - Mark the floor (Priority: P2)

The player paints a colonist's name on the floor beside a bench. Pawns walk straight over it. Later they rearrange the room: the outline shows exactly which tiles the marking covers, and a new bench placed over it simply replaces it.

**Why this priority**: The customer asked for both versions, but the wall sign alone already delivers the main benefit.

**Independent Test**: Build a floor marking, assign a colonist, walk a pawn across it, build a workbench over part of it, and check that the marking goes only when the bench is finished.

**Acceptance Scenarios**:

1. **Given** a new colony with no research done, **When** the player opens the Furniture tab, **Then** the name marking is available and costs 2 wood.
2. **Given** open floor or bare ground, **When** a name marking is built, **Then** it covers an area two tiles wide and one tile high, with a visible outline along the edge of those tiles.
3. **Given** a floor marking, **When** a pawn's route crosses it, **Then** the pawn walks over it at the speed of the floor underneath.
4. **Given** a floor marking, **When** the player assigns a colonist, chooses a skill, hovers or clicks, **Then** it behaves the same as a wall sign.
5. **Given** a floor marking, **When** the player is placing any building, **Then** the outline stays visible, and the marking does not prevent placement.
6. **Given** a workbench ordered over a marking but not finished, **When** the player looks at the marking, **Then** it is still there and still works.
7. **Given** a workbench ordered over a marking, **When** the order is cancelled, **Then** the marking stays, with its colonist and skill.
8. **Given** a workbench, furniture, wall or new flooring ordered over any part of a marking, **When** it is finished, **Then** the whole marking is gone, with no message or extra click.
9. **Given** a selected floor marking, **When** the player presses its delete button, **Then** it disappears at once, with no colonist work, and the floor underneath is unchanged.
10. **Given** a marking on a light, dark or patterned floor, **When** it is viewed at the game's normal zoom, **Then** its name, icon, level and outline can all be read.

---

### User Story 4 - Signs stay truthful when colonists leave (Priority: P2)

A crafter goes off with a caravan. Their sign turns grey but keeps its place, and returns to normal when they come home. If a colonist dies or is lost for good, their sign goes blank and can be given to someone new.

**Why this priority**: A wrong sign is worse than none, but it only matters once signs exist.

**Independent Test**: Assign two signs. Send one colonist away with a caravan and bring them back; kill the other. Check each sign at every step.

**Acceptance Scenarios**:

1. **Given** a sign showing a name and skill, **When** its colonist leaves the map in a caravan, **Then** the sign keeps the assignment and everything on it (name, icon, level and flames) turns grey.
2. **Given** a colonist at another of the player's bases, **When** the player looks at that colonist's sign on this map, **Then** it is grey.
3. **Given** a grey sign, **When** its colonist comes back to the sign's map, **Then** the sign returns to its normal colours without the player doing anything.
4. **Given** a grey sign, **When** the player clicks it, **Then** a short note says the colonist is away, the sign itself is selected, and the camera does not move.
5. **Given** an assigned sign, **When** its colonist dies, **Then** the sign goes blank.
6. **Given** an assigned sign, **When** its colonist leaves the colony for good (for example, is banished), **Then** the sign goes blank.
7. **Given** an assigned sign, **When** its colonist is kidnapped, **Then** the sign goes blank.
8. **Given** an assigned sign, **When** its colonist becomes a prisoner, **Then** the sign goes blank.
9. **Given** a sign that went blank, **When** the player assigns someone new, **Then** it shows the new colonist and the skill the sign was set to before.
10. **Given** signs with colonists, skills, a grey sign and a blank sign, **When** the game is saved and loaded, **Then** every sign is as it was.

---

### User Story 5 - Several signs together (Priority: P3)

Three crafters each have a sign on the workshop wall, the cook has one in the kitchen and another in the garden, and all of them work independently.

**Why this priority**: It builds on the other stories and mostly needs nothing extra beyond imposing no limits.

**Independent Test**: Build three signs side by side in one room with different colonists and skills, click each in turn, and check who is selected.

**Acceptance Scenarios**:

1. **Given** three signs side by side on one wall, each with its own colonist and skill, **When** the player clicks each in turn, **Then** each selects its own colonist, and no sign's contents overlap its neighbour's.
2. **Given** a colonist who already has a sign, **When** the player assigns them to a second sign, **Then** both signs show them, each with its own chosen skill.
3. **Given** a room that already has signs, **When** the player builds more, **Then** nothing limits the number.
4. **Given** an outdoor wall or open ground, **When** the player builds a sign there, **Then** it works the same as indoors.

---

### Edge Cases

**The sign**

- **The wall behind a sign is removed or destroyed**: the wall sign goes with it, as other wall-mounted things do.
- **Fire and damage**: a wall sign is wooden and can burn or be damaged. A floor marking can't be damaged.
- **Long names**: the sign shows the colonist's short name (their nickname, if they have one), shrunk to fit. If it still doesn't fit, it is cut with "…": on a floor marking, as many letters as fit; on a wall sign, to its first 4 letters when it is wider than the normal board. The tooltip always has the full name.
- **Renamed colonist**: the sign shows the new name.
- **Blank floor marking**: only the outline shows.

**Clicking**

- **Someone stands under a sign on an up-down wall**: clicking them selects them, and the writing fades while they are there.
- **Someone or something is on a floor marking**: clicking a pawn or item selects that pawn or item, not the marking's colonist.
- **Adding to a selection**: holding the game's add-to-selection key while clicking a sign adds its colonist to what is already selected.
- **Quick double-click on a sign**: counts as one click, so the colonist is selected and not the sign.
- **Dragging a selection box over signs**: works as the game normally does and never selects a colonist through their sign.
- **Another action is in progress**: when the player is placing a building, picking a target or giving an order, a click on a sign does what it would have done without the sign.
- **The colonist is on the map but inside something** (a cryptosleep casket, for example): the sign is not grey, and clicking it selects whatever holds them, as the colonist bar does.

**The colonist**

- **A slave is freed, or a colonist is enslaved by the colony**: the assignment stays.
- **A temporary colonist** (a quest guest under the player's control): can be assigned; the sign goes blank when they leave.
- **A colonist away on a quest who will come back**: counts as away, so the sign is grey, not blank.
- **A colonist dies or is lost while away**: their grey sign goes blank.
- **Babies and children of the colony**: can be assigned like anyone else; a skill they can't do shows a dash.
- **A dead colonist is resurrected, or a lost one returns**: the sign stays blank until reassigned.

**The floor marking**

- **Removing it**: neither deleting it nor building over it returns the wood.
- **A marking built over an old marking**: the new one replaces the old one when finished.
- **Things that don't count as building over it**: items, dirt, zones, power conduits, and a wall sign hung above it.
- **In a growing zone**: no crops are sown on the tiles a marking covers.
- **Places it can't go**: on tiles taken by a wall, furniture or another building, or where flooring can't be laid, such as deep water.

**Saves and other mods**

- **The mod that added a chosen skill is removed**: the sign becomes name-only, without errors.
- **The mod is added to an existing save**: signs can be built straight away.

## Requirements *(mandatory)*

### Functional Requirements

**Building**

- **FR-001**: The mod MUST provide two buildable items, "name sign" (wall) and "name marking" (floor), both in the Furniture tab and both available with no research.
- **FR-002**: A name sign MUST cost 5 wood and a name marking 2 wood.
- **FR-003**: Wall signs MUST be buildable on walls running left-right and up-down, and on either side of a wall. Writing MUST always be upright and readable from the player's view.
- **FR-004**: A wall sign MUST be a small wooden sign and MUST leave the tile beneath it free to build on and walk through.
  - On a left-right wall it MUST be a plain, wide plank flat on the wall that doesn't reach over the floor, except the upper one of two signs on the same wall piece.
  - On an up-down wall its board MUST hang under an arm that sticks out from the wall, over the tile beside the wall and not over the wall.
- **FR-005**: A floor marking MUST NOT block or slow movement, and MUST leave the floor beneath it as it was.
- **FR-006**: A floor marking MUST have a visible outline that matches the tiles it covers, including while the player is placing a building.
- **FR-007**: Finishing a building or flooring on any tile of a floor marking MUST remove the whole marking. Ordering or cancelling it MUST NOT.
- **FR-008**: A selected floor marking MUST offer a button that deletes it at once with no colonist work. Wall signs are taken down the way other buildings are.
- **FR-009**: The number of signs MUST NOT be limited per room, area, map or colonist.

**Assigning**

- **FR-010**: Each sign MUST hold at most one colonist or slave, picked from a list on the selected sign, and MUST allow reassigning and unassigning at any time.
- **FR-011**: A sign MUST go blank when its colonist dies, leaves for good, is kidnapped or becomes a prisoner. It MUST keep its chosen skill for the next colonist.
- **FR-012**: A sign MUST keep its colonist, and turn everything it shows grey, while they still belong to the colony but are not on the sign's map. It MUST return to normal when they are back.

**Showing**

- **FR-013**: An assigned sign MUST show its colonist's name, and MUST follow changes to it.
- **FR-014**: Each sign MUST let the player choose one skill or none, starting with none. With a skill chosen, it MUST show the skill's icon, the level and the passion, matching the colonist's own skill list and updating as it changes.
- **FR-015**: Icons MUST be simple white shapes that stay clear when small: Shooting bow, Melee sword, Construction hammer, Mining pickaxe, Cooking chef's hat, Plants plant, Animals paw print, Crafting anvil, Artistic brush and palette, Medical cross, Social speech bubble, Intellectual light bulb.
- **FR-016**: Skills added by other mods MUST be available to choose and MUST show a short version of their name in place of an icon.
- **FR-017**: Hovering over an assigned sign MUST show the colonist's full name and, if a skill is chosen, that skill's name in words.

**Clicking**

- **FR-018**: Clicking a sign whose colonist is on its map MUST select that colonist and MUST NOT move the camera.
- **FR-019**: Clicking a sign whose colonist is already selected MUST select the sign itself, except that a quick double-click MUST count as one click.
- **FR-020**: Clicking a grey sign MUST show a short note that the colonist is away and select the sign itself. Clicking a blank sign MUST select the sign itself.
- **FR-021**: The mod MUST NOT change what clicking, selecting or building does for anything other than its own signs. A sign's board counts as the sign, also where it hangs over a tile with something on it.

**Quality**

- **FR-022**: Each sign's colonist and chosen skill MUST survive saving and loading.
- **FR-023**: Signs MUST give no gameplay bonus or penalty (mood, beauty, work speed).
- **FR-024**: All text the player sees MUST be translatable.
- **FR-025**: The mod MUST load without errors or warnings, with or without DLCs.

### Key Entities

- **Sign**: a wall sign or a floor marking at a place on a map. It has at most one assigned colonist and at most one chosen skill, and is always blank, normal or grey.
- **Colonist**: a free colonist or slave of the player's colony, with a name and skills. May be on any number of signs.
- **Skill**: one of the game's skills, from the base game or a mod. For a colonist it has a level and a passion. Base game skills have an icon here.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: With 30 or more colonists, the player can select the one they want from a sign in view with one click.
- **SC-002**: A player with wood can have a working, assigned sign on the first day of a new colony.
- **SC-003**: In every tested case of a colonist leaving, returning, dying or being lost, their signs show the right state (normal, grey or blank) within one second of game time at normal speed.
- **SC-004**: At the game's normal zoom, the customer can read the name, icon and level on both versions, on both wall directions and on every floor they try.
- **SC-005**: Replacing a floor marking with a workbench takes no more clicks than placing the bench on empty floor.
- **SC-006**: A colony with 100 signs in view plays with no noticeable slowdown compared with the same colony without them.
- **SC-007**: The game loads with the mod, and a save with signs loads again, with no errors in the log.

## Assumptions

**Decided by the dev side**, where the PRD leaves it open or says "we decide"

- The floor marking stays readable on busy floors through a dark, partly see-through backing inside the outline. The final look is settled in the art review.
- The marking always reads left to right on screen and can't be rotated.

**Carried over from the PRD**

- Clicking a blank sign just selects it.
- A new sign starts with only the name.

**Scope and dependencies**

- RimWorld 1.7 only. Harmony is required; no DLC is. Slaves appear in the list only when the game has them.
- Not included: moving the camera on click, group signs, gameplay bonuses.
- Icons and sign art are original work by the studio's artist, in the style the customer asked for.
