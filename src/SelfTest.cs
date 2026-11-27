using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Media.Imaging;

namespace Nova {
    internal static class SelfTest {
        static readonly List<string> results=new List<string>();
        static void Check(bool condition,string name){results.Add((condition?"PASS ":"FAIL ")+name);if(!condition)throw new Exception(name);}
        public static int Run() {
            Store.Root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test-output");
            Directory.CreateDirectory(Store.Root);
            int exit=0;
            try {
                var settings=new Settings {HideTaskbar=true,Dark=true,Pins=new List<Pin>{new Pin{Name="A & B <test>",Path=@"C:\Program Files\example & test.exe"}}};
                Store.Write(Store.SettingsPath,settings);var loaded=Store.Read<Settings>(Store.SettingsPath);
                Check(loaded.HideTaskbar&&loaded.Dark&&loaded.Pins.Count==1&&loaded.Pins[0].Name==settings.Pins[0].Name&&loaded.Pins[0].Path==settings.Pins[0].Path,"Settings and pinned paths survive XML round trip");
                settings.Dark=false;Store.Write(Store.SettingsPath,settings);Check(!Store.Read<Settings>(Store.SettingsPath).Dark,"Atomic settings replacement");
                var catalog=new Catalog {Apps=new List<Pin>{new Pin{Name="Visual Studio"},new Pin{Name="Studio"},new Pin{Name="Calculator"}}};
                var found=catalog.Search("STUDIO");Check(found.Count==2&&found[0].Name=="Studio","Search is case insensitive and prefix ranked");
                Check(catalog.Search("no matching application").Count==0,"No unrelated application results");
                catalog.Scan();Check(catalog.Apps.All(p=>File.Exists(p.Path)),"Indexed Start menu entries exist ("+catalog.Apps.Count+")");
                string wallpaper=WallpaperArt.Create();BitmapFrame bitmap;using(var stream=File.OpenRead(wallpaper))bitmap=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);Check(bitmap.PixelWidth==2560&&bitmap.PixelHeight==1600,"Original wallpaper renders at 2560 × 1600");
                string snapshot=WallpaperArt.Snapshot(wallpaper);byte[] saved=File.ReadAllBytes(snapshot);File.WriteAllBytes(wallpaper,new byte[]{0});Check(File.ReadAllBytes(snapshot).SequenceEqual(saved),"Wallpaper backup survives source cache overwrite");File.Delete(wallpaper);
                Check(Native.Icon(Environment.GetFolderPath(Environment.SpecialFolder.Windows))!=null,"Windows shell icons can be loaded");
                Store.Write(Store.RecoveryPath,new Recovery {OriginalWallpaper="unused",AppliedWallpaper=Path.Combine(Store.Root,"not-applied.png")});
                string before=Native.Wallpaper();Check(Store.Restore()&&Native.Wallpaper()==before&&!File.Exists(Store.RecoveryPath),"Recovery preserves wallpaper it did not apply");
                File.WriteAllText(Store.SettingsPath,"<broken");Check(Store.Read<Settings>(Store.SettingsPath).Pins!=null,"Invalid settings fall back without crashing");
            }catch(Exception e){results.Add(e.ToString());exit=1;}
            File.WriteAllLines(Path.Combine(Store.Root,"results.txt"),results);return exit;
        }
    }
}
