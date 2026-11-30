using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

// Shell icon extraction may involve COM and disk I/O. Drain one STA queue, then release the thread.
internal static class IconReader
{
    static readonly Queue<Action> jobs = new Queue<Action>();
    static bool running;

    internal static void Request(Control owner, string[] paths, int orbitSize, Func<bool> cancelled, Action<Dictionary<string,Bitmap>> receive)
    {
        lock(jobs)
        {
            jobs.Enqueue(delegate {
                var images=new Dictionary<string,Bitmap>(StringComparer.OrdinalIgnoreCase);
                foreach(var path in paths)
                {
                    if(cancelled()) break;
                    if(images.ContainsKey(path)) continue;
                    images[path]=Targets.LoadIcon(path,orbitSize>0 ? orbitSize : 30);
                }
                try { owner.BeginInvoke((Action)delegate {receive(images);}); }
                catch(InvalidOperationException) { foreach(var b in images.Values) if(b!=null)b.Dispose(); }
            });
            if(running) return;
            running=true;
            var thread=new Thread(Drain){IsBackground=true,Name="Orbit shell icons",Priority=ThreadPriority.BelowNormal};
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }
    }

    static void Drain()
    {
        while(true){
            Action next;
            lock(jobs){
                if(jobs.Count==0){running=false;return;}
                next=jobs.Dequeue();
            }
            next();
        }
    }
}
