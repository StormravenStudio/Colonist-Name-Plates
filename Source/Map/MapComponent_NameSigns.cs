using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ColonistNamePlates
{
    /// <summary>Keeps the register of a map's signs and keeps what they show up to date. The register
    /// is filled by the buildings as they spawn and is never saved.</summary>
    public class MapComponent_NameSigns : MapComponent
    {
        private readonly List<CompNameSign> signs = new List<CompNameSign>();
        private readonly List<IntVec3> outlineCells = new List<IntVec3>();
        private float nextPausedRefresh;
        private bool neighboursChanged;
        private readonly List<Rect> boards = new List<Rect>();

        // Where the writing goes, worked out again when the zoom, a sign or what it shows changes.
        private bool placementChanged = true;
        private int placedAtStep;
        private readonly List<SignContents> placed = new List<SignContents>();
        private readonly List<Rect> wanted = new List<Rect>();

        public MapComponent_NameSigns(Map map) : base(map)
        {
        }

        /// <summary>All spawned signs on this map.</summary>
        public IReadOnlyList<CompNameSign> Signs => signs;

        /// <summary>The sign the last click was on, or null when it was left to the game. Used for
        /// double-clicks.</summary>
        internal CompNameSign LastClicked { get; set; }

        /// <summary>When that click was, in real seconds.</summary>
        internal float LastClickTime { get; set; }

        /// <summary>Where on the screen that click was.</summary>
        internal Vector2 LastClickScreen { get; set; }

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
                if (SignClicks.SwallowsDoubleClick(map, UI.MouseMapPosition()))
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
            if (SignClicks.PointerOnUI(UI.MousePositionOnUIInverted))
            {
                return;
            }

            CompNameSign sign = SignClicks.SignAt(map, UI.MouseMapPosition());
            if (sign?.Colonist != null)
            {
                Rect underPointer = new Rect(mouse.x - 1f, mouse.y - 1f, 2f, 2f);
                TooltipHandler.TipRegion(underPointer, new TipSignal(sign.TipGetter, sign.parent.thingIDNumber));
            }
        }

        // Subscribed here, after loading, so loading a save never removes a marking (research R5).
        public override void FinalizeInit()
        {
            base.FinalizeInit();
            map.events.BuildingSpawned -= OnBuildingSpawned;
            map.events.BuildingSpawned += OnBuildingSpawned;
            map.events.TerrainChanged -= OnTerrainChanged;
            map.events.TerrainChanged += OnTerrainChanged;

            // A sign that spawned before its colonist did while loading has them as away.
            for (int i = 0; i < signs.Count; i++)
            {
                signs[i].RefreshContents();
            }
        }

        // A finished building takes the place of every marking it touches, and of any marking
        // still on order there. A finished marking replaces only finished ones.
        private void OnBuildingSpawned(Building building)
        {
            bool isMarking = building is Building_NameMarking;
            if (building is Frame || (!isMarking && !Building_NameMarking.IsBuiltOverBy(building.def)))
            {
                return;
            }

            CellRect built = building.OccupiedRect();
            // Backwards: a destroyed marking leaves the register.
            for (int i = signs.Count - 1; i >= 0; i--)
            {
                if (signs[i].parent is Building_NameMarking marking && marking != building
                    && marking.OccupiedRect().Overlaps(built))
                {
                    marking.Destroy(DestroyMode.Vanish);
                }
            }

            if (!isMarking)
            {
                CancelMarkingOrders(built);
            }
        }

        private void CancelMarkingOrders(CellRect cells)
        {
            foreach (IntVec3 cell in cells)
            {
                List<Thing> things = map.thingGrid.ThingsListAt(cell);
                for (int i = things.Count - 1; i >= 0; i--)
                {
                    if (things[i].def.entityDefToBuild == SignDefOf.CNP_NameMarking)
                    {
                        things[i].Destroy(DestroyMode.Cancel);
                    }
                }
            }
        }

        private void OnTerrainChanged(IntVec3 cell)
        {
            for (int i = signs.Count - 1; i >= 0; i--)
            {
                if (signs[i].parent is Building_NameMarking marking && marking.NoteTerrainChange(cell))
                {
                    marking.Destroy(DestroyMode.Vanish);
                }
            }
        }

        public override void MapComponentUpdate()
        {
            if (signs.Count == 0 || Find.CurrentMap != map)
            {
                return;
            }

            // Once for however many signs came and went since the last frame, before the next
            // painting.
            if (neighboursChanged)
            {
                neighboursChanged = false;
                FitNeighbours();
            }

            // No ticks pass while paused, so a rename would wait for the game to run.
            if (Find.TickManager.Paused && Time.realtimeSinceStartup >= nextPausedRefresh)
            {
                nextPausedRefresh = Time.realtimeSinceStartup + SignConstants.PausedRefreshSeconds;
                RefreshNow();
            }

            DrawPlacingOutlines();
        }

        // While something is being placed, the outlines are drawn again above its ghost.
        private void DrawPlacingOutlines()
        {
            if (WorldRendererUtility.WorldSelected
                || !(Find.DesignatorManager.SelectedDesignator is Designator_Place))
            {
                return;
            }

            CellRect view = Find.CameraDriver.CurrentViewRect;
            for (int i = 0; i < signs.Count; i++)
            {
                if (!(signs[i].parent is Building_NameMarking marking) || marking.Position.Fogged(map))
                {
                    continue;
                }

                CellRect covered = marking.OccupiedRect();
                if (!covered.Overlaps(view))
                {
                    continue;
                }

                outlineCells.Clear();
                foreach (IntVec3 cell in covered)
                {
                    outlineCells.Add(cell);
                }

                // One at a time, so markings side by side keep their own outlines.
                GenDraw.DrawFieldEdges(outlineCells);
            }
        }

        public void Register(CompNameSign sign)
        {
            signs.Add(sign);
            FitWallSigns(sign);
            neighboursChanged = true;
            placementChanged = true;
            sign.RefreshContents();
        }

        public void Deregister(CompNameSign sign)
        {
            signs.Remove(sign);
            FitWallSigns(sign);
            neighboursChanged = true;
            placementChanged = true;
        }

        // Places every registered wall sign that one which came or went can matter to: those on its
        // wall tile and those over its own (research R14). One that is leaving is already off the
        // register, so it doesn't count.
        private void FitWallSigns(CompNameSign changed)
        {
            if (!(changed.parent is Building_NameSign cameOrWent))
            {
                return;
            }

            IntVec3 wall = cameOrWent.WallCell;
            IntVec3 tile = cameOrWent.Position;
            for (int i = 0; i < signs.Count; i++)
            {
                if (signs[i].parent is Building_NameSign there && (there.WallCell == wall || there.Position == tile))
                {
                    there.FitBeside(there.Rotation == Rot4.South && NorthSignOn(there.WallCell),
                        there.Rotation.IsHorizontal && SignOver(there.Position, there.Rotation.Opposite));
                }
            }
        }

        private bool NorthSignOn(IntVec3 wall)
        {
            for (int i = 0; i < signs.Count; i++)
            {
                if (signs[i].parent is Building_NameSign sign && sign.Rotation == Rot4.North && sign.WallCell == wall)
                {
                    return true;
                }
            }

            return false;
        }

        private bool SignOver(IntVec3 tile, Rot4 rotation)
        {
            for (int i = 0; i < signs.Count; i++)
            {
                if (signs[i].parent is Building_NameSign sign && sign.Rotation == rotation && sign.Position == tile)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Something a sign shows changed, so where the writing goes may have too.</summary>
        internal void ContentsChanged()
        {
            placementChanged = true;
        }

        /// <summary>Moves the writing of signs above and below each other apart (research R8). Cheap
        /// unless something changed.</summary>
        internal void PlaceContents(GUIStyle style, int pixelsPerTile)
        {
            if (!placementChanged && pixelsPerTile == placedAtStep)
            {
                return;
            }

            placementChanged = false;
            placedAtStep = pixelsPerTile;
            placed.Clear();
            wanted.Clear();
            for (int i = 0; i < signs.Count; i++)
            {
                SignContents contents = signs[i].Contents;
                contents.Shift = 0f;
                if (contents.Name == null)
                {
                    continue;
                }

                Rect board = SignExtension.BoardRectFor(signs[i].parent);
                contents.Layout(style, pixelsPerTile, board.size, signs[i].MaxWidthTiles,
                    signs[i].ShortensLongNames);
                placed.Add(contents);
                Vector2 middle = board.center * pixelsPerTile;
                middle.y -= SignPainter.Drop(signs[i].parent, contents.Size.y, board.height * pixelsPerTile);
                wanted.Add(new Rect(middle - contents.Size / 2f, contents.Size));
            }

            float[] shifts = SignStacking.Shifts(wanted);
            for (int i = 0; i < placed.Count; i++)
            {
                placed[i].Shift = shifts[i];
            }
        }

        // Tells each sign how wide it may be between its neighbours (research R8).
        private void FitNeighbours()
        {
            boards.Clear();
            for (int i = 0; i < signs.Count; i++)
            {
                boards.Add(SignExtension.BoardRectFor(signs[i].parent));
            }

            for (int i = 0; i < signs.Count; i++)
            {
                float room = float.PositiveInfinity;
                for (int j = 0; j < signs.Count; j++)
                {
                    if (i != j)
                    {
                        room = Mathf.Min(room, SignContents.RoomBetween(boards[i], boards[j]));
                    }
                }

                signs[i].Contents.RoomTiles = room;
            }

            placementChanged = true;
        }

        public override void MapComponentTick()
        {
            if (Find.TickManager.TicksGame % SignConstants.StateCheckIntervalTicks == 0)
            {
                RefreshNow();
            }
        }

        /// <summary>The state check: reads every sign's colonist again, here, away or gone, without
        /// waiting for the next one.</summary>
        public void RefreshNow()
        {
            for (int i = 0; i < signs.Count; i++)
            {
                signs[i].Check(true);
            }
        }
    }
}
