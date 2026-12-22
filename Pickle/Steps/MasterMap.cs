using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ColonistNamePlates.Steps
{
    /// <summary>One of the master map's colonists and where they stand.</summary>
    internal sealed class TestColonist
    {
        public readonly string Name;
        public readonly string LastName;
        public readonly bool Female;
        public readonly int X;
        public readonly int Z;

        public TestColonist(string name, string lastName, bool female, int x, int z)
        {
            Name = name;
            LastName = lastName;
            Female = female;
            X = x;
            Z = z;
        }
    }

    /// <summary>
    /// The definition of the master test map, as written at the top of wall-sign.feature: every value
    /// the master test save is built from. Bump <see cref="DefinitionVersion"/> whenever the build
    /// code changes in a way these values don't show, so the master is rebuilt. Pure data and file
    /// helpers, safe on any thread.
    /// </summary>
    internal static class MasterMap
    {
        public const string Name = "nameplates-base";
        public const string PackageId = "daraynlb.colonistnameplates";
        public const int DefinitionVersion = 1;
        public const int WorldSeed = 20261221;

        public static string WorldSeedString => WorldSeed.ToString(CultureInfo.InvariantCulture);

        public const int MapSize = 200;
        public const int AreaMin = 70, AreaMax = 130;

        /// <summary>The left-right wall.</summary>
        public const int NorthWallZ = 110, NorthWallMinX = 80, NorthWallMaxX = 120;

        /// <summary>The up-down wall.</summary>
        public const int EastWallX = 125, EastWallMinZ = 80, EastWallMaxZ = 105;

        public const int Wood = 500, Steel = 200;
        public const int StockX = 90, StockZ = 75, StockRadius = 6;

        public const int ColonistAge = 25;

        public static readonly TestColonist[] Colonists =
        {
            new TestColonist("Ada", "Ashby", true, 75, 75),
            new TestColonist("Bram", "Birch", false, 76, 75),
            new TestColonist("Cleo", "Carver", true, 77, 75),
        };

        public const string BuildSaveName = "ColonistNamePlatesTests-master-build";
        public const string TrialSaveName = "ColonistNamePlatesTests-master-trial";
        public const string ScenarioSavePrefix = "ColonistNamePlatesTests-";

        /// <summary>What the fingerprint hashes; the stamp keeps a readable copy.</summary>
        public static string CanonicalText => string.Join("\n", new[]
        {
            "name=" + Name,
            "definitionVersion=" + DefinitionVersion,
            "worldSeed=" + WorldSeedString,
            "mapSize=" + MapSize,
            "tile=first temperate forest tile, flat, that allows a settlement; summer",
            "start=Crashlanded quick test, run until the drop pods have landed",
            "storyteller=no incidents",
            "research=none done",
            $"testArea=({AreaMin},{AreaMin})-({AreaMax},{AreaMax}) bare soil, unroofed, unfogged, empty but for what follows",
            $"northWall=wooden, z={NorthWallZ}, x={NorthWallMinX}..{NorthWallMaxX}",
            $"eastWall=wooden, x={EastWallX}, z={EastWallMinZ}..{EastWallMaxZ}",
            $"colonists=drafted adults aged {ColonistAge}, nothing disabled: "
                + string.Join("; ", Colonists.Select(c => $"{c.Name} {c.LastName} ({c.X},{c.Z})")),
            $"stock={Wood} wood and {Steel} steel around ({StockX},{StockZ}), none elsewhere",
            "pawns=no others",
            "paused=true",
        }) + "\n";

        public static string Fingerprint => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(CanonicalText))).ToLowerInvariant();

        public static string FileSha256(string path)
        {
            using FileStream stream = File.OpenRead(path);
            return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
        }

        public static string RwsPath(string fixturesDir) => Path.Combine(fixturesDir, Name + ".rws");

        public static string TmpPath(string fixturesDir) => Path.Combine(fixturesDir, Name + ".rws.tmp");

        public static string StampPath(string fixturesDir) => Path.Combine(fixturesDir, Name + ".fingerprint.txt");

        public static bool IsUnder(string path, string dir)
        {
            string full = Path.GetFullPath(path).Replace('/', '\\').TrimEnd('\\');
            string root = Path.GetFullPath(dir).Replace('/', '\\').TrimEnd('\\');
            return full.Equals(root, StringComparison.OrdinalIgnoreCase) || full.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>The stamp next to the master save, written last in a build.</summary>
    internal sealed class MasterStamp
    {
        private const string DefinitionHeader = "--- definition ---";

        public string Fingerprint;
        public string RwsSha256;
        public string GameVersion;
        public List<string> Mods = new List<string>();

        public static MasterStamp Read(string path)
        {
            var stamp = new MasterStamp();
            foreach (string line in File.ReadAllLines(path).TakeWhile(l => l != DefinitionHeader))
            {
                int eq = line.IndexOf('=');
                if (eq <= 0)
                {
                    continue;
                }

                string value = line.Substring(eq + 1);
                switch (line.Substring(0, eq))
                {
                    case "fingerprint": stamp.Fingerprint = value; break;
                    case "rwsSha256": stamp.RwsSha256 = value; break;
                    case "gameVersion": stamp.GameVersion = value; break;
                    case "mods": stamp.Mods = value.Split(';').ToList(); break;
                }
            }

            return stamp;
        }

        public void Write(string path)
        {
            File.WriteAllText(path,
                $"fingerprint={Fingerprint}\nrwsSha256={RwsSha256}\ngameVersion={GameVersion}\nmods={string.Join(";", Mods)}\n"
                + DefinitionHeader + "\n" + MasterMap.CanonicalText,
                new UTF8Encoding(false));
        }
    }
}
