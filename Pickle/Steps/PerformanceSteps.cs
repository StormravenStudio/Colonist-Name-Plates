using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using UnityEngine;
using Verse;
using static ColonistNamePlates.Steps.Harness;
using static ColonistNamePlates.Steps.SignLookup;

namespace ColonistNamePlates.Steps
{
    /// <summary>The frame time of 100 signs in view against the same map without them
    /// (contracts/test-steps.md, PerformanceSteps; research R10).</summary>
    [PickleSteps]
    public class PerformanceSteps
    {
        private const int Rows = 5;
        private const int PerRow = 10;
        private const int RowSpacing = 4;
        private const int WarmUpFrames = 120;

        private sealed class Memory
        {
            public IntVec3 Center;
            public double? BaselineMs;
        }

        private struct Timing
        {
            /// <summary>Average time from one frame to the next.</summary>
            public double FrameMs;

            /// <summary>Average time a frame spends painting signs.</summary>
            public double PaintMs;

            /// <summary>Vertical sync stayed on, so the display paced the frames.</summary>
            public bool Synced;
        }

        private static readonly ConditionalWeakTable<PickleContext, Memory> Memories = new ConditionalWeakTable<PickleContext, Memory>();

        private static bool patched;
        private static bool timing;
        private static long paintTicks;

        // Wall signs go left of the centre, every other tile under a wall of their own; markings go
        // right of it, side by side.
        [Given("the walls for 50 name signs stand around \\({int}, {int}\\)")]
        public Task Walls(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                Memories.GetOrCreateValue(ctx).Center = Cell(ctx, x, z);
                for (int row = 0; row < Rows; row++)
                {
                    int wallZ = RowZ(z, row) + 1;
                    for (int wallX = SignX(x, 0); wallX <= SignX(x, PerRow - 1); wallX++)
                    {
                        Thing wall = ThingMaker.MakeThing(ThingDefOf.Wall, ThingDefOf.WoodLog);
                        wall.SetFaction(Faction.OfPlayer);
                        GenSpawn.Spawn(wall, Cell(ctx, wallX, wallZ), map);
                    }
                }
            });
        }

        [Given("I measure the average frame time over {int} frames at normal speed as the baseline", TimeoutSeconds = 400)]
        public async Task Baseline(PickleContext ctx, int frames)
        {
            Timing measured = await Measure(ctx, frames);
            Memories.GetOrCreateValue(ctx).BaselineMs = measured.FrameMs;
            ctx.Attach("frame-time-baseline", $"{measured.FrameMs:0.###} ms a frame over {frames} frames");
        }

        [When("50 name signs and 50 name markings are built there, each assigned and showing a skill")]
        public Task Build(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                IntVec3 center = Memories.GetOrCreateValue(ctx).Center;
                List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned.ToList();
                List<SkillDef> skills = SeveralSignsSteps.BaseSkills(ctx);
                int built = 0;
                for (int row = 0; row < Rows; row++)
                {
                    int z = RowZ(center.z, row);
                    for (int i = 0; i < PerRow; i++)
                    {
                        Fill(ctx, SignDefOf.CNP_NameSign, Cell(ctx, SignX(center.x, i), z), colonists, skills, built++);
                        Fill(ctx, SignDefOf.CNP_NameMarking, Cell(ctx, center.x + 2 + i * 2, z), colonists, skills, built++);
                    }
                }
            });
        }

        [Then("all 100 signs are in view")]
        public async Task AllInView(PickleContext ctx)
        {
            await ctx.WaitFrames(5);
            await OnMain(() =>
            {
                Map map = RequireMap(ctx);
                IReadOnlyList<CompNameSign> signs = map.GetComponent<MapComponent_NameSigns>().Signs;
                ctx.Assert(signs.Count == 100, $"there are {signs.Count} signs, not 100");
                CellRect view = Find.CameraDriver.CurrentViewRect;
                int outside = signs.Count(s => !view.Contains(s.parent.Position));
                ctx.Assert(outside == 0, $"{outside} signs are out of view");
                int unpainted = signs.Count(s => s.DrawnContents == null || s.DrawnContents.Level == null);
                ctx.Assert(unpainted == 0, $"{unpainted} signs have no name and skill painted");
            });
        }

        [Then("the average frame time over {int} frames at normal speed is at most {int} percent above the baseline", TimeoutSeconds = 400)]
        public async Task WithinBaseline(PickleContext ctx, int frames, int percent)
        {
            double? baseline = Memories.GetOrCreateValue(ctx).BaselineMs;
            ctx.Require(baseline.HasValue, "no baseline was measured");
            Timing with = await Measure(ctx, frames);

            double above = (with.FrameMs / baseline.Value - 1.0) * 100.0;
            string result = $"{with.FrameMs:0.###} ms a frame with the signs, {baseline.Value:0.###} ms without: "
                + $"{above:0.#} percent above. Painting the signs took {with.PaintMs:0.###} ms of each frame";
            if (with.Synced)
            {
                result += ". WARNING: vertical sync could not be turned off, so the display paced the frames and "
                    + "the frame time hides small costs; check it by eye on a normal screen";
            }

            ctx.Attach("frame-time-with-signs", result);
            ctx.Assert(above <= percent, result + $"; at most {percent} is allowed");
        }

        private static int RowZ(int centerZ, int row)
        {
            return centerZ + (row - Rows / 2) * RowSpacing;
        }

        private static int SignX(int centerX, int index)
        {
            return centerX - 2 - (PerRow - 1 - index) * 2;
        }

        private static void Fill(PickleContext ctx, ThingDef def, IntVec3 cell, List<Pawn> colonists, List<SkillDef> skills, int index)
        {
            AcceptanceReport report = BuildingSteps.CanPlace(ctx, def, cell, Rot4.North);
            ctx.Require(report.Accepted, $"a {def.label} can't go at ({cell.x}, {cell.z}): {report.Reason}");
            Thing thing = ThingMaker.MakeThing(def);
            thing.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(thing, cell, RequireMap(ctx), Rot4.North);
            CompNameSign sign = thing.TryGetComp<CompNameSign>();
            sign.TryAssignPawn(colonists[index % colonists.Count]);
            sign.SetSkill(skills[index % skills.Count]);
        }

        // Averages over real frames with the game running at normal speed. Vertical sync and the
        // frame cap are lifted while measuring, as far as the PC allows it.
        private static async Task<Timing> Measure(PickleContext ctx, int frames)
        {
            int vSync = 0;
            int cap = 0;
            await OnMain(() =>
            {
                RequireMap(ctx);
                PatchPaintTiming(ctx);
                vSync = QualitySettings.vSyncCount;
                cap = Application.targetFrameRate;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                Find.TickManager.CurTimeSpeed = TimeSpeed.Normal;
            });

            try
            {
                await ctx.WaitFrames(WarmUpFrames);
                var clock = new Stopwatch();
                int first = await OnMain(() =>
                {
                    ctx.Require(!Find.TickManager.Paused, "the game is paused, so it is not running at normal speed");
                    paintTicks = 0;
                    timing = true;
                    clock.Start();
                    return Time.frameCount;
                });
                await ctx.WaitFrames(frames);
                return await OnMain(() =>
                {
                    clock.Stop();
                    timing = false;
                    ctx.Require(!Find.TickManager.Paused, "the game paused while the frames were measured");
                    int drawn = Time.frameCount - first;
                    return new Timing
                    {
                        FrameMs = clock.Elapsed.TotalMilliseconds / drawn,
                        PaintMs = paintTicks * 1000.0 / Stopwatch.Frequency / drawn,
                        Synced = QualitySettings.vSyncCount != 0,
                    };
                });
            }
            finally
            {
                await OnMain(() =>
                {
                    timing = false;
                    QualitySettings.vSyncCount = vSync;
                    Application.targetFrameRate = cap;
                    Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
                });
            }
        }

        private static void PatchPaintTiming(PickleContext ctx)
        {
            if (patched)
            {
                return;
            }

            var paint = AccessTools.Method(typeof(SignPainter), nameof(SignPainter.Paint));
            ctx.Require(paint != null, "the painting method was not found");
            new Harmony("colonistnameplates.pickle-steps.timing").Patch(paint,
                prefix: new HarmonyMethod(typeof(PerformanceSteps), nameof(PaintStarts)),
                postfix: new HarmonyMethod(typeof(PerformanceSteps), nameof(PaintEnds)));
            patched = true;
        }

        private static void PaintStarts(out long __state)
        {
            __state = Stopwatch.GetTimestamp();
        }

        private static void PaintEnds(long __state)
        {
            if (timing)
            {
                paintTicks += Stopwatch.GetTimestamp() - __state;
            }
        }
    }
}
