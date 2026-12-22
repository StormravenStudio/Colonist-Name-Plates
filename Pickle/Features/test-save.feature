Feature: Colonist Name Plates - the test harness
  Spec 001 (specs/001-name-plates/). No acceptance scenario is covered here. These scenarios check
  the shared steps and the master test save that every other feature file relies on, using nothing
  that needs a sign. The test map is described at the top of wall-sign.feature.

  The Background is the check that the master save builds when needed, loads cleanly and matches
  the map definition.

  Background:
    Given the master test save "nameplates-base" is up to date
    And the save "nameplates-base" is loaded
    And the loaded map matches the master test map definition

  @harness @master-save @slow @timeout:600
  Scenario: Harness - the master save loads, the game runs and the camera size can be set
    When the game runs for 600 ticks
    And I set the camera size to 11
    And I set the camera size to 24
    Then no errors were logged
    And the master test save "nameplates-base" was not changed

  @harness @master-save @slow @timeout:600
  Scenario: Harness - the game saves and reloads cleanly and the master save is left alone
    When the game runs for 60 ticks
    And I save and reload the game
    And the game runs for 60 ticks
    And I set the camera size to 11
    Then no errors were logged
    And the master test save "nameplates-base" was not changed
