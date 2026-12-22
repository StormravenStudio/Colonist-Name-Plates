Feature: Colonist Name Plates - the wall sign
  Spec 001 (specs/001-name-plates/spec.md), User Story 1: hang a sign, assign a colonist, click to
  select them. Scenario names start with what they cover (US<story>-<scenario>, FR, SC or "Edge").
  Nothing here depends on skills, floor markings or away states, which are built later.

  One master test save, "nameplates-base", built by the test code when it is missing or out of
  date (research R12) and never saved over. Nobody makes it by hand. The test map:
  - 200 by 200, fixed seed, temperate, no incidents, no research done, game paused;
  - the test area (70..130, 70..130) is bare, unroofed, unfogged soil with nothing on it except
    what is listed here;
  - a left-right wooden wall on z = 110 from x = 80 to x = 120;
  - an up-down wooden wall on x = 125 from z = 80 to z = 105;
  - three healthy adult colonists, able to do every work type and every skill, drafted in the
    south-west corner: "Ada" (75, 75), "Bram" (76, 75), "Cleo" (77, 75);
  - 500 wood and 200 steel on the ground around (90, 75).

  How signs are described:
  - "hangs on the wall north of (x, z)": the sign is on tile (x, z) and the wall is one tile north.
  - "name marking lies at (x, z)": it covers (x, z) and (x + 1, z).
  - A letter such as "A" is the scenario's own name for one sign.

  How clicks work: "I click sign" clicks the drawn board through SignClicks.Click (a marking: its
  west tile), after noting the camera. The real mouse is manual check M1.

  Background:
    Given the master test save "nameplates-base" is up to date
    And the save "nameplates-base" is loaded
    And the loaded map matches the master test map definition

  # ---------------------------------------------------------------------------------------------
  # Building
  # ---------------------------------------------------------------------------------------------

  @us1 @master-save
  Scenario: US1-1 - the name sign is in the Furniture tab, costs 5 wood and needs no research
    Then the build menu tab "Furniture" offers "CNP_NameSign"
    And def "CNP_NameSign" costs exactly 5 "WoodLog"
    And def "CNP_NameSign" needs no research

  @us1 @master-save
  Scenario: US1-2 - on a left-right wall the sign hangs on the wall and the tile beneath stays free
    Then a name sign can be placed on the wall north of (100, 109)
    Given a name sign "A" hangs on the wall north of (100, 109)
    Then sign "A" is drawn with the texture "ColonistNamePlates/NameSign_north"
    And the cell (100, 110) holds a "Wall"
    And the cell (100, 109) is standable with no added walking cost

  @us1 @master-save
  Scenario: US1-2 - a sign can also hang on the far side of a left-right wall
    Then a name sign can be placed on the wall south of (100, 111)
    Given a name sign "A" hangs on the wall south of (100, 111)
    Then sign "A" is drawn with the texture "ColonistNamePlates/NameSign_south"

  @us1 @master-save
  Scenario: US1-3 - a sign hangs from either side of an up-down wall
    Then a name sign can be placed on the wall east of (124, 90)
    And a name sign can be placed on the wall west of (126, 90)
    Given a name sign "A" hangs on the wall east of (124, 90)
    And a name sign "B" hangs on the wall west of (126, 90)
    Then sign "A" is drawn with the texture "ColonistNamePlates/NameSign_east"
    And sign "B" is drawn with the texture "ColonistNamePlates/NameSign_west"

  # On an up-down wall each board hangs under its arm over the sign's own tile, so signs on the two
  # sides have the wall between them (research R14).
  @us1 @master-save
  Scenario: US1-3 - signs back to back on an up-down wall have separate boards and separate clicks
    Given a name sign "A" hangs on the wall east of (124, 90)
    And a name sign "B" hangs on the wall west of (126, 90)
    And I assign "Ada" to sign "A"
    And I assign "Bram" to sign "B"
    And I move the camera to (125, 90)
    And I set the camera size to 11
    Then the boards of signs "A, B" do not overlap
    When I click the cell (125, 90)
    Then the click was left to the game
    And nothing is selected
    When I click sign "A"
    Then only the colonist "Ada" is selected
    When I click sign "B"
    Then only the colonist "Bram" is selected
    And the camera has not moved or zoomed

  # The board covers the middle of the sign's own tile, so a click there is the sign, chair or not.
  # What the board leaves free is the chair's: below it (more than 0.44 under the tile's centre),
  # beside it on the wall's side (more than 0.42 towards the wall) and above it, under the arm (more
  # than 0.22 over the centre).
  @us1 @fr-004 @fr-021 @master-save
  Scenario: US1-3 - a chair under a sign on an up-down wall: the board is the sign, the rest of the tile is the chair
    Given a name sign "A" hangs on the wall east of (124, 90)
    And I assign "Ada" to sign "A"
    Then the cell (124, 90) is standable with no added walking cost
    And a "DiningChair" can be ordered at (124, 90)
    Given a finished "DiningChair" is put at (124, 90)
    And I move the camera to (124, 90)
    And I set the camera size to 11
    Then the game would select the "DiningChair" first at (124, 90)
    When I click the cell (124, 90) off centre by (0, -47) hundredths
    Then the click was left to the game
    And nothing is selected
    When I click the cell (124, 90) off centre by (46, 0) hundredths
    Then the click was left to the game
    And nothing is selected
    When I click the cell (124, 90) off centre by (0, 36) hundredths
    Then the click was left to the game
    And nothing is selected
    When I click the cell (124, 90)
    Then the click was taken by a sign
    And only the colonist "Ada" is selected
    And the camera has not moved or zoomed
    And the cell (124, 90) holds a "CNP_NameSign"

  # The mirrored sign, with another on the far side of the wall.
  @us1 @fr-021 @master-save
  Scenario: US1-3 - a chair under the mirrored sign of a back-to-back pair keeps the strip beside the board
    Given a name sign "A" hangs on the wall east of (124, 90)
    And a name sign "B" hangs on the wall west of (126, 90)
    And I assign "Ada" to sign "A"
    And I assign "Bram" to sign "B"
    And a finished "DiningChair" is put at (126, 90)
    And I move the camera to (125, 90)
    And I set the camera size to 11
    When I click the cell (126, 90) off centre by (-46, 0) hundredths
    Then the click was left to the game
    And nothing is selected
    When I click the cell (126, 90)
    Then the click was taken by a sign
    And only the colonist "Bram" is selected
    And the camera has not moved or zoomed

  # ---------------------------------------------------------------------------------------------
  # Someone under a sign
  # ---------------------------------------------------------------------------------------------

  # A is on the wall's left side, B on its right. Bram walks under one, then the other.
  @us1 @edge @master-save
  Scenario: Edge - a colonist under a sign on an up-down wall wins the click, and the writing fades while they are there
    Given a name sign "A" hangs on the wall east of (124, 90)
    And a name sign "B" hangs on the wall west of (126, 90)
    And I assign "Ada" to sign "A"
    And I assign "Cleo" to sign "B"
    And I move the camera to (125, 90)
    And I set the camera size to 11
    Then sign "A" is painted at full strength
    And sign "B" is painted at full strength
    When the colonist "Bram" stands at (124, 90)
    Then sign "A" is painted faded
    And sign "B" is painted at full strength
    When I click sign "A"
    Then the click was left to the game
    And nothing is selected
    When the colonist "Bram" stands at (126, 90)
    Then sign "A" is painted at full strength
    And sign "B" is painted faded
    When the colonist "Bram" stands at (110, 90)
    Then sign "B" is painted at full strength
    When I click sign "A"
    Then only the colonist "Ada" is selected

  @us1 @edge @master-save
  Scenario: Edge - a sign on a left-right wall does not fade while a colonist stands under it
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And I move the camera to (100, 109)
    And I set the camera size to 11
    And the colonist "Bram" stands at (100, 109)
    Then sign "A" is painted at full strength

  # ---------------------------------------------------------------------------------------------
  # Where the board sits (FR-004): the board is 0.92 by 0.66 of a tile. Left-right wall: on the wall
  # piece. Up-down wall: on the sign's own tile. Spans are research R14's.
  # ---------------------------------------------------------------------------------------------

  @us1 @fr-004 @master-save
  Scenario: FR-004 - alone, a sign with the wall above it on screen has its board wholly on the wall
    Given a name sign "A" hangs on the wall north of (100, 109)
    Then the board of sign "A" lies wholly on the tile (100, 110)
    And the board of sign "A" spans -46 to 46 across and -44 to 22 up, in hundredths of a tile from the centre of (100, 110)

  @us1 @fr-004 @master-save
  Scenario: FR-004 - alone, a sign with the wall below it on screen has its board wholly on the wall
    Given a name sign "A" hangs on the wall south of (100, 111)
    Then the board of sign "A" lies wholly on the tile (100, 110)
    And the board of sign "A" spans -46 to 46 across and -44 to 22 up, in hundredths of a tile from the centre of (100, 110)

  @us1 @fr-004 @master-save
  Scenario: FR-004 - a sign with the wall to its right has its board on its own tile, not over the wall
    Given a name sign "A" hangs on the wall east of (124, 90)
    Then the board of sign "A" lies wholly on the tile (124, 90)
    And the board of sign "A" spans -50 to 42 across and -44 to 22 up, in hundredths of a tile from the centre of (124, 90)

  @us1 @fr-004 @master-save
  Scenario: FR-004 - a sign with the wall to its left has its board on its own tile, not over the wall
    Given a name sign "A" hangs on the wall west of (126, 90)
    Then the board of sign "A" lies wholly on the tile (126, 90)
    And the board of sign "A" spans -42 to 50 across and -44 to 22 up, in hundredths of a tile from the centre of (126, 90)

  @us1 @fr-004 @master-save
  Scenario: FR-004 - on an up-down wall nothing moves when a sign comes or goes on the other side
    Given a name sign "A" hangs on the wall east of (124, 90)
    And a name sign "B" hangs on the wall west of (126, 90)
    Then the board of sign "A" spans -50 to 42 across and -44 to 22 up, in hundredths of a tile from the centre of (124, 90)
    And the board of sign "B" spans -42 to 50 across and -44 to 22 up, in hundredths of a tile from the centre of (126, 90)
    When sign "B" is destroyed by damage
    Then the board of sign "A" spans -50 to 42 across and -44 to 22 up, in hundredths of a tile from the centre of (124, 90)

  # A passage one tile wide: a second piece of wall at (123, 90), and a sign on each of the two walls,
  # both on tile (124, 90). The sign with the wall to its right (A) moves up 0.35, the other down.
  @us1 @fr-004 @edge @master-save
  Scenario: Edge - two signs on one tile from facing walls move apart, keep their own clicks and move back
    Given a finished "Wall" is put at (123, 90)
    And a name sign "A" hangs on the wall east of (124, 90)
    Then the board of sign "A" spans -50 to 42 across and -44 to 22 up, in hundredths of a tile from the centre of (124, 90)
    And a name sign can be placed on the wall west of (124, 90)
    Given a name sign "B" hangs on the wall west of (124, 90)
    Then the board of sign "A" spans -50 to 42 across and -9 to 57 up, in hundredths of a tile from the centre of (124, 90)
    And the board of sign "B" spans -42 to 50 across and -79 to -13 up, in hundredths of a tile from the centre of (124, 90)
    And the boards of signs "A, B" do not overlap
    Given "Ada" has "Crafting" at level 14 with 2 flames
    And "Bram" has "Cooking" at level 9 with 1 flames
    And I assign "Ada" to sign "A"
    And I assign "Bram" to sign "B"
    And I set sign "A" to show "Crafting"
    And I set sign "B" to show "Cooking"
    And I move the camera to (124, 90)
    And I set the camera size to 24
    Then the drawn contents of signs "A, B" do not overlap
    Given I set the camera size to 11
    Then the drawn contents of signs "A, B" do not overlap
    When I click sign "A"
    Then only the colonist "Ada" is selected
    When I click sign "B"
    Then only the colonist "Bram" is selected
    And the camera has not moved or zoomed
    When sign "B" is destroyed by damage
    Then the board of sign "A" spans -50 to 42 across and -44 to 22 up, in hundredths of a tile from the centre of (124, 90)
    Given a name sign "C" hangs on the wall west of (124, 90)
    When sign "A" is destroyed by damage
    Then the board of sign "C" spans -42 to 50 across and -44 to 22 up, in hundredths of a tile from the centre of (124, 90)

  # A is the sign with the wall above it, B the one with the wall below it. B hangs first, so it has
  # to move up (0.68) when A arrives.
  @us1 @fr-004 @master-save
  Scenario: FR-004 - on a left-right wall only the sign with the wall below it moves, and it moves back
    Given a name sign "B" hangs on the wall south of (100, 111)
    Then the board of sign "B" lies wholly on the tile (100, 110)
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And I assign "Bram" to sign "B"
    And I move the camera to (100, 110)
    And I set the camera size to 11
    Then the board of sign "A" spans -46 to 46 across and -44 to 22 up, in hundredths of a tile from the centre of (100, 110)
    And the board of sign "B" spans -46 to 46 across and 24 to 90 up, in hundredths of a tile from the centre of (100, 110)
    And the boards of signs "A, B" do not overlap
    When I click sign "A"
    Then only the colonist "Ada" is selected
    When I click sign "B"
    Then only the colonist "Bram" is selected
    And the camera has not moved or zoomed
    When sign "A" is destroyed by damage
    Then the board of sign "B" spans -46 to 46 across and -44 to 22 up, in hundredths of a tile from the centre of (100, 110)

  # A and B are back to back on the left-right wall, C and D on the up-down wall, E and F share tile
  # (124, 95) from facing walls.
  @us1 @fr-004 @fr-022 @master-save
  Scenario: FR-004 - where the boards sit is the same after saving and loading
    Given a finished "Wall" is put at (123, 95)
    And a name sign "A" hangs on the wall north of (100, 109)
    And a name sign "B" hangs on the wall south of (100, 111)
    And a name sign "C" hangs on the wall east of (124, 90)
    And a name sign "D" hangs on the wall west of (126, 90)
    And a name sign "E" hangs on the wall east of (124, 95)
    And a name sign "F" hangs on the wall west of (124, 95)
    When I save and reload the game
    Then the board of sign "A" spans -46 to 46 across and -44 to 22 up, in hundredths of a tile from the centre of (100, 110)
    And the board of sign "B" spans -46 to 46 across and 24 to 90 up, in hundredths of a tile from the centre of (100, 110)
    And the board of sign "C" spans -50 to 42 across and -44 to 22 up, in hundredths of a tile from the centre of (124, 90)
    And the board of sign "D" spans -42 to 50 across and -44 to 22 up, in hundredths of a tile from the centre of (126, 90)
    And the board of sign "E" spans -50 to 42 across and -9 to 57 up, in hundredths of a tile from the centre of (124, 95)
    And the board of sign "F" spans -42 to 50 across and -79 to -13 up, in hundredths of a tile from the centre of (124, 95)
    When sign "A" is destroyed by damage
    Then the board of sign "B" spans -46 to 46 across and -44 to 22 up, in hundredths of a tile from the centre of (100, 110)
    When sign "F" is destroyed by damage
    Then the board of sign "E" spans -50 to 42 across and -44 to 22 up, in hundredths of a tile from the centre of (124, 95)
    And the master test save "nameplates-base" was not changed

  @us1 @master-save @slow @timeout:600
  Scenario: US1-4 - a workbench ordered beneath a sign can be built there and the sign stays
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Bram" to sign "A"
    Then a "TableStonecutter" can be ordered at (100, 109)
    When I order a "TableStonecutter" at (100, 109)
    And the colonist "Ada" builds the order at (100, 109)
    Then the cell (100, 109) holds a "TableStonecutter"
    And the cell (100, 109) holds a "CNP_NameSign"
    And sign "A" is assigned to "Bram"

  @us1 @master-save
  Scenario: US1-5 - with no wall next to the tile, placing a wall sign is refused with a reason
    Then a name sign cannot be placed at (100, 95) in any direction, and a reason is given

  @us1 @sc-002 @master-save @slow @timeout:600
  Scenario: SC-002 - a colonist builds a sign from wood, and it can be assigned and used at once
    Given I note the wood on the map
    When I order a name sign on the wall north of (100, 109)
    And the colonist "Ada" builds the order at (100, 109)
    Then exactly 5 wood has been used up
    Given the sign at (100, 109) is called "A"
    When I assign "Bram" to sign "A"
    And I click sign "A"
    Then only the colonist "Bram" is selected

  # ---------------------------------------------------------------------------------------------
  # Buttons and assigning
  # ---------------------------------------------------------------------------------------------

  @us1 @master-save
  Scenario: US1-6 - clicking a blank sign selects the sign, which offers to assign a colonist
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I move the camera to (100, 109)
    And I set the camera size to 11
    When I click sign "A"
    Then only sign "A" is selected
    And sign "A" offers the button "Assign colonist"
    And the camera has not moved or zoomed
    And the inspect text of sign "A" says "Nobody assigned"

  @us1 @master-save
  Scenario: US1-7 - the assign list has the colony's colonists and no prisoners, visitors or animals
    Given a prisoner "Pim" is held at (90, 90)
    And a visitor "Vic" stands at (92, 90)
    And a colony animal "Rex" stands at (94, 90)
    And a name sign "A" hangs on the wall north of (100, 109)
    Then the assign list of sign "A" offers "Ada"
    And the assign list of sign "A" offers "Bram"
    And the assign list of sign "A" offers "Cleo"
    And the assign list of sign "A" does not offer "Pim"
    And the assign list of sign "A" does not offer "Vic"
    And the assign list of sign "A" does not offer "Rex"

  @us1 @ideology @requires:Ideology @master-save
  Scenario: US1-7 - the assign list includes slaves, and a slave can be assigned
    Given a slave "Sol" stands at (90, 90)
    And a name sign "A" hangs on the wall north of (100, 109)
    Then the assign list of sign "A" offers "Sol"
    When I assign "Sol" to sign "A"
    Then sign "A" shows the name "Sol"

  @us1 @master-save
  Scenario: US1-7 - the assign button opens the game's assign window without errors
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I select sign "A"
    When I press the button "Assign colonist" on sign "A"
    Then window "Dialog_AssignBuildingOwner" is open
    And no errors were logged
    And I close all dialogs

  @us1 @master-save
  Scenario: US1-8 - the sign shows the name of the colonist picked
    Given a name sign "A" hangs on the wall north of (100, 109)
    When I assign "Ada" to sign "A"
    Then sign "A" is assigned to "Ada"
    And sign "A" shows the name "Ada"
    And the inspect text of sign "A" says "Assigned to Ada"

  @us1 @master-save
  Scenario: US1-11 - assigning someone else replaces the colonist
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    When I assign "Bram" to sign "A"
    Then sign "A" is assigned to "Bram"
    And sign "A" shows the name "Bram"
    Given I move the camera to (100, 109)
    When I click sign "A"
    Then only the colonist "Bram" is selected

  @us1 @master-save
  Scenario: US1-12 - unassigning leaves the sign blank
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And I select sign "A"
    Then sign "A" offers the button "Unassign"
    When I press the button "Unassign" on sign "A"
    Then sign "A" is blank
    And sign "A" shows no name

  # ---------------------------------------------------------------------------------------------
  # Clicking
  # ---------------------------------------------------------------------------------------------

  @us1 @master-save
  Scenario: US1-9 - one click selects only the colonist, off screen, and the camera stays
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And I select the colonists "Bram" and "Cleo"
    And I move the camera to (100, 109)
    And I set the camera size to 11
    When I click sign "A"
    Then the click was taken by a sign
    And only the colonist "Ada" is selected
    And the camera has not moved or zoomed

  @us1 @master-save
  Scenario: US1-9 - clicking the sign's own tile works too when nothing else is there
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And I move the camera to (100, 109)
    When I click the tile of sign "A"
    Then only the colonist "Ada" is selected
    And the camera has not moved or zoomed

  @us1 @master-save
  Scenario: US1-10 - clicking again selects the sign itself
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And I move the camera to (100, 109)
    When I click sign "A"
    Then only the colonist "Ada" is selected
    When I click sign "A"
    Then only sign "A" is selected
    And sign "A" offers the button "Assign colonist"
    And sign "A" offers the button "Unassign"
    And the camera has not moved or zoomed

  @us1 @edge @master-save
  Scenario: Edge - a quick double-click counts as one click
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And I move the camera to (100, 109)
    When I double-click sign "A"
    Then only the colonist "Ada" is selected
    And the camera has not moved or zoomed

  # Regression (code review): the mouse-down that follows a click is used up once, and only for the
  # sign that was just clicked.
  @us1 @edge @master-save
  Scenario: Edge - only the second click of a double-click is used up
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And I move the camera to (100, 109)
    And I set the camera size to 11
    When I click sign "A"
    Then a second quick click on sign "A" is used up
    And a second quick click on sign "A" is left to the game
    And only the colonist "Ada" is selected

  @us1 @edge @master-save
  Scenario: Edge - a quick click on a sign that was not just clicked is left to the game
    Given a name sign "A" hangs on the wall north of (100, 109)
    And a name sign "B" hangs on the wall north of (103, 109)
    And I assign "Ada" to sign "A"
    And I move the camera to (101, 109)
    And I set the camera size to 11
    When I click sign "A"
    Then a second quick click on sign "B" is left to the game

  @us1 @edge @master-save
  Scenario: Edge - add-to-selection adds the sign's colonist to what is selected
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And I select the colonists "Bram" and "Cleo"
    When I click sign "A" holding add-to-selection
    Then the selection is exactly "Ada, Bram, Cleo"

  @us1 @fr-021 @master-save
  Scenario: FR-021 - a bench under a sign still gets its own clicks
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And a finished "TableStonecutter" is put at (100, 109)
    When I click the cell (100, 109)
    Then the click was left to the game
    And nothing is selected
    And the cell (100, 109) holds a "CNP_NameSign"

  @us1 @fr-021 @master-save
  Scenario: FR-021 - a colonist standing under a sign wins the click on that tile
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And the colonist "Bram" stands at (100, 109)
    When I click the tile of sign "A"
    Then the click was left to the game

  @us1 @fr-021 @master-save
  Scenario: FR-021 - a click away from any sign is left to the game
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    When I click the cell (105, 100)
    Then the click was left to the game
    When I click the cell (105, 110)
    Then the click was left to the game

  # ---------------------------------------------------------------------------------------------
  # Names, damage and the rest of User Story 1's edge cases
  # ---------------------------------------------------------------------------------------------

  @us1 @edge @master-save
  Scenario: Edge - the sign shows the nickname, and follows a rename
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    When the colonist "Ada" is renamed with the nickname "Sparks"
    And the game runs for 60 ticks
    Then sign "A" shows the name "Sparks"
    And the tooltip of sign "A" shows the full name of "Ada"

  # Wall signs only: a name too long for the normal board is cut to its first 4 letters and "…", so
  # the board keeps its normal width. Floor markings are not cut this way.
  @us1 @edge @master-save
  Scenario: Edge - a long name on a wall sign is cut to its first 4 letters and the tooltip keeps the full name
    Given a name sign "A" hangs on the wall north of (100, 109)
    And the colonist "Ada" is renamed with the nickname "Maximiliana-Bartholomea-Featherstonehaugh"
    And I assign "Ada" to sign "A"
    And I move the camera to (100, 110)
    And I set the camera size to 24
    When the game runs for 60 ticks
    Then sign "A" draws the name "Maxi…"
    And the tooltip of sign "A" shows the full name of "Ada"
    Given I set the camera size to 11
    And the game runs for 60 ticks
    Then sign "A" draws the name "Maxi…"
    And sign "A" draws its writing with no backing
    And the writing on sign "A" is between 88 and 96 hundredths of a tile wide
    Given "Ada" has "Crafting" at level 14 with 2 flames
    And I set sign "A" to show "Crafting"
    And the game runs for 60 ticks
    Then sign "A" draws the name "Maxi…"

  # Zoomed in, the board holds "Sparks" once the font has shrunk, so it is not cut.
  @us1 @edge @master-save
  Scenario: Edge - a name that fits the board with a smaller font is written whole
    Given a name sign "A" hangs on the wall north of (100, 109)
    And the colonist "Ada" is renamed with the nickname "Sparks"
    And I assign "Ada" to sign "A"
    And I move the camera to (100, 110)
    And I set the camera size to 11
    When the game runs for 60 ticks
    Then sign "A" draws the name "Sparks"
    And sign "A" draws its writing with no backing

  # "Nnnni" is too long for the board at the starting zoom, but "Nnnn…" would be wider than the name
  # itself. "Bram" has only four letters.
  @us1 @edge @master-save
  Scenario: Edge - a name is left whole when cutting it would make it no narrower
    Given a name sign "A" hangs on the wall north of (100, 109)
    And a name sign "B" hangs on the wall north of (104, 109)
    And the colonist "Ada" is renamed with the nickname "Nnnni"
    And I assign "Ada" to sign "A"
    And I assign "Bram" to sign "B"
    And I move the camera to (102, 110)
    And I set the camera size to 24
    When the game runs for 60 ticks
    Then sign "A" draws the name "Nnnni"
    And sign "A" draws its writing on a wood backing
    And sign "B" draws the name "Bram"

  # A marking keeps its old rule: it grows up to three tiles and shrinks the font before cutting.
  @us3 @edge @master-save
  Scenario: Edge - a long name on a floor marking is not cut to 4 letters
    Given a name marking "M" lies at (100, 100)
    And the colonist "Ada" is renamed with the nickname "Maximiliana-Bartholomea"
    And I assign "Ada" to sign "M"
    And I move the camera to (100, 100)
    And I set the camera size to 11
    When the game runs for 60 ticks
    Then sign "M" draws the name uncut

  @us1 @edge @master-save
  Scenario: Edge - a short name is drawn whole at the starting zoom
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And I move the camera to (100, 109)
    And I set the camera size to 24
    When the game runs for 60 ticks
    Then sign "A" draws the name uncut

  # ---------------------------------------------------------------------------------------------
  # The writing and what is behind it (research R14)
  # ---------------------------------------------------------------------------------------------

  @us1 @edge @master-save
  Scenario: Edge - a wall sign's writing gets a wooden backing only when it is bigger than the board
    Given the colonist "Ada" is renamed with the nickname "Jo"
    And the colonist "Bram" is renamed with the nickname "Al"
    And a name sign "A" hangs on the wall north of (100, 109)
    And a name sign "B" hangs on the wall east of (124, 90)
    And I assign "Ada" to sign "A"
    And I assign "Bram" to sign "B"
    And I move the camera to (100, 110)
    And I set the camera size to 11
    Then sign "A" draws its writing with no backing
    Given I move the camera to (124, 90)
    Then sign "B" draws its writing with no backing
    Given the colonist "Bram" is renamed with the nickname "Maximiliana-Bartholomea"
    And I set the camera size to 24
    And the game runs for 60 ticks
    Then sign "B" draws the name "Maxi…"
    And sign "B" draws its writing on a wood backing
    Given "Ada" has "Crafting" at level 14 with 2 flames
    And I set sign "A" to show "Crafting"
    And I move the camera to (100, 110)
    And I set the camera size to 24
    Then sign "A" draws its writing on a wood backing

  @us3 @edge @master-save
  Scenario: Edge - a marking's writing keeps the grey backing, and has none when it fits
    Given a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    And I move the camera to (100, 100)
    And I set the camera size to 11
    Then sign "M" draws its writing with no backing
    Given the colonist "Ada" is renamed with the nickname "Maximiliana-Bartholomea-Featherstonehaugh"
    And the game runs for 60 ticks
    Then sign "M" draws its writing on a grey backing

  # So that the arm above the board stays in sight.
  # Both placement scenarios look at camera size 24, not 11. Fully zoomed in, the writing is only about
  # 2.5 px taller than the board, so top-edge and centred writing are too close to tell apart. At 24
  # the font is at its smallest size and the writing is clearly taller.
  @us1 @fr-003 @master-save
  Scenario: US1-3 - on an up-down wall, writing taller than the board starts at the board's top edge
    Given "Ada" has "Crafting" at level 14 with 2 flames
    And "Bram" has "Crafting" at level 6 with 1 flames
    And a name sign "A" hangs on the wall east of (124, 90)
    And a name sign "B" hangs on the wall west of (126, 90)
    And I assign "Ada" to sign "A"
    And I assign "Bram" to sign "B"
    And I set sign "A" to show "Crafting"
    And I set sign "B" to show "Crafting"
    And I move the camera to (125, 90)
    And I set the camera size to 24
    Then the writing on sign "A" starts at the top of its board
    And the writing on sign "B" starts at the top of its board

  @us1 @fr-003 @master-save
  Scenario: US1-2 - on a left-right wall, writing taller than the board stays centred on it
    Given "Ada" has "Crafting" at level 14 with 2 flames
    And a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And I set sign "A" to show "Crafting"
    And I move the camera to (100, 110)
    And I set the camera size to 24
    Then the writing on sign "A" is centred on its board

  @us1 @master-save
  Scenario: US1-1 - the build menu shows the sign with the up-down wall's picture, arm and all
    Then the menu icon of def "CNP_NameSign" is the texture "ColonistNamePlates/NameSign_east"

  @us1 @edge @master-save
  Scenario: Edge - the sign goes when the wall behind it is destroyed
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    When the wall at (100, 110) is destroyed
    And the game runs for 60 ticks
    Then the cell (100, 109) holds no "CNP_NameSign"
    And no errors were logged

  @us1 @edge @master-save
  Scenario: Edge - a wall sign is wooden, can be damaged and can burn
    Given a name sign "A" hangs on the wall north of (100, 109)
    Then sign "A" is flammable
    When sign "A" takes 5 damage
    Then sign "A" has lost hit points
    When sign "A" is destroyed by damage
    Then the cell (100, 109) holds no "CNP_NameSign"

  @us1 @fr-008 @master-save @slow @timeout:600
  Scenario: FR-008 - a wall sign is taken down like other buildings, by a colonist deconstructing it
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    When the colonist "Bram" deconstructs sign "A"
    Then the cell (100, 109) holds no "CNP_NameSign"
    And no errors were logged

  @us1 @fr-023 @master-save
  Scenario: FR-023 - neither sign gives beauty or any stat bonus
    Then def "CNP_NameSign" gives no beauty and no stat bonus
    And def "CNP_NameMarking" gives no beauty and no stat bonus
