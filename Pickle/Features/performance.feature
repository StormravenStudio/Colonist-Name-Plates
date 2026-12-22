Feature: Colonist Name Plates - performance
  Spec 001, SC-006 (tasks T043, Phase 8). Kept apart from several-signs.feature so that Phase 7 can
  run its own file before these steps exist. See wall-sign.feature for the test map.

  Background:
    Given the master test save "nameplates-base" is up to date
    And the save "nameplates-base" is loaded
    And the loaded map matches the master test map definition

  # SC-006. The spec says "no noticeable slowdown"; the 10 percent limit is the QA Analyst's
  # proposal, not a number from the spec. The baseline has the same walls and colonists, no signs.
  @us5 @sc-006 @perf @slow @timeout:900 @master-save
  Scenario: SC-006 - 100 signs in view cost no noticeable frame time
    Given the walls for 50 name signs stand around (100, 90)
    And I move the camera to (100, 90)
    And I set the camera size to 30
    And I measure the average frame time over 600 frames at normal speed as the baseline
    When 50 name signs and 50 name markings are built there, each assigned and showing a skill
    Then all 100 signs are in view
    And the average frame time over 600 frames at normal speed is at most 10 percent above the baseline
    And no errors were logged
