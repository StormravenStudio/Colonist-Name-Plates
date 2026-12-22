Feature: Colonist Name Plates - the floor marking
  Spec 001, User Story 3: a two-by-one marking that pawns walk over, that goes when something is
  built over it, and that one button deletes. Away states on a marking are in
  away-and-gone.feature. See wall-sign.feature for the test map and how signs and clicks are
  described.

  "The colonist builds the order" means a real frame, with its materials, finished by a real
  colonist's work, not a spawned building. The stonecutter's table is three tiles wide, so centred
  on (102, 100) it covers only the east tile of a marking at (100, 100).

  Background:
    Given the master test save "nameplates-base" is up to date
    And the save "nameplates-base" is loaded
    And the loaded map matches the master test map definition

  # ---------------------------------------------------------------------------------------------
  # Building it
  # ---------------------------------------------------------------------------------------------

  @us3 @master-save
  Scenario: US3-1 - the name marking is in the Furniture tab, costs 2 wood and needs no research
    Then the build menu tab "Furniture" offers "CNP_NameMarking"
    And def "CNP_NameMarking" costs exactly 2 "WoodLog"
    And def "CNP_NameMarking" needs no research

  @us3 @master-save @slow @timeout:600
  Scenario: US3-2 - a marking built on bare ground covers two tiles wide and one high
    Given I note the wood on the map
    Then a name marking can be placed at (100, 100)
    When I order a name marking at (100, 100)
    And the colonist "Ada" builds the order at (100, 100)
    Then the cell (100, 100) holds a "CNP_NameMarking"
    And the cell (101, 100) holds a "CNP_NameMarking"
    And the cell (99, 100) holds no "CNP_NameMarking"
    And the cell (102, 100) holds no "CNP_NameMarking"
    And the cell (100, 101) holds no "CNP_NameMarking"
    And exactly 2 wood has been used up
    And def "CNP_NameMarking" field "rotatable" is "false"

  @us3 @master-save
  Scenario: US3-2 - a marking can be placed on a built floor and leaves it as it was
    Given the floor from (100, 100) to (101, 100) is "WoodPlankFloor"
    Then a name marking can be placed at (100, 100)
    Given a name marking "M" lies at (100, 100)
    Then the floor at (100, 100) is "WoodPlankFloor"
    And the floor at (101, 100) is "WoodPlankFloor"

  @us3 @edge @master-save
  Scenario Outline: Edge - a marking can't go on a tile taken by a building
    Given a finished "<building>" is put at (101, 100)
    Then a name marking cannot be placed at (100, 100), and a reason is given

    Examples:
      | building |
      | Wall     |
      | Stool    |
      | TableStonecutter |

  @us3 @edge @master-save
  Scenario: Edge - a marking can't go on a tile where a building is already ordered
    Given I order a "TableStonecutter" at (102, 100)
    Then a name marking cannot be placed at (100, 100), and a reason is given

  @us3 @edge @master-save
  Scenario: Edge - a marking can't go where flooring can't be laid, such as deep water
    Given the floor from (100, 100) to (101, 100) is "WaterDeep"
    Then a name marking cannot be placed at (100, 100), and a reason is given

  # Regression (code review): a gravship that lands turned also turns what it carries, rotatable or
  # not. The marking goes back to two wide and one high (research R8, turned marking).
  @us3 @edge @master-save
  Scenario: Edge - a marking set down turned is laid two wide again
    When a name marking "M" is set down turned east at (100, 100)
    Then the cell (100, 100) holds a "CNP_NameMarking"
    And the cell (101, 100) holds a "CNP_NameMarking"
    And the cell (100, 99) holds no "CNP_NameMarking"

  # Regression (code review): laying a turned marking two wide must not take another's tiles, which
  # would remove it. "M" takes (100..101, 100), so "N" goes to its other turned tile, (101..102, 99).
  @us3 @edge @master-save
  Scenario: Edge - two markings set down turned side by side both survive
    When a name marking "M" is set down turned east at (100, 100)
    And I assign "Ada" to sign "M"
    And a name marking "N" is set down turned east at (101, 100)
    Then the cell (100, 100) holds a "CNP_NameMarking"
    And the cell (101, 100) holds a "CNP_NameMarking"
    And the cell (101, 99) holds a "CNP_NameMarking"
    And the cell (102, 99) holds a "CNP_NameMarking"
    And sign "M" is assigned to "Ada"

  # ---------------------------------------------------------------------------------------------
  # Walking over it
  # ---------------------------------------------------------------------------------------------

  @us3 @master-save
  Scenario: US3-3 - a marking does not block or slow a pawn crossing it
    Given I note the walking cost from (100, 100) to (101, 100)
    And a name marking "M" lies at (100, 100)
    Then the walking cost from (100, 100) to (101, 100) is unchanged
    And the cell (100, 100) is standable with no added walking cost
    And the colonist "Ada" can walk from (97, 100) to (104, 100) straight across sign "M"

  @us3 @master-save
  Scenario: US3-3 - on a built floor the speed is that of the floor
    Given the floor from (100, 100) to (101, 100) is "WoodPlankFloor"
    And I note the walking cost from (100, 100) to (101, 100)
    When a name marking "M" lies at (100, 100)
    Then the walking cost from (100, 100) to (101, 100) is unchanged

  # ---------------------------------------------------------------------------------------------
  # It behaves like a wall sign (US3-4: Stories 1 and 2 again, on a marking)
  # ---------------------------------------------------------------------------------------------

  @us3 @master-save
  Scenario: US3-4 - a blank marking selects itself and offers assigning
    Given a name marking "M" lies at (100, 100)
    And I move the camera to (100, 100)
    And I set the camera size to 11
    When I click sign "M"
    Then only sign "M" is selected
    And sign "M" offers the button "Assign colonist"
    And sign "M" shows no name
    And the camera has not moved or zoomed

  @us3 @master-save
  Scenario: US3-4 - assign, click, click again, change and unassign on a marking
    Given a name marking "M" lies at (100, 100)
    And I move the camera to (100, 100)
    And I set the camera size to 11
    When I assign "Ada" to sign "M"
    Then sign "M" shows the name "Ada"
    And sign "M" shows no skill
    When I click sign "M"
    Then only the colonist "Ada" is selected
    And the camera has not moved or zoomed
    When I click sign "M"
    Then only sign "M" is selected
    When I assign "Bram" to sign "M"
    Then sign "M" shows the name "Bram"
    When I press the button "Unassign" on sign "M"
    Then sign "M" is blank

  @us3 @master-save
  Scenario: US3-4 - both tiles of a marking are clickable
    Given a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    When I click the cell (101, 100)
    Then only the colonist "Ada" is selected

  @us3 @edge @master-save
  Scenario: US3-4 - double-click and add-to-selection on a marking
    Given a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    When I double-click sign "M"
    Then only the colonist "Ada" is selected
    Given I select the colonists "Bram" and "Cleo"
    When I click sign "M" holding add-to-selection
    Then the selection is exactly "Ada, Bram, Cleo"

  @us3 @master-save
  Scenario: US3-4 - skill, level, flames, live update and tooltip on a marking
    Given "Ada" has "Crafting" at level 7 with 2 flames
    And a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    Then the tooltip of sign "M" shows the full name of "Ada" and nothing else
    When I open the skill list of sign "M"
    And I choose the skill "Crafting" from the open list
    Then sign "M" shows the icon of "Crafting"
    And sign "M" shows level "7"
    And sign "M" shows 2 flames
    And the tooltip of sign "M" shows the full name of "Ada" and the skill "Crafting"
    When "Ada" learns enough to reach level 8 in "Crafting"
    And the game runs for 60 ticks
    Then sign "M" shows level "8"

  @us3 @master-save
  Scenario: US3-4 - a skill the colonist can't do shows a dash on a marking
    Given "Ada" is incapable of the skill "Cooking"
    And a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    When I set sign "M" to show "Cooking"
    Then sign "M" shows level "-"
    And sign "M" shows 0 flames

  @us3 @edge @master-save
  Scenario: Edge - clicking a pawn standing on a marking is left to the game
    Given a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    And the colonist "Bram" stands at (100, 100)
    When I click the cell (100, 100)
    Then the click was left to the game
    And nothing is selected

  @us3 @edge @master-save
  Scenario: Edge - clicking an item lying on a marking is left to the game
    Given a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    And a stack of "Steel" lies at (100, 100)
    When I click the cell (100, 100)
    Then the click was left to the game
    And nothing is selected

  # The writing is painted over pawns, so it fades to let one be seen (research R7).
  @us3 @edge @master-save
  Scenario: Edge - the writing fades while a pawn stands on the marking, and comes back after
    Given a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    And I move the camera to (100, 100)
    And I set the camera size to 11
    Then sign "M" is painted at full strength
    When the colonist "Bram" stands at (101, 100)
    Then sign "M" is painted faded
    When the colonist "Bram" stands at (105, 100)
    Then sign "M" is painted at full strength

  # ---------------------------------------------------------------------------------------------
  # Its outline while placing
  # ---------------------------------------------------------------------------------------------

  # That the outline really shows above the ghost is look check "placing-over-marking" and manual.
  @us3 @master-save
  Scenario: US3-5 - while something is being placed, each marking's outline is drawn on top
    Given a name marking "M" lies at (100, 100)
    And a name marking "N" lies at (102, 100)
    And I move the camera to (100, 100)
    And I set the camera size to 11
    Then the outline of sign "M" is not drawn on top
    When I hold a "TableStonecutter" ready to place over (101, 100)
    Then the outline of sign "M" is drawn on top
    And the outline of sign "N" is drawn on top

  # ---------------------------------------------------------------------------------------------
  # Ordering and cancelling keep it
  # ---------------------------------------------------------------------------------------------

  @us3 @master-save
  Scenario: US3-5 - a building can be ordered over a marking
    Given a name marking "M" lies at (100, 100)
    Then a "TableStonecutter" can be ordered at (102, 100)
    And a "Wall" can be ordered at (100, 100)
    And a "Stool" can be ordered at (101, 100)
    And "WoodPlankFloor" flooring can be ordered at (100, 100)

  @us3 @master-save
  Scenario: US3-6 - an ordered but unfinished workbench leaves the marking there and working
    Given a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    When I order a "TableStonecutter" at (102, 100)
    And the game runs for 60 ticks
    Then the cell (100, 100) holds a "CNP_NameMarking"
    When the order at (102, 100) becomes a part-built frame
    And the game runs for 60 ticks
    Then the cell (100, 100) holds a "CNP_NameMarking"
    And sign "M" shows the name "Ada"
    When I click sign "M"
    Then only the colonist "Ada" is selected

  @us3 @master-save
  Scenario: US3-7 - cancelling the order keeps the marking, its colonist and its skill
    Given a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    And I set sign "M" to show "Crafting"
    And I order a "TableStonecutter" at (102, 100)
    When I cancel the order at (102, 100)
    And the game runs for 60 ticks
    Then the cell (100, 100) holds a "CNP_NameMarking"
    And sign "M" is assigned to "Ada"
    And sign "M" shows the icon of "Crafting"

  # ---------------------------------------------------------------------------------------------
  # Finishing something removes it
  # ---------------------------------------------------------------------------------------------

  @us3 @sc-005 @master-save @slow @timeout:600
  Scenario: US3-8 - a colonist finishing a workbench over one tile removes the whole marking
    Given a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    And I order a "TableStonecutter" at (102, 100)
    And I note the wood on the map
    And I note the messages shown
    When the colonist "Bram" builds the order at (102, 100)
    Then the cell (100, 100) holds no "CNP_NameMarking"
    And the cell (101, 100) holds no "CNP_NameMarking"
    And the cell (102, 100) holds a "TableStonecutter"
    And no new message or letter has appeared
    And the wood used up is only what the "TableStonecutter" costs
    And no errors were logged

  @us3 @master-save @slow @timeout:600
  Scenario: US3-8 - a colonist finishing a wall over a marking removes it
    Given a name marking "M" lies at (100, 100)
    And I order a "Wall" at (100, 100)
    When the colonist "Ada" builds the order at (100, 100)
    Then the cell (101, 100) holds no "CNP_NameMarking"
    And the cell (100, 100) holds a "Wall"

  @us3 @master-save @slow @timeout:600
  Scenario: US3-8 - a colonist finishing furniture over a marking removes it
    Given a name marking "M" lies at (100, 100)
    And I order a "Stool" at (101, 100)
    When the colonist "Ada" builds the order at (101, 100)
    Then the cell (100, 100) holds no "CNP_NameMarking"
    And the cell (101, 100) holds a "Stool"

  @us3 @master-save @slow @timeout:600
  Scenario: US3-8 - a colonist laying new flooring under one tile removes the marking
    Given a name marking "M" lies at (100, 100)
    And I order "WoodPlankFloor" flooring at (101, 100)
    When the colonist "Ada" builds the order at (101, 100)
    Then the cell (100, 100) holds no "CNP_NameMarking"
    And the floor at (101, 100) is "WoodPlankFloor"

  @us3 @master-save @slow @timeout:600
  Scenario: US3-8 - a different flooring laid over a floored marking removes it
    Given the floor from (100, 100) to (101, 100) is "WoodPlankFloor"
    And a name marking "M" lies at (100, 100)
    And I order "Concrete" flooring at (100, 100)
    When the colonist "Ada" builds the order at (100, 100)
    Then the cell (101, 100) holds no "CNP_NameMarking"

  @us3 @edge @master-save @slow @timeout:600
  Scenario: Edge - a new marking built over an old one replaces it
    Given a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    And I order a name marking at (101, 100)
    Then the cell (100, 100) holds a "CNP_NameMarking"
    When the colonist "Bram" builds the order at (101, 100)
    Then the cell (100, 100) holds no "CNP_NameMarking"
    And the cell (101, 100) holds a "CNP_NameMarking"
    And the cell (102, 100) holds a "CNP_NameMarking"

  # A marking that is still only an order (research R5). The table covers (101..103, 100), so it
  # shares one tile with the marking ordered at (100, 100).
  @us3 @edge @master-save @slow @timeout:600
  Scenario: Edge - a building finished over an ordered marking cancels that order
    Given I order a name marking at (100, 100)
    And I order a "TableStonecutter" at (102, 100)
    Then the cell (100, 100) holds a "Blueprint_CNP_NameMarking"
    When the colonist "Bram" builds the order at (102, 100)
    Then nothing is designated or ordered at (100, 100)
    And the cell (100, 100) holds no "CNP_NameMarking"
    And the cell (102, 100) holds a "TableStonecutter"
    And no errors were logged

  @us3 @edge @master-save @slow @timeout:600
  Scenario: Edge - a building finished over a part-built marking cancels it
    Given I order a name marking at (100, 100)
    And the order at (100, 100) becomes a part-built frame
    And I order a "TableStonecutter" at (102, 100)
    Then the cell (100, 100) holds a "Frame_CNP_NameMarking"
    When the colonist "Bram" builds the order at (102, 100)
    Then nothing is designated or ordered at (100, 100)
    And the cell (100, 100) holds no "CNP_NameMarking"
    And the cell (102, 100) holds a "TableStonecutter"
    And no errors were logged

  # ---------------------------------------------------------------------------------------------
  # Things that don't count, and floors removed or burned
  # ---------------------------------------------------------------------------------------------

  @us3 @edge @master-save
  Scenario: Edge - items, dirt, zones and power conduits don't remove a marking
    Given a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    When a stack of "Steel" lies at (100, 100)
    And dirt lies at (101, 100)
    And a stockpile zone covers (100, 100) to (101, 100)
    And a finished "PowerConduit" is put at (100, 100)
    And the game runs for 60 ticks
    Then the cell (100, 100) holds a "CNP_NameMarking"
    And sign "M" is assigned to "Ada"

  @us3 @edge @master-save
  Scenario: Edge - a wall sign hung above a marking doesn't remove it
    Given a name marking "M" lies at (100, 109)
    When a name sign "A" hangs on the wall north of (100, 109)
    And the game runs for 60 ticks
    Then the cell (100, 109) holds a "CNP_NameMarking"
    And the cell (100, 109) holds a "CNP_NameSign"

  @us3 @edge @master-save
  Scenario: Edge - removing the floor under a marking leaves it
    Given the floor from (100, 100) to (101, 100) is "WoodPlankFloor"
    And a name marking "M" lies at (100, 100)
    When the floor at (100, 100) is removed
    And the game runs for 60 ticks
    Then the cell (100, 100) holds a "CNP_NameMarking"

  # Uncovering a floor that was already there is not laying one (research R5).
  @us3 @edge @master-save
  Scenario: Edge - removing the top of two floors under a marking leaves it
    Given the floor from (100, 100) to (101, 100) is "WoodPlankFloor"
    And the floor from (100, 100) to (101, 100) has "Concrete" lying under it
    And a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    When the floor at (100, 100) is removed
    And the game runs for 60 ticks
    Then the floor at (100, 100) is "Concrete"
    And the cell (100, 100) holds a "CNP_NameMarking"
    And sign "M" is assigned to "Ada"

  @us3 @edge @master-save
  Scenario: Edge - a floor burning under a marking leaves it, and the marking can't be damaged
    Given the floor from (100, 100) to (101, 100) is "WoodPlankFloor"
    And a name marking "M" lies at (100, 100)
    Then sign "M" is not flammable
    And sign "M" cannot be damaged
    When the floor at (100, 100) burns
    And the game runs for 60 ticks
    Then the cell (100, 100) holds a "CNP_NameMarking"

  # ---------------------------------------------------------------------------------------------
  # Deleting, sowing, saving
  # ---------------------------------------------------------------------------------------------

  @us3 @master-save
  Scenario: US3-9 - the delete button removes the marking at once, with no work, and the floor is unchanged
    Given the floor from (100, 100) to (101, 100) is "WoodPlankFloor"
    And a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    And I note the wood on the map
    And I select sign "M"
    Then sign "M" offers the button "Delete marking"
    When I press the button "Delete marking" on sign "M"
    Then the cell (100, 100) holds no "CNP_NameMarking"
    And the cell (101, 100) holds no "CNP_NameMarking"
    And nothing is designated or ordered at (100, 100)
    And the floor at (100, 100) is "WoodPlankFloor"
    And the floor at (101, 100) is "WoodPlankFloor"
    And the wood on the map is unchanged
    And no errors were logged

  @us3 @edge @master-save
  Scenario: Edge - no crops are sown on the tiles a marking covers
    Given a name marking "M" lies at (100, 100)
    And a growing zone covers (98, 100) to (103, 100)
    Then sowing is refused at (100, 100)
    And sowing is refused at (101, 100)
    And sowing is offered at (99, 100)
    And sowing is offered at (102, 100)

  @us3 @fr-022 @master-save
  Scenario: FR-022 - a marking on a built floor is still there, with its colonist and skill, after loading
    Given the floor from (100, 100) to (101, 100) is "WoodPlankFloor"
    And a name marking "M" lies at (100, 100)
    And I assign "Ada" to sign "M"
    And I set sign "M" to show "Crafting"
    When I save and reload the game
    Then the cell (100, 100) holds a "CNP_NameMarking"
    And sign "M" is assigned to "Ada"
    And sign "M" shows the icon of "Crafting"
    And the master test save "nameplates-base" was not changed
