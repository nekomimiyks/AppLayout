using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Microsoft.Win32;

namespace AppLayout
{
    public class EntryStatus
    {
        public string Text;
        public int Kind; // 0=正常 1=注意 2=停止・未検出
    }

    /// 一定間隔で記憶済みウィンドウを保存位置へ戻すバックグラウンド処理
    public class Keeper
    {
        readonly ConfigStore store;
        readonly DisplayDetection displays;
        readonly object placementSync = new object();
        internal object PlacementSync { get { return placementSync; } }
        // placementSync を取得してから読み書きする。編集中も他のウィンドウは通常どおり配置する。
        internal readonly HashSet<IntPtr> PreviewHandles = new HashSet<IntPtr>();
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        Thread thread;
        volatile bool stopping;
        const long StartupGraceMilliseconds = 10000;
        // ログイン時は遅れて現れる自動起動アプリも初回だけ復元する。
        const long StartupWindowMilliseconds = StartupGraceMilliseconds + 30000;
        readonly bool logon;
        bool firstScan;
        HashSet<AppEntry> pendingRestore;
        DisplayLayout startupDisplay;
        long firstPlacementAt = -1;
        readonly Stopwatch uptime = Stopwatch.StartNew();
        int displaySignal;
        bool tracksDisplays;
        internal bool DisplayReady { get { return !tracksDisplays || displays.IsReady(CurrentSignal); } }
        int CurrentSignal { get { return Interlocked.CompareExchange(ref displaySignal, 0, 0); } }
        readonly HashSet<string> launchedAtStartup = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool launchPassDone;
        public string LogPath;

        public event Action<Dictionary<AppEntry, EntryStatus>> StatusUpdated;

        public Keeper(ConfigStore store, bool startupMode, bool restoreOnOpen = true)
        {
            this.store = store;
            displays = new DisplayDetection(store);
            launchPassDone = !startupMode;
            logon = startupMode;
            firstScan = restoreOnOpen;
        }

        public void Start()
        {
            lock (store.Sync) tracksDisplays = true;
            SystemEvents.DisplaySettingsChanging += DisplayChanged;
            SystemEvents.DisplaySettingsChanged += DisplayChanged;
            thread = new Thread(Loop) { IsBackground = true, Name = "Keeper" };
            thread.Start();
        }

        public void Stop()
        {
            stopping = true;
            SystemEvents.DisplaySettingsChanging -= DisplayChanged;
            SystemEvents.DisplaySettingsChanged -= DisplayChanged;
            wake.Set();
        }
        public void Kick() { wake.Set(); }

        void DisplayChanged(object sender, EventArgs e)
        {
            Interlocked.Increment(ref displaySignal);
            Kick();
        }

        void Loop()
        {
            while (!stopping)
            {
                int interval = 2;
                try { interval = Tick(); }
                catch (Exception ex) { Log(ex.ToString()); }
                if (!stopping) wake.WaitOne(Math.Max(1, Math.Min(interval, int.MaxValue / 1000)) * 1000);
            }
        }

        int Tick()
        {
            int signal = CurrentSignal;
            var monitors = WindowScanner.GetMonitors();
            var key = DisplayTopology.Key(monitors);
            List<AppEntry> apps; bool enabled, launchMissing; int interval;
            var result = new Dictionary<AppEntry, EntryStatus>();
            lock (store.Sync)
            {
                if (stopping) return 1;
                if (tracksDisplays && (signal != CurrentSignal || !displays.Observe(key, signal, uptime.ElapsedMilliseconds)))
                {
                    Publish(result);
                    return 1;
                }
                apps = store.Apps;
                enabled = store.Config.Enabled;
                launchMissing = store.Config.LaunchMissingAtStartup;
                interval = store.Config.IntervalSeconds;
                if (firstScan)
                {
                    firstScan = false;
                    startupDisplay = store.ActiveDisplay;
                    pendingRestore = new HashSet<AppEntry>(apps);
                }
                if (!enabled || store.Config.KeepMinimizedAtStartup || startupDisplay != store.ActiveDisplay ||
                    (firstPlacementAt >= 0 && uptime.ElapsedMilliseconds - firstPlacementAt >= StartupWindowMilliseconds))
                    pendingRestore = null;
            }
            var wins = apps.Count == 0 ? new List<WinInfo>() : WindowScanner.ReadAll();
            Dictionary<IntPtr, int> assignments;
            var matchesByEntry = WindowScanner.MatchLayouts(apps, wins, out assignments);
            bool placementDeferred = false;

            foreach (var a in apps)
            {
                if (stopping) break;
                var matches = matchesByEntry[a];
                // 初回に通常表示だったものも消し込み、その後の手動最小化を尊重する。
                bool firstMatch = pendingRestore != null && (matches.Count != 0 || !logon) && pendingRestore.Remove(a);

                EntryStatus st;
                if (matches.Count == 0)
                {
                    st = new EntryStatus { Text = "未起動（ウィンドウなし）", Kind = 2 };
                }
                else if (matches.Count > 1 || assignments[matches[0].Handle] > 1)
                    st = new EntryStatus { Text = "該当が複数", Kind = 1 };
                else if (!enabled)
                    st = new EntryStatus { Text = "一時停止中", Kind = 2 };
                else
                {
                    var w = matches[0];
                    bool minimized = w.Minimized;
                    if (minimized && !firstMatch) st = new EntryStatus { Text = "最小化中（そのまま）", Kind = 0 };
                    else
                    {
                        int r = Apply(w, a, apps, true, minimized);
                        if (r == WindowScanner.PlacementDeferred)
                        {
                            placementDeferred = true;
                            if (minimized) pendingRestore.Add(a);
                        }
                        if (r == 1) st = new EntryStatus { Text = "位置を戻しました", Kind = 0 };
                        else if (r == 0 || r == WindowScanner.PlacementDeferred) st = new EntryStatus { Text = "配置中", Kind = 0 };
                        else
                        {
                            bool off = WindowScanner.MonitorLabel(a.X, a.Y, a.Width, a.Height, monitors)== "なし";
                            st = off ? new EntryStatus { Text = "保存位置のモニタがありません", Kind = 1 }
                                     : new EntryStatus { Text = "配置を変更できませんでした", Kind = 1 };
                        }
                    }
                }
                result[a] = st;
            }
            if (pendingRestore != null && pendingRestore.Count == 0) pendingRestore = null;
            if (firstPlacementAt < 0) firstPlacementAt = uptime.ElapsedMilliseconds;
            if (!launchPassDone && !stopping)
            {
                long now = uptime.ElapsedMilliseconds;
                if (now - firstPlacementAt >= StartupGraceMilliseconds && !placementDeferred)
                {
                    if (enabled && launchMissing)
                    {
                        foreach (var entry in apps)
                        {
                            if (matchesByEntry[entry].Count != 0) continue;
                            // 起動待ちの間や直前の別アプリの起動で増えたウィンドウも確認する。
                            var current = WindowScanner.ReadAll();
                            if (current.Exists(w => !WindowScanner.IsOwn(w) && entry.Matches(w))) continue;
                            lock (store.Sync)
                            {
                                if (stopping || !store.Config.Enabled || !store.Config.LaunchMissingAtStartup ||
                                    !DisplayReady || store.Apps != apps) break;
                                if (TryLaunch(entry, current)) result[entry].Text = "起動しました";
                            }
                        }
                    }
                    lock (store.Sync) launchPassDone = DisplayReady && store.Apps == apps;
                    if (launchPassDone) launchedAtStartup.Clear();
                }
            }

            Publish(result);
            return launchPassDone && pendingRestore == null ? interval : Math.Min(interval, 2);
        }

        void Publish(Dictionary<AppEntry, EntryStatus> result)
        {
            var h = StatusUpdated;
            if (!stopping && h != null) h(result);
        }

        internal int Apply(WinInfo previous, AppEntry entry, List<AppEntry> matchedEntries, bool automatic, bool restoreMinimized = false)
        {
            lock (placementSync)
            {
                if(previous!=null && PreviewHandles.Contains(previous.Handle))return 0;
                DisplayLayout display;
                lock (store.Sync) display = store.ActiveDisplay;
                var window = WindowScanner.ReadCurrent(previous, restoreMinimized);
                if (window == null || !entry.Matches(window) ||
                    matchedEntries.Exists(other => other != entry && other.Matches(window))) return -1;
                return WindowScanner.Apply(window.Handle, window.Pid, entry.X, entry.Y, entry.Width, entry.Height,
                    entry.Maximized, delegate
                    {
                        lock (store.Sync)
                            return !stopping && DisplayReady && store.Apps == matchedEntries && (!automatic || store.Config.Enabled)
                                && (!restoreMinimized || !store.Config.KeepMinimizedAtStartup);
                    }, delegate
                    {
                        if (display != null && DisplayTopology.Key(WindowScanner.GetMonitors()) != display.Key) return false;
                        if (WindowScanner.HasOtherMatch(window, entry)) return false;
                        var latest = WindowScanner.ReadCurrent(window, restoreMinimized);
                        return latest != null && entry.Matches(latest) &&
                            !matchedEntries.Exists(other => other != entry && other.Matches(latest));
                    }, restoreMinimized);
            }
        }

        bool TryLaunch(AppEntry a, List<WinInfo> windows)
        {
            return TryLaunch(a, windows, delegate(ProcessStartInfo target)
            {
                using (Process.Start(target)) { }
            });
        }

        internal bool TryLaunch(AppEntry a, List<WinInfo> windows, Action<ProcessStartInfo> start)
        {
            // ブラウザ型アプリ（Chromeアプリ等）は本体プロセスが別用途で動いていても起動する
            bool hostedApp = !string.IsNullOrEmpty(a.AppId);
            try
            {
                if (hostedApp && windows.Exists(w => !WindowScanner.IsOwn(w) && string.Equals(w.AppId, a.AppId, StringComparison.OrdinalIgnoreCase))) return false;
                if (!hostedApp)
                {
                    var processes = Process.GetProcessesByName(a.Process ?? "");
                    foreach (var process in processes) process.Dispose();
                    if (processes.Length > 0) return false;
                }
                ProcessStartInfo target;
                if (!string.IsNullOrEmpty(a.Shortcut) && File.Exists(a.Shortcut))
                    target = new ProcessStartInfo(Path.GetFullPath(a.Shortcut)) { UseShellExecute = true };
                else if (string.IsNullOrEmpty(a.LaunchId) && !string.IsNullOrEmpty(a.ExePath) && File.Exists(a.ExePath))
                {
                    string path = Path.GetFullPath(a.ExePath);
                    target = new ProcessStartInfo(path) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(path) };
                }
                else
                {
                    string id = string.IsNullOrEmpty(a.LaunchId) ? PackagedLaunch.Resolve(a.ExePath) : a.LaunchId;
                    if (id.Length == 0) return false;
                    target = new ProcessStartInfo("explorer.exe", "shell:AppsFolder\\" + id);
                }
                string key = target.FileName + "\0" + target.Arguments;
                if (launchedAtStartup.Contains(key)) return false;
                start(target);
                launchedAtStartup.Add(key);
                return true;
            }
            catch (Exception ex) { Log("起動失敗 " + a.Name + ": " + ex.Message); return false; }
        }

        void Log(string msg)
        {
            try { if (LogPath != null) File.AppendAllText(LogPath, DateTime.Now.ToString("o") + " " + msg + Environment.NewLine); } catch { }
        }
    }
}
