using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Nova {
    internal static class UISmoke {
        public static async void Run(App app) {
            var results=new List<string>();
            try {
                Check(app.Bar.IsVisible&&app.Bar.Height==32,"Menu bar visible at intended height",results);
                Check(app.Dock.IsVisible&&app.Dock.Height==88,"Dock visible at intended height",results);
                Capture(app.Bar,"menu-bar.png");Capture(app.Dock,"dock.png");
                var prefs=Panels.Preferences(app);prefs.Show();Capture(prefs,"preferences.png");prefs.Close();results.Add("PASS Preferences constructed and rendered");
                for(int i=0;!app.Ready&&i<50;i++)await Task.Delay(100);
                var search=new SearchWindow(app);search.Show();search.Query="zzzz-no-such-application-zzzz";Check(search.ResultCount==1,"Unmatched search offers only web fallback",results);search.Query="";Check(search.ResultCount==4,"Empty search offers four working destinations",results);Capture(search,"search.png");search.Close();results.Add("PASS Search constructed and rendered");
                var controls=Panels.Controls(app);controls.Show();Capture(controls,"controls.png");controls.Close();results.Add("PASS Control Center constructed and rendered");
                var files=new FilesWindow(app,Store.Root);files.Show();await Task.Delay(500);Check(files.VisibleCount>0,"File browser asynchronously loads actual folder contents",results);Capture(files,"files.png");files.Close();results.Add("PASS File browser constructed and rendered");
            }catch(Exception e){results.Add("FAIL "+e);}
            File.WriteAllLines(Path.Combine(Store.Root,"results.txt"),results);
            app.Quit();
        }
        static void Check(bool condition,string name,List<string> results){if(!condition)throw new Exception(name);results.Add("PASS "+name);}
        static void Capture(Window window,string name) {
            window.UpdateLayout();var visual=window.Content as FrameworkElement;
            var bitmap=new RenderTargetBitmap(Math.Max(1,(int)window.ActualWidth),Math.Max(1,(int)window.ActualHeight),96,96,PixelFormats.Pbgra32);bitmap.Render(visual);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using(var stream=File.Create(Path.Combine(Store.Root,name)))png.Save(stream);
        }
    }
}
