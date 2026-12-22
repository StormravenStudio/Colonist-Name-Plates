namespace ColonistNamePlates
{
    /// <summary>Every tunable value that isn't in a def.</summary>
    public static class SignConstants
    {
        /// <summary>Ticks between state checks: half a second at normal speed, so two checks fit
        /// the one second allowed (research R4).</summary>
        public const int StateCheckIntervalTicks = 30;

        /// <summary>Real seconds between refreshes of the current map while paused.</summary>
        public const float PausedRefreshSeconds = 0.5f;

        /// <summary>Text scales with zoom but never goes below this size (research R8).</summary>
        public const int SmallestFontPixels = 10;

        /// <summary>Height of the name's font as a share of a tile, before the smallest size.</summary>
        public const float NameFontTiles = 0.32f;

        /// <summary>Side of the skill icon and the flames as a multiple of the font size.</summary>
        public const float SkillIconScale = 1.1f;

        /// <summary>Screen pixels between the icon, the level and the flames.</summary>
        public const float SkillRowGapPixels = 1f;

        /// <summary>Brightness of everything on a grey sign.</summary>
        public const float AwayGrey = 0.55f;

        /// <summary>Opacity of contents while a pawn stands under them: on a marking, or on the tile
        /// of a wall sign facing east or west (research R7, R14).</summary>
        public const float PawnFadeAlpha = 0.3f;

        /// <summary>Widest a wall sign's contents may grow, in tiles (research R8).</summary>
        public const float WallSignMaxWidthTiles = 2f;

        /// <summary>Widest a marking's contents may grow, in tiles (research R8).</summary>
        public const float MarkingMaxWidthTiles = 3f;

        /// <summary>Letters kept of a name too long for a wall sign's board.</summary>
        public const int WallSignCutLetters = 4;

        /// <summary>How much of the gap to the nearest sign in the same row one sign's contents may
        /// use, so neighbours never overlap (research R8).</summary>
        public const float NeighbourGapShare = 0.5f;

        /// <summary>Boards whose centres differ by less than this in height, in tiles, are in the
        /// same row. It takes in the wall signs' different heights on the wall.</summary>
        public const float SameRowTiles = 0.75f;

        /// <summary>Boards whose centres are at least this far apart sideways, in tiles, are beside
        /// each other. Closer ones are above and below, as back to back on a left-right wall.</summary>
        public const float SidewaysTiles = 0.25f;

        /// <summary>Real seconds within which a second click counts as the rest of a double-click on
        /// a sign.</summary>
        public const float DoubleClickSeconds = 0.5f;

        /// <summary>Screen pixels the pointer may move between the two clicks of a
        /// double-click.</summary>
        public const float DoubleClickSlackPixels = 8f;

        /// <summary>How far up, in tiles, a south sign's picture moves when a north sign hangs on the
        /// same wall tile, so both boards show (research R14).</summary>
        public const float SouthSharedRaiseTiles = 0.68f;

        /// <summary>How far, in tiles, an east sign's picture moves up and a west one's down when
        /// both hang over one tile, from facing walls (research R14).</summary>
        public const float SharedTileShiftTiles = 0.35f;

        /// <summary>Height of the game's row of main buttons along the bottom of the
        /// screen.</summary>
        public const float MainButtonsHeightPixels = 36f;

        /// <summary>Right edge of the game's resource readout, at the left of the screen.</summary>
        public const float ResourceReadoutRightPixels = 126f;

        /// <summary>Top edge of the game's resource readout.</summary>
        public const float ResourceReadoutTopPixels = 7f;

        /// <summary>Screen kept free below the resource readout, however long its list.</summary>
        public const float ResourceReadoutBottomMarginPixels = 200f;
    }
}
