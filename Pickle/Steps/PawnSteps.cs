using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static ColonistNamePlates.Steps.Harness;
using static ColonistNamePlates.Steps.SignLookup;

namespace ColonistNamePlates.Steps
{
    /// <summary>Moving, renaming and making pawns (contracts/test-steps.md, SignSteps).</summary>
    [PickleSteps]
    public class PawnSteps
    {
        [When("the colonist {string} is renamed with the nickname {string}")]
        public Task Rename(PickleContext ctx, string name, string nickname)
        {
            return OnMain(() =>
            {
                Pawn pawn = Pawn(ctx, name);
                var old = pawn.Name as NameTriple;
                ctx.Require(old != null, $"{name} has no three-part name");
                NamePawn(ctx, name, pawn);
                pawn.Name = new NameTriple(old.First, nickname, old.Last);
            });
        }

        [Given("the colonist {string} stands at \\({int}, {int}\\)")]
        public Task Move(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() =>
            {
                Pawn pawn = Pawn(ctx, name);
                pawn.Position = Cell(ctx, x, z);
                pawn.Notify_Teleported();
            });
        }

        [Given("a prisoner {string} is held at \\({int}, {int}\\)")]
        public Task Prisoner(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() =>
            {
                Pawn pawn = Outsider(ctx, name, x, z);
                pawn.guest.SetGuestStatus(Faction.OfPlayer, GuestStatus.Prisoner);
            });
        }

        [Given("a visitor {string} stands at \\({int}, {int}\\)")]
        public Task Visitor(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() => { Outsider(ctx, name, x, z); });
        }

        [Given("a slave {string} stands at \\({int}, {int}\\)")]
        public Task Slave(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() =>
            {
                Pawn pawn = Outsider(ctx, name, x, z);
                pawn.guest.SetGuestStatus(Faction.OfPlayer, GuestStatus.Slave);
                ctx.Require(pawn.IsSlaveOfColony, $"{name} did not become a slave of the colony");
            });
        }

        [Given("a colony animal {string} stands at \\({int}, {int}\\)")]
        public Task Animal(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() =>
            {
                PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail("Husky");
                ctx.Require(kind != null, "there is no Husky to spawn");
                Pawn animal = PawnGenerator.GeneratePawn(kind, Faction.OfPlayer);
                animal.Name = new NameSingle(name);
                GenSpawn.Spawn(animal, Cell(ctx, x, z), RequireMap(ctx));
                NamePawn(ctx, name, animal);
            });
        }

        /// <summary>A new adult of a friendly or neutral faction.</summary>
        private static Pawn Outsider(PickleContext ctx, string name, int x, int z)
        {
            Faction faction = Find.FactionManager.AllFactionsVisible
                .FirstOrDefault(f => !f.IsPlayer && f.def.humanlikeFaction && !f.HostileTo(Faction.OfPlayer));
            ctx.Require(faction != null, "there is no friendly or neutral faction");
            var request = new PawnGenerationRequest(PawnKindDefOf.Colonist, faction,
                forceGenerateNewPawn: true,
                canGeneratePawnRelations: false,
                developmentalStages: DevelopmentalStage.Adult);
            Pawn pawn = PawnGenerator.GeneratePawn(request);
            pawn.Name = new NameTriple(name, name, "Outsider");
            GenSpawn.Spawn(pawn, Cell(ctx, x, z), RequireMap(ctx));
            NamePawn(ctx, name, pawn);
            return pawn;
        }
    }
}
