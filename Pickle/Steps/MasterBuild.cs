using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using RimWorld.Planet;
using Verse;
using static ColonistNamePlates.Steps.Harness;

namespace ColonistNamePlates.Steps
{
    /// <summary>
    /// Builds the master test map from <see cref="MasterMap"/>, and the checks shared by the build, the
    /// trial load and every scenario's load. The same approach as the studio's other mods: the game's
    /// quick test path with a fixed seed, run directly on the main thread (not as a long event, which
    /// would never start with Pickle's fast mode).
    /// </summary>
    internal static class MasterBuild
    {
        private const double MenuTimeoutSeconds = 120;
        private const double GenerationTimeoutSeconds = 270;
        private const double ControlTimeoutSeconds = 30;
        private const int ColonistTries = 500;

        private static volatile string generationError;
        private static bool wildlifeOff;

        private static CellRect AreaRect => CellRect.FromLimits(
            new IntVec3(MasterMap.AreaMin, 0, MasterMap.AreaMin), new IntVec3(MasterMap.AreaMax, 0, MasterMap.AreaMax));

        private static IntVec3 StockCell => new IntVec3(MasterMap.StockX, 0, MasterMap.StockZ);

        private static IEnumerable<IntVec3> WallCells()
        {
            for (int x = MasterMap.NorthWallMinX; x <= MasterMap.NorthWallMaxX; x++)
            {
                yield return new IntVec3(x, 0, MasterMap.NorthWallZ);
            }

            for (int z = MasterMap.EastWallMinZ; z <= MasterMap.EastWallMaxZ; z++)
            {
                yield return new IntVec3(MasterMap.EastWallX, 0, z);
            }
        }

        public static async Task BuildMap(PickleContext ctx)
        {
            if (await OnMain(() => Current.ProgramState != ProgramState.Entry || Current.Game != null))
            {
                await OnMain(() => GenScene.GoToMainMenu());
            }

            bool atMenu = await PollUntil(ctx, () =>
                Current.ProgramState == ProgramState.Entry && Current.Game == null && !LongEventHandler.AnyEventNowOrWaiting,
                MenuTimeoutSeconds);
            ctx.Require(atMenu, "building the master: the game did not get back to the main menu in time: " + await OnMain(DescribeGameState));

            generationError = null;
            await OnMain(SetUpTestGame);

            bool playing = await PollUntil(ctx, () =>
                generationError != null
                || (Current.ProgramState == ProgramState.Playing && Find.CurrentMap != null && !LongEventHandler.AnyEventNowOrWaiting),
                GenerationTimeoutSeconds, framesBetween: 10);
            ctx.Require(generationError == null, "building the master: setting up the test game failed: " + generationError);
            ctx.Require(playing, "building the master: the test game did not start in time: " + await OnMain(DescribeGameState));

            await ctx.WaitFrames(10);
            await OnMain(() =>
            {
                ctx.Require(Find.World.info.seedString == MasterMap.WorldSeedString,
                    $"building the master: the world has seed \"{Find.World.info.seedString}\", not \"{MasterMap.WorldSeedString}\"");
            });
            await QuietWhenInControl(ctx);

            // Let the drop pods land first, so nothing arrives after the map has been shaped.
            await RunUntilColonistsLanded(ctx);

            await OnMain(() => ShapeTheMap(ctx));
            await ctx.WaitFrames(5);
            await QuietWhenInControl(ctx);
            await OnMain(() =>
            {
                List<string> problems = CheckMap(Find.CurrentMap);
                ctx.Require(problems.Count == 0, "building the master: the built map does not match the definition:\n" + string.Join("\n", problems.Take(40)));
            });
        }

        /// <summary>All in one frame, so the game never sees a colony without colonists.</summary>
        private static void ShapeTheMap(PickleContext ctx)
        {
            Map map = Find.CurrentMap;
            foreach (Pawn p in map.mapPawns.AllPawnsSpawned.ToList())
            {
                p.Destroy(DestroyMode.Vanish);
            }

            // Twice: removing the first lot can leave filth or dropped contents behind.
            Clear(map, AreaRect);
            Clear(map, AreaRect);

            foreach (ThingDef def in new[] { ThingDefOf.WoodLog, ThingDefOf.Steel })
            {
                foreach (Thing t in map.listerThings.ThingsOfDef(def).ToList())
                {
                    t.Destroy(DestroyMode.Vanish);
                }
            }

            foreach (IntVec3 cell in WallCells())
            {
                Thing wall = ThingMaker.MakeThing(ThingDefOf.Wall, ThingDefOf.WoodLog);
                wall.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(wall, cell, map, WipeMode.Vanish);
            }

            PlaceStock(ctx, map, ThingDefOf.WoodLog, MasterMap.Wood);
            PlaceStock(ctx, map, ThingDefOf.Steel, MasterMap.Steel);

            foreach (TestColonist colonist in MasterMap.Colonists)
            {
                Pawn pawn = GenerateColonist(ctx, colonist);
                GenSpawn.Spawn(pawn, new IntVec3(colonist.X, 0, colonist.Z), map, WipeMode.Vanish);
                pawn.workSettings.EnableAndInitialize();
                pawn.drafter.Drafted = true;
            }

            Find.ResearchManager.ResetAllProgress();
        }

        private static void PlaceStock(PickleContext ctx, Map map, ThingDef def, int count)
        {
            int left = count;
            while (left > 0)
            {
                Thing stack = ThingMaker.MakeThing(def);
                stack.stackCount = Math.Min(left, def.stackLimit);
                left -= stack.stackCount;
                ctx.Require(GenPlace.TryPlaceThing(stack, StockCell, map, ThingPlaceMode.Near, out Thing placed),
                    $"building the master: could not place {def.defName} near {StockCell}");
                placed.SetForbidden(false, false);
            }
        }

        /// <summary>A healthy adult who can do every work type and every skill.</summary>
        private static Pawn GenerateColonist(PickleContext ctx, TestColonist colonist)
        {
            for (int i = 0; i < ColonistTries; i++)
            {
                var request = new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer,
                    forceGenerateNewPawn: true,
                    canGeneratePawnRelations: false,
                    mustBeCapableOfViolence: true,
                    fixedBiologicalAge: MasterMap.ColonistAge,
                    fixedChronologicalAge: MasterMap.ColonistAge,
                    fixedGender: colonist.Female ? Gender.Female : Gender.Male,
                    developmentalStages: DevelopmentalStage.Adult,
                    forcedXenotype: ModsConfig.BiotechActive ? XenotypeDefOf.Baseliner : null);
                Pawn pawn = PawnGenerator.GeneratePawn(request);
                if (CanDoEverything(pawn))
                {
                    pawn.Name = new NameTriple(colonist.Name, colonist.Name, colonist.LastName);
                    return pawn;
                }

                Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.Discard);
            }

            ctx.Require(false, $"building the master: no healthy, fully capable colonist in {ColonistTries} tries");
            return null;
        }

        private static bool CanDoEverything(Pawn pawn)
        {
            return !pawn.health.Downed
                && !pawn.health.hediffSet.hediffs.Any(h => h.def.isBad)
                && pawn.skills.skills.All(s => !s.TotallyDisabled)
                && !DefDatabase<WorkTypeDef>.AllDefsListForReading.Any(pawn.WorkTypeIsDisabled);
        }

        private static async Task RunUntilColonistsLanded(PickleContext ctx)
        {
            const int MaxTicks = 5000;
            const int StableTicks = 250;
            int ran = 0;
            int lastCount = -1;
            int stableFor = 0;
            while (!await OnMain(() =>
            {
                Map map = Find.CurrentMap;
                for (int i = 0; i < 60 && ran < MaxTicks; i++)
                {
                    int count = map.mapPawns.FreeColonistsSpawnedCount;
                    bool arriving = map.listerThings.AllThings.Any(IsArrivalVehicle);
                    stableFor = count > 0 && !arriving && count == lastCount ? stableFor + 1 : 0;
                    if (stableFor >= StableTicks)
                    {
                        return true;
                    }

                    lastCount = count;
                    Find.TickManager.DoSingleTick();
                    ran++;
                }

                return ran >= MaxTicks;
            }))
            {
                await ctx.WaitFrames(1);
            }
        }

        private static bool IsArrivalVehicle(Thing t)
        {
            string cls = t.def.thingClass?.Name ?? string.Empty;
            return t is Skyfaller || cls.Contains("DropPod") || cls.Contains("ActiveTransporter");
        }

        private static void SetUpTestGame()
        {
            try
            {
                Rand.PushState(MasterMap.WorldSeed);
                try
                {
                    SetupForQuickTestPlayWithSeed(MasterMap.WorldSeedString);
                    Find.GameInitData.mapSize = MasterMap.MapSize;
                    Find.GameInitData.startingSeason = Season.Summer;
                    PlanetTile tile = FindTestTile();
                    if (tile.Valid)
                    {
                        Find.GameInitData.startingTile = tile;
                    }
                }
                finally
                {
                    Rand.PopState();
                }

                PageUtility.InitGameStart();
            }
            catch (Exception ex)
            {
                generationError = ex.ToString();
                Log.Error($"{LogPrefix}setting up the test game failed: {ex}");
            }
        }

        /// <summary>RimWorld 1.7's Root_Play.SetupForQuickTestPlay with a fixed world seed.</summary>
        private static void SetupForQuickTestPlayWithSeed(string seedString)
        {
            Current.ProgramState = ProgramState.Entry;
            Game.ClearCaches();
            Current.Game = new Game();
            Current.Game.InitData = new GameInitData();
            Current.Game.Scenario = ScenarioDefOf.Crashlanded.scenario;
            Find.Scenario.PreConfigure();
            Current.Game.storyteller = new Storyteller(StorytellerDefOf.Cassandra, DifficultyDefOf.Rough);
            Current.Game.World = WorldGenerator.GenerateWorld(0.3f, seedString,
                (OverallRainfall)3, (OverallTemperature)3, (OverallPopulation)3, (LandmarkDensity)3, null, 0f);
            Find.GameInitData.ChooseRandomStartingTile();
            Find.GameInitData.mapSize = 250;
            Find.Scenario.PostIdeoChosen();
        }

        private static PlanetTile FindTestTile()
        {
            WorldGrid grid = Find.WorldGrid;
            PlanetLayer surface = grid.Surface;
            for (int i = 0; i < surface.TilesCount; i++)
            {
                PlanetTile tile = new PlanetTile(i, surface);
                Tile info = grid[tile];
                if (info.PrimaryBiome == BiomeDefOf.TemperateForest
                    && info.hilliness == Hilliness.Flat
                    && TileFinder.IsValidTileForNewSettlement(tile))
                {
                    return tile;
                }
            }

            return PlanetTile.Invalid;
        }

        /// <summary>Clears a rectangle to bare, unroofed, unfogged soil.</summary>
        private static void Clear(Map map, CellRect rect)
        {
            foreach (IntVec3 c in rect)
            {
                foreach (Thing t in c.GetThingList(map).ToList())
                {
                    if (t.Destroyed || !t.Spawned)
                    {
                        continue;
                    }

                    if (t.def.destroyable)
                    {
                        t.Destroy(DestroyMode.Vanish);
                    }
                    else
                    {
                        t.DeSpawn(DestroyMode.Vanish);
                    }
                }

                map.zoneManager.ZoneAt(c)?.RemoveCell(c);
                map.terrainGrid.SetTerrain(c, TerrainDefOf.Soil);
                map.roofGrid.SetRoof(c, null);
                map.fogGrid.Unfog(c);
            }
        }

        /// <summary>
        /// Waits until the player has control, then pauses, stops incidents and wildlife, and closes
        /// dialogs. After a load the screen fades in, and until it has, the game silently ignores a
        /// pause request. The fade is queued as a long event of its own and doesn't count as fading
        /// while that event waits, so both have to be over.
        /// </summary>
        public static async Task QuietWhenInControl(PickleContext ctx)
        {
            bool quieted = await PollUntil(ctx, () =>
            {
                if (LongEventHandler.AnyEventNowOrWaiting || Current.ProgramState != ProgramState.Playing
                    || Find.CurrentMap == null || !Current.Game.PlayerHasControl)
                {
                    return false;
                }

                // In the same main-thread callback, so nothing can take control away in between.
                QuietTheGame();
                return true;
            }, ControlTimeoutSeconds, framesBetween: 2);
            if (!quieted)
            {
                ctx.Require(false, $"the game could not be paused: the player did not get control within {ControlTimeoutSeconds} seconds: "
                    + await OnMain(DescribeGameState));
            }
        }

        private static void QuietTheGame()
        {
            TurnOffWildlife();
            Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
            Find.Storyteller.storytellerComps.Clear();
            Find.Storyteller.incidentQueue.Clear();
            CloseDialogs();
        }

        /// <summary>
        /// The test area must hold only what the scenarios put there, but tests run thousands of
        /// ticks: switch off the game's wild plant and animal spawners for the test session.
        /// </summary>
        private static void TurnOffWildlife()
        {
            if (wildlifeOff)
            {
                return;
            }

            var plants = AccessTools.Method(typeof(WildPlantSpawner), nameof(WildPlantSpawner.WildPlantSpawnerTick));
            var animals = AccessTools.Method(typeof(WildAnimalSpawner), nameof(WildAnimalSpawner.WildAnimalSpawnerTick));
            if (plants == null || animals == null)
            {
                throw new InvalidOperationException("the game's wild plant or animal spawner was not found");
            }

            var harmony = new Harmony("colonistnameplates.pickle-steps.wildlife");
            var skip = new HarmonyMethod(typeof(MasterBuild), nameof(SkipSpawner));
            harmony.Patch(plants, prefix: skip);
            harmony.Patch(animals, prefix: skip);
            wildlifeOff = true;
        }

        private static bool SkipSpawner() => false;

        /// <summary>Everything the definition promises about the map. Empty means it matches.</summary>
        public static List<string> CheckMap(Map map)
        {
            var problems = new List<string>();
            if (map == null)
            {
                problems.Add("there is no current map");
                return problems;
            }

            if (map.Size.x != MasterMap.MapSize || map.Size.z != MasterMap.MapSize)
            {
                problems.Add($"the map is {map.Size.x} by {map.Size.z}");
                return problems;
            }

            if (!Find.TickManager.Paused)
            {
                problems.Add("the game is not paused");
            }

            CheckColonists(map, problems);
            CheckArea(map, problems);
            CheckStock(map, ThingDefOf.WoodLog, MasterMap.Wood, problems);
            CheckStock(map, ThingDefOf.Steel, MasterMap.Steel, problems);

            List<string> researched = DefDatabase<ResearchProjectDef>.AllDefsListForReading
                .Where(r => Find.ResearchManager.GetProgress(r) > 0f)
                .Select(r => r.defName)
                .ToList();
            if (researched.Count > 0)
            {
                problems.Add("research has been done: " + string.Join(", ", researched));
            }

            return problems;
        }

        private static void CheckColonists(Map map, List<string> problems)
        {
            List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned.ToList();
            foreach (TestColonist expected in MasterMap.Colonists)
            {
                Pawn p = colonists.FirstOrDefault(c => c.Name?.ToStringShort == expected.Name);
                if (p == null)
                {
                    problems.Add($"colonist {expected.Name} is not on the map");
                    continue;
                }

                if (!p.Drafted || p.Position != new IntVec3(expected.X, 0, expected.Z))
                {
                    problems.Add($"colonist {expected.Name} is not drafted at ({expected.X}, {expected.Z})");
                }

                if (!p.DevelopmentalStage.Adult() || !CanDoEverything(p))
                {
                    problems.Add($"colonist {expected.Name} is not a healthy adult who can do everything");
                }
            }

            int others = map.mapPawns.AllPawnsSpawned.Count - MasterMap.Colonists.Length;
            if (others > 0)
            {
                problems.Add($"{others} other pawn(s) on the map");
            }
        }

        private static void CheckArea(Map map, List<string> problems)
        {
            var walls = new HashSet<IntVec3>(WallCells());
            var wrong = new List<string>();
            foreach (IntVec3 c in AreaRect)
            {
                List<Thing> things = c.GetThingList(map);
                if (walls.Contains(c))
                {
                    if (!things.Any(t => t.def == ThingDefOf.Wall && t.Stuff == ThingDefOf.WoodLog))
                    {
                        wrong.Add($"{c}: no wooden wall");
                    }
                }
                else
                {
                    // Motes are passing effects, such as a chat bubble over a colonist, not
                    // things on the map.
                    Thing extra = things.FirstOrDefault(t => !(t is Pawn) && !(t is Mote) && !IsStock(t));
                    if (extra != null)
                    {
                        wrong.Add($"{c}: {extra.def.defName}");
                    }
                }

                if (c.GetTerrain(map) != TerrainDefOf.Soil || c.Roofed(map) || c.Fogged(map) || map.zoneManager.ZoneAt(c) != null)
                {
                    wrong.Add($"{c}: not bare, unroofed, unfogged soil");
                }
            }

            if (wrong.Count > 0)
            {
                problems.Add($"{wrong.Count} problem(s) in the test area: " + string.Join("; ", wrong.Take(10)));
            }
        }

        private static bool IsStock(Thing t)
        {
            return (t.def == ThingDefOf.WoodLog || t.def == ThingDefOf.Steel)
                && t.Position.InHorDistOf(StockCell, MasterMap.StockRadius);
        }

        private static void CheckStock(Map map, ThingDef def, int expected, List<string> problems)
        {
            List<Thing> stacks = map.listerThings.ThingsOfDef(def);
            int count = stacks.Sum(t => t.stackCount);
            if (count != expected || stacks.Any(t => !IsStock(t)))
            {
                problems.Add($"expected {expected} {def.defName} around {StockCell}, found {count} on the map");
            }
        }

        /// <summary>Closes dialogs that block play, leaving the test runner's own windows alone.</summary>
        public static void CloseDialogs()
        {
            foreach (Window w in Find.WindowStack.Windows.ToList())
            {
                if (!(w.GetType().Namespace ?? string.Empty).StartsWith("RimWorks", StringComparison.Ordinal)
                    && (w.layer == WindowLayer.Dialog || w is Dialog_NodeTree || w is Dialog_MessageBox))
                {
                    Find.WindowStack.TryRemove(w, false);
                }
            }
        }

        public static string DescribeGameState()
        {
            return $"program state {Current.ProgramState}, game {(Current.Game == null ? "none" : "exists")}, "
                + $"long event running or waiting {LongEventHandler.AnyEventNowOrWaiting}, screen fading {ScreenFader.IsFading()}";
        }
    }
}
