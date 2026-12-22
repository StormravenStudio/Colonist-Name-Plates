Feature: Colonist Name Plates - look states
  One scenario per way the signs can look, each ending in named screenshots at camera size 11
  (close) and 24 (the size a new game starts at), for the Lead Developer's look check (tasks T047,
  quickstart "Look states"). Run with -Filter @looks. The pictures are the point; the steps before
  them only put the sign in the state. See wall-sign.feature for the test map.

  Wall signs hang at (100, 109) on the left-right wall unless a scenario says otherwise; markings
  lie at (100, 100). The camera is where the board is: the wall piece on a left-right wall, the
  sign's own tile on an up-down wall.

  Background:
    Given the master test save "nameplates-base" is up to date
    And the save "nameplates-base" is loaded
    And the loaded map matches the master test map definition
    And "Ada" has "Crafting" at level 14 with 2 flames
    And "Bram" has "Crafting" at level 6 with 1 flames
    And "Cleo" has "Crafting" at level 3 with 0 flames

  # ---------------------------------------------------------------------------------------------
  # Wall sign in each of the four directions
  # ---------------------------------------------------------------------------------------------

  @looks @master-save
  Scenario: Look - wall sign with the wall above it on screen
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And I set sign "A" to show "Crafting"
    And I move the camera to (100, 110)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "wall-direction-north-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "wall-direction-north-24"

  @looks @master-save
  Scenario: Look - wall sign with the wall below it on screen
    Given a name sign "A" hangs on the wall south of (100, 111)
    And I assign "Ada" to sign "A"
    And I set sign "A" to show "Crafting"
    And I move the camera to (100, 110)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "wall-direction-south-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "wall-direction-south-24"

  @looks @master-save
  Scenario: Look - wall sign with the wall to its right
    Given a name sign "A" hangs on the wall east of (124, 90)
    And I assign "Ada" to sign "A"
    And I set sign "A" to show "Crafting"
    And I move the camera to (124, 90)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "wall-direction-east-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "wall-direction-east-24"

  @looks @master-save
  Scenario: Look - wall sign with the wall to its left
    Given a name sign "A" hangs on the wall west of (126, 90)
    And I assign "Ada" to sign "A"
    And I set sign "A" to show "Crafting"
    And I move the camera to (126, 90)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "wall-direction-west-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "wall-direction-west-24"

  @looks @master-save
  Scenario: Look - wall signs back to back on an up-down wall, with a chair under one
    Given a name sign "A" hangs on the wall east of (124, 90)
    And a name sign "B" hangs on the wall west of (126, 90)
    And I assign "Ada" to sign "A"
    And I assign "Bram" to sign "B"
    And I set sign "A" to show "Crafting"
    And I set sign "B" to show "Crafting"
    And a finished "DiningChair" is put at (124, 90)
    And I move the camera to (125, 90)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "wall-back-to-back-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "wall-back-to-back-24"

  @looks @master-save
  Scenario: Look - wall signs back to back on a left-right wall, writing above and below
    Given a name sign "A" hangs on the wall north of (100, 109)
    And a name sign "B" hangs on the wall south of (100, 111)
    And I assign "Ada" to sign "A"
    And I assign "Bram" to sign "B"
    And I set sign "A" to show "Crafting"
    And I set sign "B" to show "Crafting"
    And I move the camera to (100, 110)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "wall-back-to-back-left-right-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "wall-back-to-back-left-right-24"

  # ---------------------------------------------------------------------------------------------
  # Up-down wall: the arm and the plank, and readability there (research R14). The east and west
  # direction looks above are the name with a skill and two flames on each side.
  # ---------------------------------------------------------------------------------------------

  @looks @master-save
  Scenario: Look - blank signs on either side of an up-down wall
    Given a name sign "A" hangs on the wall east of (124, 90)
    And a name sign "B" hangs on the wall west of (126, 90)
    And I move the camera to (125, 90)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "up-down-blank-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "up-down-blank-24"

  @looks @master-save
  Scenario: Look - long names with a skill and two flames on an up-down wall
    Given the colonist "Ada" is renamed with the nickname "Maximiliana-Bartholomea-Featherstonehaugh"
    And a name sign "A" hangs on the wall east of (124, 90)
    And a name sign "B" hangs on the wall west of (126, 90)
    And I assign "Ada" to sign "A"
    And I assign "Ada" to sign "B"
    And I set sign "A" to show "Crafting"
    And I set sign "B" to show "Crafting"
    And I move the camera to (125, 90)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then sign "A" draws the name "Maxi…"
    And sign "B" draws the name "Maxi…"
    And I take a screenshot "up-down-long-names-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "up-down-long-names-24"

  @looks @master-save
  Scenario: Look - grey signs on either side of an up-down wall
    Given a name sign "A" hangs on the wall east of (124, 90)
    And a name sign "B" hangs on the wall west of (126, 90)
    And I assign "Ada" to sign "A"
    And I assign "Ada" to sign "B"
    And I set sign "A" to show "Crafting"
    And I set sign "B" to show "Crafting"
    And "Ada" leaves the map in a caravan
    And the game runs for 60 ticks
    Then sign "A" is grey
    And sign "B" is grey
    When I move the camera to (125, 90)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "up-down-grey-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "up-down-grey-24"

  # Bram stands under A; B on the far side stays clear, for comparison.
  @looks @master-save
  Scenario: Look - a pawn under a sign on an up-down wall
    Given a name sign "A" hangs on the wall east of (124, 90)
    And a name sign "B" hangs on the wall west of (126, 90)
    And I assign "Ada" to sign "A"
    And I assign "Ada" to sign "B"
    And I set sign "A" to show "Crafting"
    And I set sign "B" to show "Crafting"
    And the colonist "Bram" stands at (124, 90)
    And I move the camera to (125, 90)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then sign "A" is painted faded
    And I take a screenshot "pawn-under-sign-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "pawn-under-sign-24"

  @looks @master-save
  Scenario: Look - two signs over one tile, from facing walls
    Given a finished "Wall" is put at (123, 90)
    And a name sign "A" hangs on the wall east of (124, 90)
    And a name sign "B" hangs on the wall west of (124, 90)
    And I move the camera to (124, 90)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "one-tile-two-signs-blank-11"
    Given I assign "Ada" to sign "A"
    And I assign "Bram" to sign "B"
    And I set sign "A" to show "Crafting"
    And I set sign "B" to show "Crafting"
    And the game runs for 5 ticks
    Then I take a screenshot "one-tile-two-signs-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "one-tile-two-signs-24"

  # Selection brackets go round the sign's own tile.
  @looks @master-save
  Scenario: Look - a selected sign on an up-down wall
    Given a name sign "A" hangs on the wall east of (124, 90)
    And I assign "Ada" to sign "A"
    And I set sign "A" to show "Crafting"
    And I move the camera to (124, 90)
    And I set the camera size to 11
    When I select sign "A"
    And the game runs for 5 ticks
    Then I take a screenshot "selected-up-down-sign"

  # ---------------------------------------------------------------------------------------------
  # Stone walls with stone floor around them: is each board where it belongs (FR-004)
  # ---------------------------------------------------------------------------------------------

  @looks @on-the-wall @master-save
  Scenario: Look - stone wall, signs alone above and below a left-right wall
    Given the wall from (94, 110) to (106, 110) is made of "BlocksGranite"
    And the floor from (94, 106) to (106, 114) is "TileGranite"
    And a name sign "A" hangs on the wall north of (98, 109)
    And a name sign "B" hangs on the wall south of (102, 111)
    And I assign "Ada" to sign "A"
    And I assign "Bram" to sign "B"
    And I set sign "A" to show "Crafting"
    And I set sign "B" to show "Crafting"
    And I move the camera to (100, 110)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "stone-left-right-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "stone-left-right-24"

  @looks @on-the-wall @master-save
  Scenario: Look - stone wall, signs alone on either side of an up-down wall
    Given the wall from (125, 84) to (125, 96) is made of "BlocksGranite"
    And the floor from (119, 84) to (130, 96) is "TileGranite"
    And a name sign "A" hangs on the wall east of (124, 88)
    And a name sign "B" hangs on the wall west of (126, 92)
    And I assign "Ada" to sign "A"
    And I assign "Bram" to sign "B"
    And I set sign "A" to show "Crafting"
    And I set sign "B" to show "Crafting"
    And I move the camera to (125, 90)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "stone-up-down-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "stone-up-down-24"

  @looks @on-the-wall @master-save
  Scenario: Look - stone wall, signs back to back on a left-right wall
    Given the wall from (94, 110) to (106, 110) is made of "BlocksGranite"
    And the floor from (94, 106) to (106, 114) is "TileGranite"
    And a name sign "A" hangs on the wall north of (100, 109)
    And a name sign "B" hangs on the wall south of (100, 111)
    And I assign "Ada" to sign "A"
    And I assign "Bram" to sign "B"
    And I set sign "A" to show "Crafting"
    And I set sign "B" to show "Crafting"
    And I move the camera to (100, 110)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "stone-back-to-back-left-right-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "stone-back-to-back-left-right-24"

  @looks @on-the-wall @master-save
  Scenario: Look - stone wall, signs back to back on an up-down wall
    Given the wall from (125, 84) to (125, 96) is made of "BlocksGranite"
    And the floor from (119, 84) to (130, 96) is "TileGranite"
    And a name sign "A" hangs on the wall east of (124, 90)
    And a name sign "B" hangs on the wall west of (126, 90)
    And I assign "Ada" to sign "A"
    And I assign "Bram" to sign "B"
    And I set sign "A" to show "Crafting"
    And I set sign "B" to show "Crafting"
    And I move the camera to (125, 90)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "stone-back-to-back-up-down-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "stone-back-to-back-up-down-24"

  @looks @on-the-wall @master-save
  Scenario: Look - stone wall, blank signs above and below a left-right wall
    Given the wall from (94, 110) to (106, 110) is made of "BlocksGranite"
    And the floor from (94, 106) to (106, 114) is "TileGranite"
    And a name sign "A" hangs on the wall north of (98, 109)
    And a name sign "B" hangs on the wall south of (102, 111)
    And I move the camera to (100, 110)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "stone-blank-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "stone-blank-24"

  # ---------------------------------------------------------------------------------------------
  # Marking on light, dark and patterned floor
  # ---------------------------------------------------------------------------------------------

  @looks @master-save
  Scenario: Look - marking on a light floor
    Given the floor from (96, 97) to (105, 103) is "SterileTile"
    And a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    And I set sign "M" to show "Crafting"
    And I move the camera to (100, 100)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "marking-light-floor-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "marking-light-floor-24"

  @looks @master-save
  Scenario: Look - marking on a dark floor
    Given the floor from (96, 97) to (105, 103) is "TileSlate"
    And a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    And I set sign "M" to show "Crafting"
    And I move the camera to (100, 100)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "marking-dark-floor-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "marking-dark-floor-24"

  @looks @master-save
  Scenario: Look - marking on a patterned floor
    Given the floor from (96, 97) to (105, 103) is "FlagstoneGranite"
    And a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    And I set sign "M" to show "Crafting"
    And I move the camera to (100, 100)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "marking-patterned-floor-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "marking-patterned-floor-24"

  # Eight floor patches of 4 by 3 tiles, four across and two down, a marking in the middle of each.
  # Top row, left to right: wood planks, red carpet, concrete, paved tile. Bottom row: marble,
  # sandstone, sterile tile, metal tile.
  @looks @on-the-wall @master-save
  Scenario: Look - markings on many floors
    Given the floor from (88, 101) to (91, 103) is "WoodPlankFloor"
    And the floor from (95, 101) to (98, 103) is "CarpetRed"
    And the floor from (102, 101) to (105, 103) is "Concrete"
    And the floor from (109, 101) to (112, 103) is "PavedTile"
    And the floor from (88, 96) to (91, 98) is "TileMarble"
    And the floor from (95, 96) to (98, 98) is "TileSandstone"
    And the floor from (102, 96) to (105, 98) is "SterileTile"
    And the floor from (109, 96) to (112, 98) is "MetalTile"
    And a name marking "M" lies at (89, 102)
    And a name marking "N" lies at (96, 102)
    And a name marking "O" lies at (103, 102)
    And a name marking "P" lies at (110, 102)
    And a name marking "Q" lies at (89, 97)
    And a name marking "R" lies at (96, 97)
    And a name marking "S" lies at (103, 97)
    And a name marking "T" lies at (110, 97)
    And I assign "Ada" to sign "M"
    And I assign "Ada" to sign "N"
    And I assign "Ada" to sign "O"
    And I assign "Ada" to sign "P"
    And I assign "Ada" to sign "Q"
    And I assign "Ada" to sign "R"
    And I assign "Ada" to sign "S"
    And I assign "Ada" to sign "T"
    And I set sign "M" to show "Crafting"
    And I set sign "N" to show "Crafting"
    And I set sign "O" to show "Crafting"
    And I set sign "P" to show "Crafting"
    And I set sign "Q" to show "Crafting"
    And I set sign "R" to show "Crafting"
    And I set sign "S" to show "Crafting"
    And I set sign "T" to show "Crafting"
    And I move the camera to (100, 100)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "marking-many-floors-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "marking-many-floors-24"

  # ---------------------------------------------------------------------------------------------
  # Wall sign: what it shows
  # ---------------------------------------------------------------------------------------------

  @looks @master-save
  Scenario: Look - wall sign blank
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I move the camera to (100, 110)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "wall-blank-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "wall-blank-24"

  @looks @master-save
  Scenario: Look - wall sign, name only
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And I move the camera to (100, 110)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "wall-name-only-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "wall-name-only-24"

  @looks @master-save
  Scenario: Look - wall sign with a skill and no flame
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Cleo" to sign "A"
    And I set sign "A" to show "Crafting"
    And I move the camera to (100, 110)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "wall-skill-no-flame-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "wall-skill-no-flame-24"

  @looks @master-save
  Scenario: Look - wall sign with a skill and one flame
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Bram" to sign "A"
    And I set sign "A" to show "Crafting"
    And I move the camera to (100, 110)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "wall-skill-one-flame-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "wall-skill-one-flame-24"

  @looks @master-save
  Scenario: Look - wall sign with a skill and two flames
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And I set sign "A" to show "Crafting"
    And I move the camera to (100, 110)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "wall-skill-two-flames-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "wall-skill-two-flames-24"

  @looks @master-save
  Scenario: Look - wall sign with a dash
    Given "Ada" is incapable of the skill "Cooking"
    And a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And I set sign "A" to show "Cooking"
    And I move the camera to (100, 110)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "wall-dash-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "wall-dash-24"

  @looks @master-save
  Scenario: Look - wall sign grey
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And I set sign "A" to show "Crafting"
    And "Ada" leaves the map in a caravan
    And the game runs for 60 ticks
    Then sign "A" is grey
    When I move the camera to (100, 110)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "wall-grey-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "wall-grey-24"

  # ---------------------------------------------------------------------------------------------
  # Marking: what it shows
  # ---------------------------------------------------------------------------------------------

  @looks @master-save
  Scenario: Look - marking blank
    Given a name marking "M" lies at (100, 100)
    And I move the camera to (100, 100)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "marking-blank-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "marking-blank-24"

  @looks @master-save
  Scenario: Look - marking, name only
    Given a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    And I move the camera to (100, 100)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "marking-name-only-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "marking-name-only-24"

  @looks @master-save
  Scenario: Look - marking with a skill and no flame
    Given a name marking "M" lies at (100, 100)
    And I assign "Cleo" to sign "M"
    And I set sign "M" to show "Crafting"
    And I move the camera to (100, 100)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "marking-skill-no-flame-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "marking-skill-no-flame-24"

  @looks @master-save
  Scenario: Look - marking with a skill and one flame
    Given a name marking "M" lies at (100, 100)
    And I assign "Bram" to sign "M"
    And I set sign "M" to show "Crafting"
    And I move the camera to (100, 100)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "marking-skill-one-flame-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "marking-skill-one-flame-24"

  @looks @master-save
  Scenario: Look - marking with a skill and two flames
    Given a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    And I set sign "M" to show "Crafting"
    And I move the camera to (100, 100)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "marking-skill-two-flames-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "marking-skill-two-flames-24"

  @looks @master-save
  Scenario: Look - marking with a dash
    Given "Ada" is incapable of the skill "Cooking"
    And a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    And I set sign "M" to show "Cooking"
    And I move the camera to (100, 100)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "marking-dash-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "marking-dash-24"

  @looks @master-save
  Scenario: Look - marking grey
    Given a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    And I set sign "M" to show "Crafting"
    And "Ada" leaves the map in a caravan
    And the game runs for 60 ticks
    Then sign "M" is grey
    When I move the camera to (100, 100)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "marking-grey-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "marking-grey-24"

  # ---------------------------------------------------------------------------------------------
  # All twelve icons, long name, neighbours, placing over a marking
  # ---------------------------------------------------------------------------------------------

  @looks @master-save
  Scenario: Look - all twelve icons on wall signs
    Given twelve name signs, one for each base skill, hang on the wall north, every 3 tiles from (84, 109), each assigned to "Ada"
    And I move the camera to (100, 110)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "icons-wall-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "icons-wall-24"

  @looks @master-save
  Scenario: Look - all twelve icons on markings
    Given twelve name markings, one for each base skill, lie in 3 rows of 4 around (100, 100), each assigned to "Ada"
    And I move the camera to (100, 100)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "icons-marking-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "icons-marking-24"

  @looks @master-save
  Scenario: Look - long names on a wall sign and a marking
    Given the colonist "Ada" is renamed with the nickname "Maximiliana-Bartholomea-Featherstonehaugh"
    And the colonist "Bram" is renamed with the nickname "Bartholomew"
    And a name sign "A" hangs on the wall north of (97, 109)
    And a name sign "B" hangs on the wall north of (103, 109)
    And a name marking "M" lies at (96, 105)
    And a name marking "N" lies at (102, 105)
    And I assign "Ada" to sign "A"
    And I assign "Bram" to sign "B"
    And I assign "Ada" to sign "M"
    And I assign "Bram" to sign "N"
    And I set sign "A" to show "Crafting"
    And I set sign "B" to show "Crafting"
    And I move the camera to (100, 107)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then sign "A" draws the name "Maxi…"
    And sign "B" draws the name "Bart…"
    And I take a screenshot "long-names-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "long-names-24"

  # A and B are neighbours, so at camera size 24 they are cut further than 4 letters. C has room and
  # a name written whole with a smaller font.
  @looks @master-save
  Scenario: Look - cut names on neighbouring wall signs, beside a name written whole
    Given the colonist "Ada" is renamed with the nickname "Maximiliana"
    And the colonist "Bram" is renamed with the nickname "Bartholomew"
    And the colonist "Cleo" is renamed with the nickname "Sparks"
    And a name sign "A" hangs on the wall north of (99, 109)
    And a name sign "B" hangs on the wall north of (100, 109)
    And a name sign "C" hangs on the wall north of (103, 109)
    And I assign "Ada" to sign "A"
    And I assign "Bram" to sign "B"
    And I assign "Cleo" to sign "C"
    And I move the camera to (101, 110)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then sign "A" draws the name "Maxi…"
    And sign "B" draws the name "Bart…"
    And sign "C" draws the name "Sparks"
    And I take a screenshot "wall-cut-neighbours-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "wall-cut-neighbours-24"

  @looks @master-save
  Scenario: Look - three signs and three markings on adjacent tiles
    Given a name sign "A" hangs on the wall north of (99, 109)
    And a name sign "B" hangs on the wall north of (100, 109)
    And a name sign "C" hangs on the wall north of (101, 109)
    And a name marking "M" lies at (97, 105)
    And a name marking "N" lies at (99, 105)
    And a name marking "O" lies at (101, 105)
    And signs "A, B, C" are assigned to "Ada, Bram, Cleo" and show "Crafting"
    And signs "M, N, O" are assigned to "Ada, Bram, Cleo" and show "Crafting"
    And I move the camera to (100, 107)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "row-adjacent-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "row-adjacent-24"

  @looks @master-save
  Scenario: Look - three signs and three markings with a tile between them
    Given a name sign "A" hangs on the wall north of (98, 109)
    And a name sign "B" hangs on the wall north of (100, 109)
    And a name sign "C" hangs on the wall north of (102, 109)
    And a name marking "M" lies at (96, 105)
    And a name marking "N" lies at (99, 105)
    And a name marking "O" lies at (102, 105)
    And signs "A, B, C" are assigned to "Ada, Bram, Cleo" and show "Crafting"
    And signs "M, N, O" are assigned to "Ada, Bram, Cleo" and show "Crafting"
    And I move the camera to (100, 107)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "row-spaced-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "row-spaced-24"

  @looks @master-save
  Scenario: Look - a workbench being placed over a marking
    Given a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    And I set sign "M" to show "Crafting"
    And I move the camera to (100, 100)
    And I set the camera size to 11
    When I hold a "TableStonecutter" ready to place over (101, 100)
    And the game runs for 5 ticks
    Then I take a screenshot "placing-over-marking-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "placing-over-marking-24"

  # ---------------------------------------------------------------------------------------------
  # Extra states not on the quickstart list: things that also change how the mod looks
  # ---------------------------------------------------------------------------------------------

  @looks @master-save
  Scenario: Look - a skill from another mod, shown as a short name
    Given a test skill from another mod labelled "alchemy" exists
    And "Ada" has the test skill at level 5 with 1 flames
    And a name sign "A" hangs on the wall north of (100, 109)
    And a name marking "M" lies at (100, 106)
    And I assign "Ada" to sign "A"
    And I assign "Ada" to sign "M"
    And I set sign "A" to show the test skill
    And I set sign "M" to show the test skill
    And I move the camera to (100, 108)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "modded-skill-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "modded-skill-24"

  @looks @master-save
  Scenario: Look - a pawn standing on a marking
    Given a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    And I set sign "M" to show "Crafting"
    And the colonist "Bram" stands at (100, 100)
    And I move the camera to (100, 100)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "pawn-on-marking-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "pawn-on-marking-24"

  @looks @master-save
  Scenario: Look - a selected blank sign and its buttons
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I move the camera to (100, 110)
    And I set the camera size to 11
    When I select sign "A"
    And the game runs for 5 ticks
    Then I take a screenshot "selected-blank-sign"

  @looks @master-save
  Scenario: Look - a selected assigned sign, its buttons and inspect text
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And I set sign "A" to show "Crafting"
    And I move the camera to (100, 110)
    And I set the camera size to 11
    When I select sign "A"
    And the game runs for 5 ticks
    Then I take a screenshot "selected-assigned-sign"

  @looks @master-save
  Scenario: Look - a selected marking with its delete button
    Given a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    And I move the camera to (100, 100)
    And I set the camera size to 11
    When I select sign "M"
    And the game runs for 5 ticks
    Then I take a screenshot "selected-marking"

  @looks @master-save
  Scenario: Look - the assign window
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I select sign "A"
    When I press the button "Assign colonist" on sign "A"
    And the game runs for 5 ticks
    Then I take a screenshot "assign-window"
    And I close all dialogs

  @looks @master-save
  Scenario: Look - the skill list
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And I select sign "A"
    When I open the skill list of sign "A"
    And the game runs for 5 ticks
    Then I take a screenshot "skill-list"
    And I close all dialogs

  @looks @master-save
  Scenario: Look - the away note
    Given a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And "Ada" leaves the map in a caravan
    And the game runs for 60 ticks
    And I move the camera to (100, 110)
    And I set the camera size to 11
    When I click sign "A"
    Then I take a screenshot "away-note"
