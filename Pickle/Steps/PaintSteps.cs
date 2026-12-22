using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using UnityEngine;
using Verse;
using static ColonistNamePlates.Steps.Harness;
using static ColonistNamePlates.Steps.SignLookup;

namespace ColonistNamePlates.Steps
{
    /// <summary>
    /// How signs are painted and outlined (contracts/test-steps.md, PaintSteps). Test-only Harmony
    /// postfixes watch the mod's painting and the game's outline drawing, so the mod itself needs no
    /// hooks for this.
    /// </summary>
    [PickleSteps]
    public class PaintSteps
    {
        private const float WidthTolerance = 1f;

        /// <summary>A drawing this many frames old still counts as happening now.</summary>
        private const int FreshFrames = 2;

        private sealed class Painting
        {
            public float Alpha;
            public int Frame;
        }

        private sealed class Widths
        {
            public readonly Dictionary<string, float> Noted = new Dictionary<string, float>();
        }

        private static readonly ConditionalWeakTable<CompNameSign, Painting> Paintings = new ConditionalWeakTable<CompNameSign, Painting>();
        private static readonly ConditionalWeakTable<PickleContext, Widths> Notes = new ConditionalWeakTable<PickleContext, Widths>();

        // The last frame in which each set of cells had its edges drawn.
        private static readonly Dictionary<string, int> EdgeFrames = new Dictionary<string, int>();

        private static bool patched;

        [Then("sign {string} is painted at full strength")]
        public Task FullStrength(PickleContext ctx, string letter)
        {
            return AssertAlpha(ctx, letter, 1f);
        }

        [Then("sign {string} is painted faded")]
        public Task Faded(PickleContext ctx, string letter)
        {
            return AssertAlpha(ctx, letter, SignConstants.PawnFadeAlpha);
        }

        [Given("I note how wide sign {string} is painted")]
        public async Task NoteWidth(PickleContext ctx, string letter)
        {
            await ctx.WaitFrames(5);
            await OnMain(() => { Notes.GetOrCreateValue(ctx).Noted[letter] = PaintedWidth(ctx, letter); });
        }

        [Then("sign {string} is painted narrower than noted")]
        public async Task Narrower(PickleContext ctx, string letter)
        {
            await ctx.WaitFrames(5);
            await OnMain(() =>
            {
                float noted = NotedWidth(ctx, letter);
                float now = PaintedWidth(ctx, letter);
                ctx.Assert(now < noted - WidthTolerance, $"sign \"{letter}\" is {now} wide; it was {noted}");
            });
        }

        [Then("sign {string} is painted as wide as noted")]
        public async Task AsWide(PickleContext ctx, string letter)
        {
            await ctx.WaitFrames(5);
            await OnMain(() =>
            {
                float noted = NotedWidth(ctx, letter);
                float now = PaintedWidth(ctx, letter);
                ctx.Assert(Mathf.Abs(now - noted) <= WidthTolerance, $"sign \"{letter}\" is {now} wide; it was {noted}");
            });
        }

        [Then("the outline of sign {string} is drawn on top")]
        public Task OutlineDrawn(PickleContext ctx, string letter)
        {
            return AssertOutline(ctx, letter, true);
        }

        [Then("the outline of sign {string} is not drawn on top")]
        public Task OutlineNotDrawn(PickleContext ctx, string letter)
        {
            return AssertOutline(ctx, letter, false);
        }

        // ====================================================================================
        // Watching
        // ====================================================================================

        private static void Patch(PickleContext ctx)
        {
            if (patched)
            {
                return;
            }

            MethodInfo paint = AccessTools.Method(typeof(SignPainter), nameof(SignPainter.Paint));
            // The overload the others end up in.
            MethodInfo edges = AccessTools.GetDeclaredMethods(typeof(GenDraw))
                .FirstOrDefault(m => m.Name == nameof(GenDraw.DrawFieldEdges)
                    && m.GetParameters().Any(p => p.ParameterType == typeof(Color)));
            ctx.Require(paint != null && edges != null, "the painting methods to watch were not found");

            var harmony = new Harmony("colonistnameplates.pickle-steps.paint");
            harmony.Patch(paint, postfix: new HarmonyMethod(typeof(PaintSteps), nameof(PaintPostfix)));
            harmony.Patch(edges, postfix: new HarmonyMethod(typeof(PaintSteps), nameof(EdgesPostfix)));
            patched = true;
        }

        private static void PaintPostfix(CompNameSign sign, float alpha)
        {
            Painting painting = Paintings.GetOrCreateValue(sign);
            painting.Alpha = alpha;
            painting.Frame = Time.frameCount;
        }

        private static void EdgesPostfix(List<IntVec3> cells)
        {
            EdgeFrames[Key(cells)] = Time.frameCount;
        }

        private static string Key(IEnumerable<IntVec3> cells)
        {
            return string.Join(";", cells.OrderBy(c => c.x).ThenBy(c => c.z).Select(c => $"{c.x},{c.z}"));
        }

        // ====================================================================================
        // Helpers
        // ====================================================================================

        private static async Task AssertAlpha(PickleContext ctx, string letter, float alpha)
        {
            await OnMain(() => Patch(ctx));
            await ctx.WaitFrames(5);
            await OnMain(() =>
            {
                CompNameSign sign = Sign(ctx, letter);
                ctx.Assert(sign.DrawnContents != null && Paintings.TryGetValue(sign, out Painting painting)
                    && Time.frameCount - painting.Frame <= FreshFrames, $"sign \"{letter}\" is not being painted");
                Paintings.TryGetValue(sign, out Painting now);
                ctx.Assert(Mathf.Approximately(now.Alpha, alpha), $"sign \"{letter}\" is painted at opacity {now.Alpha}, not {alpha}");
            });
        }

        private static async Task AssertOutline(PickleContext ctx, string letter, bool drawn)
        {
            await OnMain(() => Patch(ctx));
            await ctx.WaitFrames(5);
            await OnMain(() =>
            {
                string key = Key(Sign(ctx, letter).parent.OccupiedRect().Cells);
                bool fresh = EdgeFrames.TryGetValue(key, out int frame) && Time.frameCount - frame <= FreshFrames;
                ctx.Assert(fresh == drawn, $"the outline of sign \"{letter}\" is {(fresh ? "" : "not ")}drawn on top");
            });
        }

        private static float PaintedWidth(PickleContext ctx, string letter)
        {
            DrawnContents drawn = Sign(ctx, letter).DrawnContents;
            ctx.Assert(drawn != null && !drawn.Name.NullOrEmpty(), $"nothing is drawn on sign \"{letter}\"");
            return drawn.Rect.width;
        }

        private static float NotedWidth(PickleContext ctx, string letter)
        {
            ctx.Require(Notes.GetOrCreateValue(ctx).Noted.TryGetValue(letter, out float width),
                $"the width of sign \"{letter}\" was never noted");
            return width;
        }
    }
}
