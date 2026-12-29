using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;

namespace AppLayout
{
    // 分割線は隣り合う長方形の辺。交差点で終わる線は行・列ごとに独立して動く。
    internal sealed class SplitLayout
    {
        internal const int Scale=12000, Min=300, MaxCount=18;
        internal int Columns, Rows;
        internal readonly List<Rectangle> Cells=new List<Rectangle>();
        // 結合しても下地の区切りは保持する。端を調整したときは接している小枠だけを伸縮する。
        readonly List<Rectangle> tiles=new List<Rectangle>();
        internal SplitLayout(int columns,int rows){Reset(columns,rows);}
        internal void Reset(int columns,int rows)
        {
            if(columns<1 || rows<1 || columns>MaxCount || rows>MaxCount)throw new ArgumentOutOfRangeException();
            Columns=columns;Rows=rows;Cells.Clear();tiles.Clear();
            for(int y=0;y<rows;y++)for(int x=0;x<columns;x++)
                Cells.Add(Rectangle.FromLTRB(x*Scale/columns,y*Scale/rows,(x+1)*Scale/columns,(y+1)*Scale/rows));
            tiles.AddRange(Cells);
        }
        internal int[] Snapshot()
        {
            var data=new List<int>{Columns,Rows};
            foreach(var c in Cells)data.AddRange(new[]{c.Left,c.Top,c.Right,c.Bottom});
            if(tiles.Count>Cells.Count)
            {
                data.Add(-1);
                foreach(var c in tiles)data.AddRange(new[]{c.Left,c.Top,c.Right,c.Bottom});
            }
            return data.ToArray();
        }
        internal bool Load(int[] data)
        {
            if(data==null || data.Length<6 ||
               data[0]<1 || data[0]>MaxCount || data[1]<1 || data[1]>MaxCount ||
               data.Length>3+8*data[0]*data[1])return false;
            int cut=Array.IndexOf(data,-1,2);
            var cells=ReadCells(data,2,cut<0?data.Length:cut);
            if(cells==null)return false;
            var parts=cut<0?LegacyTiles(cells,data[0],data[1]):ReadCells(data,cut+1,data.Length);
            if(parts==null || (cut>=0 && parts.Any(t=>!cells.Exists(c=>c.Contains(t)))))return false;
            Columns=data[0];Rows=data[1];Cells.Clear();Cells.AddRange(cells);
            tiles.Clear();tiles.AddRange(parts);return true;
        }
        static List<Rectangle> ReadCells(int[] data,int start,int end)
        {
            if((end-start)%4!=0 || end-start>4*data[0]*data[1])return null;
            var cells=new List<Rectangle>();
            long area=0;
            for(int i=start;i<end;i+=4)
            {
                int l=data[i], t=data[i+1], r=data[i+2], b=data[i+3];
                if(l<0 || t<0 || r>Scale || b>Scale || r<=l || b<=t || r-l<Min || b-t<Min)return null;
                var rect=Rectangle.FromLTRB(l,t,r,b);
                if(cells.Exists(c=>c.IntersectsWith(rect)))return null;
                area+=rect.Width*rect.Height;
                cells.Add(rect);
            }
            return area==Scale*Scale?cells:null;
        }
        static List<Rectangle> LegacyTiles(List<Rectangle> cells,int cols,int rows)
        {
            // 旧版は結合前の線がない。元の行・列の境界を広い枠から順に補う。
            var parts=new List<Rectangle>(cells);
            while(parts.Count<cols*rows)
            {
                int index=-1,pos=0,score=0;bool vertical=false;
                for(int i=0;i<parts.Count;i++)for(int axis=0;axis<2;axis++)
                {
                    var c=parts[i];int lo=axis==0?c.Left:c.Top,hi=axis==0?c.Right:c.Bottom,n=axis==0?cols:rows;
                    int mid=((lo+hi)*n+Scale)/(2*Scale),line=mid*Scale/n;
                    if(line-lo<Min || hi-line<Min || (hi-lo)*n<=score)continue;
                    index=i;pos=line;vertical=axis==0;score=(hi-lo)*n;
                }
                if(index<0)break;
                var r=parts[index];
                parts[index]=Rectangle.FromLTRB(r.Left,r.Top,vertical?pos:r.Right,vertical?r.Bottom:pos);
                parts.Add(Rectangle.FromLTRB(vertical?pos:r.Left,vertical?r.Top:pos,r.Right,r.Bottom));
            }
            return parts;
        }
        internal List<Rectangle> Parts(int index)
        {
            return Parts(Cells[index]);
        }
        internal List<Rectangle> Parts(Rectangle cell)
        {
            return tiles.FindAll(t=>cell.Contains(t));
        }
        internal void Separate(int index)
        {
            var parts=Parts(index);
            if(parts.Count<2)return;
            Cells.RemoveAt(index);Cells.AddRange(parts);
            Cells.Sort((a,b)=>a.Top==b.Top?a.Left.CompareTo(b.Left):a.Top.CompareTo(b.Top));
        }
        static int Map(int value,int length){return (int)(((long)value*length+Scale/2)/Scale);}
        internal static Rectangle Project(Rectangle area,Rectangle rect)
        {
            return Rectangle.FromLTRB(area.Left+Map(rect.Left,area.Width),area.Top+Map(rect.Top,area.Height),
                area.Left+Map(rect.Right,area.Width),area.Top+Map(rect.Bottom,area.Height));
        }
        internal Rectangle Span(int from,int to)
        {
            return Span(Cells,Cells[from],Cells[to]);
        }
        internal static Rectangle Span(List<Rectangle> cells,Rectangle from,Rectangle to)
        {
            var result=Rectangle.Union(from,to);
            // 既存の枠を途中で切らず、選択範囲が矩形になるまで広げる。
            Rectangle last;
            do
            {
                last=result;
                foreach(var cell in cells)if(cell.IntersectsWith(result))result=Rectangle.Union(result,cell);
            }while(last!=result);
            return result;
        }
        internal int Merge(Rectangle rect)
        {
            int same=Cells.IndexOf(rect);
            if(same>=0)return same;
            int index=Cells.FindIndex(r=>rect.Contains(r));
            Cells.RemoveAll(r=>rect.Contains(r));
            Cells.Insert(index,rect);
            return index;
        }
        internal sealed class Edge
        {
            internal bool Vertical;
            internal int Position,Start,End,Lower,Upper;
            internal readonly List<int> Before=new List<int>(),After=new List<int>();
            internal void Move(SplitLayout model,int value)
            {
                value=Math.Max(Lower,Math.Min(Upper,value));
                for(int i=0;i<model.tiles.Count;i++)
                {
                    var t=model.tiles[i];
                    if((Vertical?t.Bottom:t.Right)<=Start || (Vertical?t.Top:t.Left)>=End)continue;
                    if((Vertical?t.Right:t.Bottom)==Position)
                        model.tiles[i]=Rectangle.FromLTRB(t.Left,t.Top,Vertical?value:t.Right,Vertical?t.Bottom:value);
                    else if((Vertical?t.Left:t.Top)==Position)
                        model.tiles[i]=Rectangle.FromLTRB(Vertical?value:t.Left,Vertical?t.Top:value,t.Right,t.Bottom);
                }
                foreach(int i in Before)
                {
                    var r=model.Cells[i];
                    model.Cells[i]=Rectangle.FromLTRB(r.Left,r.Top,Vertical?value:r.Right,Vertical?r.Bottom:value);
                }
                foreach(int i in After)
                {
                    var r=model.Cells[i];
                    model.Cells[i]=Rectangle.FromLTRB(Vertical?value:r.Left,Vertical?r.Top:value,r.Right,r.Bottom);
                }
                Position=value;
            }
        }
        internal Edge Boundary(int index,bool vertical,bool trailing)
        {
            var r=Cells[index];
            int pos=vertical?(trailing?r.Right:r.Left):(trailing?r.Bottom:r.Top);
            if(pos==0 || pos==Scale)return null;
            var edge=new Edge{Vertical=vertical,Position=pos,Start=vertical?r.Top:r.Left,End=vertical?r.Bottom:r.Right,
                Lower=Min,Upper=Scale-Min};
            // T字のつなぎ目では、面積に隙間や重なりができない最小区間だけを連動させる。
            bool changed;
            do
            {
                changed=false;
                for(int i=0;i<Cells.Count;i++)
                {
                    var c=Cells[i];
                    int a=vertical?c.Top:c.Left,b=vertical?c.Bottom:c.Right;
                    if(b<=edge.Start || a>=edge.End)continue;
                    int lo=vertical?c.Left:c.Top,hi=vertical?c.Right:c.Bottom;
                    if(hi==pos && !edge.Before.Contains(i))
                    {edge.Before.Add(i);edge.Lower=Math.Max(edge.Lower,lo+Min);}
                    else if(lo==pos && !edge.After.Contains(i))
                    {edge.After.Add(i);edge.Upper=Math.Min(edge.Upper,hi-Min);}
                    else continue;
                    if(a<edge.Start || b>edge.End)changed=true;
                    edge.Start=Math.Min(a,edge.Start);edge.End=Math.Max(b,edge.End);
                }
            }while(changed);
            foreach(var t in tiles)
            {
                if((vertical?t.Bottom:t.Right)<=edge.Start || (vertical?t.Top:t.Left)>=edge.End)continue;
                int lo=vertical?t.Left:t.Top,hi=vertical?t.Right:t.Bottom;
                if(hi==pos)edge.Lower=Math.Max(edge.Lower,lo+Min);
                if(lo==pos)edge.Upper=Math.Min(edge.Upper,hi-Min);
            }
            return edge;
        }
        public static Rectangle WorkArea(MonitorDesc monitor)
        {
            var w = monitor.Work;
            return Rectangle.FromLTRB(w.Left, w.Top, w.Right, w.Bottom);
        }
    }

    public partial class AppController
    {
        [DllImport("dwmapi.dll", EntryPoint="DwmGetWindowAttribute")]
        static extern int ReadFrame(IntPtr hwnd, int attribute, out Native.RECT frame, int size);

        // GetWindowRect にはリサイズ用の透明な枠が含まれる。見えている枠をセルに揃える。
        static Rectangle OuterBounds(WinInfo w, Rectangle cell)
        {
            Native.RECT visible;
            if (w.Minimized || ReadFrame(w.Handle, 9, out visible, Marshal.SizeOf(typeof(Native.RECT))) != 0)
                return cell;
            int l = visible.Left-w.Bounds.Left, t = visible.Top-w.Bounds.Top;
            int r = w.Bounds.Right-visible.Right, b = w.Bounds.Bottom-visible.Bottom;
            if (l < 0 || t < 0 || r < 0 || b < 0 || l > 64 || t > 64 || r > 64 || b > 64) return cell;
            return Rectangle.FromLTRB(cell.Left-l, cell.Top-t, cell.Right+r, cell.Bottom+b);
        }

        internal List<WindowRow> SplitTargets()
        {
            var targets = new List<WindowRow>();
            lock (store.Sync)
            {
                RequireDisplay(store.ActiveDisplay);
                var wins = WindowScanner.ReadAll();
                Dictionary<IntPtr,int> counts;
                var matches = WindowScanner.MatchLayouts(store.Apps, wins, out counts);
                foreach (var w in wins)
                {
                    if (!WindowScanner.IsPickable(w)) continue;
                    AppEntry entry = null;
                    if (counts.ContainsKey(w.Handle))
                    {
                        entry = store.Apps.Find(a => a.Matches(w));
                        if (counts[w.Handle] != 1 || entry == null || matches[entry].Count != 1) entry = null;
                    }
                    targets.Add(new WindowRow { Window=w, Entry=entry, Saved=counts.ContainsKey(w.Handle),
                        Name=w.Title, Display=store.ActiveDisplay });
                }
            }
            return targets;
        }

        static bool SameWorkspace(MonitorDesc target)
        {
            var info = new Native.MONITORINFOEX { cbSize=Marshal.SizeOf(typeof(Native.MONITORINFOEX)) };
            return Native.GetMonitorInfo(target.Handle, ref info) && info.szDevice == target.Device &&
                info.rcWork.Left == target.Work.Left && info.rcWork.Right == target.Work.Right &&
                info.rcWork.Top == target.Work.Top && info.rcWork.Bottom == target.Work.Bottom;
        }

        internal SplitLayout GetSplitLayout()
        {
            var layout=new SplitLayout(4,2);
            lock(store.Sync)
            {
                // 旧形式だけが全モニターで共通。新形式は選択中のモニターの分を ReadBoard で読む。
                if(store.Config.SplitBoards==null || store.Config.SplitBoards.Count==0)layout.Load(store.Config.SplitGrid);
            }
            return layout;
        }
        static string BoardKey(DisplayLayout display,MonitorDesc monitor)
        {
            var r=monitor.Bounds;
            return (display==null?"":display.Key)+"|"+r.Left+","+r.Top+","+r.Right+","+r.Bottom;
        }
        // 名前やプロセスだけで対応付けない。通常の編集で座標が変わったら新しい座標を優先する。
        static string SlotId(AppEntry e)
        {
            return e.Id+"|"+e.X+","+e.Y+","+e.Width+","+e.Height+","+e.Maximized;
        }
        static bool OnMonitor(AppEntry e,MonitorDesc m)
        {
            long x=(long)e.X+e.Width/2,y=(long)e.Y+e.Height/2;
            return e.Width>0 && e.Height>0 && x>=m.Bounds.Left && x<m.Bounds.Right && y>=m.Bounds.Top && y<m.Bounds.Bottom;
        }
        internal int SplitMonitor(List<MonitorDesc> monitors,int current,WindowRow selected)
        {
            lock(store.Sync)
            {
                if(selected!=null)
                {
                    int registered=selected.Entry==null?-1:monitors.FindIndex(m=>OnMonitor(selected.Entry,m));
                    return registered<0?current:registered;
                }
                if(store.Apps.Any(e=>OnMonitor(e,monitors[current])))return current;
                int occupied=monitors.FindIndex(m=>store.Apps.Any(e=>OnMonitor(e,m)));
                return occupied<0?current:occupied;
            }
        }
        internal Dictionary<int,WindowRow> ReadBoard(MonitorDesc monitor,SplitLayout layout,List<WindowRow> windows)
        {
            lock(store.Sync)
            {
                var result=new Dictionary<int,WindowRow>();
                if(store.Apps.Count==0)return result;
                var geometry=SplitLayout.WorkArea(monitor);
                string key=BoardKey(store.ActiveDisplay,monitor);
                var boards=store.Config.SplitBoards;
                var saved=boards==null?null:boards.Find(b=>b!=null && b.Key==key);
                var entries=store.Apps.Where(e=>OnMonitor(e,monitor)).ToList();
                if(saved!=null && (saved.Slots==null || !layout.Load(saved.Grid) || saved.Slots.Length!=layout.Cells.Count))saved=null;
                var byRect=new Dictionary<Rectangle,WindowRow>();
                var vacant=new List<Rectangle>();
                if(saved!=null)
                {
                    for(int i=0;i<saved.Slots.Length;i++)
                    {
                        string id=saved.Slots[i];if(string.IsNullOrEmpty(id))continue;
                        var entry=entries.Find(e=>SlotId(e)==id);
                        if(entry==null){vacant.Add(layout.Cells[i]);continue;}
                        byRect[layout.Cells[i]]=BoardRow(windows,entry);
                        entries.Remove(entry);
                    }
                    foreach(var r in vacant)layout.Separate(layout.Cells.IndexOf(r));
                    if(saved.Detached!=null)entries.RemoveAll(e=>saved.Detached.Contains(SlotId(e)));
                }
                else if(entries.Count>layout.Cells.Count && layout.Cells.Count==layout.Columns*layout.Rows)
                {
                    int columns=Math.Max(layout.Columns,Math.Min(SplitLayout.MaxCount,(entries.Count+SplitLayout.MaxCount-1)/SplitLayout.MaxCount));
                    layout.Reset(columns,Math.Min(SplitLayout.MaxCount,(entries.Count+columns-1)/columns));
                }
                // 通常登録のウィンドウも、複数のマスにちょうど合えば元の大きさで示す。
                // 他の登録の場所を奪う結合や、最大化による全面結合は避ける。
                foreach(var entry in entries.Where(e=>!e.Maximized).OrderBy(e=>(long)e.Width*e.Height).ToArray())
                {
                    int first=layout.Cells.FindIndex(r=>{
                        var z=SplitLayout.Project(geometry,r);
                        return Math.Abs((long)entry.X-z.Left)<=24 && Math.Abs((long)entry.Y-z.Top)<=24;
                    });
                    int last=layout.Cells.FindIndex(r=>{
                        var z=SplitLayout.Project(geometry,r);
                        return Math.Abs((long)entry.X+entry.Width-z.Right)<=24 && Math.Abs((long)entry.Y+entry.Height-z.Bottom)<=24;
                    });
                    if(first<0 || last<0)continue;
                    var rect=layout.Span(first,last);
                    if(rect.Location!=layout.Cells[first].Location || rect.Right!=layout.Cells[last].Right ||
                       rect.Bottom!=layout.Cells[last].Bottom || byRect.Keys.Any(c=>c.IntersectsWith(rect)))continue;
                    int used=layout.Cells.Count(c=>rect.Contains(c));
                    if(used>1 && layout.Cells.Count-used+1<entries.Count+byRect.Count)continue;
                    layout.Merge(rect);byRect[rect]=BoardRow(windows,entry);entries.Remove(entry);
                }
                foreach(var pair in byRect)result[layout.Cells.IndexOf(pair.Key)]=pair.Value;
                // 旧版と通常登録は実座標から復元する。見えないリサイズ枠を考慮して
                // ぴったり収まるものから優先し、重なるウィンドウ同士を上書きしない。
                var zones=layout.Cells.Select(r=>SplitLayout.Project(geometry,r)).ToArray();
                foreach(var entry in entries)
                {
                    if(result.Count==zones.Length)break;
                    int best=-1;long distance=long.MaxValue;
                    for(int i=0;i<zones.Length;i++)
                    {
                        if(result.ContainsKey(i))continue;
                        var z=zones[i];
                        long d=Math.Abs(2L*entry.X+entry.Width-z.Left-z.Right)+Math.Abs(2L*entry.Y+entry.Height-z.Top-z.Bottom);
                        if(d<distance){distance=d;best=i;}
                    }
                    if(best<0)continue;
                    result[best]=BoardRow(windows,entry);
                }
                return result;
            }
        }
        WindowRow BoardRow(List<WindowRow> windows,AppEntry entry)
        {
            return windows.Find(w=>w.Entry==entry) ??
                new WindowRow{Entry=entry,Saved=true,Name=entry.Name,Display=store.ActiveDisplay};
        }
        sealed class Plan
        {
            public int Index;
            public WindowRow Row;
            public Rectangle Zone;
            public AppEntry Entry;
            public SplitOrigin Original;
            public WinInfo Moved;
        }

        // スナップ前の通常位置と、実際に見えているウィンドウの位置は一致しない。
        struct SplitOrigin
        {
            Native.WINDOWPLACEMENT placement;
            Native.RECT bounds;
            public bool Capture(WinInfo w)
            {
                bounds=w.Bounds;
                placement.length=Marshal.SizeOf(typeof(Native.WINDOWPLACEMENT));
                return Native.GetWindowPlacement(w.Handle,ref placement);
            }
            public void Restore(IntPtr window,bool rollback=false)
            {
                // プレビューと同じく表示状態には触れず、実寸だけ戻す。最大化の再要求はフォーカスを奪う。
                var monitor=Native.MonitorFromRect(ref bounds,0);
                Native.RECT current;
                bool crossed=Native.GetWindowRect(window,out current) && Native.MonitorFromRect(ref current,0)!=monitor;
                // 確定で最大化解除を非同期要求済みなら、遅れて反映される解除より後に最大化を戻す。
                bool resetMax=rollback && placement.showCmd==3;
                if(!resetMax && placement.showCmd!=2 && !Native.IsIconic(window) &&
                    Native.IsZoomed(window)==(placement.showCmd==3) &&
                    monitor!=IntPtr.Zero && WindowScanner.MoveWindow(window,bounds))
                {
                    // WM_DPICHANGED で対象が推奨サイズに変更した場合も、同じ画面上でもう一度合わせる。
                    if(crossed && (!Native.GetWindowRect(window,out current) || !bounds.Equals(current)))
                        WindowScanner.MoveWindow(window,bounds);
                    return;
                }
                var restore=placement;
                if(restore.showCmd==1)restore.showCmd=4; // SW_SHOWNOACTIVATE
                else if(restore.showCmd==2)restore.showCmd=7; // SW_SHOWMINNOACTIVE
                restore.flags|=4;
                if(!Native.SetWindowPlacement(window,ref restore) || !resetMax || monitor==IntPtr.Zero)return;
                WindowScanner.MoveWindow(window,bounds);
                // エラー画面より後に復元先へ入力が移らないよう、状態の反映を短時間だけ待つ。
                var wait=System.Diagnostics.Stopwatch.StartNew();
                while(wait.ElapsedMilliseconds<200 && Native.IsWindow(window))
                {
                    if(Native.IsZoomed(window) && Native.GetWindowRect(window,out current) && current.Equals(bounds))break;
                    System.Threading.Thread.Sleep(10);
                }
            }
        }

        internal void PlaceSplit(Dictionary<int,WindowRow> assigned,MonitorDesc monitor,SplitLayout grid,bool save,
            Dictionary<int,WindowRow> board=null,DisplayLayout display=null)
        {
            if(assigned.Count==0 && (!save || board==null))return;
            if(board==null){board=assigned;display=assigned.First().Value.Display;}
            var plans=new List<Plan>();
            // Keeper と同じ順序で排他。全対象を事前に照合し、移動後に一度だけ保存する。
            lock(keeper.PlacementSync)
            {
                List<AppEntry> previous;
                lock(store.Sync)
                {
                    RequireDisplay(display);
                    previous=store.Apps;
                    if(stopped || !SameWorkspace(monitor) || board.Values.Any(w=>w.Display!=display ||
                        (w.Entry!=null && !previous.Contains(w.Entry))))
                        throw new InvalidOperationException(L.T("配置を変更できませんでした"));
                    foreach(var pair in assigned)
                    {
                        var row=pair.Value;
                        RequireDisplay(row.Display);
                        var w=WindowScanner.ReadCurrent(row.Window,true);
                        if(stopped || w==null || !WindowScanner.IsPickable(w) || !SameWorkspace(monitor) ||
                           plans.Exists(p=>p.Row.Window.Handle==w.Handle))
                            throw new InvalidOperationException(L.T("配置を変更できませんでした"));
                        var registered=previous.FindAll(a=>a.Matches(w));
                        if(registered.Count!=(row.Saved?1:0) || (row.Saved && (!save || registered[0]!=row.Entry)))
                            throw new InvalidOperationException(L.T("該当が複数"));
                        var entry=row.Saved?row.Entry.Clone():(save?NewEntry(w):null);
                        if(save && (!entry.Matches(w) || WindowScanner.HasOtherMatch(w,entry)))
                            throw new InvalidOperationException(L.T("該当が複数"));
                        var plan=new Plan{Index=pair.Key,Row=row,Entry=entry,Zone=SplitLayout.Project(SplitLayout.WorkArea(monitor),grid.Cells[pair.Key])};
                        if(plan.Zone.Width<=0 || plan.Zone.Height<=0 || !plan.Original.Capture(w))
                            throw new InvalidOperationException(L.T("配置を変更できませんでした"));
                        plans.Add(plan);
                    }
                }
                // 最大化解除を要求する前に相手の応答を確認する。応答がない間は表示状態を変更しない。
                foreach(var p in plans)
                {
                    UIntPtr ignored;
                    var h=p.Row.Window.Handle;
                    if(Native.IsZoomed(h) && Native.SendMessageTimeout(h,0,IntPtr.Zero,IntPtr.Zero,3,600,out ignored)==IntPtr.Zero)
                        throw new InvalidOperationException(L.T("配置を変更できませんでした"));
                }
                int attempted=0;
                try
                {
                    foreach(var p in plans)
                    {
                        attempted++;
                        p.Moved=MoveSplit(p.Row,monitor,p.Zone,previous,p.Entry);
                    }
                    if(save)
                    {
                        lock(store.Sync)
                        {
                            RequireDisplay(display);
                            if(store.Apps!=previous || !SameWorkspace(monitor))throw new InvalidOperationException(L.T("配置を変更できませんでした"));
                            var next=new List<AppEntry>(previous);
                            foreach(var p in plans)
                            {
                                var window=WindowScanner.ReadCurrent(p.Moved);
                                if(window==null || !p.Entry.Matches(window) || WindowScanner.HasOtherMatch(window,p.Entry))
                                    throw new InvalidOperationException(L.T("配置を変更できませんでした"));
                                p.Entry.SetPosition(p.Moved);
                                if(p.Row.Saved) next[next.IndexOf(p.Row.Entry)]=p.Entry;
                                else next.Add(p.Entry);
                            }
                            var oldGrid=store.Config.SplitGrid;
                            var oldBoards=store.Config.SplitBoards;
                            var current=new SplitBoard{Key=BoardKey(display,monitor),Grid=grid.Snapshot(),Slots=new string[grid.Cells.Count]};
                            foreach(var pair in board)
                                if(pair.Value.Entry!=null)current.Slots[pair.Key]=SlotId(pair.Value.Entry);
                            foreach(var plan in plans)current.Slots[plan.Index]=SlotId(plan.Entry);
                            current.Detached=next.Where(e=>OnMonitor(e,monitor) && !current.Slots.Contains(SlotId(e))).Select(SlotId).ToArray();
                            var boards=oldBoards==null?new List<SplitBoard>():oldBoards.Where(b=>b!=null && b.Key!=current.Key).ToList();
                            boards.Add(current);
                            store.Config.SplitBoards=boards;store.Config.SplitGrid=current.Grid;store.Apps=next;
                            try {store.Save();}
                            catch {store.Apps=previous;store.Config.SplitGrid=oldGrid;store.Config.SplitBoards=oldBoards;throw;}
                        }
                        keeper.Kick();
                    }
                }
                catch
                {
                    for(int i=attempted-1;i>=0;i--)
                    {
                        var p=plans[i];
                        if(WindowScanner.ReadCurrent(p.Row.Window,true)==null)continue;
                        p.Original.Restore(p.Row.Window.Handle,true);
                    }
                    throw;
                }
            }
            LastMessage=L.F("{0}件の配置を実行しました",plans.Count);
            Changed();
        }
        WinInfo MoveSplit(WindowRow row,MonitorDesc monitor,Rectangle zone,List<AppEntry> previous,AppEntry entry)
        {
            bool save=entry!=null;
            Func<bool> valid = delegate {
                lock (store.Sync) return !stopped && keeper.DisplayReady && store.ActiveDisplay==row.Display &&
                    store.Apps==previous && SameWorkspace(monitor);
            };
            Func<bool> verify = delegate {
                var w = WindowScanner.ReadCurrent(row.Window,true);
                return w!=null && WindowScanner.IsPickable(w) &&
                    (!save || (entry.Matches(w) && !WindowScanner.HasOtherMatch(w,entry)));
            };
            var window = WindowScanner.ReadCurrent(row.Window,true);
            if (window == null) throw new InvalidOperationException(L.T("配置を変更できませんでした"));
            // 最大化解除で通常位置が復元され、その次の移動で初めて通常枠の寸法が
            // 確定することがある。補正値が変わったときだけ、もう一度だけ合わせる。
            for (int pass=0; pass<3; pass++)
            {
                // 最大化解除や DPI の異なる画面への移動で透明枠が変わる場合は再計算する。
                bool restoring=window.Maximized || window.Minimized;
                var rect = OuterBounds(window,zone);
                int result = WindowScanner.Apply(window.Handle,window.Pid,rect.X,rect.Y,rect.Width,rect.Height,
                    false,valid,verify,true,0,600);
                window = WindowScanner.ReadCurrent(window);
                // 最大化解除時に OS が以前の通常位置を優先することがある。
                // 通常状態へ移ったことを確認してから、改めて移動する。
                if(pass==0 && restoring && result!=WindowScanner.PlacementDeferred &&
                    window!=null && !window.Maximized && valid()) continue;
                if (result < 0 || window == null || window.Maximized)
                    throw new InvalidOperationException(L.T("枠に収まりません。広い範囲を選ぶか、ウィンドウの状態を確認してください。"));
                if (rect == OuterBounds(window,zone)) break;
            }
            if (!valid() || !verify()) throw new InvalidOperationException(L.T("配置を変更できませんでした"));
            return window;
        }
    }
}
