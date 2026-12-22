using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonistNamePlates
{
    /// <summary>
    /// What counts as clicking a sign, and what the click does (research R1, R2). Positions are map
    /// positions, so the mouse handler and the tests call the same code.
    /// </summary>
    public static class SignClicks
    {
        /// <summary>A pawn this close to the pointer wins, as in the game's own selection.</summary>
        private const float PawnClickRadius = 0.4f;

        /// <summary>The sign a click at this position is for, or null when the click belongs to the
        /// game.</summary>
        public static CompNameSign SignAt(Map map, Vector3 mapPosition)
        {
            if (map == null || !mapPosition.ToIntVec3().InBounds(map))
            {
                return null;
            }

            CompNameSign hit = BoardAt(map, mapPosition) ?? TileAt(map, mapPosition) ?? MarkingAt(map, mapPosition);
            return hit == null || PawnAt(mapPosition) ? null : hit;
        }

        /// <summary>One click. False when it isn't ours and the game should handle it.</summary>
        public static bool Click(Map map, Vector3 mapPosition, bool addToSelection)
        {
            CompNameSign sign = SignAt(map, mapPosition);
            MapComponent_NameSigns register = map.GetComponent<MapComponent_NameSigns>();
            register.LastClicked = sign;
            register.LastClickTime = Time.realtimeSinceStartup;
            register.LastClickScreen = mapPosition.MapToUIPosition();
            if (sign == null)
            {
                return false;
            }

            // The sign may be up to half a second behind.
            sign.Check(false);

            Selector selector = Find.Selector;
            Thing target = sign.parent;
            Pawn colonist = sign.Colonist;
            if (sign.State == SignState.Normal)
            {
                // The pawn, or the casket or carrier holding them.
                Thing holder = colonist.SpawnedParentOrMe;
                if (holder != null && !selector.IsSelected(holder))
                {
                    target = holder;
                }
            }

            if (!addToSelection)
            {
                selector.ClearSelection();
            }

            if (!selector.IsSelected(target))
            {
                selector.Select(target);
            }

            if (sign.State == SignState.Grey)
            {
                // No target, so clicking the note takes the camera nowhere.
                Messages.Message("CNP_Away".Translate(colonist.LabelShort), MessageTypeDefOf.SilentInput, false);
            }

            return true;
        }

        /// <summary>Whether the second mouse-down of a double-click is used up: the first click was
        /// on this same sign, just now and in the same place, and nothing else is waiting for this
        /// one. A yes is given only once for each click.</summary>
        public static bool SwallowsDoubleClick(Map map, Vector3 mapPosition)
        {
            Vector2 screen = mapPosition.MapToUIPosition();
            // The handler runs before windows, buttons, designators and the targeter see the event.
            if (PointerOnUI(screen) || Find.DesignatorManager.SelectedDesignator != null || Find.Targeter.IsTargeting)
            {
                return false;
            }

            MapComponent_NameSigns register = map.GetComponent<MapComponent_NameSigns>();
            CompNameSign sign = SignAt(map, mapPosition);
            if (sign == null || sign != register.LastClicked
                || Time.realtimeSinceStartup - register.LastClickTime > SignConstants.DoubleClickSeconds
                || (screen - register.LastClickScreen).magnitude > SignConstants.DoubleClickSlackPixels)
            {
                return false;
            }

            register.LastClicked = null;
            return true;
        }

        /// <summary>Whether this screen position (y downwards) is on something of the interface
        /// rather than on the map: a window, the colonist bar, a command button, the main buttons or
        /// the resource readout.</summary>
        internal static bool PointerOnUI(Vector2 screen)
        {
            return Find.WindowStack.GetWindowAt(screen) != null
                || Find.ColonistBar.ColonistOrCorpseAt(screen) != null
                || MapGizmoUtility.LastMouseOverGizmo != null
                || (screen.y > UI.screenHeight - SignConstants.MainButtonsHeightPixels && screen.y <= UI.screenHeight)
                || OnResourceReadout(screen);
        }

        // The game keeps the readout's height to itself.
        private static readonly FieldInfo ReadoutField =
            typeof(MapInterface).GetField("resourceReadout", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo ReadoutHeightField =
            typeof(ResourceReadout).GetField("lastDrawnHeight", BindingFlags.Instance | BindingFlags.NonPublic);

        private static bool OnResourceReadout(Vector2 screen)
        {
            if (screen.x < 0f || screen.x >= SignConstants.ResourceReadoutRightPixels
                || screen.y < SignConstants.ResourceReadoutTopPixels)
            {
                return false;
            }

            object readout = ReadoutField?.GetValue(Find.MapUI);
            if (readout == null || !(ReadoutHeightField?.GetValue(readout) is float height))
            {
                return false;
            }

            float room = UI.screenHeight - SignConstants.ResourceReadoutTopPixels
                - SignConstants.ResourceReadoutBottomMarginPixels;
            return screen.y < SignConstants.ResourceReadoutTopPixels + Mathf.Min(height, room);
        }

        private static CompNameSign BoardAt(Map map, Vector3 mapPosition)
        {
            Vector2 point = new Vector2(mapPosition.x, mapPosition.z);
            IReadOnlyList<CompNameSign> signs = map.GetComponent<MapComponent_NameSigns>().Signs;
            for (int i = 0; i < signs.Count; i++)
            {
                if (signs[i].parent is Building_NameSign wallSign && !wallSign.Position.Fogged(map)
                    && wallSign.BoardRect.Contains(point))
                {
                    return signs[i];
                }
            }

            return null;
        }

        /// <summary>A sign's own tile counts when nothing else selectable is on it.</summary>
        private static CompNameSign TileAt(Map map, Vector3 mapPosition)
        {
            IntVec3 cell = mapPosition.ToIntVec3();
            if (cell.Fogged(map))
            {
                return null;
            }

            CompNameSign found = null;
            List<Thing> things = map.thingGrid.ThingsListAtFast(cell);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] is Building_NameSign wallSign)
                {
                    found = wallSign.GetComp<CompNameSign>();
                }
                else if (things[i].def.selectable)
                {
                    return null;
                }
            }

            return found;
        }

        /// <summary>A marking counts on its own tiles when the game's selection would find it
        /// first, so an item or anything else on it wins. A wall sign above gives way, as its board
        /// was tested before; pawns are tested by <see cref="PawnAt"/>.</summary>
        private static CompNameSign MarkingAt(Map map, Vector3 mapPosition)
        {
            IntVec3 cell = mapPosition.ToIntVec3();
            if (cell.Fogged(map) || !HasMarking(map, cell))
            {
                return null;
            }

            var parameters = new TargetingParameters
            {
                mustBeSelectable = true,
                canTargetPawns = true,
                canTargetBuildings = true,
                canTargetItems = true,
                mapObjectTargetsMustBeAutoAttackable = false,
            };
            List<Thing> things = GenUI.ThingsUnderMouse(mapPosition, 1f, parameters);
            for (int i = 0; i < things.Count; i++)
            {
                if (!(things[i] is Pawn) && !(things[i] is Building_NameSign))
                {
                    return (things[i] as Building_NameMarking)?.GetComp<CompNameSign>();
                }
            }

            return null;
        }

        private static bool HasMarking(Map map, IntVec3 cell)
        {
            List<Thing> things = map.thingGrid.ThingsListAtFast(cell);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] is Building_NameMarking)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool PawnAt(Vector3 mapPosition)
        {
            var parameters = new TargetingParameters
            {
                mustBeSelectable = true,
                canTargetPawns = true,
                canTargetBuildings = false,
                canTargetItems = false,
                mapObjectTargetsMustBeAutoAttackable = false,
            };
            List<Thing> pawns = GenUI.ThingsUnderMouse(mapPosition, 1f, parameters);
            for (int i = 0; i < pawns.Count; i++)
            {
                if (pawns[i] is Pawn && (pawns[i].DrawPos - mapPosition).MagnitudeHorizontal() < PawnClickRadius)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
