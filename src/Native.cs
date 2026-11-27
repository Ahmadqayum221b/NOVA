using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Nova {
    internal static class Native {
        [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] public struct AppBarData { public int Size; public IntPtr Hwnd; public uint Callback, Edge; public Rect Rect; public IntPtr Param; }
        [DllImport("shell32.dll")] public static extern UIntPtr SHAppBarMessage(uint message, ref AppBarData data);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint RegisterWindowMessage(string name);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] public static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out Rect rect);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder text, int size);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder text, int size);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc callback, IntPtr param);
        public delegate bool EnumProc(IntPtr h, IntPtr param);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] public static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
        [DllImport("user32.dll", CharSet=CharSet.Unicode, EntryPoint="SystemParametersInfoW")] public static extern bool WallpaperGet(uint action, uint count, StringBuilder value, uint flags);
        [DllImport("user32.dll", CharSet=CharSet.Unicode, EntryPoint="SystemParametersInfoW")] public static extern bool WallpaperSet(uint action, uint count, string value, uint flags);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
        [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)] struct FileInfo { public IntPtr Icon; public int Index; public uint Attributes; [MarshalAs(UnmanagedType.ByValTStr, SizeConst=260)] public string DisplayName; [MarshalAs(UnmanagedType.ByValTStr, SizeConst=80)] public string TypeName; }
        [DllImport("shell32.dll", CharSet=CharSet.Unicode)] static extern IntPtr SHGetFileInfo(string path, uint attributes, ref FileInfo info, uint size, uint flags);
        public static ImageSource Icon(string path) {
            FileInfo info = new FileInfo();
            if (SHGetFileInfo(path, 0, ref info, (uint)Marshal.SizeOf(info), 0x100) == IntPtr.Zero || info.Icon == IntPtr.Zero) return null;
            try { var image = Imaging.CreateBitmapSourceFromHIcon(info.Icon, Int32Rect.Empty, BitmapSizeOptions.FromWidthAndHeight(48,48)); image.Freeze(); return image; }
            finally { DestroyIcon(info.Icon); }
        }
        public static string Wallpaper() { var value = new StringBuilder(32768); WallpaperGet(0x73, (uint)value.Capacity, value, 0); return value.ToString(); }
        public static List<IntPtr> Taskbars() {
            var handles = new List<IntPtr>();
            EnumWindows(delegate(IntPtr h, IntPtr p) { var text = new StringBuilder(256); GetClassName(h,text,256); if (text.ToString()=="Shell_TrayWnd" || text.ToString()=="Shell_SecondaryTrayWnd") handles.Add(h); return true; }, IntPtr.Zero);
            return handles;
        }
        public static void Keys(params byte[] keys) { foreach (byte k in keys) keybd_event(k,0,0,UIntPtr.Zero); for(int i=keys.Length-1;i>=0;i--) keybd_event(keys[i],0,2,UIntPtr.Zero); }
        public static string Title(IntPtr h) { var text = new StringBuilder(512); GetWindowText(h,text,512); return text.ToString(); }
        public static bool FullScreen() {
            IntPtr h=GetForegroundWindow(); uint pid; GetWindowThreadProcessId(h,out pid);
            if (pid==(uint)Process.GetCurrentProcess().Id) return false;
            var cls=new StringBuilder(256); GetClassName(h,cls,256); if(cls.ToString()=="Progman" || cls.ToString()=="WorkerW") return false;
            Rect r; if(!GetWindowRect(h,out r)) return false;
            var s=System.Windows.Forms.Screen.PrimaryScreen.Bounds;
            return r.Left<=s.Left && r.Top<=s.Top && r.Right>=s.Right && r.Bottom>=s.Bottom;
        }
    }

    internal sealed class AppBar : IDisposable {
        readonly Window window; readonly uint edge; readonly double height; Native.AppBarData data; HwndSource source; bool positioning, disposed;
        public AppBar(Window window, uint edge, double height) { this.window=window; this.edge=edge; this.height=height; window.SourceInitialized+=Initialize; }
        void Initialize(object sender, EventArgs e) {
            data=new Native.AppBarData(); data.Size=Marshal.SizeOf(data); data.Hwnd=new WindowInteropHelper(window).Handle;
            data.Callback=Native.RegisterWindowMessage("Nova.Desktop.AppBar"); data.Edge=edge;
            source=HwndSource.FromHwnd(data.Hwnd); source.AddHook(Hook);
            Native.SHAppBarMessage(0,ref data); Position();
        }
        public void Position() {
            if(positioning || disposed || data.Hwnd==IntPtr.Zero) return; positioning=true;
            try {
                var bounds=System.Windows.Forms.Screen.PrimaryScreen.Bounds;
                var dpi=source.CompositionTarget.TransformToDevice;
                int h=(int)Math.Round(height*dpi.M22);
                data.Rect=new Native.Rect { Left=bounds.Left, Top=bounds.Top, Right=bounds.Right, Bottom=bounds.Bottom };
                Native.SHAppBarMessage(2,ref data);
                if(edge==1) data.Rect.Bottom=data.Rect.Top+h; else data.Rect.Top=data.Rect.Bottom-h;
                Native.SHAppBarMessage(3,ref data);
                window.Left=data.Rect.Left/dpi.M11; window.Top=data.Rect.Top/dpi.M22;
                window.Width=(data.Rect.Right-data.Rect.Left)/dpi.M11; window.Height=height;
            } finally { positioning=false; }
        }
        IntPtr Hook(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled) {
            if(msg==data.Callback && w.ToInt32()==1 && !positioning) window.Dispatcher.BeginInvoke(new Action(Position));
            if(msg==0x7E) window.Dispatcher.BeginInvoke(new Action(Position));
            return IntPtr.Zero;
        }
        public void Dispose() { if(disposed)return; disposed=true; if(data.Hwnd!=IntPtr.Zero) Native.SHAppBarMessage(1,ref data); if(source!=null)source.RemoveHook(Hook); }
    }
}
