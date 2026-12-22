using RimWorld;
using UnityEngine;
using Verse;

namespace ColonistNamePlates
{
    /// <summary>What was last painted on a sign (contracts/test-hooks.md).</summary>
    public class DrawnContents
    {
        /// <summary>Everything painted, in screen pixels, including any part past the board.</summary>
        public Rect Rect;

        /// <summary>The name as painted.</summary>
        public string Name;

        /// <summary>The skill icon painted, or null.</summary>
        public Texture2D Icon;

        /// <summary>The short skill name painted in place of an icon, or null.</summary>
        public string ShortLabel;

        /// <summary>The level as painted, or null without a skill.</summary>
        public string Level;

        /// <summary>0, 1 or 2.</summary>
        public int Flames;

        /// <summary>Painted grey, for a colonist who is away.</summary>
        public bool Grey;
    }

    /// <summary>
    /// A sign's cached values and layout. The layout is measured again only when a value or the zoom
    /// step changes (research R10).
    /// </summary>
    public class SignContents
    {
        private const float SidePadding = 2f;
        private const string Ellipsis = "…";
        private const string CannotDo = "-";
        private const int DisabledLevel = -1;

        // One GUIContent for all measuring, so trying shorter names allocates only the strings.
        private static readonly GUIContent Measured = new GUIContent();

        private int layoutStep = -1;
        private float layoutMaxWidth;
        private int level;

        /// <summary>The colonist's short name, or null for a blank sign.</summary>
        public string Name { get; private set; }

        /// <summary>The skill shown, or null for none. A blank sign shows none.</summary>
        public SkillDef Skill { get; private set; }

        /// <summary>The skill's icon, or null when there is no skill or it has no icon.</summary>
        public Texture2D Icon { get; private set; }

        /// <summary>Shown in place of the icon, or null.</summary>
        public string ShortLabel { get; private set; }

        /// <summary>The level, "-" for a skill the colonist can't do, or null without a skill.</summary>
        public string Level { get; private set; }

        /// <summary>The colonist's passion for the skill: 0, 1 or 2.</summary>
        public int Flames { get; private set; }

        /// <summary>The name as it fits at the zoom step last laid out: whole, or cut with "…".</summary>
        public string ShownName { get; private set; }

        public int NameFontPixels { get; private set; }

        /// <summary>Font of the level and the short label.</summary>
        public int SkillFontPixels { get; private set; }

        /// <summary>Side of the skill icon and the flames, in screen pixels.</summary>
        public float IconPixels { get; private set; }

        public float NameHeight { get; private set; }

        public float ShortLabelWidth { get; private set; }

        public float LevelWidth { get; private set; }

        /// <summary>Size of the skill's row; zero without a skill.</summary>
        public Vector2 SkillRow { get; private set; }

        /// <summary>Size of the contents in screen pixels, at the zoom step last laid out.</summary>
        public Vector2 Size { get; private set; }

        /// <summary>True when the contents are bigger than the board and need their own backing.</summary>
        public bool PastBoard { get; private set; }

        /// <param name="colonist">The sign's colonist, or null.</param>
        /// <param name="chosen">The sign's chosen skill, or null.</param>
        public void Update(Pawn colonist, SkillDef chosen)
        {
            string name = colonist?.LabelShort;
            SkillDef skill = colonist == null ? null : chosen;
            int newLevel = DisabledLevel;
            int flames = 0;
            if (skill != null)
            {
                SkillRecord record = RecordOf(colonist, skill);
                if (record != null && !record.TotallyDisabled)
                {
                    newLevel = record.GetLevel();
                    // A passion added by another mod shows no flame.
                    flames = record.passion == Passion.Minor ? 1 : record.passion == Passion.Major ? 2 : 0;
                }
            }

            if (name == Name && skill == Skill && newLevel == level && flames == Flames)
            {
                return;
            }

            if (skill != Skill)
            {
                Skill = skill;
                Icon = skill == null ? null : SkillIcons.IconFor(skill);
                ShortLabel = skill == null || Icon != null ? null : SkillIcons.ShortLabelFor(skill);
            }

            Name = name;
            level = newLevel;
            Flames = flames;
            Level = skill == null ? null : newLevel == DisabledLevel ? CannotDo : newLevel.ToStringCached();
            layoutStep = -1;
        }

        /// <param name="style">The text style.</param>
        /// <param name="pixelsPerTile">The zoom step: whole screen pixels per tile.</param>
        /// <param name="board">The board's size in tiles.</param>
        /// <param name="maxWidthTiles">How far the contents may grow past the board.</param>
        public void Layout(GUIStyle style, int pixelsPerTile, Vector2 board, float maxWidthTiles)
        {
            if (pixelsPerTile == layoutStep && maxWidthTiles == layoutMaxWidth)
            {
                return;
            }

            layoutStep = pixelsPerTile;
            layoutMaxWidth = maxWidthTiles;

            float boardWidth = board.x * pixelsPerTile;
            float boardHeight = board.y * pixelsPerTile;
            float maxWidth = maxWidthTiles * pixelsPerTile;
            float room = maxWidth - SidePadding * 2f;
            Vector2 text = FitName(style, pixelsPerTile, room);
            NameHeight = text.y;
            SkillRow = Skill == null ? Vector2.zero : FitSkillRow(style, pixelsPerTile, room);

            float wanted = Mathf.Max(text.x, SkillRow.x) + SidePadding * 2f;
            float height = text.y + SkillRow.y;
            PastBoard = wanted > boardWidth || (Skill != null && height > boardHeight);
            // The skill's row is never cut, so it may be a pixel or two wider than the limit.
            float width = PastBoard ? Mathf.Max(Mathf.Min(wanted, maxWidth), SkillRow.x, boardWidth) : boardWidth;
            Size = new Vector2(width, PastBoard ? height : Mathf.Max(height, boardHeight));
        }

        private static SkillRecord RecordOf(Pawn pawn, SkillDef skill)
        {
            // Not Pawn_SkillTracker.GetSkill, which logs an error for a skill the pawn has no record of.
            if (pawn.skills != null)
            {
                for (int i = 0; i < pawn.skills.skills.Count; i++)
                {
                    if (pawn.skills.skills[i].def == skill)
                    {
                        return pawn.skills.skills[i];
                    }
                }
            }

            return null;
        }

        private static int BaseFontPixels(int pixelsPerTile)
        {
            return Mathf.Max(SignConstants.SmallestFontPixels,
                Mathf.RoundToInt(pixelsPerTile * SignConstants.NameFontTiles));
        }

        // Sets NameFontPixels and ShownName for the room there is: the font shrinks first, down to
        // the smallest size, and only then is the name cut. Returns the size of the text.
        private Vector2 FitName(GUIStyle style, int pixelsPerTile, float room)
        {
            NameFontPixels = BaseFontPixels(pixelsPerTile);
            ShownName = Name;
            Vector2 text = Measure(style, NameFontPixels, ShownName);

            while (text.x > room && NameFontPixels > SignConstants.SmallestFontPixels)
            {
                NameFontPixels--;
                text = Measure(style, NameFontPixels, ShownName);
            }

            for (int length = Name.Length - 1; length > 0 && text.x > room; length--)
            {
                // Never between the two halves of one character.
                if (!char.IsHighSurrogate(Name[length - 1]))
                {
                    ShownName = Name.Substring(0, length).TrimEnd() + Ellipsis;
                    text = Measure(style, NameFontPixels, ShownName);
                }
            }

            return text;
        }

        // Icon or short label, level, flames. Shrinks down to the smallest size to fit.
        private Vector2 FitSkillRow(GUIStyle style, int pixelsPerTile, float room)
        {
            SkillFontPixels = BaseFontPixels(pixelsPerTile);
            Vector2 row = MeasureSkillRow(style);
            while (row.x > room && SkillFontPixels > SignConstants.SmallestFontPixels)
            {
                SkillFontPixels--;
                row = MeasureSkillRow(style);
            }

            return row;
        }

        private Vector2 MeasureSkillRow(GUIStyle style)
        {
            IconPixels = Mathf.Round(SkillFontPixels * SignConstants.SkillIconScale);
            ShortLabelWidth = ShortLabel == null ? 0f : Measure(style, SkillFontPixels, ShortLabel).x;
            Vector2 levelText = Measure(style, SkillFontPixels, Level);
            LevelWidth = levelText.x;

            float width = (ShortLabel == null ? IconPixels : ShortLabelWidth)
                + SignConstants.SkillRowGapPixels + LevelWidth;
            if (Flames > 0)
            {
                width += SignConstants.SkillRowGapPixels + IconPixels;
            }

            return new Vector2(width, Mathf.Max(IconPixels, levelText.y));
        }

        private static Vector2 Measure(GUIStyle style, int fontPixels, string value)
        {
            style.fontSize = fontPixels;
            Measured.text = value;
            return style.CalcSize(Measured);
        }
    }
}
