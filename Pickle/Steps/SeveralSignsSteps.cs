using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using UnityEngine;
using Verse;
using static ColonistNamePlates.Steps.Harness;
using static ColonistNamePlates.Steps.SignLookup;

namespace ColonistNamePlates.Steps
{
    /// <summary>Many signs and colonists at once, and overlap checks on what is painted
    /// (contracts/test-steps.md, SeveralSignsSteps).</summary>
    [PickleSteps]
    public class SeveralSignsSteps
    {
        // The extra colonists stand in rows north of the north wall, clear of the signs.
        private const int CrowdMinX = 75;
        private const int CrowdMinZ = 118;
        private const int CrowdRowLength = 15;

        [Then("the drawn contents of signs {string} do not overlap")]
        public async Task DrawnApart(PickleContext ctx, string letters)
        {
            // Enough frames for the signs to be painted as they now are.
            await ctx.WaitFrames(5);
            await OnMain(() =>
            {
                string[] names = SignSteps.Split(letters);
                var drawn = new List<Rect>();
                foreach (string name in names)
                {
                    DrawnContents contents = Sign(ctx, name).DrawnContents;
                    ctx.Assert(contents != null && !contents.Name.NullOrEmpty(), $"nothing is drawn on sign \"{name}\"");
                    drawn.Add(contents.Rect);
                }

                for (int i = 0; i < drawn.Count; i++)
                {
                    for (int j = i + 1; j < drawn.Count; j++)
                    {
                        ctx.Assert(!drawn[i].Overlaps(drawn[j]),
                            $"\"{names[i]}\" {drawn[i]} and \"{names[j]}\" {drawn[j]} overlap");
                    }
                }
            });
        }

        [Given("{int} more name signs hang side by side on the wall north, starting at \\({int}, {int}\\)")]
        public Task HangRow(PickleContext ctx, int count, int x, int z)
        {
            return OnMain(() =>
            {
                for (int i = 0; i < count; i++)
                {
                    Put(ctx, SignDefOf.CNP_NameSign, Cell(ctx, x + i, z));
                }
            });
        }

        [Given("{int} more name markings lie side by side, starting at \\({int}, {int}\\)")]
        public Task LayRow(PickleContext ctx, int count, int x, int z)
        {
            return OnMain(() =>
            {
                int width = SignDefOf.CNP_NameMarking.size.x;
                for (int i = 0; i < count; i++)
                {
                    Put(ctx, SignDefOf.CNP_NameMarking, Cell(ctx, x + i * width, z));
                }
            });
        }

        [Then("the map has {int} name signs and markings")]
        public Task CountSigns(PickleContext ctx, int count)
        {
            return OnMain(() =>
            {
                int found = RequireMap(ctx).listerThings.AllThings
                    .Count(t => t is Building_NameSign || t is Building_NameMarking);
                ctx.Assert(found == count, $"the map has {found}, not {count}");
            });
        }

        [Given("the cells from \\({int}, {int}\\) to \\({int}, {int}\\) are roofed")]
        public Task Roof(PickleContext ctx, int x1, int z1, int x2, int z2)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                foreach (IntVec3 cell in CellRect.FromLimits(Cell(ctx, x1, z1), Cell(ctx, x2, z2)))
                {
                    map.roofGrid.SetRoof(cell, RoofDefOf.RoofConstructed);
                }
            });
        }

        [Given("{int} extra colonists stand in the test area")]
        public Task Crowd(PickleContext ctx, int count)
        {
            return OnMain(() =>
            {
                for (int i = 0; i < count; i++)
                {
                    Colonist(ctx, Cell(ctx, CrowdMinX + i % CrowdRowLength * 2, CrowdMinZ + i / CrowdRowLength * 2));
                }
            });
        }

        [Given("a colonist {string} stands at \\({int}, {int}\\)")]
        public Task NewColonist(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() =>
            {
                Pawn pawn = Colonist(ctx, Cell(ctx, x, z));
                pawn.Name = new NameTriple(name, name, "Newcomer");
                NamePawn(ctx, name, pawn);
            });
        }

        // ====================================================================================
        // For the look checks
        // ====================================================================================

        [Given("twelve name signs, one for each base skill, hang on the wall north, every 3 tiles from \\({int}, {int}\\), each assigned to {string}")]
        public Task TwelveSigns(PickleContext ctx, int x, int z, string name)
        {
            return OnMain(() =>
            {
                List<SkillDef> skills = BaseSkills(ctx);
                for (int i = 0; i < skills.Count; i++)
                {
                    Show(Put(ctx, SignDefOf.CNP_NameSign, Cell(ctx, x + i * 3, z)), Pawn(ctx, name), skills[i]);
                }
            });
        }

        [Given("twelve name markings, one for each base skill, lie in 3 rows of 4 around \\({int}, {int}\\), each assigned to {string}")]
        public Task TwelveMarkings(PickleContext ctx, int x, int z, string name)
        {
            return OnMain(() =>
            {
                List<SkillDef> skills = BaseSkills(ctx);
                for (int i = 0; i < skills.Count; i++)
                {
                    // Two tiles wide with one between, and a free row between the rows.
                    IntVec3 cell = Cell(ctx, x - 5 + i % 4 * 3, z + 2 - i / 4 * 2);
                    Show(Put(ctx, SignDefOf.CNP_NameMarking, cell), Pawn(ctx, name), skills[i]);
                }
            });
        }

        [Given("signs {string} are assigned to {string} and show {string}")]
        public Task AssignMany(PickleContext ctx, string letters, string names, string skill)
        {
            return OnMain(() =>
            {
                string[] signs = SignSteps.Split(letters);
                string[] pawns = SignSteps.Split(names);
                ctx.Require(signs.Length == pawns.Length, $"{signs.Length} signs and {pawns.Length} colonists");
                SkillDef def = DefDatabase<SkillDef>.GetNamedSilentFail(skill);
                ctx.Require(def != null, $"there is no skill \"{skill}\"");
                for (int i = 0; i < signs.Length; i++)
                {
                    Show(Sign(ctx, signs[i]), Pawn(ctx, pawns[i]), def);
                }
            });
        }

        /// <summary>The game's own twelve, in the order of its skill list.</summary>
        internal static List<SkillDef> BaseSkills(PickleContext ctx)
        {
            List<SkillDef> skills = DefDatabase<SkillDef>.AllDefsListForReading
                .Where(s => s.modContentPack?.IsCoreMod ?? false)
                .OrderByDescending(s => s.listOrder)
                .ToList();
            ctx.Require(skills.Count == 12, $"the game has {skills.Count} skills of its own, not 12");
            return skills;
        }

        private static void Show(CompNameSign sign, Pawn colonist, SkillDef skill)
        {
            sign.TryAssignPawn(colonist);
            sign.SetSkill(skill);
        }

        // A finished sign of the player's, facing north, where the game would allow one.
        private static CompNameSign Put(PickleContext ctx, ThingDef def, IntVec3 cell)
        {
            AcceptanceReport report = BuildingSteps.CanPlace(ctx, def, cell, Rot4.North);
            ctx.Require(report.Accepted, $"a {def.label} can't go at ({cell.x}, {cell.z}): {report.Reason}");
            Thing thing = ThingMaker.MakeThing(def);
            thing.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(thing, cell, RequireMap(ctx), Rot4.North);
            return thing.TryGetComp<CompNameSign>();
        }

        private static Pawn Colonist(PickleContext ctx, IntVec3 cell)
        {
            var request = new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer,
                forceGenerateNewPawn: true,
                canGeneratePawnRelations: false,
                developmentalStages: DevelopmentalStage.Adult);
            Pawn pawn = PawnGenerator.GeneratePawn(request);
            GenSpawn.Spawn(pawn, cell, RequireMap(ctx));
            return pawn;
        }
    }
}
