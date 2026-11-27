using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Nova {
    internal sealed class App : Application {
        public static App CurrentApp;
        public Settings Settings; public Catalog Catalog=new Catalog();
        public BarWindow Bar; public DockWindow Dock;
        AppBar topAppBar,bottomAppBar;
        System.Windows.Forms.NotifyIcon tray;
        DispatcherTimer timer;
        Recovery recovery; Process watchdog;
        public bool Ready; public string HotkeyNote="Ctrl + Alt + Space";
        public bool Exiting;
        SearchWindow search; PanelWindow controls,preferences; FilesWindow files;
        public static readonly string Exe=System.Reflection.Assembly.GetExecutingAssembly().Location;
        const string MutexName="Local\\NovaDesktop.Companion.v1";
        static Mutex mutex;

        [STAThread] public static int Main(string[] args) {
            bool uiTest=args.Contains("--ui-test");
            if(uiTest)Store.Root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test-ui");
            if(args.Length>0 && args[0]=="--watch") {
                // This process has no windows and makes no persistent changes of its own.
                int pid; if(args.Length<2 || !Int32.TryParse(args[1],out pid))return 2;
                try { Process.GetProcessById(pid).WaitForExit(); } catch(ArgumentException) {}
                try { return Store.Restore()?0:1; } catch(Exception e){Store.Log(e);return 1;}
            }
            if(args.Contains("--self-test")) return SelfTest.Run();
            if(args.Contains("--status")) {
                Directory.CreateDirectory(Store.Root);
                File.WriteAllLines(Path.Combine(Store.Root,"status.txt"),new[]{"Wallpaper="+Native.Wallpaper(),"VisibleTaskbars="+Native.Taskbars().Count(h=>Native.IsWindowVisible(h)),"WorkingArea="+System.Windows.Forms.Screen.PrimaryScreen.WorkingArea});
                return 0;
            }
            if(args.Contains("--restore")) {
                var h=Native.FindWindow(null,"Nova Menu Bar");
                if(h!=IntPtr.Zero) { PostMessage(h,0x8002,IntPtr.Zero,IntPtr.Zero); return 0; }
                try { Store.Restore(); foreach(var taskbar in Native.Taskbars())Native.ShowWindow(taskbar,5); }
                catch(Exception e){MessageBox.Show(e.Message,"Nova recovery");return 1;} return 0;
            }
            bool created; mutex=new Mutex(true,MutexName+(uiTest?".Tests":""),out created);
            if(!created) { var h=Native.FindWindow(null,"Nova Menu Bar"); if(h!=IntPtr.Zero)PostMessage(h,0x8003,IntPtr.Zero,IntPtr.Zero); mutex.Dispose(); return 0; }
            try {
                CurrentApp=new App(); return CurrentApp.Run();
            } catch(Exception e) { Store.Log(e); Store.Restore(); MessageBox.Show("Nova could not start. Windows has been restored.\n\n"+e.Message,"Nova Desktop");return 1; }
            finally { mutex.ReleaseMutex(); mutex.Dispose(); }
        }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
        protected override void OnStartup(StartupEventArgs e) {
            base.OnStartup(e); ShutdownMode=ShutdownMode.OnExplicitShutdown;
            DispatcherUnhandledException+=delegate(object s,DispatcherUnhandledExceptionEventArgs error){Store.Log(error.Exception);error.Handled=true;UI.Error("Nova encountered an error and will restore Windows.\n\n"+error.Exception.Message);Quit();};
            if(!Store.Restore()) throw new IOException("The previous wallpaper could not be restored. Use Restore Windows after checking Windows personalization settings.");
            Settings=Store.Read<Settings>(Store.SettingsPath); if(Settings.Pins==null)Settings.Pins=new List<Pin>(); UI.Dark=Settings.Dark;
            Resources.Add(typeof(Button),UI.ButtonStyle());
            recovery=new Recovery();
            watchdog=Process.Start(new ProcessStartInfo(Exe,"--watch "+Process.GetCurrentProcess().Id+(e.Args.Contains("--ui-test")?" --ui-test":"")){UseShellExecute=false,CreateNoWindow=true});
            Bar=new BarWindow(this); Dock=new DockWindow(this);
            topAppBar=new AppBar(Bar,1,32); bottomAppBar=new AppBar(Dock,3,88);
            Bar.SourceInitialized+=delegate {
                var source=HwndSource.FromHwnd(new WindowInteropHelper(Bar).Handle);source.AddHook(Hook);
                if(!Native.RegisterHotKey(source.Handle,1,0x4003,0x20))HotkeyNote="Shortcut unavailable; click the magnifier";
                Native.RegisterHotKey(source.Handle,2,0x4003,0x51);
            };
            Bar.Show(); Dock.Show();
            tray=new System.Windows.Forms.NotifyIcon {Icon=System.Drawing.SystemIcons.Application,Text="Nova Desktop • Ctrl+Alt+Space",Visible=true};
            var menu=new System.Windows.Forms.ContextMenuStrip();
            menu.Items.Add("Search",null,delegate{ShowSearch();});menu.Items.Add("Preferences",null,delegate{ShowPreferences();});menu.Items.Add("Quit & restore Windows",null,delegate{Quit();});
            tray.ContextMenuStrip=menu;tray.DoubleClick+=delegate{ShowPreferences();};
            ApplyAppearance();
            timer=new DispatcherTimer {Interval=TimeSpan.FromSeconds(1)};timer.Tick+=Tick;timer.Start();Tick(null,EventArgs.Empty);
            Task.Run(delegate {Catalog.Scan();}).ContinueWith(delegate(Task t){if(t.IsFaulted)Store.Log(t.Exception);if(!Dispatcher.HasShutdownStarted)Dispatcher.BeginInvoke(new Action(delegate{Ready=true;if(search!=null)search.Refresh();}));});
            if(e.Args.Contains("--ui-test")) {
                Settings.HideTaskbar=false;Settings.UseWallpaper=false;
                Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(delegate {UISmoke.Run(this);}));
            } else if(!Settings.WelcomeSeen || e.Args.Contains("--preferences")){Settings.WelcomeSeen=true;Save();Dispatcher.BeginInvoke(new Action(ShowPreferences));}
        }
        IntPtr Hook(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled) {
            if(msg==0x0312) { if(w.ToInt32()==1)ShowSearch();else if(w.ToInt32()==2)Quit();handled=true; }
            if(msg==0x8002){Quit();handled=true;} if(msg==0x8003){ShowPreferences();handled=true;}
            return IntPtr.Zero;
        }
        void Tick(object sender,EventArgs args) {
            Bar.Tick();
            bool fullscreen=Native.FullScreen(); Bar.Opacity=fullscreen?0:1; Dock.Opacity=fullscreen?0:1; Bar.IsHitTestVisible=!fullscreen; Dock.IsHitTestVisible=!fullscreen;
            if(Settings.HideTaskbar) HideTaskbars();
        }
        void HideTaskbars() {
            foreach(var handle in Native.Taskbars()) {
                if(Native.IsWindowVisible(handle)) {
                    if(!recovery.HiddenTaskbars.Contains(handle.ToInt64())){recovery.HiddenTaskbars.Add(handle.ToInt64());Store.Write(Store.RecoveryPath,recovery);}
                    Native.ShowWindow(handle,0);
                }
            }
        }
        public void Save(){Store.Write(Store.SettingsPath,Settings);}
        public void ApplyAppearance() {
            if(Settings.HideTaskbar)HideTaskbars();
            else {foreach(long handle in recovery.HiddenTaskbars)Native.ShowWindow(new IntPtr(handle),5); recovery.HiddenTaskbars.Clear();Store.Write(Store.RecoveryPath,recovery);}
            if(Settings.UseWallpaper) {
                string path=WallpaperArt.Create();
                if(String.IsNullOrEmpty(recovery.AppliedWallpaper)) {recovery.OriginalWallpaper=WallpaperArt.Snapshot(Native.Wallpaper());recovery.AppliedWallpaper=path;Store.Write(Store.RecoveryPath,recovery);}
                if(!Native.WallpaperSet(20,0,path,3)){Settings.UseWallpaper=false;UI.Error("Windows could not apply the wallpaper. Check your personalization settings.");}
            } else if(!String.IsNullOrEmpty(recovery.AppliedWallpaper)) {
                if(String.Equals(Native.Wallpaper(),recovery.AppliedWallpaper,StringComparison.OrdinalIgnoreCase) && !Native.WallpaperSet(20,0,recovery.OriginalWallpaper??"",3)) {UI.Error("Windows could not restore the wallpaper. Your recovery file has been retained.");return;}
                recovery.AppliedWallpaper=null;recovery.OriginalWallpaper=null;Store.Write(Store.RecoveryPath,recovery);
            }
            topAppBar.Position();bottomAppBar.Position();Save();
        }
        public void Launch(string target) {
            try {Process.Start(new ProcessStartInfo(target){UseShellExecute=true});}
            catch(Exception e){UI.Error("Could not open this item.\n\n"+e.Message);}
        }
        public void ShowSearch() {if(search!=null){search.Close();return;}search=new SearchWindow(this);search.Closed+=delegate{search=null;};search.Show();search.Activate();}
        public void ShowFiles(string path) {if(files==null){files=new FilesWindow(this,path);files.Closed+=delegate{files=null;};files.Show();} else {files.Navigate(path);files.WindowState=WindowState.Normal;files.Activate();}}
        public void ShowControls(){if(controls!=null){controls.Close();return;}controls=Panels.Controls(this);controls.Closed+=delegate{controls=null;};controls.Show();controls.Activate();}
        public void ShowPreferences(){if(preferences!=null){preferences.WindowState=WindowState.Normal;preferences.Activate();return;}preferences=Panels.Preferences(this);preferences.Closed+=delegate{preferences=null;};preferences.Show();preferences.Activate();}
        public void PinApp(Pin pin) {if(!Settings.Pins.Any(p=>String.Equals(p.Path,pin.Path,StringComparison.OrdinalIgnoreCase))){Settings.Pins.Add(pin);Save();Dock.Rebuild();}}
        public void RemovePin(Pin pin){Settings.Pins.Remove(pin);Save();Dock.Rebuild();}
        public void Quit(){if(Exiting)return;Exiting=true;Shutdown();}
        protected override void OnExit(ExitEventArgs e) {
            if(timer!=null)timer.Stop();
            if(Bar!=null){var handle=new WindowInteropHelper(Bar).Handle;Native.UnregisterHotKey(handle,1);Native.UnregisterHotKey(handle,2);}
            if(topAppBar!=null)topAppBar.Dispose();if(bottomAppBar!=null)bottomAppBar.Dispose();
            try {Store.Restore();}catch(Exception error){Store.Log(error);}
            if(tray!=null){tray.Visible=false;tray.Dispose();}
            base.OnExit(e);
        }
    }
}
