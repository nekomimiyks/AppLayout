using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AppLayout
{
    internal sealed class SplitGrid : Control
    {
        internal SplitLayout Model;
        internal Rectangle Work;
        internal event Action SelectionChanged, Assigned;
        internal WindowRow Pending;
        internal Dictionary<int,WindowRow> Apps=new Dictionary<int,WindowRow>();
        internal int Selected=-1;
        int hover=-1, start=-1, last=-1;
        SplitLayout.Edge edge,hot;
        Point pressed;
        Rectangle reduced;
        WindowRow shrinking;
        readonly Dictionary<WindowRow,Rectangle> initial=new Dictionary<WindowRow,Rectangle>();
        int[] originalLayout;
        internal void RememberAssignments()
        {
            initial.Clear();
            foreach(var pair in Apps)initial[pair.Value]=SplitLayout.Project(Work,Model.Cells[pair.Key]);
            originalLayout=Model.Snapshot();
            edits.Clear();Selected=hover=-1;hot=null;
        }
        internal bool ChangedCell(int index)
        {
            Rectangle before;
            return !initial.TryGetValue(Apps[index],out before) || before!=SplitLayout.Project(Work,Model.Cells[index]);
        }
        internal bool Edited {get{return initial.Count!=Apps.Count || Apps.Keys.Any(ChangedCell) ||
            (originalLayout!=null && !originalLayout.SequenceEqual(Model.Snapshot()));}}
        internal void Pick(WindowRow row)
        {
            Pending=row;
            if(row!=null && !dragging)
            {
                Selected=Apps.Where(p=>p.Value==row).Select(p=>p.Key).DefaultIfEmpty(-1).First();
                UpdateSelection();
            }
        }
        bool dragging;
        internal bool Dragging {get{return dragging;}}
        bool movable;
        internal bool Movable
        {
            get{return movable;}
            set
            {
                movable=value;
                if(!value && edge!=null){Capture=false;edge=null;dragging=false;}
                hot=null;Cursor=Cursors.Default;Invalidate();
            }
        }
        int S(int n){return InputLook.Pixels(this,n);}
        sealed class Edit
        {
            internal int[] Layout;
            internal Dictionary<int,WindowRow> Apps;
            internal int Selected;
        }
        readonly List<Edit> edits=new List<Edit>();
        readonly Dictionary<int,Action> drafts=new Dictionary<int,Action>();
        internal void SwitchMonitor(int previous,int next,Rectangle work,SplitLayout layout,Dictionary<int,WindowRow> apps)
        {
            if(dragging){dragging=false;edge=null;shrinking=null;reduced=Rectangle.Empty;Capture=false;}
            Work=work;
            // 未登録アプリだけの新規配置は従来どおり、行き先を切り替えて続けられる。
            if(initial.Count==0 && Apps.Count>0 && apps.Count==0 && !drafts.ContainsKey(next)){UpdateSelection();return;}
            var data=Model.Snapshot();var rows=Apps;int selected=Selected;
            var before=initial.ToArray();var original=originalLayout;var history=edits.ToArray();
            drafts[previous]=delegate {
                Model.Load(data);Apps=rows;Selected=selected;originalLayout=original;
                initial.Clear();foreach(var p in before)initial.Add(p.Key,p.Value);
                edits.Clear();edits.AddRange(history);
            };
            Action restore;
            if(drafts.TryGetValue(next,out restore)){restore();drafts.Remove(next);}
            else {Model.Load(layout.Snapshot());Apps=apps;RememberAssignments();}
            hover=-1;hot=null;
            if(Pending!=null)Pick(Pending);else UpdateSelection();
        }
        internal bool CanUndo { get {return edits.Count>0;} }
        void Checkpoint()
        {
            edits.Add(new Edit{Layout=Model.Snapshot(),Apps=new Dictionary<int,WindowRow>(Apps),Selected=Selected});
            if(edits.Count>40)edits.RemoveAt(0);
        }
        internal void Undo()
        {
            if(!CanUndo || dragging)return;
            var prior=edits.Last();edits.RemoveAt(edits.Count-1);
            Model.Load(prior.Layout);Apps=prior.Apps;Selected=prior.Selected;hover=-1;hot=null;
            UpdateSelection();
        }
        internal void ResetGrid(int cols,int rows,bool keepApps=false)
        {
            if(dragging)return;
            Checkpoint();
            var occupied=Apps.OrderBy(p=>p.Key).Select(p=>new {Cell=Model.Cells[p.Key],App=p.Value}).ToArray();
            Model.Reset(cols,rows);Apps.Clear();
            if(keepApps)
            {
                // 分割数を変えた際は元の枠に最も近い空き枠へ引き継ぐ。
                foreach(var item in occupied)
                {
                    if(Apps.Count>=Model.Cells.Count)break;
                    int index=Enumerable.Range(0,Model.Cells.Count).Where(i=>!Apps.ContainsKey(i))
                        .OrderBy(i=>Math.Abs(Model.Cells[i].Left+Model.Cells[i].Right-item.Cell.Left-item.Cell.Right)
                            +Math.Abs(Model.Cells[i].Top+Model.Cells[i].Bottom-item.Cell.Top-item.Cell.Bottom)).First();
                    Apps.Add(index,item.App);
                }
            }
            Selected=hover=-1;hot=null;UpdateSelection();
        }
        internal void Unassign()
        {
            if(dragging || !Apps.ContainsKey(Selected))return;
            Checkpoint();
            bool clear=Pending==Apps[Selected];
            Vacate(Selected);hover=-1;hot=null;
            if(clear){Pending=null;if(Assigned!=null)Assigned();}
            UpdateSelection();
        }
        void Vacate(int index)
        {
            Apps.Remove(index);
            if(Model.Parts(index).Count<2)return;
            var keep=Apps.ToDictionary(p=>Model.Cells[p.Key],p=>p.Value);
            var selected=Model.Cells[Selected];
            Model.Separate(index);
            Apps.Clear();
            foreach(var item in keep)Apps.Add(Model.Cells.IndexOf(item.Key),item.Value);
            Selected=Model.Cells.FindIndex(c=>c.Contains(selected.Location));
        }
        internal SplitGrid(SplitLayout model)
        {
            Model=model;
            SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.ResizeRedraw|
                ControlStyles.AllPaintingInWmPaint|ControlStyles.Selectable,true);
            BackColor=AppTheme.Background;TabStop=true;AccessibleName=L.T("分割配置");
        }
        Rectangle Range
        {
            get
            {
                if(dragging && !reduced.IsEmpty)return reduced;
                if(dragging && edge==null)return Model.Span(start,last);
                return Selected<0?Rectangle.Empty:Model.Cells[Selected];
            }
        }
        internal Rectangle Selection
        {
            get {var range=Range;return range.IsEmpty?Rectangle.Empty:SplitLayout.Project(Work,range);}
        }
        internal Rectangle ZoneAt(Point p)
        {
            int index=Hit(p);
            return index<0?Rectangle.Empty:SplitLayout.Project(Work,Model.Cells[index]);
        }
        internal Dictionary<WindowRow,Rectangle> PreviewZones()
        {
            var result=new Dictionary<WindowRow,Rectangle>();
            foreach(var pair in Apps)
                if(pair.Value.Window!=null && ChangedCell(pair.Key))
                    result[pair.Value]=SplitLayout.Project(Work,Model.Cells[pair.Key]);
            if(dragging && shrinking!=null && !reduced.IsEmpty)result[shrinking]=Selection;
            Rectangle original;
            if(dragging && edge==null && Pending!=null && (!initial.TryGetValue(Pending,out original) || original!=Selection))
                result[Pending]=Selection;
            return result;
        }
        internal void UpdateSelection()
        {
            Invalidate();
            if(SelectionChanged!=null)SelectionChanged();
        }
        internal Rectangle Board
        {
            get
            {
                int width=Math.Max(1,Width-S(10)),height=Math.Max(1,Height-S(10));
                if(Work.Width>0 && Work.Height>0)
                {
                    double aspect=(double)Work.Width/Work.Height;
                    width=Math.Max(1,Math.Min(width,(int)Math.Round(height*aspect)));
                    height=Math.Max(1,Math.Min(height,(int)Math.Round(width/aspect)));
                }
                return new Rectangle((Width-width)/2,(Height-height)/2,width,height);
            }
        }
        int Hit(Point p)
        {
            var board=Board;
            return Model.Cells.FindIndex(r=>SplitLayout.Project(board,r).Contains(p));
        }
        SplitLayout.Edge Divider(int i,Point p)
        {
            if(i<0)return null;
            var r=SplitLayout.Project(Board,Model.Cells[i]);
            int dx=Math.Min(p.X-r.Left,r.Right-p.X),dy=Math.Min(p.Y-r.Top,r.Bottom-p.Y);
            if(dx<=Math.Min(S(5),r.Width/4) && dx<=dy)return Model.Boundary(i,true,p.X-r.Left>r.Width/2);
            if(dy<=Math.Min(S(5),r.Height/4))return Model.Boundary(i,false,p.Y-r.Top>r.Height/2);
            return null;
        }
        void MergeRange(Rectangle rect)
        {
            var occupied=Apps.ToDictionary(p=>Model.Cells[p.Key],p=>p.Value);
            Selected=Model.Merge(rect);
            Apps.Clear();
            foreach(var item in occupied)
            {
                int index=Model.Cells.IndexOf(item.Key);
                if(index>=0)Apps.Add(index,item.Value);
                else if(rect.Contains(item.Key) && !Apps.ContainsKey(Selected))Apps[Selected]=item.Value;
            }
        }
        internal void SelectRange(int from,int to,WindowRow app)
        {
            var rect=Model.Span(from,to);
            if(from!=to || app!=null)Checkpoint();
            if(from!=to)MergeRange(rect);
            else Selected=from;
            if(app!=null)
            {
                foreach(int key in Apps.Where(p=>p.Value==app && p.Key!=Selected).Select(p=>p.Key).ToArray())Vacate(key);
                Apps[Selected]=app;
                if(Assigned!=null)Assigned();
            }
            hover=-1;hot=null;UpdateSelection();
        }
        internal void DragApp(Point p,WindowRow app,bool release)
        {
            hover=Hit(p);hot=null;Invalidate();
            if(release && hover>=0)SelectRange(hover,hover,app);
        }
        void ReduceAt(Point p)
        {
            reduced=Rectangle.Empty;
            if(shrinking==null || last!=start || Math.Abs(p.X-pressed.X)+Math.Abs(p.Y-pressed.Y)<S(5))return;
            var parts=Model.Parts(start);
            var board=Board;
            var first=parts.Find(t=>SplitLayout.Project(board,t).Contains(pressed));
            var end=parts.Find(t=>SplitLayout.Project(board,t).Contains(p));
            if(!first.IsEmpty && !end.IsEmpty)
            {
                var cell=Model.Cells[start];
                var tile=SplitLayout.Project(board,cell);
                // 外周をつかんだ時は反対側を固定。内側からならなぞったマスを残す。
                int grip=Math.Min(S(10),Math.Min(tile.Width,tile.Height)/5);
                var zone=Rectangle.Union(first,end);
                if(Math.Abs(pressed.X-p.X)>=Math.Abs(pressed.Y-p.Y))
                {
                    if(pressed.X-tile.Left<grip)zone=Rectangle.FromLTRB(end.Left,cell.Top,cell.Right,cell.Bottom);
                    else if(tile.Right-pressed.X<=grip)zone=Rectangle.FromLTRB(cell.Left,cell.Top,end.Right,cell.Bottom);
                }
                else
                {
                    if(pressed.Y-tile.Top<grip)zone=Rectangle.FromLTRB(cell.Left,end.Top,cell.Right,cell.Bottom);
                    else if(tile.Bottom-pressed.Y<=grip)zone=Rectangle.FromLTRB(cell.Left,cell.Top,cell.Right,end.Bottom);
                }
                zone=SplitLayout.Span(parts,zone,zone);
                if(zone!=cell)reduced=zone;
            }
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int i=Hit(e.Location);
            if(i<0)return;
            if(e.Button==MouseButtons.Right){Selected=i;Unassign();UpdateSelection();return;}
            if(e.Button!=MouseButtons.Left)return;
            Focus();
            var divider=Divider(i,e.Location);
            WindowRow row;
            bool canShrink=Apps.TryGetValue(i,out row) && row.Window!=null && (Pending==null || Pending==row) && Model.Parts(i).Count>1;
            // 固定中の境界からドラッグしても、隣り合う枠を誤って結合しない。
            if(!movable && divider!=null)
            {
                if(!canShrink || Selected!=i)return;
                divider=null;
            }
            edge=divider;
            if(edge!=null)Checkpoint();
            else
            {
                start=last=i;pressed=e.Location;
                if(canShrink)shrinking=row;
            }
            hot=null;dragging=true;Capture=true;UpdateSelection();
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var a=Board;
            int i=Hit(e.Location);
            if(dragging)
            {
                if(edge!=null)
                {
                    double value=edge.Vertical?(double)(e.X-a.Left)/a.Width:(double)(e.Y-a.Top)/a.Height;
                    edge.Move(Model,(int)Math.Round(value*SplitLayout.Scale));
                }
                else if(i>=0){last=i;ReduceAt(e.Location);}
                UpdateSelection();return;
            }
            if(hover==i && !movable)return;
            hover=i;hot=movable?Divider(i,e.Location):null;
            Cursor=hot!=null?(hot.Vertical?Cursors.VSplit:Cursors.HSplit):i>=0?Cursors.Hand:Cursors.Default;
            Invalidate();
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if(e.Button==MouseButtons.Left && dragging)
            {
                int end=Hit(e.Location);
                if(edge==null && end>=0){last=end;ReduceAt(e.Location);}
                dragging=false;Capture=false;
                if(edge==null && end>=0 && !reduced.IsEmpty)
                {
                    Checkpoint();Selected=start;Vacate(start);
                    MergeRange(reduced);Apps[Selected]=shrinking;
                    if(Assigned!=null)Assigned();
                    hover=-1;hot=null;
                }
                else if(edge==null && end>=0)SelectRange(start,end,Pending);
                shrinking=null;reduced=Rectangle.Empty;
                edge=null;UpdateSelection();
            }
            base.OnMouseUp(e);
        }
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if(!Capture && dragging){dragging=false;edge=null;shrinking=null;reduced=Rectangle.Empty;UpdateSelection();}
            base.OnMouseCaptureChanged(e);
        }
        protected override void OnMouseLeave(EventArgs e){hover=-1;hot=null;Invalidate();base.OnMouseLeave(e);}
        protected override bool IsInputKey(Keys key)
        {
            var k=key & Keys.KeyCode;return (k>=Keys.Left && k<=Keys.Down) || base.IsInputKey(key);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            // ドラッグ開始時のセル番号・境界を、途中のキー操作で無効にしない。
            if(dragging && (e.KeyCode==Keys.Delete || e.KeyCode==Keys.Space ||
                (e.KeyCode>=Keys.Left && e.KeyCode<=Keys.Down)))
            {
                e.SuppressKeyPress=true;
                return;
            }
            if(e.KeyCode==Keys.Delete){Unassign();return;}
            if(e.KeyCode==Keys.Space && Selected>=0){SelectRange(Selected,Selected,Pending);e.Handled=true;return;}
            if(e.KeyCode<Keys.Left || e.KeyCode>Keys.Down)return;
            e.Handled=true;
            if(Selected<0)Selected=0;
            else
            {
                var r=Model.Cells[Selected];
                int x=e.KeyCode==Keys.Left?r.Left-1:e.KeyCode==Keys.Right?r.Right:r.Left+r.Width/2;
                int y=e.KeyCode==Keys.Up?r.Top-1:e.KeyCode==Keys.Down?r.Bottom:r.Top+r.Height/2;
                int i=Model.Cells.FindIndex(c=>c.Contains(x,y));
                if(i>=0){if(e.Shift)SelectRange(Selected,i,Pending);else Selected=i;}
            }
            UpdateSelection();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g=e.Graphics;var board=Board;var range=Range;
            var flags=InputLook.TextFlags|TextFormatFlags.HorizontalCenter;
            for(int i=0;i<Model.Cells.Count;i++)
            {
                var cell=Model.Cells[i];
                var tile=SplitLayout.Project(board,cell);
                int inset=Math.Min(S(3),Math.Min(tile.Width,tile.Height)/14);
                tile.Inflate(-inset,-inset);
                bool active=range.Contains(cell),over=hover==i && !dragging && hot==null;
                WindowRow app;bool occupied=Apps.TryGetValue(i,out app);
                bool marked=occupied && (active || (dragging && i==start && shrinking!=null));
                string name=occupied && tile.Width-2*inset>=S(62)?(app.Entry!=null?app.Entry.Name:app.Window.ProcessName):(i+1).ToString();
                InputLook.Frame(g,tile,marked?AppTheme.Primary:occupied||active?AppTheme.ActiveRow:over?AppTheme.Band:AppTheme.Surface,
                    active||over?AppTheme.Accent:AppTheme.Border,Math.Min(S(5),inset+2));
                if(marked)
                {
                    var parts=Model.Parts(i);
                    if(parts.Count>1)using(var guide=new Pen(Color.FromArgb(110,AppTheme.OnPrimary),S(1)))
                    {
                        guide.DashStyle=System.Drawing.Drawing2D.DashStyle.Dash;
                        var clip=g.Save();
                        var margin=Math.Max(TextRenderer.MeasureText(name,Font).Width,TextRenderer.MeasureText("8888 × 8888",Font).Width)+S(6);
                        g.ExcludeClip(new Rectangle(tile.Left+(tile.Width-margin)/2,tile.Top+tile.Height/2-Font.Height-S(5),
                            margin,Font.Height*2+S(10)));
                        foreach(var part in parts)
                        {
                            var sub=SplitLayout.Project(board,part);
                            if(part.Right<cell.Right)g.DrawLine(guide,sub.Right,Math.Max(tile.Top,sub.Top),sub.Right,Math.Min(tile.Bottom,sub.Bottom));
                            if(part.Bottom<cell.Bottom)g.DrawLine(guide,Math.Max(tile.Left,sub.Left),sub.Bottom,Math.Min(tile.Right,sub.Right),sub.Bottom);
                        }
                        g.Restore(clip);
                    }
                    if(!reduced.IsEmpty)using(var brush=new SolidBrush(Color.FromArgb(65,AppTheme.OnPrimary)))
                        g.FillRectangle(brush,SplitLayout.Project(board,reduced));
                }
                if(tile.Width<S(16) || tile.Height<Font.Height)continue;
                var size=SplitLayout.Project(Work,cell);
                string dim=size.Width+" × "+size.Height;
                bool detail=tile.Height>=Font.Height*3 && tile.Width>=TextRenderer.MeasureText(dim,Font).Width+S(8);
                var line=tile;line.Inflate(-inset,0);
                if(!detail && line.Width<TextRenderer.MeasureText("888",Font).Width)continue;
                if(detail){line.Y+=tile.Height/2-Font.Height-S(2);line.Height=Font.Height;}
                TextRenderer.DrawText(g,name,
                    Font,line,marked?AppTheme.OnPrimary:occupied && app.Window!=null?AppTheme.Foreground:active?AppTheme.Accent:AppTheme.Muted,flags);
                if(detail){line.Y+=Font.Height+S(4);TextRenderer.DrawText(g,occupied && app.Window==null?L.T("未起動"):dim,Font,line,marked?AppTheme.OnPrimary:AppTheme.Muted,flags);}
            }
            if(!range.IsEmpty)
            {
                var rect=SplitLayout.Project(board,range);rect.Inflate(-1,-1);
                using(var pen=new Pen(AppTheme.Accent,S(2)))g.DrawRectangle(pen,rect);
            }
            var divider=edge??hot;
            if(divider!=null)
            {
                int pos=divider.Position;
                var rect=divider.Vertical?Rectangle.FromLTRB(pos,divider.Start,pos,divider.End):
                    Rectangle.FromLTRB(divider.Start,pos,divider.End,pos);
                rect=SplitLayout.Project(board,rect);
                using(var pen=new Pen(AppTheme.Accent,S(3)))g.DrawLine(pen,rect.Left,rect.Top,rect.Right,rect.Bottom);
            }
        }
    }

    // 下で列数、左で行数を指定する。
    internal sealed class CountBar : Control
    {
        const int Limit=SplitLayout.MaxCount;
        internal int Count;
        internal readonly bool Vertical;
        internal event Action<int> Picked;
        int hover;
        public CountBar(bool vertical)
        {
            Vertical=vertical;AccessibleName=L.T(vertical?"行":"列");
            Cursor=Cursors.Hand;TabStop=true;
            SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|
                ControlStyles.AllPaintingInWmPaint|ControlStyles.Selectable,true);
        }
        int Index(Point p)
        {
            if(!ClientRectangle.Contains(p))return 0;
            return Vertical?((p.Y+1)*Limit-1)/Height+1:((p.X+1)*Limit-1)/Width+1;
        }
        protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);hover=Index(e.Location);Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=0;Invalidate();}
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);int value=Index(e.Location);
            if(e.Button==MouseButtons.Left && value>0 && value!=Count && Picked!=null)Picked(value);
        }
        protected override bool IsInputKey(Keys key)
        {
            var k=key&Keys.KeyCode;return (k>=Keys.Left && k<=Keys.Down)||base.IsInputKey(key);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int value=Count+(e.KeyCode==Keys.Up || e.KeyCode==Keys.Left?-1:e.KeyCode==Keys.Down || e.KeyCode==Keys.Right?1:0);
            if(value!=Count && value>0 && value<=Limit && Picked!=null){e.Handled=true;Picked(value);}
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            int gap=InputLook.Pixels(this,1);
            for(int i=0;i<Limit;i++)
            {
                var r=Vertical?Rectangle.FromLTRB(0,Height*i/Limit,Width,Height*(i+1)/Limit):Rectangle.FromLTRB(Width*i/Limit,0,Width*(i+1)/Limit,Height);
                bool on=Count==i+1,hot=hover==i+1;
                r.Inflate(-gap,-gap);
                InputLook.Frame(e.Graphics,r,on?AppTheme.Primary:hot?AppTheme.Band:AppTheme.Surface,
                    on?AppTheme.Primary:hot?AppTheme.Accent:AppTheme.Border,gap*2);
                TextRenderer.DrawText(e.Graphics,(i+1).ToString(),Font,r,on?AppTheme.OnPrimary:AppTheme.Foreground,
                    InputLook.TextFlags|TextFormatFlags.HorizontalCenter);
            }
            if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(e.Graphics,ClientRectangle,AppTheme.Accent,BackColor);
        }
    }
}
