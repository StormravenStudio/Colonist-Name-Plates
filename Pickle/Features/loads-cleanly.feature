Feature: Colonist Name Plates loads cleanly
  The first check after any change: the mod loads on RimWorld 1.7 after Harmony, its two signs,
  textures and text exist, and the game logged no errors, and no warnings involving Colonist Name
  Plates, on the way up (spec FR-025, SC-007).

  Log rule (as in the studio's other mods): every error fails. A warning fails when its message
  or stack trace involves Colonist Name Plates (its namespace, including the test steps', its
  package ID, its folder or files, or any of its defs). Other warnings are listed in the report
  with a count, and ignored.

  These scenarios need no save: they run at the main menu. Every phase runs this file.
  A scenario can't change which DLCs are on, so both halves of FR-025 come from running this file
  twice (tasks T012): with all DLCs, and with a base-game-only mod list (run-tests.ps1
  -SaveDataFolder).

  @smoke @no-fixture
  Scenario: FR-025 - the mod loads after Harmony
    Then mod "daraynlb.colonistnameplates" is loaded
    And mod "daraynlb.colonistnameplates" loads after "brrainz.harmony"

  @smoke @no-fixture
  Scenario: FR-001 - both signs exist as defs
    Then def "CNP_NameSign" exists
    And def "CNP_NameMarking" exists

  @smoke @no-fixture
  Scenario: the sign textures exist
    Then the texture "ColonistNamePlates/NameSign_north" exists
    And the texture "ColonistNamePlates/NameSign_south" exists
    And the texture "ColonistNamePlates/NameSign_east" exists
    And the texture "ColonistNamePlates/NameSign_west" exists
    And the texture "ColonistNamePlates/NameMarking" exists

  @smoke @no-fixture
  Scenario: FR-015 - the twelve skill icons exist
    Then the texture "ColonistNamePlates/Skills/Shooting" exists
    And the texture "ColonistNamePlates/Skills/Melee" exists
    And the texture "ColonistNamePlates/Skills/Construction" exists
    And the texture "ColonistNamePlates/Skills/Mining" exists
    And the texture "ColonistNamePlates/Skills/Cooking" exists
    And the texture "ColonistNamePlates/Skills/Plants" exists
    And the texture "ColonistNamePlates/Skills/Animals" exists
    And the texture "ColonistNamePlates/Skills/Crafting" exists
    And the texture "ColonistNamePlates/Skills/Artistic" exists
    And the texture "ColonistNamePlates/Skills/Medicine" exists
    And the texture "ColonistNamePlates/Skills/Social" exists
    And the texture "ColonistNamePlates/Skills/Intellectual" exists

  @smoke @no-fixture
  Scenario: FR-024 - every piece of text the player sees has a translation key
    Then the text key "CNP_Assign" exists
    And the text key "CNP_AssignDesc" exists
    And the text key "CNP_Unassign" exists
    And the text key "CNP_UnassignDesc" exists
    And the text key "CNP_Skill" exists
    And the text key "CNP_SkillDesc" exists
    And the text key "CNP_NoSkill" exists
    And the text key "CNP_Delete" exists
    And the text key "CNP_DeleteDesc" exists
    And the text key "CNP_Away" exists
    And the text key "CNP_TipName" exists
    And the text key "CNP_TipNameSkill" exists
    And the text key "CNP_InspectBlank" exists
    And the text key "CNP_InspectAssigned" exists
    And the text key "CNP_InspectAway" exists
    And the text key "CNP_TileTaken" exists

  @smoke @no-fixture
  Scenario: SC-007 - the game starts without errors, and without warnings involving Colonist Name Plates
    Then no errors were logged while the game started
    And no warnings involving Colonist Name Plates were logged while the game started
