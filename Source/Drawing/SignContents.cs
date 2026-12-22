using RimWorld;
using UnityEngine;
using Verse;

namespace ColonistNamePlates
{
    /// <summary>What is painted behind a sign's writing.</summary>
    public enum SignBacking
    {
        /// <summary>Nothing: the writing is on the board itself.</summary>
        None,

        /// <summary>The dark patch under a marking's writing.</summary>
        Grey,

        /// <summary>A wall sign's plank, stretched to fit.</summary>
        Wood,
    }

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

        /// <summary>What was painted behind the writing.</summary>
        public SignBacking Backing;

        /// <summary>The frame it was painted in.</summary>
        public int Frame;
    }

    /// <summary>
    /// A sign's cached values and layout. The layout is measured again only when a value, the zoom
    /// step or the room beside the sign changes (research R10).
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

        // The line of the skill's block being filled during a layout.
        private float lineWidth;
        private float lineTop;
        private float lineHeight;
        private float widestLine;
        private int lineStart;

        // Left edge, top and width of the icon or short label, the level and the flames, from the
        // middle of the skill's block and its top.
        private readonly Rect[] items = new Rect[3];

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

        /// <summary>The widest these contents may be, in tiles, because of the signs beside them.
        /// Kept up to date by the map's register.</summary>
        public float RoomTiles { get; set; } = float.PositiveInfinity;

        /// <summary>The name as painted at the zoom step last laid out: whole, or cut with "…".</summary>
        public string ShownName { get; private set; }

        /// <summary>The short label as it fits, or null.</summary>
        public string ShownShortLabel { get; private set; }

        public int NameFontPixels { get; private set; }

        /// <summary>Font of the level and the short label.</summary>
        public int SkillFontPixels { get; private set; }

        public float NameHeight { get; private set; }

        /// <summary>Where the icon or short label goes in the skill's block.</summary>
        public Rect SymbolRect => items[0];

        public Rect LevelRect => items[1];

        public Rect FlamesRect => items[2];

        /// <summary>Size of the skill's block, one line or more; zero without a skill.</summary>
        public Vector2 SkillBlock { get; private set; }

        /// <summary>Size of the contents in screen pixels, at the zoom step last laid out.</summary>
        public Vector2 Size { get; private set; }

        /// <summary>True when the contents are bigger than the board and need their own backing.</summary>
        public bool PastBoard { get; private set; }

        /// <summary>How far up the contents are moved from the board's middle, in screen pixels
        /// (negative is down), to stay clear of a sign above or below. Set by the map's
        /// register.</summary>
        public float Shift { get; set; }

        /// <summary>The widest a sign's contents may be, in tiles, so as not to run into another
        /// sign's: each may use half the gap to the other on that side (research R8). Infinite when
        /// the other sign isn't beside it in the same row.</summary>
        /// <param name="board">The sign's board on the map.</param>
        /// <param name="other">The other sign's board.</param>
        public static float RoomBetween(Rect board, Rect other)
        {
            float gap = Mathf.Abs(board.center.x - other.center.x);
            if (gap < SignConstants.SidewaysTiles
                || Mathf.Abs(board.center.y - other.center.y) >= SignConstants.SameRowTiles)
            {
                return float.PositiveInfinity;
            }

            // Centred contents reach the same distance to both sides.
            return gap * SignConstants.NeighbourGapShare * 2f;
        }

        /// <param name="colonist">The sign's colonist, or null.</param>
        /// <param name="chosen">The sign's chosen skill, or null.</param>
        /// <returns>Whether anything shown changed.</returns>
        public bool Update(Pawn colonist, SkillDef chosen)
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
                return false;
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
            return true;
        }

        /// <param name="style">The text style.</param>
        /// <param name="pixelsPerTile">The zoom step: whole screen pixels per tile.</param>
        /// <param name="board">The board's size in tiles.</param>
        /// <param name="maxWidthTiles">How far the contents may grow past the board.</param>
        /// <param name="shortensLongNames">Whether a name too long for the board is cut to a few
        /// letters rather than growing past it.</param>
        public void Layout(GUIStyle style, int pixelsPerTile, Vector2 board, float maxWidthTiles,
            bool shortensLongNames)
        {
            float maxWidth = maxWidthTiles * pixelsPerTile;
            if (RoomTiles < float.PositiveInfinity)
            {
                // The true size of a tile may be half a pixel under the zoom step, and each edge is
                // rounded to a whole pixel, so stay that much inside the share.
                float share = Mathf.Floor(RoomTiles * (pixelsPerTile - 0.5f)) - 1f;
                maxWidth = Mathf.Max(0f, Mathf.Min(maxWidth, share));
            }

            if (pixelsPerTile == layoutStep && maxWidth == layoutMaxWidth)
            {
                return;
            }

            layoutStep = pixelsPerTile;
            layoutMaxWidth = maxWidth;

            float boardWidth = board.x * pixelsPerTile;
            float boardHeight = board.y * pixelsPerTile;
            float nameRoom = maxWidth - SidePadding * 2f;
            Vector2 text = shortensLongNames
                ? FitShortName(style, pixelsPerTile, Mathf.Min(boardWidth, maxWidth) - SidePadding * 2f, nameRoom)
                : FitName(style, pixelsPerTile, nameRoom);
            NameHeight = text.y;
            SkillBlock = Skill == null ? Vector2.zero : FitSkill(style, pixelsPerTile, maxWidth);

            float wanted = Mathf.Max(text.x, SkillBlock.x) + SidePadding * 2f;
            float height = text.y + SkillBlock.y;
            PastBoard = wanted > boardWidth || (Skill != null && height > boardHeight);
            // A board wider than the room beside it doesn't widen the contents.
            float width = Mathf.Min(PastBoard ? Mathf.Max(wanted, boardWidth) : boardWidth, maxWidth);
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

        // The name fits of a marking and of a wall sign set NameFontPixels and ShownName and
        // return the size of the text. The font shrinks first, down to the smallest size.

        // A marking: the name is cut only when it doesn't fit even then.
        private Vector2 FitName(GUIStyle style, int pixelsPerTile, float room)
        {
            Vector2 text = ShrinkFont(style, pixelsPerTile, Name, room);
            return CutToFit(style, text, Name.Length - 1, room);
        }

        // A wall sign: a name too long for the board is cut to its first letters, with the font as
        // large as suits the cut. It is cut further only where the room beside the sign is too small.
        private Vector2 FitShortName(GUIStyle style, int pixelsPerTile, float boardRoom, float room)
        {
            Vector2 text = ShrinkFont(style, pixelsPerTile, Name, boardRoom);
            if (text.x <= boardRoom)
            {
                return text;
            }

            int letters = SignConstants.WallSignCutLetters;
            if (Name.Length > letters)
            {
                // Never between the two halves of one character.
                int length = char.IsHighSurrogate(Name[letters - 1]) ? letters - 1 : letters;
                string cut = Cut(length);
                // Both at the smallest size here. A cut that is no narrower is of no use.
                if (Measure(style, NameFontPixels, cut).x < text.x)
                {
                    text = ShrinkFont(style, pixelsPerTile, cut, boardRoom);
                }
            }

            return CutToFit(style, text, Mathf.Min(Name.Length - 1, letters), room);
        }

        private Vector2 ShrinkFont(GUIStyle style, int pixelsPerTile, string shown, float room)
        {
            NameFontPixels = BaseFontPixels(pixelsPerTile);
            ShownName = shown;
            Vector2 text = Measure(style, NameFontPixels, shown);
            while (text.x > room && NameFontPixels > SignConstants.SmallestFontPixels)
            {
                NameFontPixels--;
                text = Measure(style, NameFontPixels, shown);
            }

            return text;
        }

        // Cuts the name shorter, from the length given down to one letter, until it fits.
        private Vector2 CutToFit(GUIStyle style, Vector2 text, int longest, float room)
        {
            for (int length = longest; length > 0 && text.x > room; length--)
            {
                // Never between the two halves of one character.
                if (!char.IsHighSurrogate(Name[length - 1]))
                {
                    ShownName = Cut(length);
                    text = Measure(style, NameFontPixels, ShownName);
                }
            }

            return text;
        }

        private string Cut(int length)
        {
            return Name.Substring(0, length).TrimEnd() + Ellipsis;
        }

        // Icon or short label, level, flames: on one line, shrunk down to the smallest size to fit.
        // Where even that is too wide, as between close neighbours, they go on further lines.
        private Vector2 FitSkill(GUIStyle style, int pixelsPerTile, float room)
        {
            float gap = SignConstants.SkillRowGapPixels;
            float icon;
            float symbol;
            Vector2 levelText;

            SkillFontPixels = BaseFontPixels(pixelsPerTile);
            while (true)
            {
                icon = Mathf.Round(SkillFontPixels * SignConstants.SkillIconScale);
                symbol = ShortLabel == null ? icon : Measure(style, SkillFontPixels, ShortLabel).x;
                levelText = Measure(style, SkillFontPixels, Level);
                float oneLine = symbol + gap + levelText.x + (Flames > 0 ? gap + icon : 0f);
                if (oneLine <= room || SkillFontPixels <= SignConstants.SmallestFontPixels)
                {
                    break;
                }

                SkillFontPixels--;
            }

            // Only in the narrowest places: a picture shrinks and a short label is cut.
            float picture = Mathf.Min(icon, Mathf.Floor(room));
            ShownShortLabel = ShortLabel;
            if (ShortLabel == null)
            {
                symbol = picture;
            }
            else
            {
                for (int length = ShortLabel.Length - 1; length > 0 && symbol > room; length--)
                {
                    ShownShortLabel = ShortLabel.Substring(0, length);
                    symbol = Measure(style, SkillFontPixels, ShownShortLabel).x;
                }

                symbol = Mathf.Min(symbol, room);
            }

            float height = Mathf.Max(icon, levelText.y);
            lineWidth = lineTop = widestLine = 0f;
            lineHeight = height;
            lineStart = 0;
            Place(0, symbol, room);
            Place(1, Mathf.Min(levelText.x, room), room);
            if (Flames > 0)
            {
                Place(2, picture, room);
            }

            int count = Flames > 0 ? 3 : 2;
            CentreLine(count);
            return new Vector2(widestLine, lineTop + height);
        }

        // Puts one item after the last, or at the start of a new line when there is no room.
        private void Place(int index, float width, float room)
        {
            float x = lineWidth > 0f ? lineWidth + SignConstants.SkillRowGapPixels : 0f;
            if (index > lineStart && x + width > room)
            {
                CentreLine(index);
                lineTop += lineHeight;
                x = 0f;
            }

            items[index] = new Rect(x, lineTop, width, lineHeight);
            lineWidth = x + width;
        }

        // Centres the finished line, the items from lineStart up to end.
        private void CentreLine(int end)
        {
            for (int i = lineStart; i < end; i++)
            {
                items[i].x -= lineWidth / 2f;
            }

            widestLine = Mathf.Max(widestLine, lineWidth);
            lineStart = end;
            lineWidth = 0f;
        }

        private static Vector2 Measure(GUIStyle style, int fontPixels, string value)
        {
            style.fontSize = fontPixels;
            Measured.text = value;
            return style.CalcSize(Measured);
        }
    }
}
