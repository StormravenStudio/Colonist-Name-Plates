using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorks.Pickle;
using UnityEngine;
using Verse;

namespace ColonistNamePlates.Steps
{
    /// <summary>
    /// What the GUI was really asked to show of a wall sign's picture (contracts/test-steps.md). A
    /// test-only Harmony postfix, so that the check of a wooden backing rests on the draw itself and
    /// not on anything the mod says about it. All of it is for the main thread only.
    /// </summary>
    internal static class PictureWatch
    {
        private struct Draw
        {
            public Rect TexCoords;
            public int Frame;
        }

        // The last draw of each sign picture at each place on the screen.
        private static readonly Dictionary<(Texture, Rect), Draw> Draws = new Dictionary<(Texture, Rect), Draw>();
        private static readonly HashSet<Texture> Pictures = new HashSet<Texture>();

        private static bool patched;

        /// <summary>Starts watching. Wait some frames afterwards before reading.</summary>
        public static void Install(PickleContext ctx)
        {
            if (patched)
            {
                return;
            }

            foreach (string side in new[] { "north", "east", "south", "west" })
            {
                Texture2D picture = ContentFinder<Texture2D>.Get("ColonistNamePlates/NameSign_" + side, false);
                ctx.Require(picture != null, $"no sign picture for {side}");
                Pictures.Add(picture);
            }

            // The game's UnityEngine is UnityStubs.dll: every overload of
            // GUI.DrawTextureWithTexCoords, which Widgets.DrawTexturePart calls too, forwards to this.
            MethodInfo sink = AccessTools.Method(typeof(GUI), "DrawTextureWithTexCoordsImpl");
            // The ways from a sign's backing to it. Any of these already compiled with the next one
            // inlined would pass the patch by, so they are compiled again, from the sink upwards.
            MethodInfo[] callers =
            {
                AccessTools.Method(typeof(GUI), nameof(GUI.DrawTextureWithTexCoords),
                    new[] { typeof(Rect), typeof(Texture), typeof(Rect) }),
                AccessTools.Method(typeof(Widgets), nameof(Widgets.DrawTexturePart)),
                AccessTools.Method(typeof(SignPainter), "PaintBacking"),
                AccessTools.Method(typeof(SignPainter), nameof(SignPainter.Paint)),
            };
            ctx.Require(sink != null && callers.All(m => m != null), "the drawing methods to watch were not found");

            var harmony = new Harmony("colonistnameplates.pickle-steps.picture");
            harmony.Patch(sink, postfix: new HarmonyMethod(typeof(PictureWatch), nameof(DrawPostfix)));
            foreach (MethodInfo caller in callers)
            {
                harmony.Patch(caller, transpiler: new HarmonyMethod(typeof(PictureWatch), nameof(Unchanged)));
            }

            patched = true;
        }

        /// <summary>The part of the picture last drawn into exactly this place in the last frames, in
        /// texture coordinates from the bottom left.</summary>
        public static bool TryGetRecent(Texture picture, Rect position, out Rect texCoords)
        {
            bool found = Draws.TryGetValue((picture, position), out Draw draw) && Time.frameCount - draw.Frame <= 2;
            texCoords = found ? draw.TexCoords : default;
            return found;
        }

        private static void DrawPostfix(Rect position, Texture image, Rect texCoords)
        {
            if (image != null && Pictures.Contains(image))
            {
                Draws[(image, position)] = new Draw { TexCoords = texCoords, Frame = Time.frameCount };
            }
        }

        private static IEnumerable<CodeInstruction> Unchanged(IEnumerable<CodeInstruction> instructions)
        {
            return instructions;
        }
    }
}
