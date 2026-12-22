Feature: Colonist Name Plates - several signs together
  Spec 001, User Story 5, plus SC-001 (30 or more colonists). SC-006 (100 signs) is in
  performance.feature, built in a later phase. See wall-sign.feature for the test map and how
  signs and clicks are described.

  Background:
    Given the master test save "nameplates-base" is up to date
    And the save "nameplates-base" is loaded
    And the loaded map matches the master test map definition

  @us5 @master-save
  Scenario: US5-1 - three signs side by side each select their own colonist and don't overlap
    Given "Ada" has "Crafting" at level 14 with 2 flames
    And "Bram" has "Cooking" at level 9 with 1 flames
    And "Cleo" has "Construction" at level 20 with 0 flames
    And a name sign "A" hangs on the wall north of (99, 109)
    And a name sign "B" hangs on the wall north of (100, 109)
    And a name sign "C" hangs on the wall north of (101, 109)
    And I assign "Ada" to sign "A"
    And I assign "Bram" to sign "B"
    And I assign "Cleo" to sign "C"
    And I set sign "A" to show "Crafting"
    And I set sign "B" to show "Cooking"
    And I set sign "C" to show "Construction"
    And I move the camera to (100, 109)
    And I set the camera size to 24
    And the game runs for 60 ticks
    Then the drawn contents of signs "A, B, C" do not overlap
    When I click sign "A"
    Then only the colonist "Ada" is selected
    When I click sign "B"
    Then only the colonist "Bram" is selected
    When I click sign "C"
    Then only the colonist "Cleo" is selected
    And the camera has not moved or zoomed
    Given I set the camera size to 11
    And the game runs for 60 ticks
    Then the drawn contents of signs "A, B, C" do not overlap

  @us5 @edge @master-save
  Scenario: US5-1 - long names on neighbouring signs and markings never overlap
    Given the colonist "Ada" is renamed with the nickname "Maximiliana-Bartholomea"
    And the colonist "Bram" is renamed with the nickname "Featherstonehaugh-Smythe"
    And a name sign "A" hangs on the wall north of (100, 109)
    And a name sign "B" hangs on the wall north of (101, 109)
    And a name marking "M" lies at (100, 100)
    And a name marking "N" lies at (102, 100)
    And I assign "Ada" to sign "A"
    And I assign "Bram" to sign "B"
    And I assign "Ada" to sign "M"
    And I assign "Bram" to sign "N"
    And I move the camera to (100, 105)
    And I set the camera size to 24
    And the game runs for 60 ticks
    Then the drawn contents of signs "A, B" do not overlap
    And the drawn contents of signs "M, N" do not overlap
    # At the starting zoom the neighbour leaves less room than 4 letters need; zoomed in it doesn't.
    And sign "A" draws fewer than 4 letters of the name before the ellipsis
    And sign "B" draws fewer than 4 letters of the name before the ellipsis
    Given I set the camera size to 11
    And the game runs for 60 ticks
    Then sign "A" draws the name "Maxi…"
    And sign "B" draws the name "Feat…"
    And the drawn contents of signs "A, B" do not overlap
    And the drawn contents of signs "M, N" do not overlap

  # Each board is on its own side of the wall, about 2.1 tiles from the other, so neither limits the
  # other (research R14). The names are far too long, so each is cut to 4 letters.
  @us5 @edge @master-save
  Scenario: US5-1 - long names on signs back to back on an up-down wall are cut to 4 letters and never overlap
    Given the colonist "Ada" is renamed with the nickname "Maximiliana-Bartholomea"
    And the colonist "Bram" is renamed with the nickname "Featherstonehaugh-Smythe"
    And a name sign "A" hangs on the wall east of (124, 90)
    And a name sign "B" hangs on the wall west of (126, 90)
    And I assign "Ada" to sign "A"
    And I assign "Bram" to sign "B"
    And I move the camera to (125, 90)
    And I set the camera size to 24
    And the game runs for 60 ticks
    Then the drawn contents of signs "A, B" do not overlap
    And sign "A" draws the name "Maxi…"
    And sign "B" draws the name "Feat…"
    Given I set the camera size to 11
    And the game runs for 60 ticks
    Then the drawn contents of signs "A, B" do not overlap
    And sign "A" draws the name "Maxi…"
    And sign "B" draws the name "Feat…"
    And the writing on sign "A" is between 88 and 96 hundredths of a tile wide
    And the writing on sign "B" is between 88 and 96 hundredths of a tile wide

  # Regression (code review): on a left-right wall the two signs stand two tiles apart, but their
  # boards are only about 0.7 of a tile apart in height (research R14), and at the starting zoom a
  # name with a skill is taller than a tile (research R8, above and below).
  @us5 @edge @master-save
  Scenario: US5-1 - signs back to back on a left-right wall never write over each other
    Given "Ada" has "Crafting" at level 14 with 2 flames
    And "Bram" has "Cooking" at level 9 with 1 flames
    And a name sign "A" hangs on the wall north of (100, 109)
    And a name sign "B" hangs on the wall south of (100, 111)
    And I assign "Ada" to sign "A"
    And I assign "Bram" to sign "B"
    And I set sign "A" to show "Crafting"
    And I set sign "B" to show "Cooking"
    And I move the camera to (100, 110)
    And I set the camera size to 24
    And the game runs for 60 ticks
    Then the boards of signs "A, B" do not overlap
    And the drawn contents of signs "A, B" do not overlap
    Given I set the camera size to 11
    And the game runs for 60 ticks
    Then the boards of signs "A, B" do not overlap
    And the drawn contents of signs "A, B" do not overlap

  @us5 @edge @master-save
  Scenario: US5-1 - a wall sign widens again when the sign beside it is taken away
    Given the colonist "Ada" is renamed with the nickname "Maximiliana-Bartholomea"
    And a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Ada" to sign "A"
    And I move the camera to (100, 109)
    And I set the camera size to 24
    And I note how wide sign "A" is painted
    Then sign "A" draws the name "Maxi…"
    When a name sign "B" hangs on the wall north of (101, 109)
    Then sign "A" is painted narrower than noted
    And sign "A" draws fewer than 4 letters of the name before the ellipsis
    When sign "B" is destroyed by damage
    Then sign "A" is painted as wide as noted
    And sign "A" draws the name "Maxi…"

  @us5 @edge @master-save
  Scenario: US5-1 - a marking widens again when the marking beside it is deleted
    Given the colonist "Ada" is renamed with the nickname "Maximiliana-Bartholomea"
    And a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    And I move the camera to (100, 100)
    And I set the camera size to 24
    And I note how wide sign "M" is painted
    When a name marking "N" lies at (102, 100)
    Then sign "M" is painted narrower than noted
    When I press the button "Delete marking" on sign "N"
    Then sign "M" is painted as wide as noted

  @us5 @master-save
  Scenario: US5-2 - one colonist on two signs, each with its own skill
    Given "Ada" has "Crafting" at level 7 with 2 flames
    And "Ada" has "Cooking" at level 3 with 1 flames
    And a name sign "A" hangs on the wall north of (100, 109)
    And a name marking "M" lies at (100, 100)
    When I assign "Ada" to sign "A"
    And I assign "Ada" to sign "M"
    And I set sign "A" to show "Crafting"
    And I set sign "M" to show "Cooking"
    Then sign "A" is assigned to "Ada"
    And sign "A" shows the icon of "Crafting"
    And sign "A" shows level "7"
    And sign "M" is assigned to "Ada"
    And sign "M" shows the icon of "Cooking"
    And sign "M" shows level "3"

  # FR-019 as written: the colonist is already selected, so the second sign selects itself.
  @us5 @edge @master-save
  Scenario: US5-2 - clicking a colonist's other sign while they are selected selects that sign
    Given a name sign "A" hangs on the wall north of (100, 109)
    And a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "A"
    And I assign "Ada" to sign "M"
    When I click sign "A"
    Then only the colonist "Ada" is selected
    When I click sign "M"
    Then only sign "M" is selected

  @us5 @master-save
  Scenario: US5-3 - signs already in the room don't limit building more
    Given a name sign "A" hangs on the wall north of (99, 109)
    And a name sign "B" hangs on the wall north of (100, 109)
    And a name sign "C" hangs on the wall north of (101, 109)
    And a name marking "M" lies at (98, 107)
    Then a name sign can be placed on the wall north of (102, 109)
    And a name marking can be placed at (100, 107)
    Given 12 more name signs hang side by side on the wall north, starting at (102, 109)
    And 12 more name markings lie side by side, starting at (90, 105)
    Then the map has 28 name signs and markings
    And no errors were logged

  @us5 @master-save
  Scenario: US5-4 - signs outdoors and on open ground work the same as indoors
    Given the cells from (98, 98) to (104, 111) are roofed
    And a name sign "A" hangs on the wall north of (100, 109)
    And a name marking "M" lies at (100, 100)
    And a name sign "B" hangs on the wall east of (124, 90)
    And a name marking "N" lies at (115, 90)
    When I assign "Ada" to sign "A"
    And I assign "Bram" to sign "M"
    And I assign "Cleo" to sign "B"
    And I assign "Ada" to sign "N"
    And I click sign "A"
    Then only the colonist "Ada" is selected
    When I click sign "M"
    Then only the colonist "Bram" is selected
    When I click sign "B"
    Then only the colonist "Cleo" is selected
    When I click sign "N"
    Then only the colonist "Ada" is selected

  @us5 @sc-001 @master-save
  Scenario: SC-001 - in a colony of more than 30, one click on a sign selects the right colonist
    Given 30 extra colonists stand in the test area
    And a colonist "Zed" stands at (85, 85)
    And a name sign "A" hangs on the wall north of (100, 109)
    And I assign "Zed" to sign "A"
    And I move the camera to (100, 109)
    When I click sign "A"
    Then only the colonist "Zed" is selected
    And the camera has not moved or zoomed
