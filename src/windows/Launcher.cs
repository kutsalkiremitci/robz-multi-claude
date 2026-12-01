// multi-claude profile launcher for Windows: claude-profile.exe <name>
//
// What a profile's shortcut runs. It starts the official Claude Desktop on the profile's data folder,
// then, for as long as the profile is open, gives its windows the profile's AppUserModelID, so the
// profile gets its own colored taskbar button. It is `multi-claude open` in a small compiled program:
// a shortcut that starts a hidden PowerShell is what antivirus heuristics flag in .lnk files
// (Kaspersky: HEUR:Trojan.WinLNK.Agent.gen), a shortcut that starts a program is not.
//
// Built by multi-claude.ps1 (Get-Launcher) with the .NET Framework 4 compiler, together with
// MultiClaude.cs, whose Window class does the tagging. C# 5, no other dependencies.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;

[assembly: System.Reflection.AssemblyTitle("multi-claude profile launcher")]
[assembly: System.Reflection.AssemblyProduct("multi-claude")]
[assembly: System.Reflection.AssemblyVersion("0.3.0.0")]

namespace MultiClaude {
    public static class Launcher {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int MessageBox(IntPtr hwnd, string text, string caption, uint type);

        static string logFile;

        [STAThread]
        public static int Main(string[] args) {
            string name = args.Length == 1 ? args[0] : "";
            if (!Regex.IsMatch(name, "^[A-Za-z0-9-]{1,24}$")) { Error("Usage: claude-profile.exe <profile name>"); return 64; }

            string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".multi-claude");
            string profile = Path.Combine(root, @"profiles\" + name);
            if (!Directory.Exists(profile)) { Error("No profile named '" + name + "'. Add it with: multi-claude add " + name); return 1; }
            // The profile folder keeps the profile's spelling, so "work" opens profile "Work" on its own data.
            name = ActualName(Path.Combine(root, "profiles"), name);
            profile = Path.Combine(root, @"profiles\" + name);
            logFile = Path.Combine(profile, "open.log");

            string dataDir = Path.Combine(root, @"data\Claude-" + name);
            string alias = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\claude-desktop.exe");
            if (!File.Exists(alias)) { Error("Claude Desktop was not found. Install it from https://claude.ai/download"); return 1; }

            // Starting Claude again while the profile runs just brings its window forward.
            try { StartClaude(alias, dataDir); }
            catch (Exception e) { Error("Claude could not be started: " + e.Message); return 1; }

            // One watcher per profile, shared with `multi-claude open`; a second launch only had to start Claude.
            bool first;
            var mutex = new Mutex(true, @"Local\MultiClaude-" + name, out first);
            if (!first) { mutex.Dispose(); return 0; }
            try {
                string self = Process.GetCurrentProcess().MainModule.FileName;
                Watch(dataDir, "MultiClaude." + name, "\"" + self + "\" " + name, "Claude " + name, Path.Combine(profile, "icon.ico"));
            } catch (Exception e) { Log("watcher stopped: " + e.Message); }
            finally { mutex.ReleaseMutex(); mutex.Dispose(); }
            return 0;
        }

        static string ActualName(string profiles, string name) {
            foreach (var dir in new DirectoryInfo(profiles).GetDirectories())
                if (string.Equals(dir.Name, name, StringComparison.OrdinalIgnoreCase)) return dir.Name;
            return name;
        }

        // Claude never inherits CLAUDE*/ANTHROPIC* variables (a launch from inside a Claude session would
        // pass that session's on). A profile with its own Claude Code folder gets CLAUDE_CONFIG_DIR.
        static void StartClaude(string alias, string dataDir) {
            string arguments = "--user-data-dir=\"" + dataDir + "\"";
            var info = new ProcessStartInfo(alias, arguments) { UseShellExecute = false };
            var drop = new List<string>();
            foreach (string key in info.EnvironmentVariables.Keys) {
                string upper = key.ToUpperInvariant();
                if (upper.StartsWith("CLAUDE") || upper.StartsWith("ANTHROPIC")) drop.Add(key);
            }
            foreach (string key in drop) info.EnvironmentVariables.Remove(key);
            string codeDir = Path.Combine(dataDir, ".claude");
            if (Directory.Exists(codeDir)) { info.EnvironmentVariables["CLAUDE_CONFIG_DIR"] = codeDir; Log("Claude Code folder: " + codeDir); }
            using (Process.Start(info)) { }
        }

        // Tags the profile's windows until the profile has been closed for a while.
        static void Watch(string dataDir, string id, string relaunch, string displayName, string icon) {
            DateTime start = DateTime.UtcNow;
            DateTime? goneSince = null, checkSince = null;
            bool seen = false;
            var tracked = new Dictionary<uint, DateTime>();   // main process id -> start time (ids get reused)
            var checkedIds = new HashSet<uint>();
            while (true) {
                double elapsed = (DateTime.UtcNow - start).TotalSeconds;
                foreach (uint pid in new List<uint>(tracked.Keys)) if (StartTimeOf(pid) != tracked[pid]) tracked.Remove(pid);
                if (tracked.Count == 0) {   // first start, or Claude restarted itself (it does after signing in)
                    foreach (uint pid in MainProcesses(dataDir)) {
                        DateTime? started = StartTimeOf(pid);
                        if (started.HasValue) tracked[pid] = started.Value;
                    }
                }
                // Before giving windows this profile's button, make sure Claude really runs on its folder.
                var unchecked_ = new List<uint>();
                foreach (uint pid in tracked.Keys) if (!checkedIds.Contains(pid)) unchecked_.Add(pid);
                if (unchecked_.Count > 0) {
                    List<string> used = UsedDataDirs(unchecked_);
                    if (used.Count == 0) {
                        if (!checkSince.HasValue) checkSince = DateTime.UtcNow;
                        if ((DateTime.UtcNow - checkSince.Value).TotalSeconds < 20) { Thread.Sleep(300); continue; }   // helpers not started yet
                        Log("could not tell which data folder Claude uses");
                    }
                    foreach (string dir in used) {
                        if (!SamePath(dir, dataDir)) { Log("Claude opened " + dir + " instead of " + dataDir + "; its windows keep the regular Claude button"); return; }
                    }
                    foreach (uint pid in unchecked_) checkedIds.Add(pid);
                    checkSince = null;
                }
                if (tracked.Count > 0) {
                    seen = true; goneSince = null;
                    foreach (IntPtr hwnd in Window.Of(new List<uint>(tracked.Keys).ToArray())) {
                        try {
                            if (Window.GetId(hwnd) != id) { Window.Tag(hwnd, id, relaunch, displayName, icon); Log("tagged window " + hwnd); }
                        } catch (Exception e) { Log("tagging window " + hwnd + " failed: " + e.Message); }
                    }
                } else {
                    if (!goneSince.HasValue) goneSince = DateTime.UtcNow;
                    int grace = elapsed < 60 ? 60 : 15;   // a first launch builds the profile: be patient
                    if ((DateTime.UtcNow - goneSince.Value).TotalSeconds > grace) {
                        if (!seen) Log("Claude closed without opening this profile (it may have handed the launch to another Claude)");
                        return;
                    }
                }
                Thread.Sleep(elapsed < 30 ? 300 : 1000);
            }
        }

        static DateTime? StartTimeOf(uint pid) {
            try { using (var p = Process.GetProcessById((int)pid)) return p.HasExited ? (DateTime?)null : p.StartTime; }
            catch { return null; }
        }

        static IEnumerable<ManagementObject> ClaudeProcesses() {
            using (var searcher = new ManagementObjectSearcher("SELECT ProcessId, ParentProcessId, CommandLine, ExecutablePath FROM Win32_Process WHERE Name = 'Claude.exe'"))
            using (var results = searcher.Get())
                foreach (ManagementObject process in results) using (process) yield return process;
        }

        // The app's main processes on this data folder: not its helpers (--type=), not Claude Code's claude.exe.
        static List<uint> MainProcesses(string dataDir) {
            var found = new List<uint>();
            foreach (ManagementObject process in ClaudeProcesses()) {
                string commandLine = process["CommandLine"] as string, exe = process["ExecutablePath"] as string;
                if (commandLine == null || exe == null || commandLine.Contains("--type=")) continue;
                if (exe.IndexOf(@"\WindowsApps\Claude_", StringComparison.OrdinalIgnoreCase) < 0) continue;
                string dir = DataDirArgument(commandLine);
                if (dir != null && SamePath(dir, dataDir)) found.Add(Convert.ToUInt32(process["ProcessId"]));
            }
            return found;
        }

        // The data folders that the helpers of these main processes really use: Claude can override
        // --user-data-dir at startup, and the helpers show what it chose.
        static List<string> UsedDataDirs(List<uint> parents) {
            var used = new List<string>();
            foreach (ManagementObject process in ClaudeProcesses()) {
                string commandLine = process["CommandLine"] as string;
                if (commandLine == null || !commandLine.Contains("--type=") || !parents.Contains(Convert.ToUInt32(process["ParentProcessId"]))) continue;
                string dir = DataDirArgument(commandLine);
                if (dir != null && !used.Exists(d => SamePath(d, dir))) used.Add(dir);
            }
            return used;
        }

        static bool SamePath(string a, string b) { return string.Equals(a.TrimEnd('\\'), b.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase); }

        // The --user-data-dir value in each quoting Claude's processes show:
        //   --user-data-dir="C:\x"   "--user-data-dir=C:\x"   --user-data-dir=C:\x
        public static string DataDirArgument(string commandLine) {
            const string flag = "--user-data-dir=";
            int at = commandLine.IndexOf(flag, StringComparison.Ordinal);
            if (at < 0) return null;
            int from = at + flag.Length;
            bool quoted = at > 0 && commandLine[at - 1] == '"';
            if (from < commandLine.Length && commandLine[from] == '"') { from++; quoted = true; }
            int end = from;
            if (quoted) { end = commandLine.IndexOf('"', from); if (end < 0) end = commandLine.Length; }
            else { while (end < commandLine.Length && !char.IsWhiteSpace(commandLine[end])) end++; }
            string dir = commandLine.Substring(from, end - from).TrimEnd('\\');
            return dir.Length > 0 ? dir : null;
        }

        static void Log(string text) {
            try {
                if (logFile == null) return;
                var info = new FileInfo(logFile);
                if (info.Exists && info.Length > 256 * 1024) info.Delete();
                File.AppendAllText(logFile, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + text + Environment.NewLine);
            } catch { }
        }

        static void Error(string text) {
            Log(text);
            MessageBox(IntPtr.Zero, text, "multi-claude", 0x10);
        }
    }
}
