// rb-modinstall: installs a kiosk mod package (mod.json + payload\) on a Redbox kiosk, and takes it off again.
//
//   rb-modinstall install   [--force] [--no-restart] [--reds DIR]
//   rb-modinstall uninstall [--no-restart] [--reds DIR]
//   rb-modinstall status
//
// install: checks the payload against mod.json and the kiosk's engine version, exports the Redbox registry keys,
// backs up every file it will replace, stops the Redbox services and the Kiosk Engine, copies the payload, then
// applies the package's system.config, marketing.config and machine (registry) settings, then starts the services that were running
// and launches the engine. A failed copy puts the old files and settings back first.
// Backups live in %ProgramData%\Redbox\mods\<id>\ and are kept from the first install, so uninstall always returns
// the kiosk to how it was before the mod, even after several updates.
//
// Written for the C# 5 compiler in Windows' .NET Framework folder (see build.ps1): no newer syntax.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Security.Cryptography;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text;
using System.Threading;
using Redbox.Reprovision;

namespace Redbox.ModInstaller
{
    public static class Program
    {
        // Stopped in this order (the two that start or stop the engine first, HAL last) and started in reverse.
        static readonly string[] KnownServices = { "updatemgrd$default", "updateclient$service", "kioskclient$service", "device$service", "HalSvc$Default" };

        static string PackageDir;
        static string Reds;
        static string StateDir;
        static StreamWriter LogFile;
        static bool Force, NoRestart;

        public static int Main(string[] args)
        {
            PackageDir = AppDomain.CurrentDomain.BaseDirectory;
            string command = args.Length > 0 ? args[0].ToLowerInvariant() : "";
            string redsArg = null;
            for (int i = 1; i < args.Length; i++)
            {
                if (args[i] == "--force") Force = true;
                else if (args[i] == "--no-restart") NoRestart = true;
                else if (args[i] == "--reds" && i + 1 < args.Length) redsArg = args[++i];
                else { Console.Error.WriteLine("unknown option " + args[i]); return Usage(); }
            }
            if (command != "install" && command != "uninstall" && command != "status") return Usage();
            try
            {
                Dictionary<string, object> mod = ReadMod();
                string id = Json.Str(mod, "Id");
                StateDir = Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Redbox\\mods"), id);
                if (command == "status") return Status(mod);
                if (!IsAdmin()) { Console.Error.WriteLine("Run this as administrator (right-click, Run as administrator)."); return 2; }
                Reds = FindReds(redsArg);
                Directory.CreateDirectory(StateDir);
                LogFile = new StreamWriter(Path.Combine(StateDir, "log.txt"), true, Encoding.UTF8);
                Log("==== " + command + " " + Json.Str(mod, "Name") + " " + Json.Str(mod, "Version") + " on " + Environment.MachineName + ", REDS " + Reds);
                return command == "install" ? Install(mod) : Uninstall(mod);
            }
            catch (Exception e)
            {
                Log("FAILED: " + e.Message);
                return 1;
            }
            finally
            {
                if (LogFile != null) LogFile.Dispose();
            }
        }

        static int Usage()
        {
            Console.Error.WriteLine("usage: rb-modinstall install [--force] [--no-restart] [--reds DIR]");
            Console.Error.WriteLine("       rb-modinstall uninstall [--no-restart] [--reds DIR]");
            Console.Error.WriteLine("       rb-modinstall status");
            return 64;
        }

        // ---- install ----

        static int Install(Dictionary<string, object> mod)
        {
            List<object> files = Json.List(mod, "Files");
            Log("checking the package");
            foreach (object f in files)
            {
                string rel = Json.Str(f, "Path");
                string src = Path.Combine(Path.Combine(PackageDir, "payload"), rel);
                if (!File.Exists(src)) throw new Exception("the package is missing payload\\" + rel);
                if (!string.Equals(Sha256(src), Json.Str(f, "Sha256"), StringComparison.OrdinalIgnoreCase)) throw new Exception("payload\\" + rel + " does not match mod.json (damaged download?)");
            }
            string engineExe = Path.Combine(Reds, "Kiosk Engine\\bin\\kioskengine.exe");
            if (!File.Exists(engineExe)) throw new Exception("no Kiosk Engine at " + engineExe);
            string have = FileVersionInfo.GetVersionInfo(engineExe).FileVersion;
            List<object> wanted = Json.List(mod, "EngineVersions");
            if (wanted != null && wanted.Count > 0 && !wanted.Contains(have))
            {
                string msg = "this mod is built for engine " + string.Join(" or ", wanted.Select(w => (string)w).ToArray()) + "; this kiosk has " + have;
                if (!Force) throw new Exception(msg + ". Use --force to install anyway (the engine may not start).");
                Log("WARNING: " + msg + "; installing anyway (--force)");
            }
            else Log("engine " + have + ": ok");
            if (files.Any(f => IsHalPath(Json.Str(f, "Path"))))
            {
                string halExe = Path.Combine(HalDir, "bin\\halsvc-win32.exe");
                if (!File.Exists(halExe)) throw new Exception("no HAL service at " + halExe);
                string halHave = FileVersionInfo.GetVersionInfo(halExe).FileVersion;
                List<object> halWanted = Json.List(mod, "HalVersions");
                if (halWanted != null && halWanted.Count > 0 && !halWanted.Contains(halHave))
                {
                    string msg = "this mod is built for HAL " + string.Join(" or ", halWanted.Select(w => (string)w).ToArray()) + "; this kiosk has " + halHave;
                    if (!Force) throw new Exception(msg + ". Use --force to install anyway (the HAL service may not start).");
                    Log("WARNING: " + msg + "; installing anyway (--force)");
                }
                else Log("HAL " + halHave + " at " + HalDir + ": ok");
            }

            Dictionary<string, object> state = ReadState() ?? new Dictionary<string, object>();
            Dictionary<string, object> backups = Json.Obj(state, "Backups") ?? new Dictionary<string, object>();
            ExportRegistry();
            // Back up each file the first time only: a later install (an update) keeps the stock copy.
            string backupDir = Path.Combine(StateDir, "backup");
            foreach (object f in files)
            {
                string rel = Json.Str(f, "Path");
                if (backups.ContainsKey(rel)) continue;
                string target = Target(rel);
                if (File.Exists(target))
                {
                    string b = Path.Combine(backupDir, rel);
                    Directory.CreateDirectory(Path.GetDirectoryName(b));
                    File.Copy(target, b, true);
                    backups[rel] = Sha256(b);
                    Log("backed up " + rel);
                }
                else backups[rel] = null;
            }
            state["Backups"] = backups;
            WriteState(state); // the backups are recorded before anything is replaced

            List<string> stopped;
            bool engineWasRunning;
            StopEverything(out stopped, out engineWasRunning);
            bool ok = false;
            // per config file (keyed by its state.json key): what earlier installs recorded, and that plus this run's
            Dictionary<string, Dictionary<string, object>> configChanges = new Dictionary<string, Dictionary<string, object>>();
            Dictionary<string, Dictionary<string, object>> newConfig = new Dictionary<string, Dictionary<string, object>>();
            foreach (ConfigFile cf in ConfigFiles)
            {
                configChanges[cf.StateKey] = Json.Obj(state, cf.StateKey) ?? new Dictionary<string, object>();
                newConfig[cf.StateKey] = new Dictionary<string, object>(configChanges[cf.StateKey]);
            }
            Dictionary<string, object> registryChanges = Json.Obj(state, "RegistryChanges") ?? new Dictionary<string, object>();
            Dictionary<string, object> newRegistry = new Dictionary<string, object>();
            try
            {
                foreach (object f in files)
                {
                    string rel = Json.Str(f, "Path");
                    CopyWithRetry(Path.Combine(Path.Combine(PackageDir, "payload"), rel), Target(rel));
                    if (!string.Equals(Sha256(Target(rel)), Json.Str(f, "Sha256"), StringComparison.OrdinalIgnoreCase)) throw new Exception(rel + " did not copy correctly");
                    Log("installed " + rel);
                }
                // settings recorded by an earlier install are skipped (see ApplySettings); this run's go in newConfig/newRegistry
                foreach (string k in registryChanges.Keys) newRegistry[k] = registryChanges[k];
                ApplySettings(mod, newConfig, newRegistry);
                ok = true;
            }
            catch (Exception e)
            {
                Log("install failed (" + e.Message + "); putting the previous files and settings back");
                Dictionary<string, Dictionary<string, object>> added = new Dictionary<string, Dictionary<string, object>>();
                foreach (ConfigFile cf in ConfigFiles)
                {
                    Dictionary<string, object> before = configChanges[cf.StateKey];
                    added[cf.StateKey] = newConfig[cf.StateKey].Where(kv => !before.ContainsKey(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value);
                }
                UndoSettings(added, newRegistry.Where(kv => !registryChanges.ContainsKey(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value));
                RestoreFiles(backups, false);
            }
            if (ok)
            {
                foreach (ConfigFile cf in ConfigFiles) state[cf.StateKey] = newConfig[cf.StateKey];
                state["RegistryChanges"] = newRegistry;
                state["Id"] = Json.Str(mod, "Id");
                state["Name"] = Json.Str(mod, "Name");
                state["Version"] = Json.Str(mod, "Version");
                state["InstalledAt"] = DateTime.Now.ToString("s");
                state["Files"] = files.Select(f => (object)Json.Str(f, "Path")).ToList();
                WriteState(state);
            }
            StartEverything(stopped, engineWasRunning);
            Log(ok ? "installed " + Json.Str(mod, "Name") + " " + Json.Str(mod, "Version") : "nothing was changed");
            return ok ? 0 : 1;
        }

        // ---- uninstall ----

        static int Uninstall(Dictionary<string, object> mod)
        {
            Dictionary<string, object> state = ReadState();
            Dictionary<string, object> backups = state == null ? null : Json.Obj(state, "Backups");
            if (backups == null || backups.Count == 0) { Log("not installed: nothing to undo"); return 0; }
            foreach (KeyValuePair<string, object> b in backups)
                if (b.Value != null && !File.Exists(Path.Combine(Path.Combine(StateDir, "backup"), b.Key))) throw new Exception("the backup of " + b.Key + " is missing; nothing was changed");
            ExportRegistry();
            List<string> stopped;
            bool engineWasRunning;
            StopEverything(out stopped, out engineWasRunning);
            bool ok = RestoreFiles(backups, true);
            Dictionary<string, Dictionary<string, object>> recorded = new Dictionary<string, Dictionary<string, object>>();
            foreach (ConfigFile cf in ConfigFiles) recorded[cf.StateKey] = Json.Obj(state, cf.StateKey);
            ok &= UndoSettings(recorded, Json.Obj(state, "RegistryChanges"));
            StartEverything(stopped, engineWasRunning);
            if (!ok) { Log("some files could not be restored; run uninstall again"); return 1; }
            LogFile.Dispose(); LogFile = null;
            string done = StateDir + ".uninstalled-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
            Directory.Move(StateDir, done);
            Console.WriteLine("uninstalled; the backups and log were kept in " + done);
            return 0;
        }

        static bool RestoreFiles(Dictionary<string, object> backups, bool log)
        {
            bool ok = true;
            foreach (KeyValuePair<string, object> b in backups)
            {
                string target = Target(b.Key);
                try
                {
                    if (b.Value == null) { if (File.Exists(target)) File.Delete(target); }
                    else CopyWithRetry(Path.Combine(Path.Combine(StateDir, "backup"), b.Key), target);
                    if (log) Log("restored " + b.Key);
                }
                catch (Exception e) { ok = false; Log("could not restore " + b.Key + ": " + e.Message); }
            }
            return ok;
        }

        // ---- status ----

        static int Status(Dictionary<string, object> mod)
        {
            Console.WriteLine("package: " + Json.Str(mod, "Name") + " " + Json.Str(mod, "Version") + " (engine " + string.Join(", ", (Json.List(mod, "EngineVersions") ?? new List<object>()).Select(v => (string)v).ToArray()) + ")");
            Dictionary<string, object> state = ReadState();
            if (state == null || Json.Str(state, "Version") == null) { Console.WriteLine("installed: no"); return 0; }
            Console.WriteLine("installed: " + Json.Str(state, "Version") + " at " + Json.Str(state, "InstalledAt"));
            Console.WriteLine("state:     " + StateDir);
            try
            {
                if (Reds == null) Reds = FindReds(null);
                foreach (object p in Json.List(state, "Files") ?? new List<object>())
                {
                    string path = Target((string)p);
                    Console.WriteLine("  " + (File.Exists(path) ? FileVersionInfo.GetVersionInfo(path).FileVersion + "  " : "MISSING  ") + p);
                }
            }
            catch (Exception e) { Console.WriteLine("  " + e.Message); }
            return 0;
        }

        // ---- services and the engine ----

        static void StopEverything(out List<string> stopped, out bool engineWasRunning)
        {
            stopped = new List<string>();
            foreach (string name in RedboxServices())
            {
                using (ServiceController sc = new ServiceController(name))
                {
                    if (sc.Status == ServiceControllerStatus.Stopped) continue;
                    Log("stopping " + name);
                    try
                    {
                        if (sc.Status != ServiceControllerStatus.StopPending) sc.Stop();
                        sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(60));
                        stopped.Add(name);
                    }
                    catch (Exception e)
                    {
                        Log("  could not stop " + name + " (" + e.Message + "); killing it");
                        KillServiceProcess(name);
                        stopped.Add(name);
                    }
                }
            }
            engineWasRunning = KillEngine();
        }

        static void StartEverything(List<string> stopped, bool engineWasRunning)
        {
            if (NoRestart)
            {
                Log("--no-restart: left stopped: " + (stopped.Count == 0 ? "nothing" : string.Join(", ", stopped.ToArray())) + (engineWasRunning ? ", the engine" : "") + ". Reboot the kiosk to start everything.");
                return;
            }
            for (int i = stopped.Count - 1; i >= 0; i--)
            {
                try
                {
                    using (ServiceController sc = new ServiceController(stopped[i]))
                    {
                        Log("starting " + stopped[i]);
                        sc.Start();
                        sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(90));
                    }
                }
                catch (Exception e) { Log("  could not start " + stopped[i] + ": " + e.Message + " (reboot the kiosk)"); }
            }
            if (Process.GetProcessesByName("kioskengine").Length > 0) { Log("the engine is already running again"); return; }
            if (!engineWasRunning) { Log("the engine was not running before; not starting it"); return; }
            if (Process.GetCurrentProcess().SessionId == 0)
            {
                Log("not on the kiosk's desktop (remote session), so the engine was not launched: reboot the kiosk, or press Ctrl+Alt+Enter on it");
                return;
            }
            string bin = Path.Combine(Reds, "Kiosk Engine\\bin");
            Log("launching the engine");
            Process.Start(new ProcessStartInfo(Path.Combine(bin, "kioskengine.exe")) { WorkingDirectory = bin, UseShellExecute = true });
        }

        // Kills the engine and waits for it to exit. Returns whether it was running.
        static bool KillEngine()
        {
            Process[] ps = Process.GetProcessesByName("kioskengine");
            foreach (Process p in ps)
            {
                Log("stopping the Kiosk Engine (pid " + p.Id + ")");
                try { p.Kill(); p.WaitForExit(30000); } catch (Exception e) { Log("  " + e.Message); }
            }
            return ps.Length > 0;
        }

        // The shell may relaunch the engine while files are being replaced: if a file is locked, kill it again and retry.
        static void CopyWithRetry(string src, string dst)
        {
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(dst));
                    File.Copy(src, dst, true);
                    return;
                }
                catch (Exception e)
                {
                    if (!(e is IOException || e is UnauthorizedAccessException) || attempt >= 6) throw;
                    Log("  " + Path.GetFileName(dst) + " is in use; stopping the engine again");
                    KillEngine();
                    Thread.Sleep(1000);
                }
            }
        }

        // Every Redbox service: the known ones first (in their order), then any other service installed under a Redbox folder.
        static List<string> RedboxServices()
        {
            Dictionary<string, string> installed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT Name, PathName FROM Win32_Service"))
                foreach (ManagementObject o in s.Get())
                    installed[(string)o["Name"]] = (string)o["PathName"] ?? "";
            List<string> list = KnownServices.Where(installed.ContainsKey).Select(n => installed.Keys.First(k => string.Equals(k, n, StringComparison.OrdinalIgnoreCase))).ToList();
            foreach (KeyValuePair<string, string> kv in installed)
                if (kv.Value.IndexOf("\\Redbox\\", StringComparison.OrdinalIgnoreCase) >= 0 && !list.Contains(kv.Key, StringComparer.OrdinalIgnoreCase))
                    list.Insert(list.Count - (list.Count > 0 && string.Equals(list[list.Count - 1], "HalSvc$Default", StringComparison.OrdinalIgnoreCase) ? 1 : 0), kv.Key);
            return list;
        }

        static void KillServiceProcess(string name)
        {
            using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT ProcessId FROM Win32_Service WHERE Name = '" + name.Replace("'", "''") + "'"))
                foreach (ManagementObject o in s.Get())
                {
                    int pid = Convert.ToInt32(o["ProcessId"]);
                    if (pid > 0) try { Process p = Process.GetProcessById(pid); p.Kill(); p.WaitForExit(30000); } catch { }
                }
        }

        // ---- registry ----

        // A snapshot of HKLM\SOFTWARE\Redbox in both registry views, each run, before anything changes. The mod does not
        // edit the registry; these are for putting a kiosk back by hand (reg import) if something else went wrong.
        static void ExportRegistry()
        {
            string dir = Path.Combine(StateDir, "registry");
            Directory.CreateDirectory(dir);
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            string reg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), Environment.Is64BitOperatingSystem ? "Sysnative\\reg.exe" : "System32\\reg.exe");
            if (!File.Exists(reg)) reg = "reg.exe";
            // REDS is 32-bit, so its keys normally live only in the 32-bit view; a missing view is noted, not warned about.
            int exported = 0; string lastErr = "";
            foreach (string view in Environment.Is64BitOperatingSystem ? new[] { "32", "64" } : new[] { "32" })
            {
                string file = Path.Combine(dir, "redbox-" + view + "bit-" + stamp + ".reg");
                string viewArg = Environment.Is64BitOperatingSystem ? " /reg:" + view : "";
                ProcessStartInfo psi = new ProcessStartInfo(reg, "export \"HKLM\\SOFTWARE\\Redbox\" \"" + file + "\" /y" + viewArg) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                using (Process p = Process.Start(psi))
                {
                    p.StandardOutput.ReadToEnd(); string err = p.StandardError.ReadToEnd(); p.WaitForExit();
                    if (p.ExitCode == 0) { exported++; Log("exported the registry (" + view + "-bit view) to " + file); }
                    else { lastErr = err.Trim(); Log("no Redbox key in the " + view + "-bit registry view (that is normal for one of the two)"); }
                }
            }
            if (exported == 0) Log("WARNING: could not export HKLM\\SOFTWARE\\Redbox from either registry view: " + lastErr);
        }

        // ---- settings: the engine's config files and its machine settings (registry) ----
        //
        // mod.json may carry
        //   "SystemConfig":    { "<CategoryName>": { "<SettingName>": "<value>", ... } }   -> Kiosk Engine\data\system.config
        //   "MarketingConfig": { "<CategoryName>": { "<SettingName>": "<value>", ... } }   -> Kiosk Engine\data\marketing.config
        //   "MachineSettings": { "<path>": { "<key>": "<value>", ... } }                   -> HKLM\SOFTWARE\Redbox\REDS\Kiosk Engine\<path>
        // Each setting is applied the first time a package brings it, and its old value is kept in state.json, so a
        // later update leaves alone anything the operator changed since, and uninstall puts the old values back.

        // A config file in Kiosk Engine\data that a package can set values in: the mod.json key, the file, and the
        // state.json key its old values are recorded under ("ConfigChanges" for system.config, as 1.0.0 wrote it).
        sealed class ConfigFile
        {
            public readonly string ModKey, FileName, StateKey;
            public ConfigFile(string modKey, string fileName, string stateKey) { ModKey = modKey; FileName = fileName; StateKey = stateKey; }
            public string FullPath { get { return Path.Combine(Reds, "Kiosk Engine\\data\\" + FileName); } }
        }

        static readonly ConfigFile[] ConfigFiles =
        {
            new ConfigFile("SystemConfig", "system.config", "ConfigChanges"),
            new ConfigFile("MarketingConfig", "marketing.config", "MarketingConfigChanges"),
        };

        // The engine is 32-bit and so is this tool, so this lands in the same registry view (WOW6432Node) it reads.
        const string MachineSettingsRoot = "SOFTWARE\\Redbox\\REDS\\Kiosk Engine";

        // Applies what the package sets and is not recorded yet, adding the old values to the maps
        // (configChanges: one map per config file, keyed by its StateKey).
        static void ApplySettings(Dictionary<string, object> mod, Dictionary<string, Dictionary<string, object>> configChanges, Dictionary<string, object> registryChanges)
        {
            foreach (ConfigFile cf in ConfigFiles) ApplyConfigFile(cf, Json.Obj(mod, cf.ModKey), configChanges[cf.StateKey]);

            Dictionary<string, object> machine = Json.Obj(mod, "MachineSettings");
            if (machine != null)
            {
                foreach (KeyValuePair<string, object> p in machine)
                {
                    Dictionary<string, object> keys = p.Value as Dictionary<string, object>;
                    if (keys == null) continue;
                    using (Microsoft.Win32.RegistryKey rk = Microsoft.Win32.Registry.LocalMachine.CreateSubKey(MachineSettingsRoot + "\\" + p.Key))
                    {
                        foreach (KeyValuePair<string, object> k in keys)
                        {
                            string id = p.Key + "\\" + k.Key;
                            if (registryChanges.ContainsKey(id)) continue;
                            object old = rk.GetValue(k.Key);
                            registryChanges[id] = old == null ? null : Convert.ToString(old);
                            rk.SetValue(k.Key, SettingText(k.Value), Microsoft.Win32.RegistryValueKind.String);
                            Log("registry: " + p.Key + "\\" + k.Key + " = " + SettingText(k.Value));
                        }
                    }
                }
            }
        }

        // Sets one config file's values. Every entry with the setting's name is set (a file can hold one per kiosk
        // type or date range); a setting the file doesn't have is added for all kiosks.
        static void ApplyConfigFile(ConfigFile cf, Dictionary<string, object> categories, Dictionary<string, object> changes)
        {
            if (categories == null || categories.Count == 0) return;
            string path = cf.FullPath;
            if (!File.Exists(path)) throw new Exception("no " + cf.FileName + " at " + path);
            string orig = Path.Combine(Path.Combine(StateDir, "backup"), cf.FileName + ".before-mod");
            if (!File.Exists(orig)) { Directory.CreateDirectory(Path.GetDirectoryName(orig)); File.Copy(path, orig); }
            Dictionary<string, object> doc = ReadConfig(path);
            List<object> data = Json.List(doc, "ConfigurationData");
            if (data == null) throw new Exception(cf.FileName + " has no ConfigurationData");
            bool changed = false;
            foreach (KeyValuePair<string, object> cat in categories)
            {
                Dictionary<string, object> settings = cat.Value as Dictionary<string, object>;
                if (settings == null) continue;
                foreach (KeyValuePair<string, object> s in settings)
                {
                    if (changes.ContainsKey(s.Key)) continue;
                    string value = SettingText(s.Value);
                    List<Dictionary<string, object>> entries = data.OfType<Dictionary<string, object>>().Where(e => Json.Str(e, "SettingName") == s.Key).ToList();
                    if (entries.Count > 0)
                    {
                        changes[s.Key] = entries.Select(e => (object)Json.Str(e, "Value")).ToList();
                        foreach (Dictionary<string, object> e in entries) e["Value"] = value;
                        Log(cf.FileName + ": " + s.Key + " = " + value + (entries.Count > 1 ? " (" + entries.Count + " entries)" : ""));
                    }
                    else
                    {
                        data.Add(NewConfigEntry(cf.FileName, data, cat.Key, s.Key, value));
                        changes[s.Key] = null;
                        Log(cf.FileName + ": added " + s.Key + " = " + value);
                    }
                    changed = true;
                }
            }
            if (changed) WriteConfig(path, doc);
        }

        // true/false in the lower case Redbox writes; anything else as given
        static string SettingText(object v)
        {
            string s = Convert.ToString(v);
            return s.Equals("true", StringComparison.OrdinalIgnoreCase) || s.Equals("false", StringComparison.OrdinalIgnoreCase) ? s.ToLowerInvariant() : s;
        }

        // Puts back the old values recorded by ApplySettings (a setting the mod added is taken out again).
        // configChanges: one map per config file, keyed by its StateKey (a missing or null map: nothing to undo there).
        static bool UndoSettings(Dictionary<string, Dictionary<string, object>> configChanges, Dictionary<string, object> registryChanges)
        {
            bool ok = true;
            foreach (ConfigFile cf in ConfigFiles)
            {
                Dictionary<string, object> changes;
                if (configChanges == null || !configChanges.TryGetValue(cf.StateKey, out changes) || changes == null || changes.Count == 0) continue;
                try
                {
                    string path = cf.FullPath;
                    Dictionary<string, object> doc = ReadConfig(path);
                    List<object> data = Json.List(doc, "ConfigurationData");
                    foreach (KeyValuePair<string, object> c in changes)
                    {
                        List<Dictionary<string, object>> entries = data.OfType<Dictionary<string, object>>().Where(e => Json.Str(e, "SettingName") == c.Key).ToList();
                        List<object> old = c.Value as List<object>;
                        if (old == null) { foreach (Dictionary<string, object> e in entries) data.Remove(e); Log(cf.FileName + ": removed " + c.Key); }
                        else
                        {
                            for (int i = 0; i < entries.Count && i < old.Count; i++) entries[i]["Value"] = old[i];
                            Log(cf.FileName + ": " + c.Key + " back to " + string.Join("/", old.Select(o => Convert.ToString(o)).ToArray()));
                        }
                    }
                    WriteConfig(path, doc);
                }
                catch (Exception e) { ok = false; Log("could not restore " + cf.FileName + ": " + e.Message); }
            }
            if (registryChanges != null)
            {
                foreach (KeyValuePair<string, object> r in registryChanges)
                {
                    try
                    {
                        int cut = r.Key.LastIndexOf('\\');
                        string sub = MachineSettingsRoot + "\\" + r.Key.Substring(0, cut), name = r.Key.Substring(cut + 1);
                        using (Microsoft.Win32.RegistryKey rk = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(sub, true))
                        {
                            if (rk == null) continue;
                            if (r.Value == null) rk.DeleteValue(name, false);
                            else rk.SetValue(name, (string)r.Value, Microsoft.Win32.RegistryValueKind.String);
                        }
                        Log("registry: " + r.Key + (r.Value == null ? " removed" : " back to " + r.Value));
                    }
                    catch (Exception e) { ok = false; Log("could not restore registry " + r.Key + ": " + e.Message); }
                }
            }
            return ok;
        }

        // A new setting entry shaped like the file's own ("all" kiosks, effective from now on).
        static Dictionary<string, object> NewConfigEntry(string fileName, List<object> data, string category, string name, string value)
        {
            Dictionary<string, object> like = data.OfType<Dictionary<string, object>>().FirstOrDefault(e => Json.Str(e, "CategoryName") == category);
            if (like == null) throw new Exception(fileName + " has no " + category + " category to add " + name + " to");
            DateTime day = DateTime.Today;
            Dictionary<string, object> e2 = new Dictionary<string, object>();
            e2["CategoryID"] = like["CategoryID"];
            e2["CategoryName"] = category;
            e2["SettingName"] = name;
            e2["SettingDataType"] = value == "true" || value == "false" ? "boolean" : "string";
            e2["DefaultTypeName"] = "all";
            e2["DefaultTypeRank"] = 0L;
            e2["DefaultTypeDataType"] = 0L;
            e2["DefaultTypeKey"] = 0L;
            e2["DefaultTypeValue"] = "*";
            e2["Value"] = value;
            Dictionary<string, object> eff = new Dictionary<string, object>();
            eff["theDate"] = day.Ticks;
            eff["dateTimeKind"] = "Unspecified";
            eff["dateString"] = day.ToString("yyyy-MM-ddTHH:mm:ss.fffffff");
            e2["EffectiveTime"] = eff;
            e2["ExpireTime"] = null;
            return e2;
        }

        static Dictionary<string, object> ReadConfig(string path)
        {
            Dictionary<string, object> doc = Json.Parse(File.ReadAllText(path)) as Dictionary<string, object>;
            if (doc == null) throw new Exception(path + " is not a config file");
            return doc;
        }

        // Written in place of the old file in one step, with the BOM Redbox's own files have.
        static void WriteConfig(string path, Dictionary<string, object> doc)
        {
            File.WriteAllText(path + ".tmp", Json.Write(doc), new UTF8Encoding(true));
            File.Copy(path + ".tmp", path, true);
            File.Delete(path + ".tmp");
        }

        // ---- helpers ----

        static Dictionary<string, object> ReadMod()
        {
            string path = Path.Combine(PackageDir, "mod.json");
            if (!File.Exists(path)) throw new Exception("no mod.json next to rb-modinstall.exe");
            Dictionary<string, object> mod = Json.Parse(File.ReadAllText(path)) as Dictionary<string, object>;
            if (mod == null || Json.Str(mod, "Id") == null || Json.List(mod, "Files") == null) throw new Exception("mod.json is not a mod description");
            return mod;
        }

        static Dictionary<string, object> ReadState()
        {
            string path = Path.Combine(StateDir, "state.json");
            return File.Exists(path) ? Json.Parse(File.ReadAllText(path)) as Dictionary<string, object> : null;
        }

        static void WriteState(Dictionary<string, object> state)
        {
            string path = Path.Combine(StateDir, "state.json");
            File.WriteAllText(path + ".tmp", Json.Write(state), new UTF8Encoding(false));
            if (File.Exists(path)) File.Delete(path);
            File.Move(path + ".tmp", path);
        }

        static string FindReds(string arg)
        {
            List<string> candidates = new List<string>();
            if (arg != null) candidates.Add(arg);
            foreach (Environment.SpecialFolder f in new[] { Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.ProgramFiles })
            {
                string pf = Environment.GetFolderPath(f);
                if (!string.IsNullOrEmpty(pf)) candidates.Add(Path.Combine(pf, "Redbox\\REDS"));
            }
            candidates.Add("C:\\Program Files\\Redbox\\REDS");
            foreach (string c in candidates)
                if (Directory.Exists(Path.Combine(c, "Kiosk Engine\\bin"))) return c;
            throw new Exception("could not find the REDS folder (tried " + string.Join(", ", candidates.Distinct().ToArray()) + "); pass --reds DIR");
        }

        // Payload paths are relative to REDS ("Kiosk Engine\bin\..."), except "halservice\..." for the HAL service's
        // install: the folder above the bin folder of the HalSvc$Default service's exe, else Redbox\halservice.
        const string HalPrefix = "halservice\\";
        static string halDir;

        static string HalDir
        {
            get
            {
                if (halDir != null) return halDir;
                try
                {
                    using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Services\\HalSvc$Default"))
                    {
                        string image = k == null ? null : k.GetValue("ImagePath") as string;
                        if (!string.IsNullOrEmpty(image))
                        {
                            image = image.Trim();
                            if (image.StartsWith("\"")) image = image.Substring(1, image.IndexOf('"', 1) - 1);
                            else if (image.IndexOf(".exe", StringComparison.OrdinalIgnoreCase) > 0) image = image.Substring(0, image.IndexOf(".exe", StringComparison.OrdinalIgnoreCase) + 4);
                            string bin = Path.GetDirectoryName(Environment.ExpandEnvironmentVariables(image));
                            if (Directory.Exists(bin)) return halDir = Path.GetDirectoryName(bin);
                        }
                    }
                }
                catch (Exception e) { Log("could not read the HAL service's path (" + e.Message + ")"); }
                string fallback = Path.Combine(Path.GetDirectoryName(Reds.TrimEnd('\\')), "halservice");
                if (!Directory.Exists(Path.Combine(fallback, "bin"))) throw new Exception("could not find the HAL service's folder (no HalSvc$Default service, no " + fallback + ")");
                return halDir = fallback;
            }
        }

        static bool IsHalPath(string rel) { return rel.StartsWith(HalPrefix, StringComparison.OrdinalIgnoreCase); }

        // where a payload path goes on this kiosk
        static string Target(string rel)
        {
            return IsHalPath(rel) ? Path.Combine(HalDir, rel.Substring(HalPrefix.Length)) : Path.Combine(Reds, rel);
        }

        static bool IsAdmin()
        {
            return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
        }

        static string Sha256(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream fs = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
        }

        static void Log(string line)
        {
            Console.WriteLine(line);
            if (LogFile != null) { LogFile.WriteLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + line); LogFile.Flush(); }
        }
    }
}
