using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Nova {
    internal static class Panels {
        static void Heading(StackPanel panel,string text,string detail) {var title=UI.Text(text,25,UI.Ink);title.FontWeight=FontWeights.SemiBold;title.Margin=new Thickness(0,5,0,7);panel.Children.Add(title);var desc=UI.Text(detail,12,UI.Muted);desc.TextWrapping=TextWrapping.Wrap;desc.Margin=new Thickness(0,0,0,18);panel.Children.Add(desc);}
        static CheckBox Toggle(StackPanel p,string title,string detail,bool value,Action<bool> change) {
            var block=new StackPanel();block.Children.Add(UI.Text(title,14,UI.Ink));var desc=UI.Text(detail,11,UI.Muted);desc.TextWrapping=TextWrapping.Wrap;desc.MaxWidth=380;desc.Margin=new Thickness(0,4,0,0);block.Children.Add(desc);
            var c=new CheckBox {Content=block,IsChecked=value,Foreground=UI.Ink,Margin=new Thickness(0,8,0,12),VerticalContentAlignment=VerticalAlignment.Center};c.Checked+=delegate{change(true);};c.Unchecked+=delegate{change(false);};p.Children.Add(c);return c;
        }
        public static PanelWindow Preferences(App app) {
            var w=new PanelWindow("Nova Desktop",610,730);w.MinHeight=480;
            var scroll=new ScrollViewer {VerticalScrollBarVisibility=ScrollBarVisibility.Auto};var p=new StackPanel {Margin=new Thickness(30,6,30,24)};scroll.Content=p;w.Body.Children.Add(scroll);
            var badge=UI.Text("N O V A   /   D E S K T O P",11,UI.Brush("#538CE6"));badge.FontWeight=FontWeights.Bold;p.Children.Add(badge);
            Heading(p,"A familiar kind of desktop.","A Mac-inspired home for your Windows apps. The menu bar and Dock are running now. Choose the finishing touches below.");
            Toggle(p,"Hide the Windows taskbar","Restored when Nova quits, including after a crash.",app.Settings.HideTaskbar,delegate(bool value){app.Settings.HideTaskbar=value;app.ApplyAppearance();});
            Toggle(p,"Use the Nova Coast wallpaper","Original vector artwork. Your previous wallpaper returns when Nova quits.",app.Settings.UseWallpaper,delegate(bool value){app.Settings.UseWallpaper=value;app.ApplyAppearance();});
            Toggle(p,"Dark appearance","Changes Nova’s panels, menu bar, and Dock after restarting Nova.",app.Settings.Dark,delegate(bool value){app.Settings.Dark=value;app.Save();});
            Toggle(p,"Launch when I sign in","Adds only a Nova shortcut to your Windows Startup folder.",StartupEnabled(),delegate(bool value){try{SetStartup(value);}catch(Exception e){UI.Error("Could not update the startup shortcut.\n"+e.Message);}});
            var shortcuts=new StackPanel();shortcuts.Children.Add(UI.Text("MAKE YOURSELF AT HOME",11,UI.Muted));
            shortcuts.Children.Add(UI.Text("Search apps, folders & the web    "+app.HotkeyNote,12,UI.Ink));shortcuts.Children.Add(UI.Text("Quit and restore Windows             Ctrl + Alt + Q",12,UI.Ink));
            var explanation=UI.Text("Pin apps: open Search, type an app name, then choose + on its row. Right-click a Dock app to remove it. Esc closes any Nova panel.",12,UI.Muted);explanation.TextWrapping=TextWrapping.Wrap;explanation.Margin=new Thickness(0,13,0,8);shortcuts.Children.Add(explanation);
            p.Children.Add(UI.Card(shortcuts,new Thickness(16)));
            var footer=new StackPanel {Orientation=Orientation.Horizontal,Margin=new Thickness(0,15,0,0)};
            footer.Children.Add(UI.Button("Open Search",app.ShowSearch));footer.Children.Add(UI.Button("Quit & restore Windows",delegate{app.Quit();}));p.Children.Add(footer);
            var note=UI.Text("Windows apps keep their own title bars. Nova uses your primary monitor and leaves Explorer running. AI automation and system-wide trackpad gestures are not included.",11,UI.Muted);note.TextWrapping=TextWrapping.Wrap;note.Margin=new Thickness(0,15,0,0);p.Children.Add(note);
            return w;
        }
        static string StartupPath {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"Nova Desktop.lnk");}}
        static bool StartupEnabled(){return File.Exists(StartupPath);}
        static void SetStartup(bool enabled) {
            if(!enabled){if(File.Exists(StartupPath))File.Delete(StartupPath);return;}
            Type type=Type.GetTypeFromProgID("WScript.Shell");dynamic shell=Activator.CreateInstance(type);dynamic shortcut=shell.CreateShortcut(StartupPath);
            try{shortcut.TargetPath=App.Exe;shortcut.WorkingDirectory=Path.GetDirectoryName(App.Exe);shortcut.Description="Nova Desktop companion";shortcut.Save();}
            finally{System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shortcut);System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);}
        }
        public static PanelWindow Controls(App app) {
            var w=new PanelWindow("Control Center",440,550);w.Topmost=true;w.ResizeMode=ResizeMode.NoResize;
            var p=new StackPanel {Margin=new Thickness(25,2,25,20)};w.Body.Children.Add(p);
            Heading(p,"Control Center","Your Windows controls, one click away.");
            var grid=new System.Windows.Controls.Primitives.UniformGrid {Columns=2};
            grid.Children.Add(Tile("\uE701","Wi-Fi & network",delegate{app.Launch("ms-settings:network-wifi");}));
            grid.Children.Add(Tile("\uE702","Bluetooth",delegate{app.Launch("ms-settings:bluetooth");}));
            grid.Children.Add(Tile("\uE767","Sound & volume",delegate{app.Launch("ms-settings:sound");}));
            grid.Children.Add(Tile("\uE793","Display & brightness",delegate{app.Launch("ms-settings:display");}));
            grid.Children.Add(Tile("\uE708","Notifications",delegate{app.Launch("ms-settings:notifications");}));
            grid.Children.Add(Tile("\uE7E8","Power & battery",delegate{app.Launch("ms-settings:powersleep");}));
            p.Children.Add(grid);
            var volume=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,15,0,8)};
            volume.Children.Add(UI.Glyph("\uE74F","Mute",delegate{Native.Keys(0xAD);}));volume.Children.Add(UI.Glyph("\uE993","Volume down",delegate{Native.Keys(0xAE);}));volume.Children.Add(UI.Glyph("\uE992","Volume up",delegate{Native.Keys(0xAF);}));p.Children.Add(volume);
            p.Children.Add(UI.Button("Nova preferences",app.ShowPreferences));
            w.Loaded+=delegate {var area=SystemParameters.WorkArea;w.Left=area.Right-w.Width-12;w.Top=area.Top+8;};return w;
        }
        static Button Tile(string glyph,string name,Action action){var p=new StackPanel {Margin=new Thickness(0,5,0,5)};var icon=UI.Text(glyph,23,UI.Brush("#5595F2"));icon.FontFamily=new FontFamily("Segoe MDL2 Assets");icon.HorizontalAlignment=HorizontalAlignment.Left;p.Children.Add(icon);var label=UI.Text(name,12,UI.Ink);label.Margin=new Thickness(0,10,0,0);p.Children.Add(label);var b=UI.Button("",action);b.Content=p;b.HorizontalContentAlignment=HorizontalAlignment.Left;return b;}
    }
    internal class SearchWindow : PanelWindow {
        internal string Query {set{input.Text=value;}}
        internal int ResultCount {get{return rows.Length;}}
        readonly App app;TextBox input;StackPanel results;ScrollViewer scroll;TextBlock hint;int selected;Button[] rows=new Button[0];
        public SearchWindow(App app):base("Search",720,540) {
            this.app=app;Topmost=true;ResizeMode=ResizeMode.NoResize;
            var root=new Grid {Margin=new Thickness(24,0,24,20)};root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition());root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});Body.Children.Add(root);
            input=new TextBox {FontSize=26,Padding=new Thickness(8,9,8,9),Foreground=UI.Ink,Background=Brushes.Transparent,BorderThickness=new Thickness(0),CaretBrush=UI.Ink};input.TextChanged+=delegate{Refresh();};root.Children.Add(input);
            hint=UI.Text("Search apps, or enter a folder path",11,UI.Muted);hint.Margin=new Thickness(8,5,0,12);Grid.SetRow(hint,1);root.Children.Add(hint);
            results=new StackPanel();scroll=new ScrollViewer {Content=results,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};Grid.SetRow(scroll,2);root.Children.Add(scroll);
            var footer=UI.Text("↑ ↓  Navigate       Enter  Open       +  Pin to Dock       Esc  Close",11,UI.Muted);footer.Margin=new Thickness(8,12,0,0);Grid.SetRow(footer,3);root.Children.Add(footer);
            PreviewKeyDown+=delegate(object s,KeyEventArgs e){if(e.Key==Key.Down){Select(Math.Min(selected+1,rows.Length-1));e.Handled=true;}else if(e.Key==Key.Up){Select(Math.Max(0,selected-1));e.Handled=true;}else if(e.Key==Key.Enter && rows.Length>0){rows[selected].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));e.Handled=true;}};
            Loaded+=delegate {var area=SystemParameters.WorkArea;Top=area.Top+Math.Max(35,(area.Height-Height)*0.23);input.Focus();};Refresh();
        }
        public void Refresh() {
            results.Children.Clear();var buttons=new System.Collections.Generic.List<Button>();selected=0;
            string query=input.Text.Trim();
            hint.Text=!app.Ready?"Indexing your Start menu…":"Apps, places, and web search";
            if(query.Length==0) {
                Add(buttons,"Files","Browse your home folder",delegate{app.ShowFiles(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));Close();},null);
                Add(buttons,"Downloads","Recent downloads",delegate{app.ShowFiles(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads"));Close();},null);
                Add(buttons,"All applications","Open the Windows applications folder",delegate{app.Launch("shell:AppsFolder");Close();},null);
                Add(buttons,"Nova preferences","Wallpaper, taskbar, startup, and appearance",delegate{app.ShowPreferences();Close();},null);
            } else {
                foreach(var entry in app.Catalog.Search(query)){var pin=entry;Add(buttons,pin.Name,"Application",delegate{app.Launch(pin.Path);Close();},pin);}
                string path=Environment.ExpandEnvironmentVariables(query.Trim('"'));
                if(Path.IsPathRooted(path) && (Directory.Exists(path)||File.Exists(path)))Add(buttons,Path.GetFileName(path.TrimEnd('\\')),path,delegate{if(Directory.Exists(path))app.ShowFiles(path);else app.Launch(path);Close();},null);
                Add(buttons,"Search the web for “"+query+"”","Opens your default browser",delegate{app.Launch("https://www.bing.com/search?q="+Uri.EscapeDataString(query));Close();},null);
            }
            rows=buttons.ToArray();Select(0);
        }
        void Add(System.Collections.Generic.List<Button> buttons,string name,string detail,Action action,Pin pin) {
            var grid=new Grid();grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            var label=new StackPanel();label.Children.Add(UI.Text(name,14,UI.Ink));var sub=UI.Text(detail,11,UI.Muted);sub.Margin=new Thickness(0,3,0,0);label.Children.Add(sub);
            var open=UI.Button("",action);open.Content=label;open.HorizontalContentAlignment=HorizontalAlignment.Stretch;open.Padding=new Thickness(12,10,12,10);open.Background=Brushes.Transparent;grid.Children.Add(open);buttons.Add(open);
            if(pin!=null){var add=UI.Button("+",delegate{app.PinApp(pin);});add.ToolTip="Pin "+pin.Name+" to Dock";System.Windows.Automation.AutomationProperties.SetName(add,(string)add.ToolTip);Grid.SetColumn(add,1);grid.Children.Add(add);}
            results.Children.Add(grid);
        }
        void Select(int index){if(rows.Length==0)return;selected=Math.Max(0,index);for(int i=0;i<rows.Length;i++)rows[i].Background=i==selected?UI.Brush(UI.Dark?"#40558ED5":"#25548BEE"):Brushes.Transparent;rows[selected].BringIntoView();}
    }
}
