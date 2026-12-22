Feature: Colonist Name Plates - name readability
  Task T011b (research R8): screenshots of names alone on wall signs at camera size 11 (close) and
  24 (the size a new game starts at), to be read by eye. Needs no skill steps. See wall-sign.feature
  for the test map.

  Background:
    Given the master test save "nameplates-base" is up to date
    And the save "nameplates-base" is loaded
    And the loaded map matches the master test map definition

  @looks @readability @master-save
  Scenario: Look - names on wall signs at both zooms
    Given the colonist "Cleo" is renamed with the nickname "Sparks"
    And a name sign "A" hangs on the wall north of (96, 109)
    And a name sign "B" hangs on the wall north of (100, 109)
    And a name sign "C" hangs on the wall north of (104, 109)
    And I assign "Ada" to sign "A"
    And I assign "Bram" to sign "B"
    And I assign "Cleo" to sign "C"
    And I move the camera to (100, 109)
    And I set the camera size to 11
    And the game runs for 5 ticks
    Then I take a screenshot "readability-11"
    When I set the camera size to 24
    And the game runs for 5 ticks
    Then I take a screenshot "readability-24"
