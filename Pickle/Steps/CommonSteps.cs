using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using UnityEngine;
using Verse;
using static ColonistNamePlates.Steps.Harness;

namespace ColonistNamePlates.Steps
{
    /// <summary>
    /// The steps every feature file shares (contracts/test-steps.md, CommonSteps). Scenarios load the
    /// master save with Pickle's stock 'the save ... is loaded', between the two master steps here.
    /// </summary>
    [PickleSteps]
    public class CommonSteps
    {
        private const float CameraTolerance = 0.01f;

        /// <summary>The trial load runs once per game session.</summary>
        private static bool trialLoadPassed;

        /// <summary>What one scenario remembers between these steps.</summary>
        private sealed class Noted
        {
            public string RwsPath;
            public DateTime? WriteTimeUtc;
            public Vector3? CameraPosition;
            public float CameraSize;
        }

        private static readonly ConditionalWeakTable<PickleContext, Noted> States = new ConditionalWeakTable<PickleContext, Noted>();

        // ====================================================================================
        // The master test save
        // ====================================================================================

        [Given("the master test save {string} is up to date", TimeoutSeconds = 600)]
        public async Task MasterIsUpToDate(PickleContext ctx, string name)
        {
            RequireMasterName(ctx, name);
            MasterSave.Env env = await OnMain(() => MasterSave.Locate(ctx));

            string reason = MasterSave.RebuildReason(env);
            bool built = false;
            if (reason != null)
            {
                await MasterSave.Build(ctx, env, reason);
                built = true;
            }

            if (built || !trialLoadPassed)
            {
                List<string> problems = await MasterSave.TrialLoad(ctx, env, "master-trial-load-1");
                if (problems.Count > 0 && !built)
                {
                    ctx.Attach("master-trial-load-1", string.Join("\n", problems));
                    await MasterSave.Build(ctx, env, "the trial load was not clean");
                    problems = await MasterSave.TrialLoad(ctx, env, "master-trial-load-2");
                }

                ctx.Require(problems.Count == 0, $"the master test save {env.RwsPath} does not load cleanly:\n" + string.Join("\n", problems.Take(20)));
                trialLoadPassed = true;
            }

            Noted noted = States.GetOrCreateValue(ctx);
            noted.RwsPath = env.RwsPath;
            noted.WriteTimeUtc = File.GetLastWriteTimeUtc(env.RwsPath);

            string listProblem = await OnMain(MasterSave.RefreshFixtureList);
            ctx.Require(listProblem == null, listProblem);

            // Capture the log of the stock load step that runs next; closed by the map check.
            await OnMain(LogCapture.Start);
        }

        [Given("the loaded map matches the master test map definition", TimeoutSeconds = 60)]
        public async Task LoadedMapMatches(PickleContext ctx)
        {
            await OnMain(() =>
            {
                bool wasCapturing = LogCapture.IsCapturing;
                List<LogLine> logged = LogCapture.Stop();
                ctx.Require(wasCapturing, "the master load's log was not being captured; run 'the master test save ... is up to date' just before loading it");
                List<string> failing = LogRule.Check(ctx, "master-load", logged);
                ctx.Require(failing.Count == 0, "loading the master test save logged errors or warnings:\n" + string.Join("\n", failing.Take(20)));
            });

            // The storyteller's comps come back on every load.
            await MasterBuild.QuietWhenInControl(ctx);

            await OnMain(() =>
            {
                List<string> problems = MasterBuild.CheckMap(RequireMap(ctx));
                ctx.Require(problems.Count == 0, "the loaded map does not match the master test map definition:\n" + string.Join("\n", problems));
            });
        }

        [Then("the master test save {string} was not changed")]
        public async Task MasterNotChanged(PickleContext ctx, string name)
        {
            RequireMasterName(ctx, name);
            MasterSave.Env env = await OnMain(() => MasterSave.Locate(ctx));
            ctx.Require(File.Exists(env.StampPath), $"the master's stamp {env.StampPath} is missing");
            ctx.Assert(File.Exists(env.RwsPath), $"the master test save {env.RwsPath} is gone");
            ctx.Assert(MasterMap.FileSha256(env.RwsPath) == MasterStamp.Read(env.StampPath).RwsSha256, $"the master test save {env.RwsPath} was changed");

            Noted noted = States.GetOrCreateValue(ctx);
            if (noted.WriteTimeUtc.HasValue)
            {
                ctx.Assert(File.GetLastWriteTimeUtc(env.RwsPath) == noted.WriteTimeUtc.Value,
                    $"the master test save {env.RwsPath} was written to during the scenario");
            }
        }

        private static void RequireMasterName(PickleContext ctx, string name)
        {
            ctx.Require(name == MasterMap.Name, $"this mod has one master test save, \"{MasterMap.Name}\"; \"{name}\" is not it");
        }

        // ====================================================================================
        // Save and reload, and time
        // ====================================================================================

        [When("I save and reload the game", TimeoutSeconds = 300)]
        public Task SaveAndReload(PickleContext ctx)
        {
            return SaveAndReload(ctx, null, null);
        }

        /// <summary>Saves the game under a scenario name, optionally changes the file, and loads it
        /// back.</summary>
        /// <param name="edit">Changes the written save before it is loaded, or null. Runs off the main
        /// thread, so it must not touch the game.</param>
        /// <param name="expected">Picks out log lines the change itself is bound to cause, or null.</param>
        internal static async Task SaveAndReload(PickleContext ctx, Action<string> edit, Func<LogLine, bool> expected)
        {
            MasterSave.Env env = await OnMain(() => MasterSave.Locate(ctx));
            string saveName = MasterMap.ScenarioSavePrefix + "reload-" + Guid.NewGuid().ToString("N");
            string path = await OnMain(() =>
            {
                RequireMap(ctx);
                return GenFilePaths.FilePathForSavedGame(saveName);
            });
            ctx.Require(!MasterMap.IsUnder(path, env.FixturesDir), $"refusing to save a scenario into the fixtures folder: {path}");

            try
            {
                await OnMain(LogCapture.Start);
                string problem = null;
                List<LogLine> logged;
                try
                {
                    await OnMain(() => GameDataSaveLoader.SaveGame(saveName));
                    bool saved = await PollUntil(ctx, () => File.Exists(path) && !LongEventHandler.AnyEventNowOrWaiting, MasterSave.SaveTimeoutSeconds);
                    ctx.Require(saved, $"the game did not write the scenario's save {path}");
                    edit?.Invoke(path);
                    problem = await MasterSave.LoadSave(ctx, saveName);
                }
                finally
                {
                    logged = await OnMain(LogCapture.Stop);
                }

                ctx.Require(problem == null, $"loading the scenario's save back failed: {problem}");
                if (expected != null)
                {
                    logged.RemoveAll(line => expected(line));
                }

                List<string> failing = await OnMain(() => LogRule.Check(ctx, "save-and-reload", logged));
                ctx.Assert(failing.Count == 0, "saving and reloading logged errors or warnings:\n" + string.Join("\n", failing.Take(20)));
            }
            finally
            {
                MasterSave.DeleteIfExists(path);
            }
        }

        /// <summary>Runs the game for real ticks, paused or not, letting frames draw between chunks.</summary>
        [When("the game runs for {int} ticks", TimeoutSeconds = 300)]
        public async Task GameRuns(PickleContext ctx, int ticks)
        {
            const int TicksPerChunk = 60;
            ctx.Require(ticks > 0, "the number of ticks must be above 0");
            int target = await OnMain(() =>
            {
                RequireMap(ctx);
                return Find.TickManager.TicksGame + ticks;
            });

            while (!await OnMain(() =>
            {
                for (int i = 0; i < TicksPerChunk && Find.TickManager.TicksGame < target; i++)
                {
                    Find.TickManager.DoSingleTick();
                }

                return Find.TickManager.TicksGame >= target;
            }))
            {
                await ctx.WaitFrames(1);
            }

            // One drawn frame after the last tick, for anything painted from the new state.
            await ctx.WaitFrames(1);
        }

        // ====================================================================================
        // Load checks
        // ====================================================================================

        [Then("the texture {string} exists")]
        public Task TextureExists(PickleContext ctx, string path)
        {
            return OnMain(() => ctx.Assert(ContentFinder<Texture2D>.Get(path, false) != null, $"no texture at \"{path}\""));
        }

        [Then("the text key {string} exists")]
        public Task TextKeyExists(PickleContext ctx, string key)
        {
            return OnMain(() => ctx.Assert(key.CanTranslate(), $"no text for the key \"{key}\""));
        }

        [Then("no warnings involving Colonist Name Plates were logged while the game started")]
        public Task NoOwnStartupWarnings(PickleContext ctx)
        {
            return OnMain(() =>
            {
                if (StartupLogSnapshot.StartupLines == null)
                {
                    StartupLogSnapshot.Take();
                }

                List<string> failing = LogRule.Check(ctx, "startup", StartupLogSnapshot.StartupLines);
                ctx.Assert(failing.Count == 0, "logged while the game started:\n" + string.Join("\n", failing));
            });
        }

        // ====================================================================================
        // Camera
        // ====================================================================================

        [When("I set the camera size to {int}")]
        public async Task SetCameraSize(PickleContext ctx, int size)
        {
            await OnMain(() =>
            {
                RequireMap(ctx);
                Find.CameraDriver.SetRootSize(size);
            });
            await ctx.WaitFrames(3);
            await OnMain(() => ctx.Require(Mathf.Abs(Find.CameraDriver.RootSize - size) < CameraTolerance,
                $"the camera size is {Find.CameraDriver.RootSize}, not {size}"));
        }

        /// <summary>Remembers where the camera is, for 'the camera has not moved or zoomed'. Every
        /// click step calls this before it clicks. Main thread only.</summary>
        internal static void NoteCamera(PickleContext ctx)
        {
            Noted noted = States.GetOrCreateValue(ctx);
            noted.CameraPosition = CameraPosition(ctx);
            noted.CameraSize = Find.CameraDriver.RootSize;
        }

        [Then("the camera has not moved or zoomed")]
        public async Task CameraUnchanged(PickleContext ctx)
        {
            // Give a jump or a pan the frames it would need to show.
            await ctx.WaitFrames(10);
            await OnMain(() =>
            {
                Noted noted = States.GetOrCreateValue(ctx);
                ctx.Require(noted.CameraPosition.HasValue, "the camera was never noted; a click step does that");
                Vector3 before = noted.CameraPosition.Value;
                Vector3 now = CameraPosition(ctx);
                float size = Find.CameraDriver.RootSize;
                ctx.Assert(Mathf.Abs(now.x - before.x) < CameraTolerance && Mathf.Abs(now.z - before.z) < CameraTolerance,
                    $"the camera moved from ({before.x:0.##}, {before.z:0.##}) to ({now.x:0.##}, {now.z:0.##})");
                ctx.Assert(Mathf.Abs(size - noted.CameraSize) < CameraTolerance,
                    $"the camera zoomed from size {noted.CameraSize:0.##} to {size:0.##}");
            });
        }

        /// <summary>The camera's own position, without screen shake.</summary>
        private static Vector3 CameraPosition(PickleContext ctx)
        {
            FieldInfo field = AccessTools.Field(typeof(CameraDriver), "rootPos");
            ctx.Require(field != null, "the camera's position field was not found");
            return (Vector3)field.GetValue(Find.CameraDriver);
        }
    }
}
