Feature: Colonist Name Plates - one skill
  Spec 001, User Story 2: a sign shows one chosen skill's icon, level and passion. Checked on wall
  signs; the same on a floor marking is in floor-marking.feature (US3-4). See wall-sign.feature for
  the test map and how signs and clicks are described.

  Skills are named by defName (the medical skill is "Medicine"). "0, 1 or 2 flames" is no, minor or
  major passion.

  Background:
    Given the master test save "nameplates-base" is up to date
    And the save "nameplates-base" is loaded
    And the loaded map matches the master test map definition
    And a name sign "A" hangs on the wall north of (100, 109)

  @us2 @master-save
  Scenario: US2-1 - a newly assigned sign shows only the name
    Given "Ada" has "Crafting" at level 7 with 2 flames
    When I assign "Ada" to sign "A"
    Then sign "A" shows the name "Ada"
    And sign "A" shows no skill

  @us2 @master-save
  Scenario: US2-2 - choosing Crafting shows the anvil, the level and two flames
    Given "Ada" has "Crafting" at level 7 with 2 flames
    And I assign "Ada" to sign "A"
    When I open the skill list of sign "A"
    And I choose the skill "Crafting" from the open list
    Then sign "A" shows the name "Ada"
    And sign "A" shows the icon of "Crafting"
    And sign "A" shows level "7"
    And sign "A" shows 2 flames

  @us2 @master-save
  Scenario: US2-2 - one flame and no flame follow the colonist's passion
    Given "Ada" has "Crafting" at level 4 with 1 flames
    And "Bram" has "Crafting" at level 0 with 0 flames
    When I assign "Ada" to sign "A"
    And I set sign "A" to show "Crafting"
    Then sign "A" shows level "4"
    And sign "A" shows 1 flames
    When I assign "Bram" to sign "A"
    Then sign "A" shows level "0"
    And sign "A" shows 0 flames

  @us2 @master-save
  Scenario: US2-3 - each of the twelve base game skills shows its own icon
    Given I assign "Ada" to sign "A"
    When I open the skill list of sign "A"
    Then the open list offers the skill "Shooting"
    And the open list offers the skill "Melee"
    And the open list offers the skill "Construction"
    And the open list offers the skill "Mining"
    And the open list offers the skill "Cooking"
    And the open list offers the skill "Plants"
    And the open list offers the skill "Animals"
    And the open list offers the skill "Crafting"
    And the open list offers the skill "Artistic"
    And the open list offers the skill "Medicine"
    And the open list offers the skill "Social"
    And the open list offers the skill "Intellectual"
    And I close all dialogs
    When I set sign "A" to show "Shooting"
    Then sign "A" shows the icon of "Shooting"
    When I set sign "A" to show "Melee"
    Then sign "A" shows the icon of "Melee"
    When I set sign "A" to show "Construction"
    Then sign "A" shows the icon of "Construction"
    When I set sign "A" to show "Mining"
    Then sign "A" shows the icon of "Mining"
    When I set sign "A" to show "Cooking"
    Then sign "A" shows the icon of "Cooking"
    When I set sign "A" to show "Plants"
    Then sign "A" shows the icon of "Plants"
    When I set sign "A" to show "Animals"
    Then sign "A" shows the icon of "Animals"
    When I set sign "A" to show "Crafting"
    Then sign "A" shows the icon of "Crafting"
    When I set sign "A" to show "Artistic"
    Then sign "A" shows the icon of "Artistic"
    When I set sign "A" to show "Medicine"
    Then sign "A" shows the icon of "Medicine"
    When I set sign "A" to show "Social"
    Then sign "A" shows the icon of "Social"
    When I set sign "A" to show "Intellectual"
    Then sign "A" shows the icon of "Intellectual"

  @us2 @sc-003 @master-save
  Scenario: US2-4 - a level gained shows by itself
    Given "Ada" has "Crafting" at level 7 with 1 flames
    And I assign "Ada" to sign "A"
    And I set sign "A" to show "Crafting"
    When "Ada" learns enough to reach level 8 in "Crafting"
    And the game runs for 60 ticks
    Then sign "A" shows level "8"

  @us2 @fr-014 @master-save
  Scenario: FR-014 - a change of passion shows by itself
    Given "Ada" has "Crafting" at level 7 with 0 flames
    And I assign "Ada" to sign "A"
    And I set sign "A" to show "Crafting"
    When "Ada" has "Crafting" at level 7 with 2 flames
    And the game runs for 60 ticks
    Then sign "A" shows 2 flames

  @us2 @master-save
  Scenario: US2-5 - changing from Crafting to Cooking shows the chef's hat, level and passion
    Given "Ada" has "Crafting" at level 7 with 2 flames
    And "Ada" has "Cooking" at level 3 with 1 flames
    And I assign "Ada" to sign "A"
    And I set sign "A" to show "Crafting"
    When I open the skill list of sign "A"
    And I choose the skill "Cooking" from the open list
    Then sign "A" shows the icon of "Cooking"
    And sign "A" shows level "3"
    And sign "A" shows 1 flames

  @us2 @master-save
  Scenario: US2-6 - "No skill" leaves only the name, and a click still selects the colonist
    Given I assign "Ada" to sign "A"
    And I set sign "A" to show "Crafting"
    When I open the skill list of sign "A"
    And I choose "No skill" from the open list
    Then sign "A" shows the name "Ada"
    And sign "A" shows no skill
    Given I move the camera to (100, 109)
    When I click sign "A"
    Then only the colonist "Ada" is selected
    And the camera has not moved or zoomed

  @us2 @master-save
  Scenario: US2-7 - the tooltip has the full name and the skill's name in words
    Given I assign "Ada" to sign "A"
    When I set sign "A" to show "Crafting"
    Then the tooltip of sign "A" shows the full name of "Ada" and the skill "Crafting"

  @us2 @master-save
  Scenario: US2-8 - the tooltip of a name-only sign mentions no skill
    Given I assign "Ada" to sign "A"
    Then the tooltip of sign "A" shows the full name of "Ada" and nothing else

  @us2 @master-save
  Scenario: US2-9 - a skill the colonist can't do shows a dash and no flames
    Given "Ada" is incapable of the skill "Cooking"
    And I assign "Ada" to sign "A"
    When I set sign "A" to show "Cooking"
    Then sign "A" shows the icon of "Cooking"
    And sign "A" shows level "-"
    And sign "A" shows 0 flames

  @us2 @edge @biotech @requires:Biotech @master-save
  Scenario: Edge - a child can be assigned, and a skill they can't do shows a dash
    Given a child colonist "Kit" stands at (90, 90)
    And "Kit" is incapable of the skill "Cooking"
    Then the assign list of sign "A" offers "Kit"
    When I assign "Kit" to sign "A"
    And I set sign "A" to show "Cooking"
    Then sign "A" shows the name "Kit"
    And sign "A" shows level "-"
    And sign "A" shows 0 flames

  @us2 @edge @biotech @requires:Biotech @master-save
  Scenario: Edge - a baby of the colony can be assigned
    Given a baby colonist "Pip" lies at (90, 90)
    Then the assign list of sign "A" offers "Pip"
    When I assign "Pip" to sign "A"
    Then sign "A" shows the name "Pip"
    And no errors were logged

  @us2 @master-save
  Scenario: US2-10 - a skill added by another mod can be chosen and shows a short name instead of an icon
    Given a test skill from another mod labelled "alchemy" exists
    And "Ada" has the test skill at level 5 with 1 flames
    And I assign "Ada" to sign "A"
    When I open the skill list of sign "A"
    And I choose the test skill from the open list
    Then sign "A" shows the short name "alch" in place of an icon, ignoring case
    And sign "A" shows level "5"
    And sign "A" shows 1 flames
    And the tooltip of sign "A" shows the full name of "Ada" and the test skill
    And no errors were logged

  @us2 @edge @master-save
  Scenario: US2-2 - choosing a skill on a blank sign keeps it for the colonist assigned next
    Given "Ada" has "Crafting" at level 7 with 2 flames
    And I set sign "A" to show "Crafting"
    Then sign "A" is blank
    When I assign "Ada" to sign "A"
    Then sign "A" shows the icon of "Crafting"
    And sign "A" shows level "7"
