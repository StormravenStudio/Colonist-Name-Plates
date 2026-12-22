using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonistNamePlates
{
    /// <summary>Keeps the register of a map's signs and keeps what they show up to date. The register
    /// is filled by the buildings as they spawn and is never saved.</summary>
    public class MapComponent_NameSigns : MapComponent
    {
        private readonly List<CompNameSign> signs = new List<CompNameSign>();

        public MapComponent_NameSigns(Map map) : base(map)
        {
        }

        /// <summary>All spawned signs on this map.</summary>
        public IReadOnlyList<CompNameSign> Signs => signs;

        /// <summary>The sign the last click was on, or null when it was left to the game. Used for
        /// double-clicks.</summary>
        internal CompNameSign LastClicked { get; set; }

        // The game calls this before its selector sees the same event (research R1).
        public override void MapComponentOnGUI()
        {
            if (signs.Count == 0)
            {
                return;
            }

            Event current = Event.current;
            if (current.type == EventType.MouseDown && current.button == 0 && current.clickCount == 2)
            {
                // Otherwise the game selects everything on screen that matches what is now under
                // the pointer.
                if (!OverColonistBar() && SignClicks.SwallowsDoubleClick(map, UI.MouseMapPosition()))
                {
                    current.Use();
                }
            }
            else if (current.rawType == EventType.MouseUp && current.button == 0)
            {
                // rawType, as the selector tests it. A plain click is a drag box that never grew;
                // while building or targeting, the box was never started.
                DragBox dragBox = Find.Selector.dragBox;
                if (dragBox.active && !dragBox.IsValid && !OverColonistBar()
                    && SignClicks.Click(map, UI.MouseMapPosition(), current.shift))
                {
                    dragBox.active = false;
                }
            }
            else if (current.type == EventType.Repaint)
            {
                Tooltip(current.mousePosition);
            }
        }

        private static bool OverColonistBar()
        {
            return Find.ColonistBar.ColonistOrCorpseAt(UI.MousePositionOnUIInverted) != null;
        }

        private void Tooltip(Vector2 mouse)
        {
            if (Find.WindowStack.GetWindowAt(UI.MousePositionOnUIInverted) != null || OverColonistBar())
            {
                return;
            }

            CompNameSign sign = SignClicks.SignAt(map, UI.MouseMapPosition());
            if (sign?.Colonist != null)
            {
                Rect underPointer = new Rect(mouse.x - 1f, mouse.y - 1f, 2f, 2f);
                TooltipHandler.TipRegion(underPointer, new TipSignal(sign.TipText, sign.parent.thingIDNumber));
            }
        }

        public void Register(CompNameSign sign)
        {
            signs.Add(sign);
            sign.RefreshContents();
        }

        public void Deregister(CompNameSign sign)
        {
            signs.Remove(sign);
        }

        public override void MapComponentTick()
        {
            if (Find.TickManager.TicksGame % SignConstants.StateCheckIntervalTicks == 0)
            {
                RefreshNow();
            }
        }

        /// <summary>Reads every sign's colonist again without waiting for the next check.</summary>
        public void RefreshNow()
        {
            for (int i = 0; i < signs.Count; i++)
            {
                signs[i].RefreshContents();
            }
        }
    }
}
