using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonistNamePlates
{
    /// <summary>
    /// What stands for a skill on a sign (research R9): an icon for the base game's skills, a short
    /// form of the name for any other. Textures are loaded at startup, on the main thread, because
    /// a sign can read them while a save is loading on another one.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class SkillIcons
    {
        private const string Folder = "ColonistNamePlates/Skills/";
        private const int ShortLabelLength = 4;

        private static readonly Dictionary<string, Texture2D> Icons = new Dictionary<string, Texture2D>();
        private static readonly Texture2D MinorPassion = ContentFinder<Texture2D>.Get("UI/Icons/PassionMinor");
        private static readonly Texture2D MajorPassion = ContentFinder<Texture2D>.Get("UI/Icons/PassionMajor");

        static SkillIcons()
        {
            string[] baseSkills =
            {
                "Shooting", "Melee", "Construction", "Mining", "Cooking", "Plants",
                "Animals", "Crafting", "Artistic", "Medicine", "Social", "Intellectual",
            };

            foreach (string defName in baseSkills)
            {
                Texture2D icon = ContentFinder<Texture2D>.Get(Folder + defName, false);
                if (icon != null)
                {
                    Icons[defName] = icon;
                }
            }
        }

        /// <summary>The skill's icon, or null when it has none.</summary>
        public static Texture2D IconFor(SkillDef skill)
        {
            return Icons.TryGetValue(skill.defName, out Texture2D icon) ? icon : null;
        }

        /// <summary>The first few letters of the skill's name, for a skill without an icon.</summary>
        public static string ShortLabelFor(SkillDef skill)
        {
            string label = skill.skillLabel.CapitalizeFirst();
            if (label.Length <= ShortLabelLength)
            {
                return label;
            }

            // Never between the two halves of one character.
            int length = char.IsHighSurrogate(label[ShortLabelLength - 1]) ? ShortLabelLength - 1 : ShortLabelLength;
            return label.Substring(0, length).TrimEnd();
        }

        /// <summary>One flame or two, as in the game's skill list.</summary>
        public static Texture2D Flames(int count)
        {
            return count == 1 ? MinorPassion : MajorPassion;
        }
    }
}
