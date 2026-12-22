using System.Collections.Generic;
using Verse;

namespace ColonistNamePlates
{
    /// <summary>Keeps the register of a map's signs and keeps what they show up to date. The register
    /// is filled by the buildings as they spawn and is never saved.</summary>
    public class MapComponent_NameSigns : MapComponent
    {
        private readonly List<CompNameSign> signs = new List<CompNameSign>();

        public MapComponent_NameSigns(Map map) : base(map)
        {
        }

        /// <summary>All spawned signs on this map.</summary>
        public IReadOnlyList<CompNameSign> Signs => signs;

        public void Register(CompNameSign sign)
        {
            signs.Add(sign);
            sign.RefreshContents();
        }

        public void Deregister(CompNameSign sign)
        {
            signs.Remove(sign);
        }

        public override void MapComponentTick()
        {
            if (Find.TickManager.TicksGame % SignConstants.StateCheckIntervalTicks == 0)
            {
                RefreshNow();
            }
        }

        /// <summary>Reads every sign's colonist again without waiting for the next check.</summary>
        public void RefreshNow()
        {
            for (int i = 0; i < signs.Count; i++)
            {
                signs[i].RefreshContents();
            }
        }
    }
}
