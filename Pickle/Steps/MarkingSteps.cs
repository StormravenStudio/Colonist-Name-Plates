using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using static ColonistNamePlates.Steps.Harness;
using static ColonistNamePlates.Steps.SignLookup;

namespace ColonistNamePlates.Steps
{
    /// <summary>Markings, floors, orders, walking, sowing and what lies on a marking
    /// (contracts/test-steps.md, MarkingSteps).</summary>
    [PickleSteps]
    public class MarkingSteps
    {
        private const int TicksPerFrame = 200;
        private const int MaxWalkTicks = 5000;

        private sealed class Noted
        {
            public readonly Dictionary<CellRect, int> WalkingCosts = new Dictionary<CellRect, int>();
            public List<object> Messages;
        }

        private static readonly ConditionalWeakTable<PickleContext, Noted> Notes = new ConditionalWeakTable<PickleContext, Noted>();

        private static readonly Color GhostColor = new Color(0.5f, 1f, 0.6f, 0.4f);

        private static ThingDef heldDef;
        private static IntVec3 heldCell;
        private static bool ghostPatched;

        // ====================================================================================
        // Markings
        // ====================================================================================

        [Given("a name marking {string} lies at \\({int}, {int}\\)")]
        public Task Lay(PickleContext ctx, string letter, int x, int z)
        {
            return OnMain(() =>
            {
                IntVec3 cell = Cell(ctx, x, z);
                ThingDef def = SignDefOf.CNP_NameMarking;
                AcceptanceReport report = BuildingSteps.CanPlace(ctx, def, cell, Rot4.North);
                ctx.Require(report.Accepted, $"a name marking can't lie at ({x}, {z}): {report.Reason}");

                Thing marking = ThingMaker.MakeThing(def);
                marking.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(marking, cell, RequireMap(ctx), Rot4.North);
                NameSign(ctx, letter, marking);
            });
        }

        // As a gravship that lands turned puts it down: rotated, though the def allows no rotation.
        // No placement check, which the game doesn't make then either.
        [When("a name marking {string} is set down turned {word} at \\({int}, {int}\\)")]
        public Task LayTurned(PickleContext ctx, string letter, string direction, int x, int z)
        {
            return OnMain(() =>
            {
                Thing marking = ThingMaker.MakeThing(SignDefOf.CNP_NameMarking);
                marking.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(marking, Cell(ctx, x, z), RequireMap(ctx), Direction(ctx, direction));
                ctx.Assert(marking.Rotation == Rot4.North, $"the marking stayed turned {direction}");
                NameSign(ctx, letter, marking);
            });
        }

        [When("I order a name marking at \\({int}, {int}\\)")]
        public Task Order(PickleContext ctx, int x, int z)
        {
            return OnMain(() => BuildingSteps.PlaceOrder(ctx, SignDefOf.CNP_NameMarking, Cell(ctx, x, z), Rot4.North));
        }

        [Then("a name marking can be placed at \\({int}, {int}\\)")]
        public Task CanPlace(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                AcceptanceReport report = BuildingSteps.CanPlace(ctx, SignDefOf.CNP_NameMarking, Cell(ctx, x, z), Rot4.North);
                ctx.Assert(report.Accepted, $"refused: {report.Reason}");
            });
        }

        [Then("a name marking cannot be placed at \\({int}, {int}\\), and a reason is given")]
        public Task CannotPlace(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                AcceptanceReport report = BuildingSteps.CanPlace(ctx, SignDefOf.CNP_NameMarking, Cell(ctx, x, z), Rot4.North);
                ctx.Assert(!report.Accepted, $"a name marking can be placed at ({x}, {z})");
                ctx.Assert(!report.Reason.NullOrEmpty(), $"no reason is given at ({x}, {z})");
            });
        }

        [Then("sign {string} is not flammable")]
        public Task NotFlammable(PickleContext ctx, string letter)
        {
            return OnMain(() =>
            {
                Thing sign = Sign(ctx, letter).parent;
                ctx.Assert(sign.GetStatValue(StatDefOf.Flammability) <= 0f && !sign.FlammableNow,
                    $"sign \"{letter}\" is flammable");
            });
        }

        [Then("sign {string} cannot be damaged")]
        public Task CannotBeDamaged(PickleContext ctx, string letter)
        {
            return OnMain(() =>
            {
                Thing sign = Sign(ctx, letter).parent;
                ctx.Assert(!sign.def.useHitPoints, $"sign \"{letter}\" has hit points");
                sign.TakeDamage(new DamageInfo(DamageDefOf.Bomb, 10000f));
                ctx.Assert(sign.Spawned, $"damage removed sign \"{letter}\"");
            });
        }

        // ====================================================================================
        // Floors and orders
        // ====================================================================================

        [Given("the floor from \\({int}, {int}\\) to \\({int}, {int}\\) is {string}")]
        public Task SetFloor(PickleContext ctx, int x1, int z1, int x2, int z2, string defName)
        {
            return OnMain(() =>
            {
                TerrainDef floor = Terrain(ctx, defName);
                foreach (IntVec3 cell in Area(ctx, x1, z1, x2, z2))
                {
                    RequireMap(ctx).terrainGrid.SetTerrain(cell, floor);
                }
            });
        }

        [Given("the floor from \\({int}, {int}\\) to \\({int}, {int}\\) has {string} lying under it")]
        public Task SetUnderFloor(PickleContext ctx, int x1, int z1, int x2, int z2, string defName)
        {
            return OnMain(() =>
            {
                TerrainDef floor = Terrain(ctx, defName);
                foreach (IntVec3 cell in Area(ctx, x1, z1, x2, z2))
                {
                    RequireMap(ctx).terrainGrid.SetUnderTerrain(cell, floor);
                }
            });
        }

        // The build tool picked from the menu. Its own ghost follows the real mouse, which a test
        // can't place, so a second one is drawn over the tile until the scenario ends.
        [When("I hold a {string} ready to place over \\({int}, {int}\\)")]
        public Task Hold(PickleContext ctx, string defName, int x, int z)
        {
            return OnMain(() =>
            {
                ThingDef def = Def(ctx, defName);
                // Hidden ones too: the test colony has researched nothing, and what is held makes
                // no difference to the outlines.
                Designator_Build designator = BuildCopyCommandUtility.FindAllowedDesignator(def, false);
                ctx.Require(designator != null, $"the build menu has no tool for {defName}");
                Find.DesignatorManager.Select(designator);
                heldCell = Cell(ctx, x, z);
                heldDef = def;
                PatchGhost(ctx);
            });
        }

        [AfterScenario]
        public Task PutDownAfterwards(PickleContext ctx)
        {
            return OnMain(() =>
            {
                if (heldDef != null)
                {
                    heldDef = null;
                    if (Current.ProgramState == ProgramState.Playing)
                    {
                        Find.DesignatorManager.Deselect();
                    }
                }
            });
        }

        private static void PatchGhost(PickleContext ctx)
        {
            if (ghostPatched)
            {
                return;
            }

            MethodInfo update = AccessTools.Method(typeof(DesignatorManager), nameof(DesignatorManager.DesignatorManagerUpdate));
            ctx.Require(update != null, "the game's update of the build tool was not found");
            new Harmony("colonistnameplates.pickle-steps.ghost")
                .Patch(update, postfix: new HarmonyMethod(typeof(MarkingSteps), nameof(GhostPostfix)));
            ghostPatched = true;
        }

        private static void GhostPostfix()
        {
            if (heldDef != null && Current.ProgramState == ProgramState.Playing && Find.DesignatorManager.SelectedDesignator != null)
            {
                GhostDrawer.DrawGhostThing(heldCell, Rot4.North, heldDef, null, GhostColor, AltitudeLayer.Blueprint,
                    stuff: heldDef.MadeFromStuff ? GenStuff.DefaultStuffFor(heldDef) : null);
            }
        }

        [Then("the floor at \\({int}, {int}\\) is {string}")]
        public Task FloorIs(PickleContext ctx, int x, int z, string defName)
        {
            return OnMain(() =>
            {
                TerrainDef floor = Cell(ctx, x, z).GetTerrain(RequireMap(ctx));
                ctx.Assert(floor == Terrain(ctx, defName), $"the floor at ({x}, {z}) is {floor.defName}, not {defName}");
            });
        }

        [When("I order {string} flooring at \\({int}, {int}\\)")]
        public Task OrderFloor(PickleContext ctx, string defName, int x, int z)
        {
            return OnMain(() => BuildingSteps.PlaceOrder(ctx, Terrain(ctx, defName), Cell(ctx, x, z), Rot4.North));
        }

        [Then("{string} flooring can be ordered at \\({int}, {int}\\)")]
        public Task CanOrderFloor(PickleContext ctx, string defName, int x, int z)
        {
            return OnMain(() =>
            {
                AcceptanceReport report = BuildingSteps.CanPlace(ctx, Terrain(ctx, defName), Cell(ctx, x, z), Rot4.North);
                ctx.Assert(report.Accepted, $"{defName} can't be ordered at ({x}, {z}): {report.Reason}");
            });
        }

        [When("I cancel the order at \\({int}, {int}\\)")]
        public Task Cancel(PickleContext ctx, int x, int z)
        {
            return OnMain(() => OrderAt(ctx, x, z).Destroy(DestroyMode.Cancel));
        }

        [When("the order at \\({int}, {int}\\) becomes a part-built frame")]
        public Task PartBuild(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                Blueprint blueprint = OrderAt(ctx, x, z) as Blueprint;
                ctx.Require(blueprint != null, $"there is no blueprint at ({x}, {z})");
                Pawn worker = map.mapPawns.FreeColonistsSpawned.First();
                bool replaced = blueprint.TryReplaceWithSolidThing(worker, out Thing created, out bool _);
                Frame frame = created as Frame;
                ctx.Require(replaced && frame != null, $"the order at ({x}, {z}) did not become a frame");
                BuildingSteps.DeliverMaterials(ctx, map, frame);
                frame.workDone = frame.WorkToBuild / 2f;
            });
        }

        [Then("nothing is designated or ordered at \\({int}, {int}\\)")]
        public Task NothingOrdered(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                IntVec3 cell = Cell(ctx, x, z);
                List<Thing> things = cell.GetThingList(map);
                ctx.Assert(!things.Any(t => t is Blueprint || t is Frame), $"something is ordered at ({x}, {z})");
                ctx.Assert(!map.designationManager.AllDesignationsAt(cell).Any()
                        && things.All(t => !map.designationManager.AllDesignationsOn(t).Any()),
                    $"something is designated at ({x}, {z})");
            });
        }

        [When("the floor at \\({int}, {int}\\) is removed")]
        public Task RemoveFloor(PickleContext ctx, int x, int z)
        {
            return OnMain(() => ChangeFloor(ctx, x, z, (grid, cell) => grid.RemoveTopLayer(cell, false)));
        }

        [When("the floor at \\({int}, {int}\\) burns")]
        public Task BurnFloor(PickleContext ctx, int x, int z)
        {
            return OnMain(() => ChangeFloor(ctx, x, z, (grid, cell) => grid.Notify_TerrainBurned(cell)));
        }

        // ====================================================================================
        // Walking
        // ====================================================================================

        [Given("I note the walking cost from \\({int}, {int}\\) to \\({int}, {int}\\)")]
        public Task NoteWalkingCost(PickleContext ctx, int x1, int z1, int x2, int z2)
        {
            return OnMain(() =>
            {
                CellRect area = Area(ctx, x1, z1, x2, z2);
                Notes.GetOrCreateValue(ctx).WalkingCosts[area] = WalkingCost(ctx, area);
            });
        }

        [Then("the walking cost from \\({int}, {int}\\) to \\({int}, {int}\\) is unchanged")]
        public Task WalkingCostUnchanged(PickleContext ctx, int x1, int z1, int x2, int z2)
        {
            return OnMain(() =>
            {
                CellRect area = Area(ctx, x1, z1, x2, z2);
                ctx.Require(Notes.GetOrCreateValue(ctx).WalkingCosts.TryGetValue(area, out int before),
                    "that walking cost was never noted");
                int now = WalkingCost(ctx, area);
                ctx.Assert(now == before, $"walking there cost {before} and now costs {now}");
            });
        }

        [Then("the colonist {string} can walk from \\({int}, {int}\\) to \\({int}, {int}\\) straight across sign {string}", TimeoutSeconds = 300)]
        public async Task WalksAcross(PickleContext ctx, string name, int x1, int z1, int x2, int z2, string letter)
        {
            var visited = new HashSet<IntVec3>();
            IntVec3 end = IntVec3.Invalid;
            await OnMain(() =>
            {
                Pawn pawn = Pawn(ctx, name);
                end = Cell(ctx, x2, z2);
                pawn.Position = Cell(ctx, x1, z1);
                pawn.Notify_Teleported();
                pawn.drafter.Drafted = true;
                ctx.Require(pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Goto, end), JobTag.Misc),
                    $"{name} would not walk");
            });

            int ran = 0;
            while (!await OnMain(() =>
            {
                Pawn pawn = Pawn(ctx, name);
                for (int i = 0; i < TicksPerFrame && pawn.Position != end; i++)
                {
                    Find.TickManager.DoSingleTick();
                    visited.Add(pawn.Position);
                    ran++;
                }

                return pawn.Position == end;
            }))
            {
                ctx.Require(ran < MaxWalkTicks, $"{name} did not arrive in {MaxWalkTicks} ticks");
                await ctx.WaitFrames(1);
            }

            await OnMain(() =>
            {
                ctx.Assert(visited.All(c => c.z == z1), $"{name} left the straight line: {string.Join(" ", visited)}");
                ctx.Assert(Sign(ctx, letter).parent.OccupiedRect().Cells.All(visited.Contains),
                    $"{name} did not cross sign \"{letter}\": {string.Join(" ", visited)}");
            });
        }

        // ====================================================================================
        // Things that lie on a marking
        // ====================================================================================

        [Given("a stack of {string} lies at \\({int}, {int}\\)")]
        public Task Stack(PickleContext ctx, string defName, int x, int z)
        {
            return OnMain(() =>
            {
                Thing stack = ThingMaker.MakeThing(Def(ctx, defName));
                stack.stackCount = Math.Min(20, stack.def.stackLimit);
                GenSpawn.Spawn(stack, Cell(ctx, x, z), RequireMap(ctx));
            });
        }

        // Spawned directly: the game's filth maker tracks no dirt onto bare soil.
        [Given("dirt lies at \\({int}, {int}\\)")]
        public Task Dirt(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Filth_Dirt), Cell(ctx, x, z), RequireMap(ctx));
            });
        }

        [Given("a stockpile zone covers \\({int}, {int}\\) to \\({int}, {int}\\)")]
        public Task Stockpile(PickleContext ctx, int x1, int z1, int x2, int z2)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                Cover(ctx, new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, map.zoneManager), Area(ctx, x1, z1, x2, z2));
            });
        }

        [Given("a growing zone covers \\({int}, {int}\\) to \\({int}, {int}\\)")]
        public Task GrowingZone(PickleContext ctx, int x1, int z1, int x2, int z2)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                Cover(ctx, new Zone_Growing(map.zoneManager), Area(ctx, x1, z1, x2, z2));
            });
        }

        [Then("sowing is refused at \\({int}, {int}\\)")]
        public Task SowingRefused(PickleContext ctx, int x, int z)
        {
            return OnMain(() => ctx.Assert(!SowingOffered(ctx, x, z), $"sowing is offered at ({x}, {z})"));
        }

        [Then("sowing is offered at \\({int}, {int}\\)")]
        public Task SowingIsOffered(PickleContext ctx, int x, int z)
        {
            return OnMain(() => ctx.Assert(SowingOffered(ctx, x, z), $"sowing is refused at ({x}, {z})"));
        }

        // ====================================================================================
        // Messages and wood
        // ====================================================================================

        [Given("I note the messages shown")]
        public Task NoteMessages(PickleContext ctx)
        {
            return OnMain(() => { Notes.GetOrCreateValue(ctx).Messages = MessagesAndLetters(ctx); });
        }

        [Then("no new message or letter has appeared")]
        public Task NoNewMessage(PickleContext ctx)
        {
            return OnMain(() =>
            {
                List<object> before = Notes.GetOrCreateValue(ctx).Messages;
                ctx.Require(before != null, "the messages were never noted");
                List<object> added = MessagesAndLetters(ctx).Except(before).ToList();
                ctx.Assert(added.Count == 0, "new: " + string.Join("; ", added.Select(Describe)));
            });
        }

        [Then("the wood used up is only what the {string} costs")]
        public Task OnlyCostUsed(PickleContext ctx, string defName)
        {
            return OnMain(() =>
            {
                ThingDef def = Def(ctx, defName);
                ThingDef stuff = def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null;
                int cost = def.CostListAdjusted(stuff).Where(c => c.thingDef == ThingDefOf.WoodLog).Sum(c => c.count);
                int used = BuildingSteps.WoodUsedSinceNoted(ctx);
                ctx.Assert(used == cost, $"{used} wood has been used up; a {defName} costs {cost}");
            });
        }

        [Then("the wood on the map is unchanged")]
        public Task WoodUnchanged(PickleContext ctx)
        {
            return OnMain(() =>
            {
                int used = BuildingSteps.WoodUsedSinceNoted(ctx);
                ctx.Assert(used == 0, $"{used} wood has gone since it was noted");
            });
        }

        // ====================================================================================
        // Helpers. Main thread only.
        // ====================================================================================

        private static TerrainDef Terrain(PickleContext ctx, string defName)
        {
            TerrainDef def = DefDatabase<TerrainDef>.GetNamedSilentFail(defName);
            ctx.Require(def != null, $"there is no floor \"{defName}\"");
            return def;
        }

        private static CellRect Area(PickleContext ctx, int x1, int z1, int x2, int z2)
        {
            IntVec3 from = Cell(ctx, x1, z1);
            IntVec3 to = Cell(ctx, x2, z2);
            return CellRect.FromLimits(from.x, from.z, to.x, to.z);
        }

        private static Thing OrderAt(PickleContext ctx, int x, int z)
        {
            Thing order = Cell(ctx, x, z).GetThingList(RequireMap(ctx)).FirstOrDefault(t => t is Blueprint || t is Frame);
            ctx.Require(order != null, $"nothing is ordered at ({x}, {z})");
            return order;
        }

        private static void ChangeFloor(PickleContext ctx, int x, int z, Action<TerrainGrid, IntVec3> change)
        {
            Map map = RequireMap(ctx);
            IntVec3 cell = Cell(ctx, x, z);
            TerrainDef before = cell.GetTerrain(map);
            change(map.terrainGrid, cell);
            ctx.Require(cell.GetTerrain(map) != before, $"the floor at ({x}, {z}) is still {before.defName}");
        }

        private static int WalkingCost(PickleContext ctx, CellRect area)
        {
            Map map = RequireMap(ctx);
            return area.Cells.Sum(c => map.pathing.Normal.pathGrid.CalculatedCostAt(c, false, IntVec3.Invalid));
        }

        private static void Cover(PickleContext ctx, Zone zone, CellRect area)
        {
            Map map = RequireMap(ctx);
            map.zoneManager.RegisterZone(zone);
            foreach (IntVec3 cell in area)
            {
                zone.AddCell(cell);
                ctx.Require(cell.GetZone(map) == zone, $"the zone does not cover {cell}");
            }
        }

        // Asks the game's own sowing work, with a colonist, what it would do on the tile.
        private static bool SowingOffered(PickleContext ctx, int x, int z)
        {
            Map map = RequireMap(ctx);
            IntVec3 cell = Cell(ctx, x, z);
            ctx.Require(cell.GetZone(map) is Zone_Growing, $"there is no growing zone at ({x}, {z})");
            var work = DefDatabase<WorkGiverDef>.GetNamed("GrowerSow").Worker as WorkGiver_Scanner;
            FieldInfo wanted = AccessTools.Field(typeof(WorkGiver_Grower), "wantedPlantDef");
            ctx.Require(work != null && wanted != null, "the game's sowing work was not found");

            // The work giver remembers the last zone's plant; make it look again.
            wanted.SetValue(null, null);
            Job job = work.JobOnCell(map.mapPawns.FreeColonistsSpawned.First(), cell);
            wanted.SetValue(null, null);
            return job != null && job.def == JobDefOf.Sow;
        }

        private static List<object> MessagesAndLetters(PickleContext ctx)
        {
            FieldInfo field = AccessTools.Field(typeof(Messages), "liveMessages");
            ctx.Require(field != null, "the messages on screen were not found");
            return ((System.Collections.IEnumerable)field.GetValue(null)).Cast<object>()
                .Concat(Find.LetterStack.LettersListForReading)
                .ToList();
        }

        private static string Describe(object shown)
        {
            return shown is Letter letter
                ? letter.Label.ToString()
                : AccessTools.Field(shown.GetType(), "text")?.GetValue(shown) as string ?? shown.ToString();
        }
    }
}
