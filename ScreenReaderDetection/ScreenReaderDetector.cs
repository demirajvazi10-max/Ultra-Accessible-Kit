using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace UltraAccessibleKit
{
    /// <summary>
    /// Detects whether a screen reader (JAWS, NVDA, Windows Narrator, etc.) is
    /// currently running, so an app can automatically start in the right mode.
    /// </summary>
    /// <remarks>
    /// No detection method is 100% reliable — this is the best available signal,
    /// not a guarantee. Every Ultra app should still keep a manual override
    /// (e.g. a "Display mode" menu / shortcut) regardless of what this returns.
    /// </remarks>
    public static class ScreenReaderDetector
    {
        // SPI_GETSCREENREADER (0x0046): the standard Windows-wide flag that
        // JAWS, NVDA and Narrator set when they start, specifically so apps can
        // detect them. WPF doesn't expose it, so the native API is called directly.
        private const uint SPI_GETSCREENREADER = 0x0046;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, ref bool pvParam, uint fWinIni);

        // Exact process names (without ".exe"), so other programs that merely
        // contain a similar word (a "Dolphin" emulator, "Fusion 360"...) are not
        // mistaken for a screen reader.
        private static readonly Dictionary<string, string> KnownProcesses = new(StringComparer.OrdinalIgnoreCase)
        {
            ["nvda"] = "NVDA",
            ["jfw"] = "JAWS",
            ["narrator"] = "Narrator",
            ["sa"] = "System Access",
            ["zoomtext"] = "ZoomText",
            ["zt"] = "ZoomText",
            ["fusion"] = "Fusion",
            ["snova"] = "SuperNova",
            ["supernova"] = "SuperNova",
            ["hal"] = "Dolphin",
            ["wineyes"] = "Window-Eyes",
        };

        /// <summary>
        /// True when Windows reports a screen reader, or a known screen reader
        /// process is running.
        /// </summary>
        public static bool IsScreenReaderActive() => IsScreenReaderFlagSet() || FindRunningReader() != null;

        /// <summary>
        /// The name of the running screen reader ("JAWS", "NVDA", "Narrator"...),
        /// "a screen reader" when Windows reports one but it can't be named, or
        /// null when none is running. Useful for messages and logs.
        /// </summary>
        public static string? GetActiveScreenReaderName()
        {
            string? byProcess = FindRunningReader();
            if (byProcess != null) return byProcess;
            return IsScreenReaderFlagSet() ? "a screen reader" : null;
        }

        /// <summary>The Windows-wide "screen reader present" flag on its own.</summary>
        public static bool IsScreenReaderFlagSet()
        {
            bool result = false;
            try
            {
                if (SystemParametersInfo(SPI_GETSCREENREADER, 0, ref result, 0))
                    return result;
            }
            catch { /* not on Windows, or the call is blocked */ }
            return false;
        }

        private static string? FindRunningReader()
        {
            try
            {
                foreach (var proc in Process.GetProcesses())
                {
                    try
                    {
                        if (KnownProcesses.TryGetValue(proc.ProcessName ?? "", out var name))
                            return name;
                    }
                    catch { /* process exited mid-enumeration, or access denied */ }
                    finally { proc.Dispose(); }
                }
            }
            catch { /* enumeration itself can fail in locked-down environments */ }
            return null;
        }
    }
}
