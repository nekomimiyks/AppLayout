using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AppLayout
{
    // ドラッグ中のマウスやキーボードのフォーカスを奪わない実寸プレビュー。
    internal sealed class ZoneOutline : Form
    {
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                var p=base.CreateParams;
                // Form.TopMost の設定は初回のハンドル作成時に枠をアクティブ化する。
                // 作成時のスタイルだけで最前面に置き、編集中のクリックを奪わない。
                p.ExStyle |= 0x8 | 0x08000000 | 0x80 | 0x20 | 0x80000; // TOPMOST, NOACTIVATE, TOOLWINDOW, TRANSPARENT, LAYERED
                return p;
            }
        }
        internal ZoneOutline()
        {
            FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false;
            StartPosition=FormStartPosition.Manual; Opacity=.9;
        }
        protected override void WndProc(ref Message m)
        {
            if(m.Msg==0x84){m.Result=new IntPtr(-1);return;} // WM_NCHITTEST: HTTRANSPARENT
            if(m.Msg==0x21){m.Result=new IntPtr(3);return;}  // WM_MOUSEACTIVATE: MA_NOACTIVATE
            base.WndProc(ref m);
        }
        internal void Mark(Rectangle rect,Rectangle exclude,int stroke)
        {
            if(rect.IsEmpty){if(Visible)Hide();return;}
            BackColor=AppTheme.Accent;
            var frame=new Rectangle(Point.Empty,rect.Size);
            var ring=new Region(frame);
            frame.Inflate(-stroke,-stroke);
            if(frame.Width>0 && frame.Height>0)ring.Exclude(frame);
            exclude.Offset(-rect.X,-rect.Y);ring.Exclude(exclude);
            Region=ring;
            Bounds=rect;
            if(!Visible)Show();
        }
    }

    // 標準のリストではドラッグ中に選択行が切り替わるため、押した行を離すまで固定する。
    internal sealed class SplitWindowList : ListBox
    {
        bool held;
        protected override void WndProc(ref Message m)
        {
            if(m.Msg==0x201 || m.Msg==0x203 || (held && (m.Msg==0x200 || m.Msg==0x202)))
            {
                var pt=new Point(unchecked((int)m.LParam.ToInt64()));
                var mouse=new MouseEventArgs(MouseButtons.Left,1,pt.X,pt.Y,0);
                if(m.Msg==0x200)OnMouseMove(mouse);
                else if(m.Msg==0x202)
                {
                    held=false;OnMouseUp(mouse);Capture=false;
                }
                else
                {
                    Focus();
                    int index=IndexFromPoint(pt);
                    if(index>=0)
                    {
                        // ダブルクリックの2回目で、選んだばかりの行を解除しない。
                        SelectedIndex=SelectedIndex==index && m.Msg!=0x203?-1:index;
                        held=true;Capture=true;OnMouseDown(mouse);
                    }
                }
                return;
            }
            base.WndProc(ref m);
        }
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if(!Capture)held=false;
            base.OnMouseCaptureChanged(e);
        }
    }

    internal sealed class SplitDialog : DpiAwareForm
    {
        readonly AppController controller;
        readonly DisplayLayout display;
        int activeMonitor;
        readonly List<MonitorDesc> monitors;
        readonly List<WindowRow> windows;
        readonly ThemedSelect monitor=new ThemedSelect();
        readonly SplitWindowList targets=new SplitWindowList();
        readonly CountBar bottom=new CountBar(false),left=new CountBar(true);
        readonly ToggleSwitch resize=new ToggleSwitch {Name="MoveDividers",AutoSize=false};
        readonly SplitGrid grid;
        readonly Button once,save,reset,undo,remove;
        readonly Label title,hint,size,state,counts;
        readonly Panel page=new Panel();
        readonly ZoneOutline outline=new ZoneOutline();
        readonly AppController.SplitPreview live;
        readonly Timer render=new Timer{Interval=32}, settle=new Timer{Interval=160};
        WindowRow hovering;
        Rectangle hoverZone;
        bool ready,showingPreview,dragging;
        Point origin;
        WindowRow dragApp;
        internal IntPtr Placed {get;private set;}

        Label Caption(string text)
        {
            var c=new Label {Text=L.T(text),ForeColor=AppTheme.Muted,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false,AutoEllipsis=true};
            page.Controls.Add(c);return c;
        }
        Button Command(string label,bool primary,Action action)
        {
            var b=AppTheme.Button(L.T(label),primary);
            b.AutoSize=false;b.MinimumSize=Size.Empty;b.Padding=Padding.Empty;
            b.Click+=delegate {action();};page.Controls.Add(b);return b;
        }
        internal SplitDialog(AppController owner,SplitLayout layout,IntPtr selected,bool shortcut)
        {
            controller=owner;display=owner.CurrentDisplay;windows=owner.SplitTargets();monitors=WindowScanner.GetMonitors();
            live=new AppController.SplitPreview(owner);
            render.Tick+=delegate {render.Stop();RenderWindows(false);};
            settle.Tick+=delegate {settle.Stop();RenderWindows(true);};
            if(monitors.Count==0)throw new InvalidOperationException(L.T("モニタなし"));
            AppTheme.Apply(this);
            Text="AppLayout   /   "+L.T("分割配置")+(shortcut?"    ·    Ctrl + Alt + Z":"");
            ShowInTaskbar=false;MinimizeBox=false;ShowIcon=false;
            StartPosition=FormStartPosition.Manual;TopMost=true;AutoScroll=true;
            page.BackColor=BackColor;Controls.Add(page);
            title=Caption("起動中のアプリ");title.ForeColor=AppTheme.Foreground;
            hint=Caption("左で行数、下で列数を選択。マスをなぞって結合し、アプリをドラッグして配置します。");
            size=Caption("");size.ForeColor=AppTheme.Accent;size.TextAlign=ContentAlignment.MiddleRight;
            counts=Caption("");state=Caption("");
            int chosen=windows.FindIndex(w=>w.Window.Handle==selected);
            var current=chosen>=0?Screen.FromHandle(windows[chosen].Window.Handle):Screen.FromPoint(Cursor.Position);
            monitor.Name="SplitMonitor";monitor.AccessibleName=Texts.Monitor;
            monitor.SetItems(monitors.Select(m=>Texts.Monitor+" "+m.Label+"   ·   "+SplitLayout.WorkArea(m).Width+" × "+SplitLayout.WorkArea(m).Height));
            monitor.SelectedIndex=owner.SplitMonitor(monitors,Math.Max(0,monitors.FindIndex(m=>m.Device==current.DeviceName)),
                chosen<0?null:windows[chosen]);
            grid=new SplitGrid(layout){Name="SplitGrid",Work=SplitLayout.WorkArea(monitors[monitor.SelectedIndex])};
            activeMonitor=monitor.SelectedIndex;
            grid.Apps=owner.ReadBoard(monitors[activeMonitor],layout,windows);
            grid.RememberAssignments();
            targets.Name="SplitWindows";targets.AccessibleName=title.Text;
            targets.DrawMode=DrawMode.OwnerDrawFixed;targets.IntegralHeight=false;targets.BorderStyle=BorderStyle.None;
            targets.BackColor=AppTheme.Surface;targets.ForeColor=AppTheme.Foreground;
            targets.DrawItem+=DrawTarget;
            targets.Items.AddRange(windows.Select(w=>w.Name).ToArray());targets.SelectedIndex=chosen;
            grid.Pick(chosen<0?null:windows[chosen]);
            targets.SelectedIndexChanged+=delegate {grid.Pick(targets.SelectedIndex<0?null:windows[targets.SelectedIndex]);};
            targets.MouseDown+=StartDrag;
            targets.MouseMove+=MoveDrag;
            targets.MouseUp+=EndDrag;
            targets.MouseCaptureChanged+=delegate {if(!targets.Capture)EndHover();};
            targets.Cursor=Cursors.Hand;
            resize.Text=L.T("境界線を動かす");
            resize.ForeColor=AppTheme.Foreground;
            resize.CheckedChanged+=delegate {grid.Movable=resize.Checked;};
            page.Controls.AddRange(new Control[]{targets,monitor,left,grid,bottom,resize});
            bottom.Name="ColumnsBottom";left.Name="RowsLeft";
            bottom.Picked+=ChangeColumns;left.Picked+=ChangeRows;
            undo=Command("元に戻す",false,grid.Undo);
            reset=Command("リセット",false,delegate {grid.ResetGrid(layout.Columns,layout.Rows);});
            remove=Command("枠から外す",false,grid.Unassign);
            once=Command("今回だけ配置",false,delegate {Place(false);});
            save=Command("配置して保存",true,delegate {Place(true);});
            save.Name="SplitSave";once.Name="SplitOnce";
            monitor.SelectedIndexChanged+=delegate {
                int next=monitor.SelectedIndex;
                if(next<0 || next==activeMonitor)return;
                EndHover();
                var model=controller.GetSplitLayout();
                var apps=controller.ReadBoard(monitors[next],model,windows);
                grid.SwitchMonitor(activeMonitor,next,SplitLayout.WorkArea(monitors[next]),model,apps);
                activeMonitor=next;PerformLayout();
            };
            grid.SelectionChanged+=RefreshActions;
            grid.Assigned+=delegate {targets.SelectedIndex=-1;};
            int tab=0;foreach(Control child in page.Controls)child.TabIndex=tab++;
            ready=true;
            ClientSize=Ui.Sz(982,584);
            Bounds=FitBounds(new Rectangle(current.WorkingArea.Left+(current.WorkingArea.Width-Width)/2,
                current.WorkingArea.Top+Ui.S(24),Width,Height),current.WorkingArea);
            MinimumSize=new Size(Math.Min(Width,Ui.S(720)),Math.Min(Height,Ui.S(440)));
            RefreshActions();
        }
        void DrawTarget(object sender,DrawItemEventArgs e)
        {
            if(e.Index<0 || e.Index>=windows.Count)return;
            var w=windows[e.Index];var r=e.Bounds;
            bool marked=(e.State&DrawItemState.Selected)!=0;
            int assigned=grid.Apps.Where(p=>p.Value==w).Select(p=>p.Key+1).FirstOrDefault();
            using(var brush=new SolidBrush(marked?AppTheme.ActiveRow:AppTheme.Surface))e.Graphics.FillRectangle(brush,r);
            if(marked)using(var brush=new SolidBrush(AppTheme.Accent))e.Graphics.FillRectangle(brush,r.Left,r.Top,S(3),r.Height);
            int badge=S(24);var square=new Rectangle(r.X+S(8),r.Y+(r.Height-badge)/2,badge,badge);
            InputLook.Frame(e.Graphics,square,assigned>0?AppTheme.Primary:AppTheme.Band,assigned>0?AppTheme.Primary:AppTheme.Border,S(5));
            TextRenderer.DrawText(e.Graphics,assigned>0?assigned.ToString():"⠿",Font,square,assigned>0?AppTheme.OnPrimary:AppTheme.Muted,
                InputLook.TextFlags|TextFormatFlags.HorizontalCenter);
            var line=new Rectangle(square.Right+S(8),r.Y+S(4),Math.Max(1,r.Right-square.Right-S(16)),(r.Height-S(8))/2);
            TextRenderer.DrawText(e.Graphics,w.Entry==null?w.Window.ProcessName:w.Entry.Name,Font,line,marked?AppTheme.Accent:AppTheme.Foreground,InputLook.TextFlags);
            line.Y+=line.Height;
            TextRenderer.DrawText(e.Graphics,w.Name,Font,line,AppTheme.Muted,InputLook.TextFlags);
            using(var pen=new Pen(AppTheme.Border))e.Graphics.DrawLine(pen,r.Left,r.Bottom-1,r.Right,r.Bottom-1);
        }
        void StartDrag(object sender,MouseEventArgs e)
        {
            int i=targets.IndexFromPoint(e.Location);
            if(i<0 || e.Button!=MouseButtons.Left)return;
            origin=e.Location;dragApp=windows[i];targets.Capture=true;
            if(grid.Pending==dragApp && grid.Apps.ContainsValue(dragApp))grid.Pick(dragApp);
        }
        void MoveDrag(object sender,MouseEventArgs e)
        {
            if(dragApp==null || e.Button!=MouseButtons.Left)return;
            if(!dragging && Math.Abs(e.X-origin.X)+Math.Abs(e.Y-origin.Y)<S(6))return;
            dragging=true;targets.Cursor=Cursors.SizeAll;
            var pos=grid.PointToClient(targets.PointToScreen(e.Location));
            grid.DragApp(pos,dragApp,false);
            var zone=grid.ZoneAt(pos);
            if(zone==hoverZone)return;
            hovering=zone.IsEmpty?null:dragApp;hoverZone=zone;QueueWindows();
        }
        void EndDrag(object sender,MouseEventArgs e)
        {
            if(dragging && dragApp!=null)grid.DragApp(grid.PointToClient(targets.PointToScreen(e.Location)),dragApp,true);
            targets.Capture=false;EndHover();
        }
        void EndHover()
        {
            dragApp=hovering=null;hoverZone=Rectangle.Empty;dragging=false;targets.Cursor=Cursors.Hand;
            if(ready)QueueWindows();
        }
        void QueueWindows()
        {
            if(!ready || !Visible || Disposing)return;
            if(!render.Enabled)render.Start();
            settle.Stop();settle.Start();
        }
        void RenderWindows(bool final)
        {
            if(!ready || !Visible || Disposing)return;
            var zones=grid.PreviewZones();
            if(hovering!=null)zones[hovering]=hoverZone;
            bool ok=live.Show(zones,monitors[monitor.SelectedIndex],final);
            // 別モニターへ移動した最前面アプリが自ら前に出ても、編集画面の入力先は維持する。
            if(showingPreview && zones.Count>0 && ((Native.GetWindowLong(Handle,-20)&8)==0 ||
                zones.Any(p=>p.Value.IntersectsWith(Bounds) && (Native.GetWindowLong(p.Key.Window.Handle,-20)&8)!=0)))
                KeepAbovePreview();
            if(!ok && zones.Count>0){state.Text=L.T("配置を変更できませんでした");state.ForeColor=AppTheme.Warning;}
        }
        internal void KeepAbovePreview()
        {
            Native.SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x213); // TOPMOST, NOOWNERZORDER | NOMOVE | NOSIZE | NOACTIVATE
        }
        void ChangeColumns(int n){grid.ResetGrid(n,grid.Model.Rows,true);}
        void ChangeRows(int n){grid.ResetGrid(grid.Model.Columns,n,true);}
        void Place(bool persist)
        {
            if(grid.Dragging || dragging || (!persist && !once.Enabled) || (persist && !save.Enabled))return;
            render.Stop();settle.Stop();outline.Hide();
            bool hadFocus=Native.GetForegroundWindow()==Handle;
            try
            {
                live.Show(grid.PreviewZones(),monitors[monitor.SelectedIndex],true);
                var moves=grid.Apps.Where(p=>p.Value.Window!=null && grid.ChangedCell(p.Key)).ToDictionary(p=>p.Key,p=>p.Value);
                controller.PlaceSplit(moves,monitors[monitor.SelectedIndex],grid.Model,persist,grid.Apps,display);
                live.Finish(moves.Values);
                if(moves.Count>0)Placed=(moves.ContainsKey(grid.Selected)?moves[grid.Selected]:moves.Values.Last()).Window.Handle;
                DialogResult=DialogResult.OK;
            }
            catch(Exception ex)
            {
                var foreground=Native.GetForegroundWindow();
                if(hadFocus && grid.Apps.Values.Any(w=>w.Window!=null && w.Window.Handle==foreground))Activate();
                KeepAbovePreview();
                MessageBox.Show(this,ex.Message,L.T("配置を変更できませんでした"),MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }
        }
        void RefreshActions()
        {
            int n=grid.Apps.Count;
            bool known=grid.Apps.Values.Any(w=>w.Saved);
            bool ambiguous=grid.Apps.Values.Any(w=>w.Saved && w.Entry==null);
            state.Text=ambiguous?L.T("該当が複数"):known?L.T("登録済みの配置を更新します。"):L.F("配置予定 {0} 件",n);
            state.ForeColor=ambiguous?AppTheme.Warning:AppTheme.Muted;
            once.Visible=!known;once.Enabled=n>0 && !known;save.Enabled=grid.Edited && !ambiguous;
            remove.Enabled=grid.Apps.ContainsKey(grid.Selected);undo.Enabled=grid.CanUndo;
            hint.Text=remove.Enabled && grid.Apps[grid.Selected].Window!=null && grid.Model.Parts(grid.Selected).Count>1
                ?L.T("結合枠の中で、残したいマスをドラッグすると枠が縮みます。")
                :L.T("左で行数、下で列数を選択。マスをなぞって結合し、アプリをドラッグして配置します。");
            var zone=grid.Selection;
            size.Text=zone.IsEmpty?"":zone.Width+" × "+zone.Height+" px";
            bottom.Count=grid.Model.Columns;left.Count=grid.Model.Rows;
            counts.Text=L.F("{0} 列 × {1} 行",bottom.Count,left.Count);
            bottom.Invalidate();left.Invalidate();
            targets.Invalidate();Preview();QueueWindows();
        }
        void Preview()
        {
            if(showingPreview && ready && !outline.IsDisposed)outline.Mark(grid.Selection,Bounds,S(4));
        }
        protected override void OnActivated(EventArgs e){base.OnActivated(e);showingPreview=true;Preview();}
        protected override void OnDeactivate(EventArgs e){showingPreview=false;outline.Hide();base.OnDeactivate(e);}
        protected override void OnLocationChanged(EventArgs e){base.OnLocationChanged(e);Preview();}
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            var area=SplitLayout.WorkArea(monitors[monitor.SelectedIndex]);
            var frame=Size-ClientSize;
            int width=S(982)+frame.Width,height=S(584)+frame.Height;
            Bounds=FitBounds(new Rectangle(area.Left+(area.Width-width)/2,area.Top+S(24),width,height),area);
        }
        protected override void OnShown(EventArgs e){base.OnShown(e);grid.Focus();}
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            ready=false;render.Stop();settle.Stop();live.Dispose();outline.Hide();
            base.OnFormClosed(e);
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing)
            {
                ready=false;showingPreview=false;render.Dispose();settle.Dispose();
                if(live!=null)live.Dispose();
                outline.Dispose();
            }
            base.Dispose(disposing);
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys key)
        {
            if(key==Keys.Escape){DialogResult=DialogResult.Cancel;return true;}
            if((grid.Dragging || dragging) && (key==Keys.Enter || key==(Keys.Control|Keys.Z)))return true;
            if(key==(Keys.Control|Keys.Z)){grid.Undo();return true;}
            if(key==Keys.Enter && grid.Focused && save.Enabled){save.PerformClick();return true;}
            return base.ProcessCmdKey(ref msg,key);
        }
        int S(int n){return (int)Math.Round(n*UiScale);}
        int ButtonWidth(Button c){return Math.Max(S(76),TextRenderer.MeasureText(c.Text,c.Font).Width+S(22));}
        protected override void OnTextMetricsChanged(){base.OnTextMetricsChanged();PerformLayout();}
        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if(!ready || page.IsDisposed || ClientSize.Width==0)return;
            int pad=S(16),gap=S(8),line=Font.Height+S(6),input=Math.Max(S(32),line+S(8)),bar=Math.Max(S(30),line+S(6));
            int actions=ButtonWidth(undo)+ButtonWidth(reset)+ButtonWidth(remove)+ButtonWidth(once)+ButtonWidth(save)+gap*5;
            int rowHeight=Math.Max(line,resize.GetPreferredSize(Size.Empty).Height);
            int minBarHeight=SplitLayout.MaxCount*(Font.Height+S(4));
            int minBarWidth=SplitLayout.MaxCount*(TextRenderer.MeasureText("18",Font).Width+S(5));
            int width=Math.Max(Math.Max(S(700),actions+S(215)),ClientSize.Width);
            width=Math.Max(width,S(265)+3*pad+bar+minBarWidth+S(10));
            int height=Math.Max(pad*2+input*2+bar+rowHeight+gap*3+S(10)+minBarHeight,ClientSize.Height);
            page.SuspendLayout();
            try
            {
                page.Size=new Size(width,height);
                int list=Math.Min(S(265),width/4),x=2*pad+list,w=width-pad-x;
                title.SetBounds(pad,pad,list,input);
                int mw=Math.Max(S(210),Math.Min(w/2,monitor.GetPreferredSize(Size.Empty).Width));
                monitor.SetBounds(x,pad,mw,input);
                counts.SetBounds(x+mw+gap*2,pad,(w-mw)/2-gap*2,input);
                size.SetBounds(x+mw+(w-mw)/2,pad,(w-mw)/2,input);
                int y=pad+input+gap,buttons=height-pad-input,end=buttons-gap*2-rowHeight;
                targets.ItemHeight=Math.Min(250,Font.Height*2+S(14));
                targets.SetBounds(pad,y,list,end-y);
                grid.SetBounds(x+bar,y,w-bar,end-y-bar);
                var a=grid.Board;a.Offset(grid.Location);
                int bw=Math.Max(a.Width,minBarWidth),bh=Math.Max(a.Height,minBarHeight);
                bottom.SetBounds(grid.Left+(grid.Width-bw)/2,grid.Bottom,bw,bar);
                left.SetBounds(grid.Left-bar,grid.Top+(grid.Height-bh)/2,bar,bh);
                int switchWidth=Math.Max(list,resize.GetPreferredSize(Size.Empty).Width);
                resize.SetBounds(pad,end+gap,switchWidth,rowHeight);
                hint.SetBounds(resize.Right+pad,end+gap,width-resize.Right-pad*2,rowHeight);
                int bx=pad;
                foreach(var b in new[]{undo,reset,remove}){b.SetBounds(bx,buttons,ButtonWidth(b),input);bx=b.Right+gap;}
                save.SetBounds(width-pad-ButtonWidth(save),buttons,ButtonWidth(save),input);
                once.SetBounds(save.Left-gap-ButtonWidth(once),buttons,ButtonWidth(once),input);
                state.SetBounds(bx,buttons,(once.Visible?once.Left:save.Left)-bx-gap,input);
            }
            finally{page.ResumeLayout();}
            Preview();
        }
    }
}
