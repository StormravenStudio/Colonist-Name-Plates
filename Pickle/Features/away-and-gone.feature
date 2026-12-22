Feature: Colonist Name Plates - colonists who are away or gone
  Spec 001, User Story 4: grey while away, blank when gone, within one second of game time at
  normal speed (SC-003). Every timing check waits 60 ticks after the change; none asks the mod to
  refresh. Sign "A" is a wall sign, sign "M" a floor marking. See wall-sign.feature for the test
  map and how signs and clicks are described.

  Background:
    Given the master test save "nameplates-base" is up to date
    And the save "nameplates-base" is loaded
    And the loaded map matches the master test map definition
    And "Ada" has "Crafting" at level 7 with 2 flames
    And a name sign "A" hangs on the wall north of (100, 109)
    And a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "A"
    And I set sign "A" to show "Crafting"
    And I assign "Ada" to sign "M"
    And I set sign "M" to show "Crafting"

  # ---------------------------------------------------------------------------------------------
  # Away
  # ---------------------------------------------------------------------------------------------

  @us4 @sc-003 @master-save
  Scenario: US4-1 - in a caravan the sign keeps everything and turns grey
    When "Ada" leaves the map in a caravan
    And the game runs for 60 ticks
    Then sign "A" is assigned to "Ada"
    And sign "A" is grey
    And sign "A" shows the name "Ada"
    And sign "A" shows the icon of "Crafting"
    And sign "A" shows level "7"
    And sign "A" shows 2 flames
    And the inspect text of sign "A" says "Assigned to Ada (away)"
    And sign "M" is assigned to "Ada"
    And sign "M" is grey

  @us4 @sc-003 @master-save @slow @timeout:600
  Scenario: US4-2 - at another of the player's bases the sign is grey
    Given a second colony map exists
    When "Ada" moves to the second colony map
    And the game runs for 60 ticks
    Then sign "A" is assigned to "Ada"
    And sign "A" is grey
    And sign "M" is grey

  @us4 @sc-003 @master-save
  Scenario: US4-3 - coming home returns the sign to normal by itself
    Given "Ada" leaves the map in a caravan
    And the game runs for 60 ticks
    Then sign "A" is grey
    When "Ada" comes home from the caravan
    And the game runs for 60 ticks
    Then sign "A" is in full colour
    And sign "M" is in full colour
    And sign "A" shows level "7"

  @us4 @sc-003 @master-save @slow @timeout:600
  Scenario: US4-3 - coming back from another base returns the sign to normal
    Given a second colony map exists
    And "Ada" moves to the second colony map
    And the game runs for 60 ticks
    When "Ada" comes back to the first map
    And the game runs for 60 ticks
    Then sign "A" is in full colour

  @us4 @master-save
  Scenario: US4-4 - clicking a grey sign shows a note, selects the sign and leaves the camera
    Given "Ada" leaves the map in a caravan
    And the game runs for 60 ticks
    And I move the camera to (100, 109)
    And I set the camera size to 11
    When I click sign "A"
    Then only sign "A" is selected
    And the away note for "Ada" is shown, pointing nowhere
    And the camera has not moved or zoomed
    When I click sign "M"
    Then only sign "M" is selected
    And the camera has not moved or zoomed

  @us4 @master-save
  Scenario: US4-1 - a colonist who is already away can be assigned, and the sign is grey at once
    Given "Bram" leaves the map in a caravan
    Then the assign list of sign "A" offers "Bram"
    When I assign "Bram" to sign "A"
    Then sign "A" shows the name "Bram"
    And sign "A" is grey

  @us4 @edge @sc-003 @master-save
  Scenario: Edge - away on a quest the colonist will come back from: grey, not blank
    When "Ada" leaves on a quest that brings them back
    And the game runs for 600 ticks
    Then sign "A" is assigned to "Ada"
    And sign "A" is grey

  @us4 @edge @master-save
  Scenario: Edge - inside a cryptosleep casket on the map the sign is not grey and a click selects the casket
    When "Ada" is put into a cryptosleep casket at (90, 100)
    And the game runs for 60 ticks
    Then sign "A" is in full colour
    When I click sign "A"
    Then only the casket holding "Ada" is selected

  @us4 @edge @master-save
  Scenario: SC-003 - the check runs on game ticks, not only on the refresh while paused
    When "Ada" dies and the game runs for 60 ticks in the same frame
    Then sign "A" is blank

  # A gravship carries buildings from one map to another; they must not be unassigned on the way
  # (research R3). No DLC needed: the step moves the signs through the same calls.
  @us4 @edge @master-save @slow @timeout:600
  Scenario: Edge - signs carried to another map keep their colonist and skill
    Given a second colony map exists
    When signs "A, M" are carried to the second colony map as a gravship carries them
    And the game runs for 60 ticks
    Then sign "A" is assigned to "Ada"
    And sign "A" shows the icon of "Crafting"
    And sign "A" is grey
    And sign "M" is assigned to "Ada"
    And sign "M" shows the icon of "Crafting"
    And sign "M" is grey
    When "Ada" moves to the second colony map
    And the game runs for 60 ticks
    Then sign "A" is in full colour
    And sign "M" is in full colour
    And no errors were logged

  # ---------------------------------------------------------------------------------------------
  # Gone
  # ---------------------------------------------------------------------------------------------

  @us4 @sc-003 @master-save
  Scenario: US4-5 - death blanks every sign of that colonist
    When "Ada" dies
    And the game runs for 60 ticks
    Then sign "A" is blank
    And sign "A" shows no name
    And sign "A" shows no skill
    And sign "M" is blank

  @us4 @sc-003 @master-save
  Scenario: US4-6 - a banished colonist's sign goes blank
    When "Ada" is banished
    And the game runs for 60 ticks
    Then sign "A" is blank
    And sign "M" is blank

  @us4 @sc-003 @master-save
  Scenario: US4-6 - a colonist left behind for good: the sign goes blank
    When "Ada" is left behind for good
    And the game runs for 60 ticks
    Then sign "A" is blank

  @us4 @sc-003 @master-save
  Scenario: US4-7 - a kidnapped colonist's sign goes blank
    When "Ada" is kidnapped
    And the game runs for 60 ticks
    Then sign "A" is blank
    And sign "M" is blank

  @us4 @sc-003 @master-save
  Scenario: US4-8 - a colonist who becomes a prisoner: the sign goes blank
    When "Ada" is taken prisoner by the colony
    And the game runs for 60 ticks
    Then sign "A" is blank
    And sign "M" is blank

  @us4 @edge @sc-003 @master-save
  Scenario: Edge - a colonist who dies while away: the grey sign goes blank
    Given "Ada" leaves the map in a caravan
    And the game runs for 60 ticks
    Then sign "A" is grey
    When "Ada" dies
    And the game runs for 60 ticks
    Then sign "A" is blank

  @us4 @edge @sc-003 @master-save
  Scenario: Edge - a colonist lost while away: the grey sign goes blank
    Given "Ada" leaves the map in a caravan
    And the game runs for 60 ticks
    When "Ada" is kidnapped
    And the game runs for 60 ticks
    Then sign "A" is blank

  @us4 @edge @master-save
  Scenario: Edge - a resurrected colonist's old sign stays blank until reassigned
    Given "Ada" dies
    And the game runs for 60 ticks
    Then sign "A" is blank
    When "Ada" is resurrected
    And the game runs for 120 ticks
    Then sign "A" is blank
    When I assign "Ada" to sign "A"
    Then sign "A" shows the name "Ada"

  @us4 @edge @master-save
  Scenario: Edge - a lost colonist who returns does not fill the sign again
    Given "Ada" is kidnapped
    And the game runs for 60 ticks
    When "Ada" is returned to the colony
    And the game runs for 120 ticks
    Then sign "A" is blank

  @us4 @master-save
  Scenario: US4-9 - a sign that went blank keeps its skill for the next colonist
    Given "Bram" has "Crafting" at level 3 with 1 flames
    And "Ada" dies
    And the game runs for 60 ticks
    When I assign "Bram" to sign "A"
    Then sign "A" shows the name "Bram"
    And sign "A" shows the icon of "Crafting"
    And sign "A" shows level "3"
    And sign "A" shows 1 flames

  # ---------------------------------------------------------------------------------------------
  # Changes of standing that keep or end an assignment
  # ---------------------------------------------------------------------------------------------

  @us4 @edge @ideology @requires:Ideology @master-save
  Scenario: Edge - a colonist enslaved by the colony, then freed, stays assigned
    When "Ada" is enslaved by the colony
    And the game runs for 60 ticks
    Then sign "A" is assigned to "Ada"
    And sign "A" is in full colour
    When "Ada" is freed from slavery
    And the game runs for 60 ticks
    Then sign "A" is assigned to "Ada"
    And sign "A" is in full colour

  @us4 @edge @master-save
  Scenario: Edge - a temporary colonist can be assigned, and the sign goes blank when they leave
    Given a temporary colonist "Tam" joins on a quest at (90, 90)
    Then the assign list of sign "A" offers "Tam"
    When I assign "Tam" to sign "A"
    Then sign "A" shows the name "Tam"
    When the temporary colonist "Tam" leaves
    And the game runs for 60 ticks
    Then sign "A" is blank

  # ---------------------------------------------------------------------------------------------
  # Saving and loading
  # ---------------------------------------------------------------------------------------------

  @us4 @fr-022 @sc-007 @master-save
  Scenario: US4-10 - assigned, grey and blank signs are all as they were after saving and loading
    Given a name sign "B" hangs on the wall north of (104, 109)
    And I assign "Bram" to sign "B"
    And a name sign "C" hangs on the wall north of (108, 109)
    And a name sign "D" hangs on the wall east of (124, 90)
    And I set sign "D" to show "Cooking"
    And I assign "Cleo" to sign "M"
    And "Cleo" leaves the map in a caravan
    And the game runs for 60 ticks
    And I note what every sign holds
    When I save and reload the game
    And the game runs for 60 ticks
    Then every sign holds what was noted
    And sign "A" is in full colour
    And sign "A" shows the icon of "Crafting"
    And sign "M" is grey
    And sign "B" shows no skill
    And sign "C" is blank
    And sign "D" is blank
    And the master test save "nameplates-base" was not changed
    When I assign "Ada" to sign "D"
    Then sign "D" shows the icon of "Cooking"

  @us4 @edge @master-save
  Scenario: Edge - the mod that added the chosen skill is removed: the sign becomes name-only, without errors
    When I save and reload the game with the saved skill of sign "A" changed to "CNP_SkillThatIsGone"
    And the game runs for 60 ticks
    Then sign "A" is assigned to "Ada"
    And sign "A" shows the name "Ada"
    And sign "A" shows no skill
    And no errors were logged

  @us4 @edge @master-save
  Scenario: Edge - a save whose sign points at a colonist who no longer exists loads as blank, without errors
    When I save and reload the game with the saved colonist of sign "A" changed to a missing pawn
    And the game runs for 60 ticks
    Then sign "A" is blank
    And no errors were logged
