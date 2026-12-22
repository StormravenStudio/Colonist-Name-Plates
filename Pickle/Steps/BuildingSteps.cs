using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using Verse.AI;
using static ColonistNamePlates.Steps.Harness;
using static ColonistNamePlates.Steps.SignLookup;

namespace ColonistNamePlates.Steps
{
    /// <summary>Placing, building, damaging and taking down, and what the defs promise
    /// (contracts/test-steps.md, SignSteps).</summary>
    [PickleSteps]
    public class BuildingSteps
    {
        private const int TicksPerFrame = 200;
        private const int MaxJobTicks = 40000;

        private sealed class Wood
        {
            public int? Noted;
        }

        private static readonly ConditionalWeakTable<PickleContext, Wood> WoodNotes = new ConditionalWeakTable<PickleContext, Wood>();

        // ====================================================================================
        // Placing
        // ====================================================================================

        [Given("a name sign {string} hangs on the wall {word} of \\({int}, {int}\\)")]
        public Task HangSign(PickleContext ctx, string letter, string direction, int x, int z)
        {
            return OnMain(() =>
            {
                IntVec3 cell = Cell(ctx, x, z);
                Rot4 rot = Direction(ctx, direction);
                ThingDef def = SignDefOf.CNP_NameSign;
                AcceptanceReport report = CanPlace(ctx, def, cell, rot);
                ctx.Require(report.Accepted, $"a name sign can't hang at ({x}, {z}): {report.Reason}");

                Thing sign = ThingMaker.MakeThing(def);
                sign.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(sign, cell, RequireMap(ctx), rot);
                NameSign(ctx, letter, sign);
            });
        }

        [Then("a name sign can be placed on the wall {word} of \\({int}, {int}\\)")]
        public Task CanHang(PickleContext ctx, string direction, int x, int z)
        {
            return OnMain(() =>
            {
                AcceptanceReport report = CanPlace(ctx, SignDefOf.CNP_NameSign, Cell(ctx, x, z), Direction(ctx, direction));
                ctx.Assert(report.Accepted, $"refused: {report.Reason}");
            });
        }

        [Then("a name sign cannot be placed at \\({int}, {int}\\) in any direction, and a reason is given")]
        public Task CannotHang(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                for (int i = 0; i < 4; i++)
                {
                    Rot4 rot = new Rot4(i);
                    AcceptanceReport report = CanPlace(ctx, SignDefOf.CNP_NameSign, Cell(ctx, x, z), rot);
                    ctx.Assert(!report.Accepted, $"a name sign can be placed at ({x}, {z}) facing {rot.ToStringHuman()}");
                    ctx.Assert(!report.Reason.NullOrEmpty(), $"no reason is given at ({x}, {z}) facing {rot.ToStringHuman()}");
                }
            });
        }

        [Then("a {string} can be ordered at \\({int}, {int}\\)")]
        public Task CanOrder(PickleContext ctx, string defName, int x, int z)
        {
            return OnMain(() =>
            {
                AcceptanceReport report = CanPlace(ctx, Def(ctx, defName), Cell(ctx, x, z), Rot4.North);
                ctx.Assert(report.Accepted, $"a {defName} can't be ordered at ({x}, {z}): {report.Reason}");
            });
        }

        [When("I order a {string} at \\({int}, {int}\\)")]
        public Task Order(PickleContext ctx, string defName, int x, int z)
        {
            return OnMain(() => PlaceOrder(ctx, Def(ctx, defName), Cell(ctx, x, z), Rot4.North));
        }

        [When("I order a name sign on the wall {word} of \\({int}, {int}\\)")]
        public Task OrderSign(PickleContext ctx, string direction, int x, int z)
        {
            return OnMain(() => PlaceOrder(ctx, SignDefOf.CNP_NameSign, Cell(ctx, x, z), Direction(ctx, direction)));
        }

        [Given("the sign at \\({int}, {int}\\) is called {string}")]
        public Task CallSign(PickleContext ctx, int x, int z, string letter)
        {
            return OnMain(() =>
            {
                Thing sign = Cell(ctx, x, z).GetThingList(RequireMap(ctx)).FirstOrDefault(t => t.TryGetComp<CompNameSign>() != null);
                ctx.Require(sign != null, $"there is no sign at ({x}, {z})");
                NameSign(ctx, letter, sign);
            });
        }

        [Given("a finished {string} is put at \\({int}, {int}\\)")]
        public Task PutBuilding(PickleContext ctx, string defName, int x, int z)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                IntVec3 cell = Cell(ctx, x, z);
                ThingDef def = Def(ctx, defName);
                Thing thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
                thing.SetFaction(Faction.OfPlayer);
                List<CompNameSign> signs = map.GetComponent<MapComponent_NameSigns>().Signs.ToList();
                GenSpawn.Spawn(thing, cell, map, Rot4.North);
                ctx.Require(signs.All(s => s.parent.Spawned), $"putting a {defName} at ({x}, {z}) removed a sign");
            });
        }

        // On the loaded map only; the master save is not written.
        [Given("the wall from \\({int}, {int}\\) to \\({int}, {int}\\) is made of {string}")]
        public Task WallStuff(PickleContext ctx, int x1, int z1, int x2, int z2, string stuffName)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                CellRect cells = CellRect.FromLimits(Cell(ctx, x1, z1), Cell(ctx, x2, z2));
                ThingDef stuff = Def(ctx, stuffName);
                ctx.Require(stuff.IsStuff && stuff.stuffProps.CanMake(ThingDefOf.Wall), $"a wall can't be made of {stuffName}");
                // Taking a wall away takes its signs with it.
                ctx.Require(!map.GetComponent<MapComponent_NameSigns>().Signs
                        .Any(s => s.parent is Building_NameSign sign && cells.Contains(sign.WallCell)),
                    $"a sign already hangs on the wall from ({x1}, {z1}) to ({x2}, {z2})");

                List<Building> walls = cells.Cells.Select(c => c.GetEdifice(map))
                    .Where(b => b != null && b.def == ThingDefOf.Wall).ToList();
                ctx.Require(walls.Count > 0, $"there is no wall from ({x1}, {z1}) to ({x2}, {z2})");
                foreach (Building old in walls)
                {
                    Thing wall = ThingMaker.MakeThing(ThingDefOf.Wall, stuff);
                    wall.SetFaction(old.Faction);
                    // Spawning over a wall takes the old one away.
                    GenSpawn.Spawn(wall, old.Position, map);
                }
            });
        }

        // ====================================================================================
        // Work by a real colonist
        // ====================================================================================

        [When("the colonist {string} builds the order at \\({int}, {int}\\)", TimeoutSeconds = 500)]
        public async Task Build(PickleContext ctx, string name, int x, int z)
        {
            Frame frame = null;
            BuildableDef building = null;
            await OnMain(() =>
            {
                Map map = RequireMap(ctx);
                IntVec3 cell = Cell(ctx, x, z);
                Pawn pawn = Pawn(ctx, name);
                Thing order = cell.GetThingList(map).FirstOrDefault(t => t is Blueprint || t is Frame);
                ctx.Require(order != null, $"nothing is ordered at ({x}, {z})");

                frame = order as Frame;
                if (frame == null)
                {
                    bool replaced = ((Blueprint)order).TryReplaceWithSolidThing(pawn, out Thing created, out bool _);
                    frame = created as Frame;
                    ctx.Require(replaced && frame != null, $"the order at ({x}, {z}) did not become a frame");
                }

                building = frame.def.entityDefToBuild;
                DeliverMaterials(ctx, map, frame);
                // A botched construction would return the order; a master builder never botches.
                pawn.skills.GetSkill(SkillDefOf.Construction).Level = 20;
            });

            await Work(ctx, name, () => frame, JobDefOf.FinishFrame, () => !frame.Spawned);
            await OnMain(() => ctx.Require(
                building is TerrainDef
                    ? Cell(ctx, x, z).GetTerrain(RequireMap(ctx)) == building
                    : Cell(ctx, x, z).GetThingList(RequireMap(ctx)).Any(t => t.def == building),
                $"the frame at ({x}, {z}) is gone, but no {building.defName} stands there"));
        }

        [When("the colonist {string} deconstructs sign {string}", TimeoutSeconds = 500)]
        public async Task Deconstruct(PickleContext ctx, string name, string letter)
        {
            Thing sign = null;
            await OnMain(() =>
            {
                sign = Sign(ctx, letter).parent;
                RequireMap(ctx).designationManager.AddDesignation(new Designation(sign, DesignationDefOf.Deconstruct));
            });
            await Work(ctx, name, () => sign, JobDefOf.Deconstruct, () => sign.Destroyed);
        }

        /// <summary>Orders the colonist to do the job and runs the game until it is done.</summary>
        private static async Task Work(PickleContext ctx, string name, Func<Thing> target, JobDef jobDef, Func<bool> done)
        {
            int ran = 0;
            int orders = 0;
            while (!await OnMain(() =>
            {
                Pawn pawn = Pawn(ctx, name);
                for (int i = 0; i < TicksPerFrame && !done(); i++)
                {
                    if (pawn.CurJobDef != jobDef)
                    {
                        ctx.Require(orders++ < 5, $"{name} keeps dropping the job {jobDef.defName}; now doing {pawn.CurJobDef?.defName}");
                        pawn.drafter.Drafted = false;
                        ctx.Require(pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(jobDef, target()), JobTag.Misc),
                            $"{name} would not take the job {jobDef.defName}");
                    }

                    Find.TickManager.DoSingleTick();
                    ran++;
                }

                return done();
            }))
            {
                ctx.Require(ran < MaxJobTicks, $"{name} did not finish the job {jobDef.defName} in {MaxJobTicks} ticks");
                await ctx.WaitFrames(1);
            }

            await OnMain(() => { Pawn(ctx, name).drafter.Drafted = true; });
            await ctx.WaitFrames(1);
        }

        internal static void DeliverMaterials(PickleContext ctx, Map map, Frame frame)
        {
            foreach (ThingDefCountClass cost in frame.def.entityDefToBuild.CostListAdjusted(frame.Stuff))
            {
                int left = cost.count;
                while (left > 0)
                {
                    Thing stack = map.listerThings.ThingsOfDef(cost.thingDef).FirstOrDefault(t => t.Spawned);
                    ctx.Require(stack != null, $"not enough {cost.thingDef.defName} on the map to build with");
                    Thing part = stack.SplitOff(Math.Min(left, stack.stackCount));
                    left -= part.stackCount;
                    ctx.Require(frame.resourceContainer.TryAdd(part), $"the frame would not take {cost.thingDef.defName}");
                }
            }
        }

        // ====================================================================================
        // What is on a tile
        // ====================================================================================

        [Then("the cell \\({int}, {int}\\) holds a {string}")]
        public Task Holds(PickleContext ctx, int x, int z, string defName)
        {
            return OnMain(() =>
            {
                List<Thing> things = Cell(ctx, x, z).GetThingList(RequireMap(ctx));
                ctx.Assert(things.Any(t => t.def.defName == defName),
                    $"({x}, {z}) holds: {string.Join(", ", things.Select(t => t.def.defName))}");
            });
        }

        [Then("the cell \\({int}, {int}\\) holds no {string}")]
        public Task HoldsNo(PickleContext ctx, int x, int z, string defName)
        {
            return OnMain(() => ctx.Assert(
                Cell(ctx, x, z).GetThingList(RequireMap(ctx)).All(t => t.def.defName != defName),
                $"({x}, {z}) still holds a {defName}"));
        }

        [Then("the cell \\({int}, {int}\\) is standable with no added walking cost")]
        public Task Walkable(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                IntVec3 cell = Cell(ctx, x, z);
                ctx.Assert(cell.Standable(map), $"({x}, {z}) is not standable");
                int cost = map.pathing.Normal.pathGrid.CalculatedCostAt(cell, false, IntVec3.Invalid);
                int bare = cell.GetTerrain(map).pathCost;
                ctx.Assert(cost == bare, $"walking over ({x}, {z}) costs {cost}; the bare floor costs {bare}");
            });
        }

        [When("the wall at \\({int}, {int}\\) is destroyed")]
        public Task DestroyWall(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                Building wall = Cell(ctx, x, z).GetEdifice(RequireMap(ctx));
                ctx.Require(wall != null && wall.def == ThingDefOf.Wall, $"there is no wall at ({x}, {z})");
                wall.Destroy(DestroyMode.KillFinalize);
            });
        }

        // ====================================================================================
        // Wood
        // ====================================================================================

        [Given("I note the wood on the map")]
        public Task NoteWood(PickleContext ctx)
        {
            return OnMain(() => { WoodNotes.GetOrCreateValue(ctx).Noted = WoodOnMap(ctx); });
        }

        [Then("exactly {int} wood has been used up")]
        public Task WoodUsed(PickleContext ctx, int count)
        {
            return OnMain(() =>
            {
                int? noted = WoodNotes.GetOrCreateValue(ctx).Noted;
                ctx.Require(noted.HasValue, "the wood was never noted");
                int used = noted.Value - WoodOnMap(ctx);
                ctx.Assert(used == count, $"{used} wood has been used up, not {count}");
            });
        }

        /// <summary>What "I note the wood on the map" saw, less what is there now.</summary>
        internal static int WoodUsedSinceNoted(PickleContext ctx)
        {
            int? noted = WoodNotes.GetOrCreateValue(ctx).Noted;
            ctx.Require(noted.HasValue, "the wood was never noted");
            return noted.Value - WoodOnMap(ctx);
        }

        private static int WoodOnMap(PickleContext ctx)
        {
            return RequireMap(ctx).listerThings.ThingsOfDef(ThingDefOf.WoodLog).Sum(t => t.stackCount);
        }

        // ====================================================================================
        // Damage
        // ====================================================================================

        [Then("sign {string} is flammable")]
        public Task Flammable(PickleContext ctx, string letter)
        {
            return OnMain(() => ctx.Assert(Sign(ctx, letter).parent.GetStatValue(StatDefOf.Flammability) > 0f,
                $"sign \"{letter}\" is not flammable"));
        }

        [When("sign {string} takes {int} damage")]
        public Task Damage(PickleContext ctx, string letter, int amount)
        {
            return OnMain(() => { Sign(ctx, letter).parent.TakeDamage(new DamageInfo(DamageDefOf.Blunt, amount)); });
        }

        [Then("sign {string} has lost hit points")]
        public Task LostHitPoints(PickleContext ctx, string letter)
        {
            return OnMain(() =>
            {
                Thing sign = Sign(ctx, letter).parent;
                ctx.Assert(sign.HitPoints < sign.MaxHitPoints, $"sign \"{letter}\" has {sign.HitPoints} of {sign.MaxHitPoints} hit points");
            });
        }

        [When("sign {string} is destroyed by damage")]
        public Task DestroyByDamage(PickleContext ctx, string letter)
        {
            return OnMain(() =>
            {
                Thing sign = Sign(ctx, letter).parent;
                sign.TakeDamage(new DamageInfo(DamageDefOf.Blunt, 10000f));
                ctx.Assert(sign.Destroyed, $"sign \"{letter}\" survived the damage");
            });
        }

        // ====================================================================================
        // What the defs promise
        // ====================================================================================

        [Then("the build menu tab {string} offers {string}")]
        public Task MenuOffers(PickleContext ctx, string tab, string defName)
        {
            return OnMain(() =>
            {
                RequireMap(ctx);
                DesignationCategoryDef category = DefDatabase<DesignationCategoryDef>.GetNamedSilentFail(tab);
                ctx.Require(category != null, $"there is no build menu tab \"{tab}\"");
                ctx.Assert(category.AllResolvedDesignators.OfType<Designator_Build>()
                        .Any(d => d.PlacingDef.defName == defName && d.Visible),
                    $"the tab \"{tab}\" does not offer {defName}");
            });
        }

        [Then("def {string} needs no research")]
        public Task NoResearch(PickleContext ctx, string defName)
        {
            return OnMain(() => ctx.Assert(Def(ctx, defName).researchPrerequisites.NullOrEmpty(), $"{defName} needs research"));
        }

        [Then("def {string} costs exactly {int} {string}")]
        public Task Costs(PickleContext ctx, string defName, int count, string resource)
        {
            return OnMain(() =>
            {
                ThingDef def = Def(ctx, defName);
                List<ThingDefCountClass> costs = def.costList ?? new List<ThingDefCountClass>();
                ctx.Assert(def.costStuffCount == 0 && costs.Count == 1 && costs[0].thingDef.defName == resource && costs[0].count == count,
                    $"{defName} costs {string.Join(", ", costs.Select(c => $"{c.count} {c.thingDef.defName}"))} and {def.costStuffCount} of its material");
            });
        }

        [Then("def {string} gives no beauty and no stat bonus")]
        public Task NoBonus(PickleContext ctx, string defName)
        {
            return OnMain(() =>
            {
                ThingDef def = Def(ctx, defName);
                foreach (StatDef stat in new[] { StatDefOf.Beauty, StatDefOf.BeautyOutdoors, StatDefOf.Comfort })
                {
                    float value = def.GetStatValueAbstract(stat);
                    float none = stat == StatDefOf.Comfort ? stat.defaultBaseValue : 0f;
                    ctx.Assert(value == none, $"{defName} has {stat.defName} {value}");
                }

                ctx.Assert(def.equippedStatOffsets.NullOrEmpty(), $"{defName} has stat offsets");
                ctx.Assert(def.comps.All(c => !(c is CompProperties_Facility)), $"{defName} is a facility that boosts other things");
            });
        }

        // ====================================================================================
        // Helpers
        // ====================================================================================

        internal static AcceptanceReport CanPlace(PickleContext ctx, BuildableDef def,IntVec3 cell, Rot4 rot)
        {
            ThingDef stuff = def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null;
            return GenConstruct.CanPlaceBlueprintAt(def, cell, rot, RequireMap(ctx), false, null, null, stuff);
        }

        internal static void PlaceOrder(PickleContext ctx, BuildableDef def,IntVec3 cell, Rot4 rot)
        {
            AcceptanceReport report = CanPlace(ctx, def, cell, rot);
            ctx.Require(report.Accepted, $"a {def.defName} can't be ordered at {cell}: {report.Reason}");
            ThingDef stuff = def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null;
            GenConstruct.PlaceBlueprintForBuild(def, cell, RequireMap(ctx), rot, Faction.OfPlayer, stuff);
        }
    }
}
