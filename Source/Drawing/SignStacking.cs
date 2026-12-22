using System.Collections.Generic;
using UnityEngine;

namespace ColonistNamePlates
{
    /// <summary>
    /// Keeps signs above and below each other from writing over one another (research R8). Width is
    /// limited between signs in one row; between rows nothing is cut or shrunk, the writing is moved
    /// apart instead, only as far as needed.
    /// </summary>
    internal static class SignStacking
    {
        /// <summary>Screen pixels kept free between two moved contents, so rounding to whole pixels
        /// can't make them touch.</summary>
        private const float Gap = 2f;

        private const int EvenRounds = 16;

        private struct Pair
        {
            public int Low;
            public int High;
            public float Apart;
        }

        /// <param name="wanted">Where each sign's contents would go left to themselves, in screen
        /// pixels with y growing upwards.</param>
        /// <returns>How far up each one has to move, in pixels; negative is down.</returns>
        public static float[] Shifts(IReadOnlyList<Rect> wanted)
        {
            int count = wanted.Count;

            // Lowest first. Each pair keeps this order, so none can pass through another.
            var order = new List<int>(count);
            for (int i = 0; i < count; i++)
            {
                order.Add(i);
            }

            order.Sort((a, b) =>
            {
                int byHeight = wanted[a].center.y.CompareTo(wanted[b].center.y);
                return byHeight != 0 ? byHeight : a.CompareTo(b);
            });

            // Only contents that share screen columns can meet. Listed by the upper one, lowest first.
            var pairs = new List<Pair>();
            for (int high = 1; high < count; high++)
            {
                for (int low = 0; low < high; low++)
                {
                    Rect upper = wanted[order[high]];
                    Rect lower = wanted[order[low]];
                    if (upper.xMin < lower.xMax && lower.xMin < upper.xMax)
                    {
                        pairs.Add(new Pair
                        {
                            Low = order[low],
                            High = order[high],
                            Apart = (upper.height + lower.height) / 2f + Gap,
                        });
                    }
                }
            }

            var centers = new float[count];
            for (int i = 0; i < count; i++)
            {
                centers[i] = wanted[i].center.y;
            }

            // First both of a pair give way equally.
            bool moved = true;
            for (int round = 0; round < EvenRounds && moved; round++)
            {
                moved = false;
                for (int i = 0; i < pairs.Count; i++)
                {
                    Pair pair = pairs[i];
                    float missing = pair.Apart - (centers[pair.High] - centers[pair.Low]);
                    if (missing > 0.01f)
                    {
                        centers[pair.Low] -= missing / 2f;
                        centers[pair.High] += missing / 2f;
                        moved = true;
                    }
                }
            }

            // Then whatever a long stack still lacks goes upwards, which leaves no overlap at all.
            for (int i = 0; i < pairs.Count; i++)
            {
                Pair pair = pairs[i];
                centers[pair.High] = Mathf.Max(centers[pair.High], centers[pair.Low] + pair.Apart);
            }

            for (int i = 0; i < count; i++)
            {
                centers[i] -= wanted[i].center.y;
            }

            return centers;
        }
    }
}
