# Name plates: ready for you to try (22 December 2026)

## What we're building

Two things you can assign a colonist to: a **wooden sign on a wall** and a **marking on the floor**.
Each shows the colonist's name and, if you like, one skill with its level and passion flames. Click it
and that colonist is selected, without the camera moving.

## What we tested today

- Building, assigning, clicking and choosing a skill, for both the sign and the marking.
- Colonists who are away (grey plate), and those who die, leave, are kidnapped or become prisoners
  (blank plate).
- Signs on walls running both ways, two signs on the same piece of wall, several signs in a row, and
  markings on light, dark and patterned floors.
- All 204 automatic tests passed. Three failed once while the game was drawing a blank screen and
  passed when run again.
- We looked at pictures from the game of every way a plate can look.

## Issues we found (and fixed)

- A wrong patch of wood showed behind the writing on the new wall signs.
- Plates close above or below each other could write over one another. The writing now moves apart.

## Decisions you made today

- The wall sign sits on the wall itself. On up-down walls it sticks out sideways under an arm; on
  left-right walls it is a plain wide board.
- You approved the art: both wall signs, the floor marking, the 12 skill icons and the writing size.
- A long name on a wall sign is cut to 4 letters and "...". Hover over the sign for the full name.

## Where this leaves name plates

The test version is ready. Two things to expect:

- At the zoom a new game starts with, signs on wall tiles right next to each other are cramped: names
  shrink to one letter and the skill stacks on several lines. Leave a tile between signs, or zoom in.
- At that zoom a long name can still be a little wider than its board or marking.
