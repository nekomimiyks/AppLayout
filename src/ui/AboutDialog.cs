using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AppLayout
{
    internal sealed class AboutDialog : DpiAwareForm
    {
        const string ReviewUri = "ms-windows-store://review/?ProductId=9N36X9JGXH91";
        const string ReviewPage = "https://apps.microsoft.com/detail/9N36X9JGXH91";
        const string NewIssue = "https://github.com/nekomimiyks/AppLayout/issues/new?title=";

        internal const string GitHubUrl = "https://github.com/nekomimiyks";
        internal const string StoreUrl = "https://apps.microsoft.com/search/publisher?name=nekomimiyks";
        internal const string StoreAppUrl = "ms-windows-store://publisher/?name=nekomimiyks";

        public AboutDialog()
        {
            Text = L.T("アプリについて");
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowInTaskbar = ShowIcon = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            AppTheme.Apply(this);

            var content = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1, Dock = DockStyle.Fill, Padding = new Padding(Ui.S(20)), Margin = Padding.Empty };
            var name = new Label { AutoSize = true, Text = L.T("AppLayout – ウィンドウ配置の保存と復元"), Margin = new Padding(0, 0, 0, Ui.S(6)) };
            var version = new Label { Name = "AboutVersion", AutoSize = true, Text = L.F("バージョン: {0}", RunningVersion()),
                ForeColor = AppTheme.Muted, Margin = new Padding(0, 0, 0, Ui.S(16)) };
            var github = MakeLink(L.T("GitHubの公開アプリ"), GitHubUrl);
            var store = MakeLink(L.T("Microsoft Storeの公開アプリ"), StoreUrl);
            var close = AppTheme.Button(L.T("閉じる"), false);
            close.Anchor = AnchorStyles.Right;
            close.Margin = new Padding(0, Ui.S(8), 0, 0);
            close.DialogResult = DialogResult.Cancel;
            CancelButton = close;
            var rows = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Top, Margin = Padding.Empty };
            rows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            rows.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            version.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            version.Margin = new Padding(Ui.S(24), 0, 0, Ui.S(12));
            rows.Controls.Add(name);
            rows.Controls.Add(version);
            AddDivider(rows);
            var heading = new Label { AutoSize = true, Text = L.T("フィードバック"), Margin = new Padding(0, 0, 0, Ui.S(12)) };
            rows.Controls.Add(heading);
            rows.SetColumnSpan(heading, 2);
            AddFeedback(rows, L.T("アプリを評価する"), "Microsoft Store", ReviewUri);
            AddFeedback(rows, L.T("機能をリクエストする"), "GitHub", NewIssue + "%5BFeature%5D%20");
            AddFeedback(rows, L.T("不具合を報告する"), "GitHub", NewIssue + "%5BBug%5D%20");
            AddDivider(rows);
            content.Controls.Add(rows);
            var publishers = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            github.Margin = new Padding(0, 0, Ui.S(16), 0);
            store.Margin = Padding.Empty;
            publishers.Controls.Add(github);
            publishers.Controls.Add(store);
            content.Controls.Add(publishers);
            content.Controls.Add(close);
            Controls.Add(content);
            ActiveControl = close;
        }

        static void AddDivider(TableLayoutPanel rows)
        {
            var divider = new Panel { Height = 1, BackColor = AppTheme.Border, Dock = DockStyle.Top, Margin = new Padding(0, 0, 0, Ui.S(12)) };
            rows.Controls.Add(divider);
            rows.SetColumnSpan(divider, 2);
        }

        void AddFeedback(TableLayoutPanel rows, string caption, string destination, string url)
        {
            var link = MakeLink(caption, url);
            link.Margin = new Padding(0, 0, Ui.S(28), Ui.S(12));
            var target = new Label { AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Text = destination + " ↗", Margin = Padding.Empty, Cursor = Cursors.Hand, ForeColor = AppTheme.Muted };
            target.Click += delegate { ((IButtonControl)link).PerformClick(); };
            rows.Controls.Add(link);
            rows.Controls.Add(target);
        }

        static string RunningVersion()
        {
#if STORE_BUILD
            try
            {
                var version = Windows.ApplicationModel.Package.Current.Id.Version;
                return new Version(version.Major, version.Minor, version.Build, version.Revision).ToString();
            }
            catch (InvalidOperationException) { } // パッケージ外で起動した開発ビルド。
            catch (COMException) { }
#else
            var version = ReleaseCheck.InstalledVersion;
            if (version != null) return version.ToString();
#endif
            return L.T("開発ビルド");
        }

        LinkLabel MakeLink(string caption, string url)
        {
            var link = AppTheme.Link(caption, AppTheme.Accent);
            link.Margin = new Padding(0, 0, 0, Ui.S(8));
            link.Links[0].LinkData = url;
            link.LinkClicked += delegate(object sender, LinkLabelLinkClickedEventArgs e)
            {
                try
                {
                    string target = (string)e.Link.LinkData;
                    if (target == StoreUrl) OpenStore(OpenUrl);
                    else if (target == ReviewUri)
                    {
                        try { OpenUrl(ReviewUri); }
                        catch (Win32Exception) { OpenUrl(ReviewPage); }
                    }
                    else OpenUrl(target);
                }
                catch (Win32Exception)
                {
                    MessageBox.Show(this, L.T("ブラウザーを開けませんでした。"), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            return link;
        }

        static void OpenStore(Action<string> open)
        {
            try { open(StoreAppUrl); }
            catch (Win32Exception) { open(StoreUrl); }
        }

        static void OpenUrl(string url)
        {
            using (Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })) { }
        }
    }
}
