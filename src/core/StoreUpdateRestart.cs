#if STORE_BUILD
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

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
            return new StoreUpdateRestart(form, settingsPath, startHidden,
                delegate { ExitForUpdate(form, controller); });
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
        string registeredCommand;
        bool ending;

        internal StoreUpdateRestart(Form form, string settingsPath, bool startHidden, Action shutDown)
        {
            this.form = form;
            this.settingsPath = settingsPath;
            this.shutDown = shutDown;
            Register(startHidden);
            form.HandleCreated += HandleCreated;
            form.HandleDestroyed += HandleDestroyed;
            if (form.IsHandleCreated) AssignHandle(form.Handle);
        }

        void HandleCreated(object sender, EventArgs e) { AssignHandle(form.Handle); }
        void HandleDestroyed(object sender, EventArgs e) { ReleaseHandle(); }

        void Register(bool hidden)
        {
            string command = hidden ? RestartHidden : RestartVisible;
            if (command == registeredCommand) return;
            int hr = RegisterApplicationRestart(command, NoCrash | NoHang | NoReboot);
            if (hr == 0) registeredCommand = command;
            else
            {
                string logPath = Path.Combine(Path.GetDirectoryName(settingsPath), "update-restart.log");
                try { File.AppendAllText(logPath, DateTimeOffset.Now.ToString("o") +
                    " RegisterApplicationRestart HRESULT=0x" + hr.ToString("X8") + Environment.NewLine); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        protected override void WndProc(ref Message message)
        {
            long flags = message.LParam.ToInt64();
            bool updateClose = (flags & (CloseApp | Logoff)) == CloseApp;
            if (message.Msg == QueryEndSession && updateClose)
            {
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
            form.HandleCreated -= HandleCreated;
            form.HandleDestroyed -= HandleDestroyed;
            ReleaseHandle();
        }
    }
}
#endif
