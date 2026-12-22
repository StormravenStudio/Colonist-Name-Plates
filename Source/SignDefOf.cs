using RimWorld;
using Verse;

namespace ColonistNamePlates
{
    [DefOf]
    public static class SignDefOf
    {
        public static ThingDef CNP_NameSign;
        public static ThingDef CNP_NameMarking;

        static SignDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(SignDefOf));
        }
    }
}
