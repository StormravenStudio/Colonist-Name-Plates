using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using static ColonistNamePlates.Steps.Harness;
using static ColonistNamePlates.Steps.SignLookup;

namespace ColonistNamePlates.Steps
{
    /// <summary>Clicking, assigning, selecting and reading signs (contracts/test-steps.md,
    /// SignSteps).</summary>
    [PickleSteps]
    public class SignSteps
    {
        private sealed class Clicked
        {
            public bool? Taken;
        }

        private static readonly ConditionalWeakTable<PickleContext, Clicked> Clicks = new ConditionalWeakTable<PickleContext, Clicked>();

        // ====================================================================================
        // Clicks
        // ====================================================================================

        [When("I click sign {string}")]
        public Task ClickSign(PickleContext ctx, string letter)
        {
            return OnMain(() => Click(ctx, BoardPoint(Sign(ctx, letter)), false));
        }

        [When("I click sign {string} holding add-to-selection")]
        public Task ClickSignAdding(PickleContext ctx, string letter)
        {
            return OnMain(() => Click(ctx, BoardPoint(Sign(ctx, letter)), true));
        }

        [When("I click the tile of sign {string}")]
        public Task ClickSignTile(PickleContext ctx, string letter)
        {
            return OnMain(() => Click(ctx, Sign(ctx, letter).parent.Position.ToVector3Shifted(), false));
        }

        [When("I click the cell \\({int}, {int}\\)")]
        public Task ClickCell(PickleContext ctx, int x, int z)
        {
            return OnMain(() => Click(ctx, Cell(ctx, x, z).ToVector3Shifted(), false));
        }

        [When("I double-click sign {string}")]
        public Task DoubleClickSign(PickleContext ctx, string letter)
        {
            return OnMain(() =>
            {
                Vector3 point = BoardPoint(Sign(ctx, letter));
                Click(ctx, point, false);
                Map map = RequireMap(ctx);
                if (!SignClicks.SwallowsDoubleClick(map, point))
                {
                    SignClicks.Click(map, point, false);
                }
            });
        }

        // The mouse-down that would follow the last click, asked of the handler's own logic.
        [Then("a second quick click on sign {string} is used up")]
        public Task SecondClickUsedUp(PickleContext ctx, string letter)
        {
            return OnMain(() => ctx.Assert(SignClicks.SwallowsDoubleClick(RequireMap(ctx), BoardPoint(Sign(ctx, letter))),
                "the second click was left to the game"));
        }

        [Then("a second quick click on sign {string} is left to the game")]
        public Task SecondClickLeft(PickleContext ctx, string letter)
        {
            return OnMain(() => ctx.Assert(!SignClicks.SwallowsDoubleClick(RequireMap(ctx), BoardPoint(Sign(ctx, letter))),
                "the second click was used up"));
        }

        [Then("the click was taken by a sign")]
        public Task ClickTaken(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(LastClick(ctx), "the click was left to the game"));
        }

        [Then("the click was left to the game")]
        public Task ClickLeft(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(!LastClick(ctx), "a sign took the click"));
        }

        [Then("the game would select the {string} first at \\({int}, {int}\\)")]
        public Task GameWouldSelect(PickleContext ctx, string defName, int x, int z)
        {
            return OnMain(() =>
            {
                var parameters = new TargetingParameters
                {
                    mustBeSelectable = true,
                    canTargetPawns = true,
                    canTargetBuildings = true,
                    canTargetItems = true,
                    mapObjectTargetsMustBeAutoAttackable = false,
                };
                List<Thing> things = GenUI.ThingsUnderMouse(Cell(ctx, x, z).ToVector3Shifted(), 1f, parameters);
                ctx.Assert(things.Count > 0 && things[0].def.defName == defName,
                    $"the game would select, in order: {string.Join(", ", things.Select(t => t.def.defName))}");
            });
        }

        [Then("the boards of signs {string} do not overlap")]
        public Task BoardsApart(PickleContext ctx, string letters)
        {
            return OnMain(() =>
            {
                string[] names = Split(letters);
                List<Rect> boards = names.Select(n => ((Building_NameSign)Sign(ctx, n).parent).BoardRect).ToList();
                for (int i = 0; i < boards.Count; i++)
                {
                    for (int j = i + 1; j < boards.Count; j++)
                    {
                        ctx.Assert(!boards[i].Overlaps(boards[j]),
                            $"the boards of \"{names[i]}\" {boards[i]} and \"{names[j]}\" {boards[j]} overlap");
                    }
                }
            });
        }

        [Then("the board of sign {string} lies wholly on the tile \\({int}, {int}\\)")]
        public Task BoardOnTile(PickleContext ctx, string letter, int x, int z)
        {
            return OnMain(() =>
            {
                Rect board = ((Building_NameSign)Sign(ctx, letter).parent).BoardRect;
                ctx.Assert(LiesOnTile(board, Cell(ctx, x, z)),
                    $"the board of \"{letter}\" {board} is not wholly on ({x}, {z})");
            });
        }

        [Then("the board of sign {string} reaches past the tile \\({int}, {int}\\)")]
        public Task BoardPastTile(PickleContext ctx, string letter, int x, int z)
        {
            return OnMain(() =>
            {
                Rect board = ((Building_NameSign)Sign(ctx, letter).parent).BoardRect;
                ctx.Assert(!LiesOnTile(board, Cell(ctx, x, z)),
                    $"the board of \"{letter}\" {board} does not reach past ({x}, {z})");
            });
        }

        // ====================================================================================
        // Assigning and selecting
        // ====================================================================================

        [When("I assign {string} to sign {string}")]
        public Task Assign(PickleContext ctx, string name, string letter)
        {
            return OnMain(() => Sign(ctx, letter).TryAssignPawn(Pawn(ctx, name)));
        }

        [Then("the assign list of sign {string} offers {string}")]
        public Task ListOffers(PickleContext ctx, string letter, string name)
        {
            return OnMain(() => ctx.Assert(Sign(ctx, letter).AssigningCandidates.Contains(Pawn(ctx, name)),
                $"the list of sign \"{letter}\" does not offer {name}"));
        }

        [Then("the assign list of sign {string} does not offer {string}")]
        public Task ListLeavesOut(PickleContext ctx, string letter, string name)
        {
            return OnMain(() => ctx.Assert(!Sign(ctx, letter).AssigningCandidates.Contains(Pawn(ctx, name)),
                $"the list of sign \"{letter}\" offers {name}"));
        }

        [When("I select sign {string}")]
        public Task SelectSign(PickleContext ctx, string letter)
        {
            return OnMain(() =>
            {
                Find.Selector.ClearSelection();
                Find.Selector.Select(Sign(ctx, letter).parent, false);
            });
        }

        [When("I select the colonists {string} and {string}")]
        public Task SelectColonists(PickleContext ctx, string first, string second)
        {
            return OnMain(() =>
            {
                Find.Selector.ClearSelection();
                Find.Selector.Select(Pawn(ctx, first), false);
                Find.Selector.Select(Pawn(ctx, second), false);
            });
        }

        [Then("only the colonist {string} is selected")]
        public Task OnlyColonistSelected(PickleContext ctx, string name)
        {
            return OnMain(() => AssertSelection(ctx, new object[] { Pawn(ctx, name) }));
        }

        [Then("only sign {string} is selected")]
        public Task OnlySignSelected(PickleContext ctx, string letter)
        {
            return OnMain(() => AssertSelection(ctx, new object[] { Sign(ctx, letter).parent }));
        }

        [Then("nothing is selected")]
        public Task NothingSelected(PickleContext ctx)
        {
            return OnMain(() => AssertSelection(ctx, new object[0]));
        }

        [Then("the selection is exactly {string}")]
        public Task SelectionIs(PickleContext ctx, string names)
        {
            return OnMain(() => AssertSelection(ctx, Split(names).Select(n => (object)Pawn(ctx, n)).ToArray()));
        }

        // ====================================================================================
        // Buttons and reading
        // ====================================================================================

        [Then("sign {string} offers the button {string}")]
        public Task OffersButton(PickleContext ctx, string letter, string label)
        {
            return OnMain(() => ctx.Assert(Button(Sign(ctx, letter), label) != null,
                $"sign \"{letter}\" has no button \"{label}\""));
        }

        [When("I press the button {string} on sign {string}")]
        public Task PressButton(PickleContext ctx, string label, string letter)
        {
            return OnMain(() =>
            {
                Command_Action button = Button(Sign(ctx, letter), label) as Command_Action;
                ctx.Require(button != null, $"sign \"{letter}\" has no button \"{label}\"");
                ctx.Require(!button.Disabled, $"the button \"{label}\" is disabled: {button.disabledReason}");
                button.action();
            });
        }

        [Then("sign {string} is assigned to {string}")]
        public Task AssignedTo(PickleContext ctx, string letter, string name)
        {
            return OnMain(() =>
            {
                Pawn colonist = Sign(ctx, letter).Colonist;
                ctx.Assert(colonist == Pawn(ctx, name), $"sign \"{letter}\" is assigned to {colonist?.LabelShort ?? "nobody"}");
            });
        }

        [Then("sign {string} is blank")]
        public Task Blank(PickleContext ctx, string letter)
        {
            return OnMain(() =>
            {
                Pawn colonist = Sign(ctx, letter).Colonist;
                ctx.Assert(colonist == null, $"sign \"{letter}\" is assigned to {colonist?.LabelShort}");
            });
        }

        // What the sign holds to show. Whether it was painted is checked by the cut-name steps.
        [Then("sign {string} shows the name {string}")]
        public Task ShowsName(PickleContext ctx, string letter, string name)
        {
            return OnMain(() =>
            {
                string shown = Sign(ctx, letter).Contents.Name;
                ctx.Assert(shown == name, $"sign \"{letter}\" shows \"{shown}\", not \"{name}\"");
            });
        }

        [Then("sign {string} shows no name")]
        public Task ShowsNoName(PickleContext ctx, string letter)
        {
            return OnMain(() =>
            {
                string shown = Sign(ctx, letter).Contents.Name;
                ctx.Assert(shown == null, $"sign \"{letter}\" shows \"{shown}\"");
            });
        }

        [Then("sign {string} draws the name cut with an ellipsis")]
        public async Task DrawsCut(PickleContext ctx, string letter)
        {
            await ctx.WaitFrames(5);
            await OnMain(() =>
            {
                CompNameSign sign = Sign(ctx, letter);
                string drawn = DrawnName(ctx, sign, letter);
                ctx.Assert(drawn != sign.Contents.Name && drawn.EndsWith("…", StringComparison.Ordinal),
                    $"sign \"{letter}\" draws \"{drawn}\" for \"{sign.Contents.Name}\"");
            });
        }

        [Then("sign {string} draws the name uncut")]
        public async Task DrawsUncut(PickleContext ctx, string letter)
        {
            await ctx.WaitFrames(5);
            await OnMain(() =>
            {
                CompNameSign sign = Sign(ctx, letter);
                string drawn = DrawnName(ctx, sign, letter);
                ctx.Assert(drawn == sign.Contents.Name, $"sign \"{letter}\" draws \"{drawn}\" for \"{sign.Contents.Name}\"");
            });
        }

        [Then("the inspect text of sign {string} says {string}")]
        public Task InspectSays(PickleContext ctx, string letter, string text)
        {
            return OnMain(() =>
            {
                string inspect = Sign(ctx, letter).parent.GetInspectString();
                ctx.Assert(inspect.Contains(text), $"the inspect text of sign \"{letter}\" is \"{inspect}\"");
            });
        }

        [Then("the tooltip of sign {string} shows the full name of {string}")]
        public Task TooltipFullName(PickleContext ctx, string letter, string name)
        {
            return OnMain(() =>
            {
                string tip = Sign(ctx, letter).TipText;
                string full = Pawn(ctx, name).Name.ToStringFull;
                ctx.Assert(tip != null && tip.Contains(full), $"the tooltip of sign \"{letter}\" is \"{tip}\", without \"{full}\"");
            });
        }

        [Then("sign {string} is drawn with the texture {string}")]
        public Task DrawnWithTexture(PickleContext ctx, string letter, string path)
        {
            return OnMain(() =>
            {
                Thing sign = Sign(ctx, letter).parent;
                Texture2D expected = ContentFinder<Texture2D>.Get(path, false);
                ctx.Require(expected != null, $"no texture at \"{path}\"");
                Texture drawn = sign.Graphic.MatAt(sign.Rotation, sign).mainTexture;
                ctx.Assert(drawn == expected, $"sign \"{letter}\" is drawn with \"{drawn?.name}\"");
            });
        }

        // ====================================================================================
        // Helpers
        // ====================================================================================

        internal static string[] Split(string list)
        {
            return list.Split(',').Select(n => n.Trim()).ToArray();
        }

        private static bool LiesOnTile(Rect board, IntVec3 cell)
        {
            const float tolerance = 0.02f;
            return board.xMin >= cell.x - tolerance && board.xMax <= cell.x + 1 + tolerance
                && board.yMin >= cell.z - tolerance && board.yMax <= cell.z + 1 + tolerance;
        }

        /// <summary>The middle of the board, or a marking's west tile.</summary>
        private static Vector3 BoardPoint(CompNameSign sign)
        {
            if (sign.parent is Building_NameSign wallSign)
            {
                Vector2 center = wallSign.BoardRect.center;
                return new Vector3(center.x, 0f, center.y);
            }

            return sign.parent.OccupiedRect().Min.ToVector3Shifted();
        }

        private static void Click(PickleContext ctx, Vector3 point, bool addToSelection)
        {
            Map map = RequireMap(ctx);
            CommonSteps.NoteCamera(ctx);
            Clicks.GetOrCreateValue(ctx).Taken = SignClicks.Click(map, point, addToSelection);
        }

        private static bool LastClick(PickleContext ctx)
        {
            bool? taken = Clicks.GetOrCreateValue(ctx).Taken;
            ctx.Require(taken.HasValue, "nothing was clicked");
            return taken.Value;
        }

        private static void AssertSelection(PickleContext ctx, object[] expected)
        {
            List<object> selected = Find.Selector.SelectedObjectsListForReading;
            ctx.Assert(selected.Count == expected.Length && expected.All(selected.Contains),
                $"selected: {(selected.Count == 0 ? "nothing" : string.Join(", ", selected))}");
        }

        private static Command Button(CompNameSign sign, string label)
        {
            return sign.parent.GetGizmos().OfType<Command>()
                .FirstOrDefault(c => string.Equals(c.Label, label, StringComparison.OrdinalIgnoreCase));
        }

        private static string DrawnName(PickleContext ctx, CompNameSign sign, string letter)
        {
            string drawn = sign.DrawnContents?.Name;
            ctx.Assert(!string.IsNullOrEmpty(drawn), $"sign \"{letter}\" has nothing drawn");
            return drawn;
        }
    }
}
