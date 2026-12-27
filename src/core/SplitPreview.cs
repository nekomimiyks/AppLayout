using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;

namespace AppLayout
{
    public partial class AppController
    {
        // プレビューは設定に書き込まない。対象から外したときとキャンセル時に元の表示状態へ戻す。
        internal sealed class SplitPreview : IDisposable
        {
            sealed class Original
            {
                public Native.WINDOWPLACEMENT Placement;
                public Rectangle Zone;
            }
            readonly Dictionary<WindowRow,Original> active=new Dictionary<WindowRow,Original>();
            readonly AppController owner;
            bool finished;
            public SplitPreview(AppController controller){owner=controller;}

            void Release(WindowRow row,bool keep)
            {
                var old=active[row];
                var h=row.Window.Handle;
                if(!keep && WindowScanner.ReadCurrent(row.Window,true)!=null)
                {
                    old.Placement.flags|=4;
                    Native.SetWindowPlacement(h,ref old.Placement);
                }
                active.Remove(row);
                owner.keeper.PreviewHandles.Remove(h);
            }

            internal bool Show(Dictionary<WindowRow,Rectangle> zones,MonitorDesc monitor,bool settle)
            {
                if(finished)return false;
                lock(owner.keeper.PlacementSync)
                {
                    foreach(var row in active.Keys.Where(w=>!zones.ContainsKey(w)).ToArray())Release(row,false);
                    if(owner.stopped || !owner.DisplayReady || !SameWorkspace(monitor))return false;
                    bool ok=true;
                    foreach(var pair in zones)
                    {
                        WindowRow row=pair.Key;
                        var zone=pair.Value;
                        if(row.Display!=owner.CurrentDisplay || zone.IsEmpty || !SplitLayout.WorkArea(monitor).Contains(zone))
                        {ok=false;continue;}
                        Original original;
                        bool first=!active.TryGetValue(row,out original);
                        if(!first && !settle && zone==original.Zone)continue;
                        var w=WindowScanner.ReadCurrent(row.Window,true);
                        if(w==null || !WindowScanner.IsPickable(w)){ok=false;continue;}
                        if(first)
                        {
                            original=new Original();
                            original.Placement.length=Marshal.SizeOf(typeof(Native.WINDOWPLACEMENT));
                            if(!Native.GetWindowPlacement(w.Handle,ref original.Placement)){ok=false;continue;}
                            active.Add(row,original);
                            owner.keeper.PreviewHandles.Add(w.Handle);
                        }
                        var rect=OuterBounds(w,zone);
                        if(w.Minimized || w.Maximized)
                        {
                            var dest=new Native.RECT{Left=rect.Left,Top=rect.Top,Right=rect.Right,Bottom=rect.Bottom};
                            ok &= WindowScanner.SetDisplayPlacement(w.Handle,dest,monitor.Handle,ref w.Bounds,false);
                        }
                        else if(first || rect.Left!=w.Bounds.Left || rect.Top!=w.Bounds.Top || rect.Width!=w.Width || rect.Height!=w.Height)
                        {
                            // 操作中は相手の応答待ちをせず、初回だけ通常のウィンドウの手前に出す。
                            uint flags=0x4000u|0x0010u|(first?0u:4u);
                            ok &= Native.SetWindowPos(w.Handle,IntPtr.Zero,rect.X,rect.Y,rect.Width,rect.Height,flags);
                        }
                        original.Zone=zone;
                    }
                    return ok;
                }
            }

            internal void Finish(IEnumerable<WindowRow> confirmed)
            {
                if(finished)return;
                finished=true;
                lock(owner.keeper.PlacementSync)
                {
                    foreach(var row in active.Keys.ToArray())Release(row,confirmed!=null && confirmed.Contains(row));
                }
            }
            public void Dispose(){Finish(null);}
        }
    }
}
