# Colonist Name Plates — Product Requirements Document

**Status:** Approved by the customer on 2026-12-21.

_Draft, written 2026-12-18. Modelled on TattooMagic's docs/PRD.md. Product level only: what the player experiences and why. Technical decisions belong in the specs._

## 1. Summary

Signs you assign to a colonist. Hang a wooden sign on a wall, or paint a marking on the floor, assign a colonist to it, and it shows their name and, if you like, one skill you choose and their passion for it. Click the sign and that colonist is selected, ready for orders, without the camera moving. It's made for big colonies, where finding your best crafter in the colonist bar takes too long. Target version and dependencies are listed in section 4.

## 2. Goals

- Find and select the right colonist for a workstation in one click, however big the colony is.
- See at a glance who "owns" a room or a bench, and how skilled they are.
- Cheap and available from day one, so it's useful in any colony.

## 3. Non-Goals (v1)

- No camera jump on click. Selecting the colonist is all it does.
- No group signs (e.g. "all crafters"). One colonist per sign.
- No gameplay bonuses (mood, work speed) from having a sign.

## 4. Target Platform & Dependencies

| Item | Decision |
|---|---|
| RimWorld version | 1.7 only (studio policy) |
| Hard dependency | Harmony (the 1.7 version) |
| Soft dependency | None planned |
| DLC dependency | None required |

## 5. Core Mechanic

### 5.1 Two versions
- **Wall sign:** looks like the small hanging wooden sign already in the game (bracket arm, small board), mounted on a wall. The tile beneath it stays free, so a workbench can go right under it.
- **Any wall, either direction:** the wall sign can hang on walls running left-right and walls running up-down (as seen on screen). On a wall running left-right, the board faces the player so the name and skill are easy to read. _(Added 2026-12-20 at the customer's request.)_ We assume the writing stays upright and readable on up-down walls too.
- **Floor marking:** just the name, skill icon and level on the floor. It acts like flooring: pawns walk over it freely. _(Changed 2026-12-21 at the customer's request; before, nothing could be built on it.)_
  - **Clear edges:** it has a visible outline, so when you're placing something like a workbench you can see exactly which tiles it covers.
  - **Building over it removes it:** place a workbench, furniture, a wall or new flooring over the marking and the marking goes away by itself. You don't have to remove it first. It disappears once the new thing is built, so cancelling the order keeps the marking.
  - **Easy to delete:** select it and press one button, and it's gone straight away without a colonist having to do any work.
- **As many as you like:** there's no limit per room or area, indoors or outdoors. Three crafters can have three signs on the workshop wall, and the same goes for the kitchen or the garden. _(Added 2026-12-21 at the customer's request.)_
- Both work the same way.

### 5.2 Getting them
- No research needed.
- Cheap to build: a bit of wood.

### 5.3 Assigning a colonist
- Select the sign and pick a colonist from a list, like assigning a bed.
- Each sign holds one colonist or slave.
- If that colonist dies, leaves the colony for good, is kidnapped or becomes a prisoner, the sign goes blank until you assign someone new.
- **Being away doesn't clear a sign.** If the colonist is still yours but not on the sign's map (in a caravan, or at another of your bases), the sign keeps them and everything on it (name, skill icon, level and flames) turns grey. It goes back to normal when they return. _(Added 2026-12-21 at the customer's request.)_

### 5.4 What it shows
- The colonist's name.
- One skill, chosen per sign (e.g. Crafting in the workshop), with its level and passion flames.
- **The skill is optional.** A sign can show only the name, for colonists you just want to select quickly, such as haulers or defenders. We assume a new sign starts with only the name, and you add a skill if you want one. You can change it or take it off at any time. _(Added 2026-12-21 at the customer's request.)_
- **The skill is shown as an icon, not a word,** which saves room on the sign. Simple white shapes that stay clear when small, drawn by our artist in the style of the customer's reference pictures. _(Added 2026-12-21 at the customer's request.)_

  | Skill | Icon | | Skill | Icon |
  |---|---|---|---|---|
  | Shooting | Bow | | Animals | Paw print |
  | Melee | Sword | | Crafting | Anvil |
  | Construction | Hammer | | Artistic | Brush and palette |
  | Mining | Pickaxe | | Medical | Cross |
  | Cooking | Chef's hat | | Social | Speech bubble |
  | Plants | Plant | | Intellectual | Light bulb |

- Hovering over a sign shows the colonist's name and the skill's name in words. _(Confirmed by the customer 2026-12-21.)_
- We assume a skill added by another mod shows a short version of its name, since it has no icon.
- The skill level updates live as the colonist levels up.

### 5.5 Clicking it
- Clicking the sign selects the assigned colonist, so you can give orders straight away (e.g. prioritise working at that bench).
- The camera does not move to them.

## 6. Starter Content (v1)

_Draft for review._

| Item | Where | Build cost | Research |
|---|---|---|---|
| Name sign | On a wall | A bit of wood (_exact amount to decide_) | None |
| Name marking | On the floor | A bit of wood (_exact amount to decide_) | None |

## 7. Compatibility

- Skills added by other mods should be available to choose, if they exist. _(See section 9.)_

## 8. Success Criteria

- Loads cleanly with no errors in the dev console.
- Both versions can be built with no research. The wall sign leaves the tile below it free, and the floor marking can be walked over.
- The floor marking's edges are easy to see while placing a building. Building over it removes it with no extra clicks, and it can be deleted in one step.
- Several signs work side by side in one room, each with its own colonist and skill.
- When a colonist leaves on a caravan, their signs stay assigned and turn grey, then go back to normal when they return.
- Assigning works like a bed. The sign shows the name, the chosen skill's icon, level and passion, and updates as the colonist levels up.
- A sign with no skill chosen shows only the name and works the same way.
- Clicking a sign selects its colonist without moving the camera.
- The sign goes blank when its colonist dies, leaves, is kidnapped or becomes a prisoner, and can be reassigned.
- The wall sign can be hung on walls running in both directions, and on left-right walls its board faces the player and is readable.

## 9. Open Questions

- ~~**Leaving, not dying:**~~ **Decided 2026-12-20:** if the colonist leaves the colony, is kidnapped or becomes a prisoner, the sign goes blank, same as death. Confirmed by the customer.
- **Clicking a blank sign:** we assume it just selects the sign so you can assign someone.
- ~~**Colonist on another map** (caravan, other base):~~ **Decided 2026-12-21:** the name turns grey and the sign stays assigned. Clicking a grey sign shows a short note saying the colonist is away. Confirmed by the customer.
- ~~**Who can be assigned:**~~ **Decided 2026-12-20:** colonists and slaves. Confirmed by the customer.
- **Floor marking readability:** how the text stays readable on busy floors. We decide.
- **Exact wood cost.** We decide.

## 10. Out of Scope / Future Considerations

- 2026-12-18: Idea received and clarified with the customer. All gameplay questions answered (see section 5).
- 2026-12-21: Approved by the customer, with skill icons, name-only signs, greyed-out signs for colonists who are away, and floor markings you can build over.
