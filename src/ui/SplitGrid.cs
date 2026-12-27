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
            Checkpoint();Apps.Remove(Selected);UpdateSelection();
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
                result[pair.Value]=SplitLayout.Project(Work,Model.Cells[pair.Key]);
            if(dragging && edge==null && Pending!=null)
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
        internal void SelectRange(int from,int to,WindowRow app)
        {
            var rect=Model.Span(from,to);
            if(from!=to || app!=null)Checkpoint();
            if(from!=to)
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
            else Selected=from;
            if(app!=null)
            {
                foreach(int key in Apps.Where(p=>p.Value==app).Select(p=>p.Key).ToArray())Apps.Remove(key);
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
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int i=Hit(e.Location);
            if(i<0)return;
            if(e.Button==MouseButtons.Right){Selected=i;Unassign();UpdateSelection();return;}
            if(e.Button!=MouseButtons.Left)return;
            Focus();
            var divider=Divider(i,e.Location);
            // 固定中の境界からドラッグしても、隣り合う枠を誤って結合しない。
            if(!movable && divider!=null)return;
            edge=divider;
            if(edge!=null)Checkpoint();
            else start=last=i;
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
                else if(i>=0)last=i;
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
                dragging=false;Capture=false;
                if(edge==null && Hit(e.Location)>=0)SelectRange(start,Hit(e.Location),Pending);
                edge=null;UpdateSelection();
            }
            base.OnMouseUp(e);
        }
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if(!Capture && dragging){dragging=false;edge=null;UpdateSelection();}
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
                InputLook.Frame(g,tile,occupied||active?AppTheme.ActiveRow:over?AppTheme.Band:AppTheme.Surface,
                    active||over?AppTheme.Accent:AppTheme.Border,Math.Min(S(5),inset+2));
                if(tile.Width<S(16) || tile.Height<Font.Height)continue;
                var size=SplitLayout.Project(Work,cell);
                string dim=size.Width+" × "+size.Height;
                bool detail=tile.Height>=Font.Height*3 && tile.Width>=TextRenderer.MeasureText(dim,Font).Width+S(8);
                var line=tile;line.Inflate(-inset,0);
                if(!detail && line.Width<TextRenderer.MeasureText("888",Font).Width)continue;
                if(detail){line.Y+=tile.Height/2-Font.Height-S(2);line.Height=Font.Height;}
                TextRenderer.DrawText(g,occupied && line.Width>=S(62)?(app.Entry!=null?app.Entry.Name:app.Window.ProcessName):(i+1).ToString(),
                    Font,line,occupied?AppTheme.Foreground:active?AppTheme.Accent:AppTheme.Muted,flags);
                if(detail){line.Y+=Font.Height+S(4);TextRenderer.DrawText(g,dim,Font,line,AppTheme.Muted,flags);}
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
