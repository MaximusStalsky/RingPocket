using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// A message-only window queues one pair of signed screen coordinates per Explorer command.
internal sealed class CreationReceiver : NativeWindow, IDisposable
{
    const int CreateGroupMessage=0x8001;
    static readonly IntPtr MessageOnly=new IntPtr(-3);
    readonly Action<Point> create;

    internal CreationReceiver(string profile,Action<Point> create)
    {
        this.create=create;
        CreateHandle(new CreateParams {Parent=MessageOnly,Caption=profile});
    }

    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string caption);
    [DllImport("user32.dll",SetLastError=true)]
    static extern bool PostMessage(IntPtr window,int message,IntPtr x,IntPtr y);

    internal static bool Send(string profile,Point point)
    {
        var clock=Stopwatch.StartNew();
        do {
            IntPtr target=FindWindowEx(MessageOnly,IntPtr.Zero,null,profile);
            if(target!=IntPtr.Zero) return PostMessage(target,CreateGroupMessage,new IntPtr(point.X),new IntPtr(point.Y));
            Thread.Sleep(20);
        } while(clock.ElapsedMilliseconds<4000);
        return false;
    }

    protected override void WndProc(ref Message message)
    {
        if(message.Msg==CreateGroupMessage) {
            create(new Point(unchecked((int)message.WParam.ToInt64()),unchecked((int)message.LParam.ToInt64())));
            return;
        }
        base.WndProc(ref message);
    }
    public void Dispose(){DestroyHandle();}
}
