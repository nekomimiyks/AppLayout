using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace AppLayout
{
    static class Program
    {
        // ファイル名・UI案・配置フォルダが変わっても同じセッションでは1つだけ起動する。
        public const string InstanceMutexName = "Local\\AppLayoutGUI-Single";
        public const string ShowEventName = "Local\\AppLayoutGUI-Show";

        [STAThread]
        static void Main(string[] args)
        {
            Native.MakeDpiAware();
            bool startup = Array.Exists(args, a => a.Equals("/startup", StringComparison.OrdinalIgnoreCase));
            bool startHidden = startup;
            bool restoreOnOpen = true;
#if STORE_BUILD
            var restart = StoreUpdateRestart.Activation(args);
            if (restart != StoreUpdateRestart.Resume.None)
            {
                startup = false;
                restoreOnOpen = false;
                startHidden = restart == StoreUpdateRestart.Resume.Tray;
            }
#endif

            bool created;
            // 単一起動の判定より先にイベントを確保し、初回起動中の表示要求も保持する。
            using (var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName))
            using (var mutex = new Mutex(true, InstanceMutexName, out created))
            {
                if (!created)
                {
#if STORE_BUILD
                    if (restart != StoreUpdateRestart.Resume.None) return;
#endif
                    // 既に起動中なら、そちらのウィンドウを前面に出す
                    Native.AllowSetForegroundWindow(-1);
                    showEvent.Set();
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                ConfigStore store = null;
                try
                {
                    store = ConfigStore.OpenDefault();
#if STORE_BUILD
                    bool firstLaunch = args.Length == 0 && !File.Exists(store.Path)
                        && !Directory.Exists(Path.GetDirectoryName(store.Path));
#endif
                    store.Load();
#if STORE_BUILD
                    StoreShortcut.Offer(firstLaunch);
#endif
                }
                catch (Exception ex)
                {
                    L.SetLanguage("auto");
                    MessageBox.Show(L.T("設定ファイルを読み込めませんでした。\n") + (store == null ? "" : store.Path + "\n\n") + ex.Message, L.T("AppLayout – ウィンドウ配置の保存と復元"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                L.SetLanguage(store.Config.Language);
                var controller = new AppController(store, startup, restoreOnOpen);
                using (var form = UiFactory.CreateMainForm(controller))
#if STORE_BUILD
                using (StoreUpdateRestart.AttachIfPackaged(form, controller, store.Path, startHidden))
#endif
                    Shell.Run(form, controller, startHidden);
            }
        }
    }
}

namespace AppLayout
{
    public static class Ui
    {
        static float k = -1;
        public static float K
        {
            get
            {
                if (k < 0) { using (var g = System.Drawing.Graphics.FromHwnd(System.IntPtr.Zero)) k = g.DpiX / 96f; }
                return k;
            }
        }
        public static int S(int v) { return (int)System.Math.Round(v * K); }
        public static System.Drawing.Size Sz(int w, int h) { return new System.Drawing.Size(S(w), S(h)); }
        internal static void SetDpi(int dpi) { if (dpi >= 48 && dpi <= 768) k = dpi / 96f; }
    }
}
