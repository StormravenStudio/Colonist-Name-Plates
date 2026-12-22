using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
    /// <summary>Skills, passions, the skill list and what a sign shows of them
    /// (contracts/test-steps.md, SkillSteps).</summary>
    [PickleSteps]
    public class SkillSteps
    {
        private const string TestSkillDefName = "CNP_TestSkill";
        private const float PaintCheckCameraSize = 11f;

        // ====================================================================================
        // Skills and passions
        // ====================================================================================

        [Given("{string} has {string} at level {int} with {int} flames")]
        public Task HasSkill(PickleContext ctx, string name, string skill, int level, int flames)
        {
            return OnMain(() => SetRecord(ctx, Pawn(ctx, name), Skill(ctx, skill), level, flames));
        }

        [Given("{string} has the test skill at level {int} with {int} flames")]
        public Task HasTestSkill(PickleContext ctx, string name, int level, int flames)
        {
            return OnMain(() => SetRecord(ctx, Pawn(ctx, name), Skill(ctx, TestSkillDefName), level, flames));
        }

        /// <summary>Gives the colonist a background that rules the skill's work out, as the game
        /// does it.</summary>
        [Given("{string} is incapable of the skill {string}")]
        public Task Incapable(PickleContext ctx, string name, string skill)
        {
            return OnMain(() =>
            {
                Pawn pawn = Pawn(ctx, name);
                SkillDef def = Skill(ctx, skill);
                bool adult = pawn.DevelopmentalStage.Adult();
                BackstorySlot preferred = adult ? BackstorySlot.Adulthood : BackstorySlot.Childhood;
                // The game rules a skill out by the skill's own work tags, or else when every kind
                // of work that uses it is ruled out (SkillDef.IsDisabled).
                List<WorkTypeDef> work = DefDatabase<WorkTypeDef>.AllDefsListForReading
                    .Where(w => w.relevantSkills.Contains(def))
                    .ToList();
                BackstoryDef backstory = DefDatabase<BackstoryDef>.AllDefsListForReading
                    .Where(b => (b.workDisables & def.disablingWorkTags) != WorkTags.None
                        || (work.Count > 0 && work.All(w => (w.workTags & b.workDisables) != WorkTags.None)))
                    .OrderBy(b => b.slot == preferred ? 0 : 1)
                    .ThenBy(b => b.defName, StringComparer.Ordinal)
                    .FirstOrDefault();
                ctx.Require(backstory != null, $"no backstory rules out {skill}");

                // A child only has a childhood, so whatever fits goes there.
                if (adult && backstory.slot == BackstorySlot.Adulthood)
                {
                    pawn.story.Adulthood = backstory;
                }
                else
                {
                    pawn.story.Childhood = backstory;
                }

                pawn.Notify_DisabledWorkTypesChanged();
                pawn.skills.Notify_SkillDisablesChanged();
                ctx.Require(Record(ctx, pawn, def).TotallyDisabled, $"{name} can still do {skill}");
            });
        }

        [When("{string} learns enough to reach level {int} in {string}")]
        public Task Learns(PickleContext ctx, string name, int level, string skill)
        {
            return OnMain(() =>
            {
                SkillRecord record = Record(ctx, Pawn(ctx, name), Skill(ctx, skill));
                ctx.Require(record.GetLevel() == level - 1, $"{name} is at level {record.GetLevel()}, not {level - 1}");
                record.Learn(record.XpRequiredForLevelUp - record.xpSinceLastLevel + 1f, true, true);
                ctx.Require(record.GetLevel() == level, $"{name} reached level {record.GetLevel()}, not {level}");
            });
        }

        // ====================================================================================
        // A skill from another mod
        // ====================================================================================

        [Given("a test skill from another mod labelled {string} exists")]
        public Task TestSkill(PickleContext ctx, string label)
        {
            return OnMain(() =>
            {
                RequireMap(ctx);
                RemoveTestSkill();
                var def = new SkillDef { defName = TestSkillDefName, label = label, skillLabel = label };
                DefDatabase<SkillDef>.Add(def);
                foreach (Pawn pawn in PawnsFinder.AllMapsWorldAndTemporary_Alive)
                {
                    pawn.skills?.skills.Add(new SkillRecord(pawn, def));
                }
            });
        }

        [AfterScenario]
        public Task RemoveTestSkillAfterwards(PickleContext ctx)
        {
            return OnMain(RemoveTestSkill);
        }

        // ====================================================================================
        // The skill list
        // ====================================================================================

        [When("I open the skill list of sign {string}")]
        public Task OpenList(PickleContext ctx, string letter)
        {
            return OnMain(() =>
            {
                string prefix = "CNP_Skill".Translate("").Resolve();
                Command_Action button = Sign(ctx, letter).parent.GetGizmos().OfType<Command_Action>()
                    .FirstOrDefault(c => c.Label.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
                ctx.Require(button != null, $"sign \"{letter}\" has no skill button");
                button.action();

                // The real mouse is anywhere during a test, and a menu far from it closes itself.
                OpenMenu(ctx).vanishIfMouseDistant = false;
            });
        }

        [Then("the open list offers the skill {string}")]
        public Task ListOffersSkill(PickleContext ctx, string skill)
        {
            return OnMain(() => { Option(ctx, OpenMenu(ctx), Label(Skill(ctx, skill))); });
        }

        [When("I choose the skill {string} from the open list")]
        public Task ChooseSkill(PickleContext ctx, string skill)
        {
            return OnMain(() => Choose(ctx, Label(Skill(ctx, skill))));
        }

        [When("I choose the test skill from the open list")]
        public Task ChooseTestSkill(PickleContext ctx)
        {
            return OnMain(() => Choose(ctx, Label(Skill(ctx, TestSkillDefName))));
        }

        [When("I choose {string} from the open list")]
        public Task ChooseOption(PickleContext ctx, string label)
        {
            return OnMain(() => Choose(ctx, label));
        }

        [When("I set sign {string} to show {string}")]
        public Task SetSkill(PickleContext ctx, string letter, string skill)
        {
            return OnMain(() => Sign(ctx, letter).SetSkill(Skill(ctx, skill)));
        }

        [When("I set sign {string} to show the test skill")]
        public Task SetTestSkill(PickleContext ctx, string letter)
        {
            return OnMain(() => Sign(ctx, letter).SetSkill(Skill(ctx, TestSkillDefName)));
        }

        // ====================================================================================
        // What the sign holds to show, and what is painted of it
        // ====================================================================================

        [Then("sign {string} shows no skill")]
        public async Task ShowsNoSkill(PickleContext ctx, string letter)
        {
            bool assigned = await OnMain(() =>
            {
                SignContents shown = Sign(ctx, letter).Contents;
                ctx.Assert(shown.Skill == null && shown.Icon == null && shown.ShortLabel == null
                        && shown.Level == null && shown.Flames == 0,
                    $"sign \"{letter}\" shows {shown.Skill?.defName}, level \"{shown.Level}\", {shown.Flames} flames");
                return shown.Name != null;
            });

            // Nothing at all is painted on a blank sign.
            if (assigned)
            {
                await AssertPainted(ctx, letter, drawn =>
                    drawn.Icon == null && drawn.ShortLabel == null && drawn.Level == null && drawn.Flames == 0);
            }
        }

        [Then("sign {string} shows the icon of {string}")]
        public async Task ShowsIcon(PickleContext ctx, string letter, string skill)
        {
            Texture2D icon = await OnMain(() =>
            {
                SignContents shown = Sign(ctx, letter).Contents;
                Texture2D expected = ContentFinder<Texture2D>.Get("ColonistNamePlates/Skills/" + skill, false);
                ctx.Require(expected != null, $"no icon texture for {skill}");
                ctx.Assert(shown.Skill == Skill(ctx, skill) && shown.Icon == expected,
                    $"sign \"{letter}\" shows {shown.Skill?.defName ?? "no skill"} with \"{shown.Icon?.name ?? shown.ShortLabel}\"");
                return expected;
            });
            await AssertPainted(ctx, letter, drawn => drawn.Icon == icon);
        }

        [Then("sign {string} shows level {string}")]
        public async Task ShowsLevel(PickleContext ctx, string letter, string level)
        {
            await OnMain(() =>
            {
                string shown = Sign(ctx, letter).Contents.Level;
                ctx.Assert(shown == level, $"sign \"{letter}\" shows level \"{shown}\", not \"{level}\"");
            });
            await AssertPainted(ctx, letter, drawn => drawn.Level == level);
        }

        [Then("sign {string} shows {int} flames")]
        public async Task ShowsFlames(PickleContext ctx, string letter, int flames)
        {
            await OnMain(() =>
            {
                int shown = Sign(ctx, letter).Contents.Flames;
                ctx.Assert(shown == flames, $"sign \"{letter}\" shows {shown} flames, not {flames}");
            });
            await AssertPainted(ctx, letter, drawn => drawn.Flames == flames);
        }

        [Then("sign {string} shows the short name {string} in place of an icon, ignoring case")]
        public async Task ShowsShortName(PickleContext ctx, string letter, string text)
        {
            await OnMain(() =>
            {
                SignContents shown = Sign(ctx, letter).Contents;
                ctx.Assert(shown.Icon == null && string.Equals(shown.ShortLabel, text, StringComparison.OrdinalIgnoreCase),
                    $"sign \"{letter}\" shows \"{shown.Icon?.name ?? shown.ShortLabel}\"");
            });
            await AssertPainted(ctx, letter, drawn =>
                drawn.Icon == null && string.Equals(drawn.ShortLabel, text, StringComparison.OrdinalIgnoreCase));
        }

        [Then("the tooltip of sign {string} shows the full name of {string} and nothing else")]
        public Task TooltipNameOnly(PickleContext ctx, string letter, string name)
        {
            return OnMain(() =>
            {
                string tip = Sign(ctx, letter).TipText;
                string full = Pawn(ctx, name).Name.ToStringFull;
                ctx.Assert(tip == full, $"the tooltip of sign \"{letter}\" is \"{tip}\", not just \"{full}\"");
            });
        }

        [Then("the tooltip of sign {string} shows the full name of {string} and the skill {string}")]
        public Task TooltipSkill(PickleContext ctx, string letter, string name, string skill)
        {
            return OnMain(() => AssertTip(ctx, letter, name, Skill(ctx, skill)));
        }

        [Then("the tooltip of sign {string} shows the full name of {string} and the test skill")]
        public Task TooltipTestSkill(PickleContext ctx, string letter, string name)
        {
            return OnMain(() => AssertTip(ctx, letter, name, Skill(ctx, TestSkillDefName)));
        }

        // ====================================================================================
        // Young colonists
        // ====================================================================================

        [Given("a child colonist {string} stands at \\({int}, {int}\\)")]
        public Task Child(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() => Young(ctx, name, x, z, DevelopmentalStage.Child));
        }

        [Given("a baby colonist {string} lies at \\({int}, {int}\\)")]
        public Task Baby(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() => Young(ctx, name, x, z, DevelopmentalStage.Baby));
        }

        // ====================================================================================
        // Helpers. Main thread only.
        // ====================================================================================

        private static void Young(PickleContext ctx, string name, int x, int z, DevelopmentalStage stage)
        {
            var request = new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer,
                forceGenerateNewPawn: true,
                canGeneratePawnRelations: false,
                allowDowned: true,
                developmentalStages: stage);
            Pawn pawn = PawnGenerator.GeneratePawn(request);
            pawn.Name = new NameTriple(name, name, "Young");
            GenSpawn.Spawn(pawn, Cell(ctx, x, z), RequireMap(ctx));
            NamePawn(ctx, name, pawn);
        }

        /// <summary>Brings the sign into view close up, checks what was painted on it from then on,
        /// and puts the camera back. Not for the main thread: it waits for frames.</summary>
        private static async Task AssertPainted(PickleContext ctx, string letter, Func<DrawnContents, bool> expected)
        {
            FieldInfo rootPos = AccessTools.Field(typeof(CameraDriver), "rootPos");
            Vector3 position = default;
            float size = 0f;
            int since = 0;
            Map viewed = null;
            await OnMain(() =>
            {
                ctx.Require(rootPos != null, "the camera's position field was not found");
                viewed = RequireMap(ctx);
                position = (Vector3)rootPos.GetValue(Find.CameraDriver);
                size = Find.CameraDriver.RootSize;
                since = Time.frameCount;
                Thing thing = Sign(ctx, letter).parent;
                Current.Game.CurrentMap = thing.Map;
                Find.CameraDriver.SetRootPosAndSize(thing.DrawPos, PaintCheckCameraSize);
            });

            try
            {
                await ctx.WaitFrames(5);
                await OnMain(() =>
                {
                    DrawnContents drawn = Sign(ctx, letter).DrawnContents;
                    ctx.Assert(drawn != null && drawn.Frame > since, $"nothing was painted on sign \"{letter}\"");
                    ctx.Assert(expected(drawn),
                        $"sign \"{letter}\" is painted with \"{drawn.Icon?.name ?? drawn.ShortLabel}\", level \"{drawn.Level}\", {drawn.Flames} flames");
                });
            }
            finally
            {
                await OnMain(() =>
                {
                    Current.Game.CurrentMap = viewed;
                    Find.CameraDriver.SetRootPosAndSize(position, size);
                });
            }
        }

        private static SkillDef Skill(PickleContext ctx, string defName)
        {
            SkillDef def = DefDatabase<SkillDef>.GetNamedSilentFail(defName);
            ctx.Require(def != null, $"there is no skill \"{defName}\"");
            return def;
        }

        private static SkillRecord Record(PickleContext ctx, Pawn pawn, SkillDef def)
        {
            SkillRecord record = pawn.skills?.skills.FirstOrDefault(s => s.def == def);
            ctx.Require(record != null, $"{pawn.LabelShort} has no record of {def.defName}");
            return record;
        }

        private static void SetRecord(PickleContext ctx, Pawn pawn, SkillDef def, int level, int flames)
        {
            SkillRecord record = Record(ctx, pawn, def);
            // Genes and the like add to the level shown; take that off the stored one.
            record.levelInt = level - record.Aptitude;
            record.xpSinceLastLevel = 0f;
            record.passion = flames == 2 ? Passion.Major : flames == 1 ? Passion.Minor : Passion.None;
            ctx.Require(!record.TotallyDisabled && record.GetLevel() == level,
                $"{pawn.LabelShort} could not be given level {level} in {def.defName}");
        }

        private static void RemoveTestSkill()
        {
            SkillDef def = DefDatabase<SkillDef>.GetNamedSilentFail(TestSkillDefName);
            if (def == null)
            {
                return;
            }

            if (Current.ProgramState == ProgramState.Playing)
            {
                foreach (Pawn pawn in PawnsFinder.AllMapsWorldAndTemporary_Alive)
                {
                    pawn.skills?.skills.RemoveAll(s => s.def == def);
                }
            }

            MethodInfo remove = AccessTools.Method(typeof(DefDatabase<SkillDef>), "Remove");
            remove.Invoke(null, new object[] { def });
        }

        private static string Label(SkillDef def)
        {
            return def.skillLabel.CapitalizeFirst();
        }

        private static FloatMenu OpenMenu(PickleContext ctx)
        {
            FloatMenu menu = Find.WindowStack.WindowOfType<FloatMenu>();
            ctx.Require(menu != null, "no list is open");
            return menu;
        }

        private static FloatMenuOption Option(PickleContext ctx, FloatMenu menu, string label)
        {
            FieldInfo field = AccessTools.Field(typeof(FloatMenu), "options");
            ctx.Require(field != null, "the menu's options were not found");
            var options = (List<FloatMenuOption>)field.GetValue(menu);
            FloatMenuOption option = options.FirstOrDefault(o => string.Equals(o.Label, label, StringComparison.OrdinalIgnoreCase));
            ctx.Assert(option != null, $"the list offers: {string.Join(", ", options.Select(o => o.Label))}; not \"{label}\"");
            return option;
        }

        private static void Choose(PickleContext ctx, string label)
        {
            FloatMenu menu = OpenMenu(ctx);
            Option(ctx, menu, label).Chosen(false, menu);
            menu.Close(false);
        }

        private static void AssertTip(PickleContext ctx, string letter, string name, SkillDef skill)
        {
            string tip = Sign(ctx, letter).TipText;
            string full = Pawn(ctx, name).Name.ToStringFull;
            ctx.Assert(tip != null && tip.Contains(full) && tip.Contains(Label(skill)),
                $"the tooltip of sign \"{letter}\" is \"{tip}\", without \"{full}\" and \"{Label(skill)}\"");
        }
    }
}
