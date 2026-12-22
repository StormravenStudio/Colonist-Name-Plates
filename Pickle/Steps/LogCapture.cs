using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using HarmonyLib;
using RimWorks.Pickle;
using UnityEngine;
using Verse;

namespace ColonistNamePlates.Steps
{
    internal enum LogLineKind
    {
        Error,
        Warning,
    }

    /// <summary>One captured error or warning.</summary>
    internal sealed class LogLine
    {
        public LogLineKind Kind;
        public string Text;
        public string StackTrace;
        public string Source;

        public LogLine(LogLineKind kind, string text, string stackTrace, string source)
        {
            Kind = kind;
            Text = text ?? string.Empty;
            StackTrace = stackTrace ?? string.Empty;
            Source = source;
        }
    }

    /// <summary>
    /// Collects every error and warning logged while a capture is open: through patches on
    /// Log.Error(string) and Log.Warning(string), and through Unity's log callback for errors that
    /// don't go through those. Start and Stop on the main thread.
    /// </summary>
    internal static class LogCapture
    {
        private static readonly string OwnFramePrefix = typeof(LogCapture).FullName;
        private static readonly List<LogLine> Captured = new List<LogLine>();

        private static bool patched;
        private static volatile bool capturing;

        [ThreadStatic]
        private static int insideLogCall;

        public static bool IsCapturing => capturing;

        public static void Start()
        {
            if (!patched)
            {
                var error = AccessTools.Method(typeof(Log), nameof(Log.Error), new[] { typeof(string) });
                var warning = AccessTools.Method(typeof(Log), nameof(Log.Warning), new[] { typeof(string) });
                if (error == null || warning == null)
                {
                    throw new InvalidOperationException("Log.Error(string) or Log.Warning(string) was not found; the log capture can't be installed");
                }

                var harmony = new Harmony("colonistnameplates.pickle-steps.log");
                var prefix = new HarmonyMethod(typeof(LogCapture), nameof(EnterPrefix));
                var finalizer = new HarmonyMethod(typeof(LogCapture), nameof(LeaveFinalizer));
                harmony.Patch(error, prefix: prefix, postfix: new HarmonyMethod(typeof(LogCapture), nameof(ErrorPostfix)), finalizer: finalizer);
                harmony.Patch(warning, prefix: prefix, postfix: new HarmonyMethod(typeof(LogCapture), nameof(WarningPostfix)), finalizer: finalizer);
                Application.logMessageReceivedThreaded += OnUnityLog;
                patched = true;
            }

            lock (Captured)
            {
                Captured.Clear();
            }

            capturing = true;
        }

        public static List<LogLine> Stop()
        {
            capturing = false;
            lock (Captured)
            {
                return Captured.ToList();
            }
        }

        private static void EnterPrefix() => insideLogCall++;

        private static Exception LeaveFinalizer(Exception __exception)
        {
            insideLogCall = Math.Max(0, insideLogCall - 1);
            return __exception;
        }

        private static void ErrorPostfix(string __0) => AddFromLog(LogLineKind.Error, __0, "Log.Error");

        private static void WarningPostfix(string __0) => AddFromLog(LogLineKind.Warning, __0, "Log.Warning");

        private static void AddFromLog(LogLineKind kind, string text, string source)
        {
            if (!capturing)
            {
                return;
            }

            // This class's own frames name the mod's namespace and would make every warning look like ours.
            string stack = string.Join("\n", (Environment.StackTrace ?? string.Empty).Split('\n')
                .Select(l => l.TrimEnd('\r'))
                .Where(l => l.Trim().Length > 0
                    && l.IndexOf(OwnFramePrefix, StringComparison.Ordinal) < 0
                    && l.IndexOf("System.Environment.get_StackTrace", StringComparison.Ordinal) < 0));
            lock (Captured)
            {
                Captured.Add(new LogLine(kind, text, stack, source));
            }
        }

        private static void OnUnityLog(string condition, string stackTrace, LogType type)
        {
            // Lines raised from inside Log.Error or Log.Warning are already captured there.
            if (!capturing || insideLogCall > 0 || (type != LogType.Error && type != LogType.Exception && type != LogType.Assert))
            {
                return;
            }

            lock (Captured)
            {
                Captured.Add(new LogLine(LogLineKind.Error, condition, stackTrace, "Unity " + type));
            }
        }
    }

    /// <summary>A copy of the errors and warnings logged while the game started, taken when Pickle
    /// builds its step table, before any scenario.</summary>
    [PickleEntry]
    public static class StartupLogSnapshot
    {
        private static List<LogLine> startupLines;

        internal static List<LogLine> StartupLines => startupLines;

        public static void Init()
        {
            if (startupLines == null)
            {
                Take();
            }
        }

        internal static void Take()
        {
            startupLines = Log.Messages.ToList()
                .Where(m => m.type == LogMessageType.Warning || m.type == LogMessageType.Error)
                .Select(m => new LogLine(
                    m.type == LogMessageType.Error ? LogLineKind.Error : LogLineKind.Warning,
                    m.text,
                    m.StackTrace,
                    "startup log"))
                .ToList();
        }
    }

    /// <summary>
    /// The log rule of loads-cleanly.feature: every error fails; a warning fails only if its text or
    /// stack trace involves Colonist Name Plates; other warnings are listed in the report and ignored.
    /// Main thread only.
    /// </summary>
    internal static class LogRule
    {
        private static List<string> markers;

        public static List<string> Check(PickleContext ctx, string where, IEnumerable<LogLine> lines)
        {
            markers ??= BuildMarkers();
            var failing = new List<string>();
            var ignored = new StringBuilder();
            int ignoredCount = 0;

            foreach (LogLine line in lines)
            {
                if (line.Kind == LogLineKind.Error)
                {
                    failing.Add($"error ({line.Source}): {line.Text.Trim()}\n{line.StackTrace}");
                    continue;
                }

                string marker = markers.FirstOrDefault(m => line.Text.IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0
                    || line.StackTrace.IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0);
                if (marker != null)
                {
                    failing.Add($"warning involving Colonist Name Plates ({line.Source}; matched \"{marker}\"): {line.Text.Trim()}\n{line.StackTrace}");
                }
                else
                {
                    ignored.Append('\n').Append(++ignoredCount).Append(". (").Append(line.Source).Append(") ").Append(line.Text.Trim());
                }
            }

            ctx.Attach(where + "-ignored-warnings", $"{ignoredCount} warning(s) not involving Colonist Name Plates ignored; {failing.Count} failure(s).{ignored}");
            return failing;
        }

        private static List<string> BuildMarkers()
        {
            var set = new List<string> { "ColonistNamePlates", "CNP_", "Colonist Name Plates", MasterMap.PackageId };
            ModContentPack mod = LoadedModManager.RunningModsListForReading
                .FirstOrDefault(m => string.Equals(m.PackageId, MasterMap.PackageId, StringComparison.OrdinalIgnoreCase));
            if (mod != null && !string.IsNullOrEmpty(mod.RootDir))
            {
                set.Add(mod.RootDir.Replace('\\', '/'));
                set.Add(mod.RootDir.Replace('/', '\\'));
                foreach (Assembly asm in mod.assemblies?.loadedAssemblies ?? new List<Assembly>())
                {
                    set.Add(asm.GetName().Name);
                }
            }

            return set;
        }
    }
}
