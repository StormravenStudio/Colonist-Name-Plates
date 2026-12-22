using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorks.Pickle.Run;
using RimWorks.Pickle.Web;
using RimWorld;
using Verse;
using static ColonistNamePlates.Steps.Harness;

namespace ColonistNamePlates.Steps
{
    /// <summary>
    /// The master test save's files: built into this mod's Pickle/Fixtures folder when missing or out
    /// of date, trial-loaded, and never saved over. All game access is inside OnMain; file work runs
    /// on the step thread.
    /// </summary>
    internal static class MasterSave
    {
        private const double LoadTimeoutSeconds = 240;
        public const double SaveTimeoutSeconds = 60;

        internal sealed class Env
        {
            public string FixturesDir;
            public string RwsPath;
            public string TmpPath;
            public string StampPath;
            public string GameVersion;
            public List<string> Mods;
        }

        /// <summary>Main thread only.</summary>
        public static Env Locate(PickleContext ctx)
        {
            ModContentPack mod = LoadedModManager.RunningModsListForReading
                .FirstOrDefault(m => string.Equals(m.PackageId, MasterMap.PackageId, StringComparison.OrdinalIgnoreCase));
            ctx.Require(mod != null, $"the mod {MasterMap.PackageId} is not among the running mods");

            string dir = Path.Combine(mod.RootDir, "Pickle", "Fixtures");
            return new Env
            {
                FixturesDir = dir,
                RwsPath = MasterMap.RwsPath(dir),
                TmpPath = MasterMap.TmpPath(dir),
                StampPath = MasterMap.StampPath(dir),
                GameVersion = VersionControl.CurrentVersionStringWithRev,
                Mods = LoadedModManager.RunningModsListForReading.Select(m => m.PackageId).ToList(),
            };
        }

        /// <summary>Null when the master can be used as it is.</summary>
        public static string RebuildReason(Env env)
        {
            if (!File.Exists(env.RwsPath) || !File.Exists(env.StampPath))
            {
                return "the master save or its stamp is missing";
            }

            MasterStamp stamp = MasterStamp.Read(env.StampPath);
            if (stamp.Fingerprint != MasterMap.Fingerprint)
            {
                return "the definition changed";
            }

            if (stamp.RwsSha256 != MasterMap.FileSha256(env.RwsPath))
            {
                return "the master was changed after it was built";
            }

            if (stamp.GameVersion != env.GameVersion)
            {
                return "the game version changed";
            }

            return stamp.Mods.SequenceEqual(env.Mods, StringComparer.OrdinalIgnoreCase) ? null : "the active mod list changed";
        }

        public static async Task Build(PickleContext ctx, Env env, string reason)
        {
            await OnMain(() => Log.Message($"{LogPrefix}building the master test save: {reason}"));
            Directory.CreateDirectory(env.FixturesDir);
            DeleteIfExists(env.StampPath);
            DeleteIfExists(env.TmpPath);

            await MasterBuild.BuildMap(ctx);

            string buildSaveName = MasterMap.BuildSaveName + "-" + Guid.NewGuid().ToString("N");
            string savePath = await OnMain(() =>
            {
                string path = GenFilePaths.FilePathForSavedGame(buildSaveName);
                ctx.Require(!MasterMap.IsUnder(path, env.FixturesDir), $"the game's save list {path} is inside the fixtures folder");
                GameDataSaveLoader.SaveGame(buildSaveName);
                return path;
            });

            bool saved = await PollUntil(ctx, () => File.Exists(savePath) && !LongEventHandler.AnyEventNowOrWaiting, SaveTimeoutSeconds);
            ctx.Require(saved, $"building the master: the game did not write {savePath}");

            File.Copy(savePath, env.TmpPath, true);
            File.Move(env.TmpPath, env.RwsPath, true);
            File.Delete(savePath);

            new MasterStamp
            {
                Fingerprint = MasterMap.Fingerprint,
                RwsSha256 = MasterMap.FileSha256(env.RwsPath),
                GameVersion = env.GameVersion,
                Mods = env.Mods,
            }.Write(env.StampPath);
            ctx.Attach("master-build", $"reason: {reason}\nsaved to {env.RwsPath}");
        }

        /// <summary>Loads a copy of the master and returns the problems; empty means clean.</summary>
        public static async Task<List<string>> TrialLoad(PickleContext ctx, Env env, string where)
        {
            var problems = new List<string>();
            string trialPath = await OnMain(() => GenFilePaths.FilePathForSavedGame(MasterMap.TrialSaveName));
            ctx.Require(!MasterMap.IsUnder(trialPath, env.FixturesDir), $"the trial copy {trialPath} would be inside the fixtures folder");
            File.Copy(env.RwsPath, trialPath, true);
            try
            {
                await OnMain(LogCapture.Start);
                string loadProblem;
                List<LogLine> logged;
                try
                {
                    loadProblem = await LoadSave(ctx, MasterMap.TrialSaveName);
                }
                finally
                {
                    logged = await OnMain(LogCapture.Stop);
                }

                problems.AddRange(await OnMain(() => LogRule.Check(ctx, where, logged)));
                if (loadProblem != null)
                {
                    problems.Add(loadProblem);
                }
                else
                {
                    problems.AddRange(await OnMain(() =>
                    {
                        MasterBuild.QuietTheGame();
                        return MasterBuild.CheckMap(Find.CurrentMap);
                    }));
                }
            }
            finally
            {
                DeleteIfExists(trialPath);
            }

            return problems;
        }

        /// <summary>
        /// Pickle lists every suite's fixtures when the run starts, so a master built during the
        /// run is unknown to the stock load step. Rescan the running session's list, as Pickle's
        /// own save-recording step does. Null on success, otherwise what went wrong. Main thread only.
        /// </summary>
        public static string RefreshFixtureList()
        {
            RunSession session = PickleHttpServer.ActiveSession;
            FieldInfo suites = AccessTools.Field(typeof(RunSession), "suites");
            MethodInfo discover = AccessTools.Method("RimWorks.Pickle.SuiteScanner:DiscoverSuites");
            if (session == null || suites == null || discover == null)
            {
                return "cannot refresh Pickle's fixture list, so it may not find a master built during this run; "
                    + $"Pickle's internals changed (session: {session != null}, suites field: {suites != null}, DiscoverSuites: {discover != null})";
            }

            suites.SetValue(session, discover.Invoke(null, null));
            return null;
        }

        /// <summary>Loads a save from the save list. Null on success, otherwise what went wrong.</summary>
        public static async Task<string> LoadSave(PickleContext ctx, string saveName)
        {
            Game before = await OnMain(() =>
            {
                Game g = Current.Game;
                GameDataSaveLoader.LoadGame(saveName);
                return g;
            });

            bool settled = await PollUntil(ctx, () =>
                !LongEventHandler.AnyEventNowOrWaiting
                && ((Current.ProgramState == ProgramState.Entry && Current.Game == null)
                    || (Current.ProgramState == ProgramState.Playing && Current.Game != null && !ReferenceEquals(Current.Game, before) && Find.CurrentMap != null)),
                LoadTimeoutSeconds, framesBetween: 10);

            if (!settled || !await OnMain(() => Current.ProgramState == ProgramState.Playing && Find.CurrentMap != null))
            {
                return $"the save \"{saveName}\" did not load: " + await OnMain(MasterBuild.DescribeGameState);
            }

            await ctx.WaitFrames(10);
            await OnMain(MasterBuild.CloseDialogs);
            return null;
        }

        public static void DeleteIfExists(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
