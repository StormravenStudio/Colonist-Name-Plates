using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Xml;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using RimWorld.Planet;
using Verse;
using static ColonistNamePlates.Steps.Harness;
using static ColonistNamePlates.Steps.SignLookup;

namespace ColonistNamePlates.Steps
{
    /// <summary>Colonists leaving, returning, dying and being lost, and what their signs make of it
    /// (contracts/test-steps.md, WhereaboutsSteps). Each change is made the way the game makes it.</summary>
    [PickleSteps]
    public class WhereaboutsSteps
    {
        /// <summary>A small second base is enough, and quicker to generate.</summary>
        private const int SecondMapSize = 75;

        private const int LentTicks = 600000;
        private const string MissingPawnId = "Thing_Human999999999";

        private sealed class Held
        {
            public string Skill;
            public int Colonist;
            public SignState State;
        }

        private sealed class Memory
        {
            public Map SecondMap;
            public readonly Dictionary<string, Quest> Lodgers = new Dictionary<string, Quest>();
            public Dictionary<int, Held> Noted;
        }

        private static readonly ConditionalWeakTable<PickleContext, Memory> Memories = new ConditionalWeakTable<PickleContext, Memory>();

        // ====================================================================================
        // Caravans and other maps
        // ====================================================================================

        [When("{string} leaves the map in a caravan")]
        public Task LeaveInCaravan(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Pawn(ctx, name);
                ctx.Require(pawn.Spawned, $"{name} is not on a map");
                PlanetTile tile = pawn.Map.Tile;
                pawn.DeSpawn();
                CaravanMaker.MakeCaravan(new[] { pawn }, Faction.OfPlayer, tile, true);
                ctx.Require(pawn.IsCaravanMember(), $"{name} did not join a caravan");
            });
        }

        [When("{string} comes home from the caravan")]
        public Task ComeHome(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Pawn(ctx, name);
                Caravan caravan = pawn.GetCaravan();
                ctx.Require(caravan != null, $"{name} is not in a caravan");
                Map map = RequireMap(ctx);
                CaravanEnterMapUtility.Enter(caravan, map, p => CellFinder.RandomClosewalkCellNear(HomeCell(), map, 4));
                ctx.Require(pawn.Spawned && pawn.Map == map, $"{name} did not come back to the map");
            });
        }

        [Given("a second colony map exists", TimeoutSeconds = 500)]
        public Task SecondMap(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Map first = RequireMap(ctx);
                ctx.Require(TileFinder.TryFindPassableTileWithTraversalDistance(first.Tile, 2, 6, out PlanetTile tile,
                    t => !Find.WorldObjects.AnyWorldObjectAt(t) && TileFinder.IsValidTileForNewSettlement(t)),
                    "there is no free tile for a second base");

                var settlement = (Settlement)WorldObjectMaker.MakeWorldObject(WorldObjectDefOf.Settlement);
                settlement.SetFaction(Faction.OfPlayer);
                settlement.Tile = tile;
                settlement.Name = "Second base";
                Find.WorldObjects.Add(settlement);

                Map second = GetOrGenerateMapUtility.GetOrGenerateMap(tile, new IntVec3(SecondMapSize, 1, SecondMapSize),
                    WorldObjectDefOf.Settlement);
                ctx.Require(second != null && second != first, "the second map was not generated");
                Current.Game.CurrentMap = first;
                Memories.GetOrCreateValue(ctx).SecondMap = second;
            });
        }

        [When("{string} moves to the second colony map")]
        public Task MoveAway(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Map second = Memories.GetOrCreateValue(ctx).SecondMap;
                ctx.Require(second != null, "there is no second colony map");
                Move(ctx, Pawn(ctx, name), second, second.Center);
            });
        }

        // The same calls in the same order as the game's gravship: every thing is told, then taken
        // off its map, later spawned on the other, and told again (GravshipUtility.GenerateGravship,
        // GravshipPlacementUtility). A wall sign gets a wall to hang on at the far end.
        [When("signs {string} are carried to the second colony map as a gravship carries them")]
        public Task CarrySigns(PickleContext ctx, string letters)
        {
            return OnMain(() =>
            {
                Map second = Memories.GetOrCreateValue(ctx).SecondMap;
                ctx.Require(second != null, "there is no second colony map");
                List<Thing> things = SignSteps.Split(letters).Select(n => (Thing)Sign(ctx, n).parent).ToList();

                foreach (Thing thing in things)
                {
                    thing.PreSwapMap();
                }

                foreach (Thing thing in things)
                {
                    thing.DeSpawn(DestroyMode.WillReplace);
                }

                // Well apart from each other, on cleared soil.
                for (int i = 0; i < things.Count; i++)
                {
                    IntVec3 cell = second.Center + new IntVec3(i * 5 - 5, 0, 8);
                    Clear(second, CellRect.CenteredOn(cell, 2));
                    if (things[i] is Building_NameSign)
                    {
                        Thing wall = ThingMaker.MakeThing(ThingDefOf.Wall, ThingDefOf.WoodLog);
                        wall.SetFaction(Faction.OfPlayer);
                        GenSpawn.Spawn(wall, cell + things[i].Rotation.FacingCell, second);
                    }

                    GenSpawn.Spawn(things[i], cell, second, things[i].Rotation);
                }

                foreach (Thing thing in things)
                {
                    thing.PostSwapMap();
                    ctx.Require(thing.Spawned && thing.Map == second, $"{thing.ThingID} did not reach the second map");
                }
            });
        }

        [When("{string} comes back to the first map")]
        public Task MoveBack(PickleContext ctx, string name)
        {
            return OnMain(() => Move(ctx, Pawn(ctx, name), RequireMap(ctx), HomeCell()));
        }

        // Lent to another faction, as by the game's quest: off the map, into the world, with the
        // quest holding on to them until they are due back.
        [When("{string} leaves on a quest that brings them back")]
        public Task LeaveOnQuest(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Pawn(ctx, name);
                var part = new QuestPart_LendColonistsToFaction
                {
                    lendColonistsToFaction = Friendly(ctx),
                    returnMap = RequireMap(ctx).Parent,
                    returnLentColonistsInTicks = LentTicks,
                };
                FieldInfo lent = AccessTools.Field(typeof(QuestPart_LendColonistsToFaction), "lentColonists");
                ctx.Require(lent != null, "the quest's list of lent colonists was not found");
                ((List<Thing>)lent.GetValue(part)).Add(pawn);
                AddQuest(part);

                pawn.DeSpawn();
                Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.KeepForever);
                ctx.Require(pawn.IsBorrowedByAnyFaction(), $"{name} is not on loan");
            });
        }

        [When("{string} is put into a cryptosleep casket at \\({int}, {int}\\)")]
        public Task Casket(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() =>
            {
                Pawn pawn = Pawn(ctx, name);
                var casket = (Building_CryptosleepCasket)ThingMaker.MakeThing(Def(ctx, "CryptosleepCasket"));
                casket.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(casket, Cell(ctx, x, z), RequireMap(ctx));
                pawn.DeSpawn();
                ctx.Require(casket.TryAcceptThing(pawn), $"the casket did not take {name}");
            });
        }

        // ====================================================================================
        // Gone, and back again
        // ====================================================================================

        [When("{string} dies")]
        public Task Dies(PickleContext ctx, string name)
        {
            return OnMain(() => Kill(ctx, name));
        }

        /// <summary>No frame is drawn in between, so only the check on game ticks can see it.</summary>
        [When("{string} dies and the game runs for {int} ticks in the same frame")]
        public Task DiesAndRuns(PickleContext ctx, string name, int ticks)
        {
            return OnMain(() =>
            {
                Kill(ctx, name);
                for (int i = 0; i < ticks; i++)
                {
                    Find.TickManager.DoSingleTick();
                }
            });
        }

        [When("{string} is resurrected")]
        public Task Resurrected(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Pawn(ctx, name);
                ctx.Require(pawn.Dead, $"{name} is not dead");
                ctx.Require(ResurrectionUtility.TryResurrect(pawn) && !pawn.Dead, $"{name} was not resurrected");
            });
        }

        [When("{string} is banished")]
        public Task Banished(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Pawn(ctx, name);
                PawnBanishUtility.Banish(pawn);
                ctx.Require(pawn.Faction != Faction.OfPlayer, $"{name} is still a colonist");
            });
        }

        // What happens to a colonist on a map that closes without them.
        [When("{string} is left behind for good")]
        public Task LeftBehind(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Pawn(ctx, name);
                pawn.DeSpawnOrDeselect();
                Find.WorldPawns.PassToWorld(pawn);
                WorldPawnSituation situation = Find.WorldPawns.GetSituation(pawn);
                ctx.Require(situation == WorldPawnSituation.Free, $"{name} is {situation} in the world, not free");
            });
        }

        [When("{string} is kidnapped")]
        public Task Kidnapped(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Pawn(ctx, name);
                Faction enemy = Find.FactionManager.RandomEnemyFaction();
                ctx.Require(enemy != null, "there is no enemy faction");
                pawn.GetCaravan()?.RemovePawn(pawn);
                enemy.kidnapped.Kidnap(pawn, null);
                ctx.Require(PawnUtility.IsKidnappedPawn(pawn), $"{name} was not kidnapped");
            });
        }

        [When("{string} is returned to the colony")]
        public Task Returned(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Pawn(ctx, name);
                foreach (Faction faction in Find.FactionManager.AllFactionsListForReading)
                {
                    if (faction.kidnapped.KidnappedPawnsListForReading.Contains(pawn))
                    {
                        faction.kidnapped.RemoveKidnappedPawn(pawn);
                    }
                }

                GenSpawn.Spawn(pawn, HomeCell(), RequireMap(ctx));
                ctx.Require(pawn.Spawned && pawn.IsColonist, $"{name} did not come back");
            });
        }

        [When("{string} is taken prisoner by the colony")]
        public Task Imprisoned(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Pawn(ctx, name);
                pawn.guest.SetGuestStatus(Faction.OfPlayer, GuestStatus.Prisoner);
                ctx.Require(pawn.IsPrisoner, $"{name} is not a prisoner");
            });
        }

        [When("{string} is enslaved by the colony")]
        public Task Enslaved(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Pawn(ctx, name);
                pawn.guest.SetGuestStatus(Faction.OfPlayer, GuestStatus.Slave);
                ctx.Require(pawn.IsSlaveOfColony, $"{name} is not a slave of the colony");
            });
        }

        [When("{string} is freed from slavery")]
        public Task Freed(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Pawn(ctx, name);
                pawn.guest.SetGuestStatus(null);
                ctx.Require(!pawn.IsSlave && pawn.IsColonist, $"{name} is not a free colonist again");
            });
        }

        // ====================================================================================
        // Temporary colonists
        // ====================================================================================

        [Given("a temporary colonist {string} joins on a quest at \\({int}, {int}\\)")]
        public Task LodgerJoins(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() =>
            {
                Faction home = Friendly(ctx);
                var request = new PawnGenerationRequest(PawnKindDefOf.Colonist, home,
                    forceGenerateNewPawn: true,
                    canGeneratePawnRelations: false,
                    developmentalStages: DevelopmentalStage.Adult);
                Pawn pawn = PawnGenerator.GeneratePawn(request);
                pawn.Name = new NameTriple(name, name, "Lodger");
                pawn.SetFaction(Faction.OfPlayer);

                var part = new QuestPart_ExtraFaction
                {
                    extraFaction = new ExtraFaction(home, ExtraFactionType.HomeFaction),
                };
                part.affectedPawns.Add(pawn);
                Quest quest = AddQuest(part);

                GenSpawn.Spawn(pawn, Cell(ctx, x, z), RequireMap(ctx));
                ctx.Require(pawn.IsQuestLodger() && pawn.IsColonist, $"{name} is not a temporary colonist");
                NamePawn(ctx, name, pawn);
                Memories.GetOrCreateValue(ctx).Lodgers[name] = quest;
            });
        }

        [When("the temporary colonist {string} leaves")]
        public Task LodgerLeaves(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Pawn(ctx, name);
                ctx.Require(Memories.GetOrCreateValue(ctx).Lodgers.TryGetValue(name, out Quest quest), $"{name} did not join on a quest");
                LeaveQuestPartUtility.MakePawnLeave(pawn, quest);
                ctx.Require(pawn.Faction != Faction.OfPlayer, $"{name} is still a colonist");
            });
        }

        // ====================================================================================
        // What the signs make of it
        // ====================================================================================

        [Then("sign {string} is grey")]
        public Task Grey(PickleContext ctx, string letter)
        {
            return AssertColour(ctx, letter, SignState.Grey);
        }

        [Then("sign {string} is in full colour")]
        public Task FullColour(PickleContext ctx, string letter)
        {
            return AssertColour(ctx, letter, SignState.Normal);
        }

        [Then("the away note for {string} is shown, pointing nowhere")]
        public Task AwayNote(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                FieldInfo field = AccessTools.Field(typeof(Messages), "liveMessages");
                ctx.Require(field != null, "the game's list of messages was not found");
                var messages = (List<Message>)field.GetValue(null);
                string text = "CNP_Away".Translate(Pawn(ctx, name).LabelShort).Resolve().CapitalizeFirst();
                Message note = messages.FirstOrDefault(m => m.text == text);
                ctx.Assert(note != null, $"no message \"{text}\"; shown: {string.Join(" | ", messages.Select(m => m.text))}");
                ctx.Assert(note.lookTargets == null || !note.lookTargets.IsValid, "the note points somewhere");
            });
        }

        [Then("only the casket holding {string} is selected")]
        public Task OnlyCasketSelected(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                List<object> selected = Find.Selector.SelectedObjectsListForReading;
                ctx.Assert(selected.Count == 1 && selected[0] is Building_CryptosleepCasket casket
                        && casket.ContainedThing == Pawn(ctx, name),
                    $"selected: {(selected.Count == 0 ? "nothing" : string.Join(", ", selected))}");
            });
        }

        [When("I note what every sign holds")]
        public Task NoteSigns(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Memories.GetOrCreateValue(ctx).Noted = AllSigns().ToDictionary(s => s.parent.thingIDNumber, Holding);
            });
        }

        [Then("every sign holds what was noted")]
        public Task SignsAsNoted(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Dictionary<int, Held> noted = Memories.GetOrCreateValue(ctx).Noted;
                ctx.Require(noted != null && noted.Count > 0, "nothing was noted");
                List<CompNameSign> signs = AllSigns().ToList();
                ctx.Assert(signs.Count == noted.Count, $"there are {signs.Count} signs, not {noted.Count}");
                foreach (CompNameSign sign in signs)
                {
                    ctx.Assert(noted.TryGetValue(sign.parent.thingIDNumber, out Held before), $"{sign.parent.ThingID} is new");
                    Held now = Holding(sign);
                    ctx.Assert(now.Colonist == before.Colonist && now.Skill == before.Skill && now.State == before.State,
                        $"{sign.parent.ThingID} held colonist {before.Colonist}, skill {before.Skill}, {before.State}; "
                        + $"now colonist {now.Colonist}, skill {now.Skill}, {now.State}");
                }
            });
        }

        // ====================================================================================
        // Changed saves
        // ====================================================================================

        [When("I save and reload the game with the saved skill of sign {string} changed to {string}", TimeoutSeconds = 300)]
        public async Task ReloadWithSkill(PickleContext ctx, string letter, string skill)
        {
            string id = await OnMain(() => Sign(ctx, letter).parent.ThingID);
            await CommonSteps.SaveAndReload(ctx, path => EditSign(ctx, path, id, "skill", skill), null);
        }

        [When("I save and reload the game with the saved colonist of sign {string} changed to a missing pawn", TimeoutSeconds = 300)]
        public async Task ReloadWithMissingColonist(PickleContext ctx, string letter)
        {
            string id = await OnMain(() => Sign(ctx, letter).parent.ThingID);
            // The game itself warns about the reference that leads nowhere; that warning is the
            // change being made, not something the mod does.
            await CommonSteps.SaveAndReload(ctx, path => EditSign(ctx, path, id, "assignedPawns/li", MissingPawnId),
                line => line.Kind == LogLineKind.Warning
                    && line.Text.Contains("Could not resolve reference to object with loadID " + MissingPawnId));
        }

        // ====================================================================================
        // Helpers. Main thread only, but for EditSign.
        // ====================================================================================

        private static void EditSign(PickleContext ctx, string path, string thingId, string node, string value)
        {
            var save = new XmlDocument();
            save.Load(path);
            XmlNode target = save.SelectSingleNode($"//thing[id='{thingId}']/{node}");
            ctx.Require(target != null, $"the save holds no {node} for {thingId}");
            target.InnerText = value;
            save.Save(path);
        }

        // Bare, unroofed soil, so whatever the map generator put there is out of the way.
        private static void Clear(Map map, CellRect area)
        {
            foreach (IntVec3 cell in area)
            {
                map.roofGrid.SetRoof(cell, null);
                foreach (Thing thing in cell.GetThingList(map).Where(t => !(t is Pawn) && t.def.destroyable).ToList())
                {
                    if (!thing.Destroyed)
                    {
                        thing.Destroy(DestroyMode.Vanish);
                    }
                }

                map.terrainGrid.SetTerrain(cell, TerrainDefOf.Soil);
            }
        }

        private static IntVec3 HomeCell()
        {
            TestColonist first = MasterMap.Colonists[0];
            return new IntVec3(first.X, 0, first.Z);
        }

        private static void Move(PickleContext ctx, Pawn pawn, Map map, IntVec3 near)
        {
            ctx.Require(pawn.Spawned, $"{pawn.LabelShort} is not on a map");
            pawn.DeSpawn();
            GenSpawn.Spawn(pawn, CellFinder.RandomClosewalkCellNear(near, map, 6), map);
            ctx.Require(pawn.Map == map, $"{pawn.LabelShort} did not move");
        }

        private static void Kill(PickleContext ctx, string name)
        {
            Pawn pawn = Pawn(ctx, name);
            pawn.Kill(null);
            ctx.Require(pawn.Dead, $"{name} did not die");
        }

        private static Faction Friendly(PickleContext ctx)
        {
            Faction faction = Find.FactionManager.AllFactionsVisible
                .FirstOrDefault(f => !f.IsPlayer && f.def.humanlikeFaction && !f.HostileTo(Faction.OfPlayer));
            ctx.Require(faction != null, "there is no friendly or neutral faction");
            return faction;
        }

        private static Quest AddQuest(QuestPart part)
        {
            Quest quest = Quest.MakeRaw();
            quest.SetInitiallyAccepted();
            quest.AddPart(part);
            Find.QuestManager.Add(quest);
            return quest;
        }

        private static IEnumerable<CompNameSign> AllSigns()
        {
            return Find.Maps.SelectMany(m => m.GetComponent<MapComponent_NameSigns>().Signs);
        }

        private static Held Holding(CompNameSign sign)
        {
            return new Held
            {
                Colonist = sign.Colonist?.thingIDNumber ?? -1,
                Skill = sign.Skill?.defName ?? "none",
                State = sign.State,
            };
        }

        // The sign's own state, and for one in view what was painted as well.
        private static async Task AssertColour(PickleContext ctx, string letter, SignState state)
        {
            await ctx.WaitFrames(3);
            await OnMain(() =>
            {
                CompNameSign sign = Sign(ctx, letter);
                ctx.Assert(sign.State == state, $"sign \"{letter}\" is {sign.State}, not {state}");

                if (sign.parent.Map == Find.CurrentMap && Find.CameraDriver.CurrentViewRect.Contains(sign.parent.Position)
                    && Find.CameraDriver.CurrentZoom < CameraZoomRange.Far)
                {
                    ctx.Assert(sign.DrawnContents != null, $"sign \"{letter}\" is in view but has nothing drawn");
                    ctx.Assert(sign.DrawnContents.Grey == (state == SignState.Grey),
                        $"sign \"{letter}\" is painted {(sign.DrawnContents.Grey ? "grey" : "in full colour")}");
                }
            });
        }
    }
}
