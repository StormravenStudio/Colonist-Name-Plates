using System;
using System.Diagnostics;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorks.Pickle.Runtime;
using Verse;

namespace ColonistNamePlates.Steps
{
    /// <summary>
    /// Shared plumbing for the steps. Test tooling only, never shipped in the mod's DLL.
    ///
    /// Threading: once a game is running, Pickle calls steps on a thread-pool thread, and RimWorld
    /// refuses map access there. Every step does ALL of its game access inside <see cref="OnMain{T}"/>,
    /// which posts the work to Pickle's main-thread queue (PickleDriver.Post) and hands back the
    /// result. Nothing touches the game after an await, wherever that resumes. Waiting is done by
    /// polling with OnMain between awaits, never by blocking the main thread.
    /// </summary>
    internal static class Harness
    {
        internal const string LogPrefix = "[ColonistNamePlates tests] ";

        /// <summary>Runs <paramref name="work"/> on the game's main thread and returns its result. An
        /// exception it throws (including a failed ctx.Assert/Require) faults the returned task.</summary>
        internal static Task<T> OnMain<T>(Func<T> work)
        {
            var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            PickleDriver.Post(() =>
            {
                try
                {
                    tcs.SetResult(work());
                }
                catch (Exception ex)
                {
                    tcs.SetException(ex);
                }
            });
            return tcs.Task;
        }

        internal static Task OnMain(Action work) => OnMain(() => { work(); return true; });

        /// <summary>The current map, or a failed setup if no game is running. Main thread only.</summary>
        internal static Map RequireMap(PickleContext ctx)
        {
            Map map = Current.ProgramState == ProgramState.Playing ? Find.CurrentMap : null;
            ctx.Require(map != null, "no current map; load the master test save first (Background)");
            return map;
        }

        /// <summary>Polls the condition on the main thread until it is true. False when the timeout
        /// (real time) passes first.</summary>
        internal static async Task<bool> PollUntil(PickleContext ctx, Func<bool> condition, double timeoutSeconds, int framesBetween = 5)
        {
            Stopwatch clock = Stopwatch.StartNew();
            while (true)
            {
                if (await OnMain(condition))
                {
                    return true;
                }

                if (clock.Elapsed.TotalSeconds > timeoutSeconds)
                {
                    return false;
                }

                await ctx.WaitFrames(framesBetween);
            }
        }
    }
}
