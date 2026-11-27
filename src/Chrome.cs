using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace Nova {
    internal class BarWindow : Window {
        readonly App app; TextBlock clock,active,battery,network;
        public BarWindow(App app) {
            this.app=app;Title="Nova Menu Bar";WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;ShowActivated=false;Topmost=true;
            AllowsTransparency=true;Background=Brushes.Transparent;Height=32;FontFamily=new FontFamily("Segoe UI");
            var root=new DockPanel {LastChildFill=true,Background=UI.Surface};
            var right=new StackPanel {Orientation=Orientation.Horizontal};DockPanel.SetDock(right,System.Windows.Controls.Dock.Right);root.Children.Add(right);
            right.Children.Add(UI.Glyph("\uE721","Search • Ctrl+Alt+Space",app.ShowSearch));
            network=UI.Text("",11,UI.Ink);network.Margin=new Thickness(8,0,8,0);right.Children.Add(network);
            battery=UI.Text("",11,UI.Ink);battery.Margin=new Thickness(4,0,8,0);right.Children.Add(battery);
            right.Children.Add(UI.Glyph("\uE713","Control Center",app.ShowControls));
            clock=UI.Text("",12,UI.Ink);clock.Margin=new Thickness(10,0,16,0);right.Children.Add(clock);
            var left=new StackPanel {Orientation=Orientation.Horizontal};root.Children.Add(left);
            var brand=UI.Button("✦",delegate {var menu=new ContextMenu();Add(menu,"About & preferences",app.ShowPreferences);Add(menu,"Open Files",delegate{app.ShowFiles(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));});Add(menu,"Task View",delegate{Native.Keys(0x5B,0x09);});menu.Items.Add(new Separator());Add(menu,"Quit & restore Windows",app.Quit);menu.IsOpen=true;});brand.FontSize=20;brand.Margin=new Thickness(8,0,2,0);brand.Padding=new Thickness(9,0,9,0);left.Children.Add(brand);
            active=UI.Text("Desktop",12,UI.Ink);active.FontWeight=FontWeights.SemiBold;active.MaxWidth=240;active.Margin=new Thickness(10,0,18,0);left.Children.Add(active);
            var files=UI.Button("Files",delegate{app.ShowFiles(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));});files.Padding=new Thickness(7,3,7,3);left.Children.Add(files);
            var view=UI.Button("Windows",delegate{ShowWindows();});view.Padding=new Thickness(7,3,7,3);left.Children.Add(view);
            Content=root;Closing+=delegate(object s,System.ComponentModel.CancelEventArgs e){if(!app.Exiting){e.Cancel=true;Dispatcher.BeginInvoke(new Action(app.Quit));}};
        }
        static void Add(ContextMenu menu,string label,Action action){var i=new MenuItem{Header=label};i.Click+=delegate{action();};menu.Items.Add(i);}
        public void Tick() {
            clock.Text=DateTime.Now.ToString("ddd d MMM   h:mm tt");
            network.Text=NetworkInterface.GetIsNetworkAvailable()?"● Online":"○ Offline";
            var power=System.Windows.Forms.SystemInformation.PowerStatus;
            battery.Text=power.BatteryChargeStatus.HasFlag(System.Windows.Forms.BatteryChargeStatus.NoSystemBattery)?"AC":(power.BatteryLifePercent<0?"Battery":Math.Round(power.BatteryLifePercent*100)+"%")+(power.PowerLineStatus==System.Windows.Forms.PowerLineStatus.Online?" ↯":"");
            IntPtr h=Native.GetForegroundWindow();uint pid;Native.GetWindowThreadProcessId(h,out pid);
            if(pid==(uint)Process.GetCurrentProcess().Id){active.Text="Nova";return;}
            try {using(var p=Process.GetProcessById((int)pid)){active.Text=p.ProcessName.Equals("explorer",StringComparison.OrdinalIgnoreCase)?"Desktop":p.ProcessName;}}catch{active.Text="Desktop";}
        }
        void ShowWindows() {
            var menu=new ContextMenu();int count=0;
            Native.EnumWindows(delegate(IntPtr h,IntPtr p){uint pid;Native.GetWindowThreadProcessId(h,out pid);string title=Native.Title(h);if(Native.IsWindowVisible(h)&&title.Length>0&&pid!=(uint)Process.GetCurrentProcess().Id){IntPtr target=h;Add(menu,title.Length>70?title.Substring(0,70)+"…":title,delegate{Native.ShowWindow(target,9);Native.SetForegroundWindow(target);});count++;}return true;},IntPtr.Zero);
            if(count==0)menu.Items.Add(new MenuItem{Header="No open windows",IsEnabled=false});menu.Items.Add(new Separator());Add(menu,"Open Windows Task View",delegate{Native.Keys(0x5B,0x09);});menu.IsOpen=true;
        }
    }
    internal class DockWindow : Window {
        readonly App app; StackPanel items;
        public DockWindow(App app) {
            this.app=app;Title="Nova Dock";WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;ShowActivated=false;Topmost=true;AllowsTransparency=true;Background=Brushes.Transparent;FontFamily=new FontFamily("Segoe UI");Height=88;
            items=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
            var card=UI.Card(items,new Thickness(7,5,7,5));card.HorizontalAlignment=HorizontalAlignment.Center;card.VerticalAlignment=VerticalAlignment.Bottom;card.Margin=new Thickness(10,0,10,8);card.Effect=new DropShadowEffect{BlurRadius=15,ShadowDepth=3,Opacity=0.25};
            var scroll=new ScrollViewer {Content=card,HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled};Content=scroll;Rebuild();
        }
        public void Rebuild() {
            items.Children.Clear();
            Add("Files","\uE8B7","#168CFF",delegate{app.ShowFiles(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));},null);
            Add("Applications","\uE71D","#B16BF0",delegate{app.ShowSearch();},null);
            Add("Browser","\uE774","#15A7DD",delegate{app.Launch("https://www.bing.com");},null);
            Add("Downloads","\uE896","#3EBDA1",delegate{app.ShowFiles(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads"));},null);
            foreach(var pin in app.Settings.Pins){var p=pin;Add(p.Name,"\uE8A5","#607AAA",delegate{app.Launch(p.Path);},p);}
            items.Children.Add(new Border {Width=1,Background=UI.Brush("#507C899E"),Margin=new Thickness(7,8,7,8)});
            Add("Task View","\uE7F4","#5C6FC9",delegate{Native.Keys(0x5B,0x09);},null);
            Add("Control Center","\uE713","#7D8FA7",app.ShowControls,null);
            Add("Recycle Bin","\uE74D","#9BAEC2",delegate{app.Launch("shell:RecycleBinFolder");},null);
        }
        void Add(string name,string glyph,string color,Action action,Pin pin) {
            var icon=new Grid {Width=44,Height=44};
            icon.Background=Brushes.Transparent;
            ImageSource image=null;if(pin!=null)try{image=Native.Icon(pin.Path);}catch{}
            if(image!=null)icon.Children.Add(new Image {Source=image,Width=40,Height=40});
            else {
                var tile=new Border {CornerRadius=new CornerRadius(11),Background=new LinearGradientBrush(((SolidColorBrush)UI.Brush(color)).Color,Color.FromRgb(42,68,113),90)};
                var symbol=UI.Text(glyph,25,Brushes.White);symbol.FontFamily=new FontFamily("Segoe MDL2 Assets");symbol.HorizontalAlignment=HorizontalAlignment.Center;tile.Child=symbol;icon.Children.Add(tile);
            }
            var b=UI.Button("",action);b.Content=icon;b.Padding=new Thickness(4);b.Margin=new Thickness(1);b.Background=Brushes.Transparent;b.ToolTip=name;b.RenderTransformOrigin=new Point(.5,1);
            System.Windows.Automation.AutomationProperties.SetName(b,name);
            var transform=new ScaleTransform(1,1);b.RenderTransform=transform;
            b.MouseEnter+=delegate{transform.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(1.16,TimeSpan.FromMilliseconds(130)));transform.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(1.16,TimeSpan.FromMilliseconds(130)));};
            b.MouseLeave+=delegate{transform.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(1,TimeSpan.FromMilliseconds(130)));transform.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(1,TimeSpan.FromMilliseconds(130)));};
            if(pin!=null){var menu=new ContextMenu();var remove=new MenuItem{Header="Remove from Dock"};remove.Click+=delegate{app.RemovePin(pin);};menu.Items.Add(remove);b.ContextMenu=menu;}
            items.Children.Add(b);
        }
    }
}
