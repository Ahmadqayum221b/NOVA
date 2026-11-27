using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Nova {
    public class Pin { public string Name {get;set;} public string Path {get;set;} }
    public class Settings {
        public bool HideTaskbar {get;set;}
        public bool UseWallpaper {get;set;}
        public bool Dark {get;set;}
        public bool WelcomeSeen {get;set;}
        public List<Pin> Pins {get;set;}
        public Settings() { Pins=new List<Pin>(); }
    }
    public class Recovery {
        public string OriginalWallpaper {get;set;}
        public string AppliedWallpaper {get;set;}
        public List<long> HiddenTaskbars {get;set;}
        public Recovery() { HiddenTaskbars=new List<long>(); }
    }
    internal static class Store {
        public static string Root = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"data");
        public static string SettingsPath {get{return System.IO.Path.Combine(Root,"settings.xml");}}
        public static string RecoveryPath {get{return System.IO.Path.Combine(Root,"recovery.xml");}}
        public static T Read<T>(string path) where T:new() {
            if(!File.Exists(path)) return new T();
            try { using(var stream=File.OpenRead(path)) return (T)new XmlSerializer(typeof(T)).Deserialize(stream); }
            catch(Exception e) { Log(e); return new T(); }
        }
        public static void Write<T>(string path,T value) {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            string temp=path+".tmp";
            using(var stream=File.Create(temp)) new XmlSerializer(typeof(T)).Serialize(stream,value);
            if(File.Exists(path)) File.Replace(temp,path,null); else File.Move(temp,path);
        }
        public static void Log(Exception e) { try { Directory.CreateDirectory(Root); File.AppendAllText(System.IO.Path.Combine(Root,"nova.log"),DateTime.Now.ToString("s")+" "+e+Environment.NewLine); } catch {} }
        public static bool Restore() {
            if(!File.Exists(RecoveryPath)) return true;
            var recovery=Read<Recovery>(RecoveryPath); bool success=true;
            foreach(long handle in recovery.HiddenTaskbars) Native.ShowWindow(new IntPtr(handle),5);
            // Only undo our wallpaper, preserving any later manual change by the user.
            if(!String.IsNullOrEmpty(recovery.AppliedWallpaper) && String.Equals(Native.Wallpaper(),recovery.AppliedWallpaper,StringComparison.OrdinalIgnoreCase))
                success=Native.WallpaperSet(20,0,recovery.OriginalWallpaper ?? "",3);
            if(success) File.Delete(RecoveryPath);
            return success;
        }
    }
    internal static class WallpaperArt {
        public static string Snapshot(string original) {
            if(String.IsNullOrEmpty(original) || !File.Exists(original))return original;
            string path=System.IO.Path.Combine(Store.Root,"Wallpaper before Nova.png");
            if(String.Equals(original,path,StringComparison.OrdinalIgnoreCase))return original;
            Directory.CreateDirectory(Store.Root);
            // Decode with OnLoad so Windows' mutable TranscodedWallpaper cache is never our only backup.
            BitmapFrame frame;
            using(var stream=File.OpenRead(original))frame=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(frame);
            using(var stream=File.Create(path))encoder.Save(stream);
            return path;
        }
        public static string Create() {
            string path=System.IO.Path.Combine(Store.Root,"Nova Coast.png"); Directory.CreateDirectory(Store.Root);
            if(File.Exists(path))return path;
            const int w=2560,h=1600;
            var visual=new DrawingVisual();
            using(var dc=visual.RenderOpen()) {
                var sky=new LinearGradientBrush(Color.FromRgb(21,45,91),Color.FromRgb(151,180,210),90);
                dc.DrawRectangle(sky,null,new Rect(0,0,w,h));
                var sun=new RadialGradientBrush(Color.FromArgb(170,255,224,201),Color.FromArgb(0,255,216,195));
                dc.DrawEllipse(sun,null,new Point(1970,390),1050,810);
                Draw(dc,"M 0,940 C 330,600 610,810 970,610 C 1350,370 1600,750 1940,630 C 2200,520 2420,610 2560,510 L 2560,1600 L 0,1600 Z", "#436794", "#8CAFC4");
                Draw(dc,"M 0,1180 C 420,970 650,1060 970,850 C 1390,580 1560,1030 1920,860 C 2290,690 2420,920 2560,810 L 2560,1600 L 0,1600 Z", "#254879", "#719CA9");
                Draw(dc,"M 0,1430 C 420,1180 690,1350 1120,1120 C 1570,880 1800,1190 2150,1010 C 2360,910 2460,1030 2560,970 L 2560,1600 L 0,1600 Z", "#122A50", "#396F80");
                Draw(dc,"M 0,1550 C 400,1400 700,1570 1170,1360 C 1680,1120 1960,1490 2560,1220 L 2560,1600 L 0,1600 Z", "#10213D", "#244657");
            }
            var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32); bitmap.Render(visual);
            var encoder=new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap)); using(var stream=File.Create(path)) encoder.Save(stream);
            return path;
        }
        static void Draw(DrawingContext dc,string geometry,string a,string b) { dc.DrawGeometry(new LinearGradientBrush((Color)ColorConverter.ConvertFromString(a),(Color)ColorConverter.ConvertFromString(b),15),null,Geometry.Parse(geometry)); }
    }
    internal sealed class Catalog {
        public List<Pin> Apps = new List<Pin>();
        public void Scan() {
            var apps=new List<Pin>();
            foreach(string root in new[]{Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu)})
                ScanFolder(root,apps);
            Apps=apps.GroupBy(p=>p.Name,StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).OrderBy(p=>p.Name).ToList();
        }
        void ScanFolder(string folder,List<Pin> apps) {
            try {
                foreach(string file in Directory.GetFiles(folder)) if(new[]{".lnk",".appref-ms",".url"}.Contains(System.IO.Path.GetExtension(file).ToLowerInvariant())) apps.Add(new Pin{Name=System.IO.Path.GetFileNameWithoutExtension(file),Path=file});
                foreach(string dir in Directory.GetDirectories(folder)) { if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)==0) ScanFolder(dir,apps); }
            } catch(UnauthorizedAccessException) {} catch(IOException) {}
        }
        public List<Pin> Search(string query) {
            query=(query??"").Trim();
            return Apps.Where(p=>p.Name.IndexOf(query,StringComparison.CurrentCultureIgnoreCase)>=0)
                .OrderBy(p=>p.Name.StartsWith(query,StringComparison.CurrentCultureIgnoreCase)?0:1).ThenBy(p=>p.Name).Take(25).ToList();
        }
    }
}
