#if STORE_BUILD
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Windows.ApplicationModel;
using Windows.Services.Store;

namespace AppLayout
{
    internal sealed class StoreUpdateRestart : NativeWindow, IDisposable
    {
        const int QueryEndSession = 0x0011;
        const int EndSession = 0x0016;
        const long CloseApp = 0x00000001; // ENDSESSION_CLOSEAPP (WinUser.h)
        const long Logoff = 0x80000000;
        const int InsufficientBuffer = 122;
        const uint NoCrash = 1, NoHang = 2, NoReboot = 8;
        const string RestartVisible = "/update-restart";
        const string RestartHidden = "/update-restart-tray";

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int RegisterApplicationRestart(string commandLine, uint flags);
        [DllImport("kernel32.dll", ExactSpelling = true)]
        static extern int GetCurrentPackageFullName(ref uint length, IntPtr name);
        [DllImport("user32.dll")]
        static extern bool IsWindowEnabled(IntPtr window);

        [ComImport, Guid("3E68D4BD-7135-4D10-8018-9FB6D9F33FA1"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IInitializeWithWindow { void Initialize(IntPtr window); }

        internal enum Resume { None, Window, Tray }

        internal static Resume Activation(string[] args)
        {
            foreach (var arg in args)
            {
                if (arg.Equals(RestartVisible, StringComparison.OrdinalIgnoreCase)) return Resume.Window;
                if (arg.Equals(RestartHidden, StringComparison.OrdinalIgnoreCase)) return Resume.Tray;
            }
            return Resume.None;
        }

        internal static bool HasPackageIdentity()
        {
            uint length = 0;
            return GetCurrentPackageFullName(ref length, IntPtr.Zero) == InsufficientBuffer;
        }

        internal static StoreUpdateRestart AttachIfPackaged(Form form, AppController controller, string settingsPath, bool startHidden)
        {
            if (!HasPackageIdentity()) return null;
            var restart = new StoreUpdateRestart(form, settingsPath, startHidden,
                delegate { ExitForUpdate(form, controller); });
            restart.timer.Tick += restart.CheckStore;
            restart.timer.Start();
            return restart;
        }

        internal static void ExitForUpdate(Form form, AppController controller)
        {
            controller.PrepareForPackageUpdate();
            Application.Exit();
            // A main form that started in the tray may never have entered Application.OpenForms.
            if (!form.IsDisposed) form.Dispose();
        }

        readonly Form form;
        readonly string settingsPath;
        readonly Action shutDown;
        readonly Timer timer = new Timer { Interval = 5 * 60 * 1000 };
        string registeredCommand;
        bool ending, disposed, checking;

        internal StoreUpdateRestart(Form form, string settingsPath, bool startHidden, Action shutDown)
        {
            this.form = form;
            this.settingsPath = settingsPath;
            this.shutDown = shutDown;
            Register(startHidden);
            form.HandleCreated += HandleCreated;
            form.HandleDestroyed += HandleDestroyed;
            form.VisibleChanged += VisibleChanged;
            if (form.IsHandleCreated) AssignHandle(form.Handle);
        }

        void HandleCreated(object sender, EventArgs e) { AssignHandle(form.Handle); }
        void HandleDestroyed(object sender, EventArgs e) { ReleaseHandle(); }
        void VisibleChanged(object sender, EventArgs e)
        {
            if (!ending && !form.Disposing && !form.IsDisposed) Register(!form.Visible);
        }

        bool IdleInTray()
        {
            return !ending && !disposed && !form.Disposing && !form.IsDisposed &&
                form.IsHandleCreated && !form.Visible && !Editing();
        }

        bool Editing()
        {
            if (!IsWindowEnabled(form.Handle)) return true;
            foreach (Form open in Application.OpenForms)
                if (open.Modal && open.Visible) return true;
            return false;
        }

        internal async Task CheckWhenIdle(Func<Task<bool>> find, Func<Task> install)
        {
            if (checking || !IdleInTray()) return;
            checking = true;
            try
            {
                if (await find() && IdleInTray()) await install();
            }
            finally { checking = false; }
        }

        async void CheckStore(object sender, EventArgs e)
        {
            if (!IdleInTray() || checking) return;
            timer.Stop();
            try
            {
                StoreContext store = null;
                StorePackageUpdate update = null;
                await CheckWhenIdle(async delegate
                {
                    store = StoreContext.GetDefault();
                    ((IInitializeWithWindow)(object)store).Initialize(form.Handle);
                    if (!store.CanSilentlyDownloadStorePackageUpdates) return false;
                    var found = new TaskCompletionSource<IReadOnlyList<StorePackageUpdate>>(TaskCreationOptions.RunContinuationsAsynchronously);
                    var query = store.GetAppAndOptionalStorePackageUpdatesAsync();
                    query.Completed = (op, status) => Complete(found, op.GetResults);
                    var updates = await found.Task;
                    if (!IdleInTray()) return false;
                    string family = Package.Current.Id.FamilyName;
                    foreach (var item in updates)
                    {
                        if (String.Equals(item.Package.Id.FamilyName, family, StringComparison.OrdinalIgnoreCase))
                        {
                            update = item;
                            break;
                        }
                    }
                    return update != null;
                }, async delegate
                {
                    if (!store.CanSilentlyDownloadStorePackageUpdates) return;
                    if (!Register(true)) return;
                    Log("Request silent update");
                    var installed = new TaskCompletionSource<StorePackageUpdateResult>(TaskCreationOptions.RunContinuationsAsynchronously);
                    var request = store.TrySilentDownloadAndInstallStorePackageUpdatesAsync(new[] { update });
                    request.Completed = (op, status) => Complete(installed, op.GetResults);
                    var result = await installed.Task;
                    Log("Silent update: " + result.OverallState);
                });
            }
            catch (Exception ex)
            {
                Log("Store update HRESULT=0x" + ex.HResult.ToString("X8") + " " + ex.Message);
            }
            finally
            {
                if (!disposed && !ending)
                {
                    timer.Interval = form.Visible ? 5 * 60 * 1000 : 60 * 60 * 1000;
                    timer.Start();
                }
            }
        }

        static void Complete<T>(TaskCompletionSource<T> completion, Func<T> getResults)
        {
            try { completion.TrySetResult(getResults()); }
            catch (Exception ex) { completion.TrySetException(ex); }
        }

        bool Register(bool hidden)
        {
            string command = hidden ? RestartHidden : RestartVisible;
            if (command == registeredCommand) return true;
            int hr = RegisterApplicationRestart(command, NoCrash | NoHang | NoReboot);
            if (hr == 0) registeredCommand = command;
            else Log("RegisterApplicationRestart HRESULT=0x" + hr.ToString("X8"));
            return hr == 0;
        }

        void Log(string text)
        {
            string path = Path.Combine(Path.GetDirectoryName(settingsPath), "update-restart.log");
            try
            {
                if (File.Exists(path) && new FileInfo(path).Length >= 128 * 1024) File.WriteAllText(path, "");
                File.AppendAllText(path, DateTimeOffset.Now.ToString("o") + " " + text + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        protected override void WndProc(ref Message message)
        {
            long flags = message.LParam.ToInt64();
            bool updateClose = (flags & (CloseApp | Logoff)) == CloseApp;
            if (message.Msg == QueryEndSession && updateClose)
            {
                if (Editing())
                {
                    message.Result = IntPtr.Zero;
                    return;
                }
                Register(!form.Visible);
                message.Result = new IntPtr(1);
                return;
            }
            if (message.Msg == EndSession && updateClose)
            {
                if (message.WParam != IntPtr.Zero && !ending)
                {
                    ending = true;
                    shutDown();
                }
                message.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref message);
        }

        public void Dispose()
        {
            disposed = true;
            timer.Dispose();
            form.VisibleChanged -= VisibleChanged;
            form.HandleCreated -= HandleCreated;
            form.HandleDestroyed -= HandleDestroyed;
            ReleaseHandle();
        }
    }
}
#endif
