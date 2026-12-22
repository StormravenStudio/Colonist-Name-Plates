using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static ColonistNamePlates.Steps.Harness;

namespace ColonistNamePlates.Steps
{
    /// <summary>
    /// The names a scenario gives to signs and pawns, and the things the sign steps find on the map.
    /// Main thread only.
    /// </summary>
    internal static class SignLookup
    {
        private sealed class Names
        {
            public readonly Dictionary<string, int> Signs = new Dictionary<string, int>();
            public readonly Dictionary<string, Pawn> Pawns = new Dictionary<string, Pawn>();

            // Pawns found by their own name, kept so they can still be named once dead or lost.
            // Loading a save makes new pawns, so they are only good for the game they came from.
            public readonly Dictionary<string, Pawn> Found = new Dictionary<string, Pawn>();
            public Game FoundIn;
        }

        private static readonly ConditionalWeakTable<PickleContext, Names> States = new ConditionalWeakTable<PickleContext, Names>();

        public static void NameSign(PickleContext ctx, string letter, Thing sign)
        {
            States.GetOrCreateValue(ctx).Signs[letter] = sign.thingIDNumber;
        }

        public static CompNameSign Sign(PickleContext ctx, string letter)
        {
            ctx.Require(States.GetOrCreateValue(ctx).Signs.TryGetValue(letter, out int id), $"the scenario has no sign \"{letter}\"");
            CompNameSign sign = Find.Maps
                .SelectMany(m => m.GetComponent<MapComponent_NameSigns>().Signs)
                .FirstOrDefault(s => s.parent.thingIDNumber == id);
            ctx.Require(sign != null, $"sign \"{letter}\" is no longer on any map");
            return sign;
        }

        public static void NamePawn(PickleContext ctx, string name, Pawn pawn)
        {
            States.GetOrCreateValue(ctx).Pawns[name] = pawn;
        }

        /// <summary>By the name the scenario first gave them: a rename keeps the first name.</summary>
        public static Pawn Pawn(PickleContext ctx, string name)
        {
            Names names = States.GetOrCreateValue(ctx);
            if (names.FoundIn != Current.Game)
            {
                names.Found.Clear();
                names.FoundIn = Current.Game;
            }

            if (!names.Pawns.TryGetValue(name, out Pawn pawn) && !names.Found.TryGetValue(name, out pawn))
            {
                pawn = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction
                    .FirstOrDefault(p => (p.Name is NameTriple triple ? triple.First : p.LabelShort) == name);
                if (pawn != null)
                {
                    names.Found[name] = pawn;
                }
            }

            ctx.Require(pawn != null, $"there is no pawn \"{name}\"");
            return pawn;
        }

        public static IntVec3 Cell(PickleContext ctx, int x, int z)
        {
            var cell = new IntVec3(x, 0, z);
            ctx.Require(cell.InBounds(RequireMap(ctx)), $"({x}, {z}) is not on the map");
            return cell;
        }

        public static ThingDef Def(PickleContext ctx, string defName)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            ctx.Require(def != null, $"there is no def \"{defName}\"");
            return def;
        }

        public static Rot4 Direction(PickleContext ctx, string word)
        {
            switch (word)
            {
                case "north": return Rot4.North;
                case "south": return Rot4.South;
                case "east": return Rot4.East;
                case "west": return Rot4.West;
                default:
                    ctx.Require(false, $"\"{word}\" is not north, south, east or west");
                    return Rot4.North;
            }
        }
    }
}
