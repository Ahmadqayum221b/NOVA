using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace Nova {
    internal static class UI {
        public static bool Dark;
        public static Brush Ink {get{return Brush(Dark?"#F2F4F9":"#202B3E");}}
        public static Brush Muted {get{return Brush(Dark?"#B4BFD1":"#65738A");}}
        public static Brush Surface {get{return Brush(Dark?"#FF252D3D":"#FFF1F4FA");}}
        public static SolidColorBrush Brush(string hex) { var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); b.Freeze(); return b; }
        public static TextBlock Text(string text,double size,Brush color) { return new TextBlock {Text=text,FontSize=size,Foreground=color,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis}; }
        public static Button Button(string text,Action action) {
            var b=new Button {Content=text,Padding=new Thickness(13,9,13,9),Margin=new Thickness(3),Cursor=Cursors.Hand,Foreground=Ink,Background=Brush(Dark?"#30FFFFFF":"#70FFFFFF"),BorderThickness=new Thickness(0),FontSize=13};
            b.Click+=delegate { action(); }; return b;
        }
        public static Button Glyph(string glyph,string tooltip,Action action) { var b=Button(glyph,action); b.FontFamily=new FontFamily("Segoe MDL2 Assets"); b.FontSize=17; b.ToolTip=tooltip; System.Windows.Automation.AutomationProperties.SetName(b,tooltip); return b; }
        public static Border Card(UIElement child,Thickness padding) { return new Border {Child=child,Padding=padding,CornerRadius=new CornerRadius(16),Background=Surface,BorderBrush=Brush(Dark?"#30FFFFFF":"#CCFFFFFF"),BorderThickness=new Thickness(1)}; }
        public static void Animate(Window w) { w.Opacity=0; w.BeginAnimation(Window.OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(160))); }
        public static void Error(string message) { MessageBox.Show(message,"Nova Desktop",MessageBoxButton.OK,MessageBoxImage.Information); }
        public static Style ButtonStyle() {
            var style=new Style(typeof(Button));
            var template=new ControlTemplate(typeof(Button));
            var border=new FrameworkElementFactory(typeof(Border)); border.Name="Chrome";
            border.SetValue(Border.CornerRadiusProperty,new CornerRadius(8));
            border.SetBinding(Border.BackgroundProperty,new System.Windows.Data.Binding("Background"){RelativeSource=System.Windows.Data.RelativeSource.TemplatedParent});
            var content=new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetBinding(FrameworkElement.HorizontalAlignmentProperty,new System.Windows.Data.Binding("HorizontalContentAlignment"){RelativeSource=System.Windows.Data.RelativeSource.TemplatedParent}); content.SetBinding(FrameworkElement.VerticalAlignmentProperty,new System.Windows.Data.Binding("VerticalContentAlignment"){RelativeSource=System.Windows.Data.RelativeSource.TemplatedParent});
            content.SetBinding(FrameworkElement.MarginProperty,new System.Windows.Data.Binding("Padding"){RelativeSource=System.Windows.Data.RelativeSource.TemplatedParent});
            border.AppendChild(content); template.VisualTree=border;
            var hover=new Trigger {Property=UIElement.IsMouseOverProperty,Value=true}; hover.Setters.Add(new Setter(UIElement.OpacityProperty,0.72)); template.Triggers.Add(hover);
            var focus=new Trigger {Property=UIElement.IsKeyboardFocusedProperty,Value=true}; focus.Setters.Add(new Setter(Border.BorderBrushProperty,Brush("#548BEE"),"Chrome")); focus.Setters.Add(new Setter(Border.BorderThicknessProperty,new Thickness(2),"Chrome")); template.Triggers.Add(focus);
            style.Setters.Add(new Setter(Control.TemplateProperty,template)); return style;
        }
    }
    internal class PanelWindow : Window {
        public Grid Body=new Grid();
        public PanelWindow(string title,double width,double height) {
            Title=title; Width=width; Height=height; MinWidth=Math.Min(420,width); MinHeight=Math.Min(260,height);
            WindowStyle=WindowStyle.None; AllowsTransparency=true; Background=Brushes.Transparent;
            FontFamily=new FontFamily("Segoe UI"); FontSize=13; Foreground=UI.Ink;
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
            var root=new Grid(); root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(48)}); root.RowDefinitions.Add(new RowDefinition());
            var header=new Grid {Background=Brushes.Transparent};
            header.MouseLeftButtonDown+=delegate(object s,MouseButtonEventArgs e){ if(e.ClickCount==2){WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;} else DragMove(); };
            var dots=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(15,0,0,0)};
            dots.Children.Add(Dot("#FF6058","Close",delegate{Close();})); dots.Children.Add(Dot("#FFBE2F","Minimize",delegate{WindowState=WindowState.Minimized;})); dots.Children.Add(Dot("#28C840","Resize",delegate{WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;}));
            header.Children.Add(UI.Text(title,13,UI.Ink)); ((TextBlock)header.Children[0]).HorizontalAlignment=HorizontalAlignment.Center; header.Children.Add(dots); root.Children.Add(header);
            Grid.SetRow(Body,1); root.Children.Add(Body);
            var card=UI.Card(root,new Thickness(0)); card.Margin=new Thickness(20); card.Effect=new DropShadowEffect {BlurRadius=24,ShadowDepth=6,Opacity=0.23}; Content=card;
            var chrome=new System.Windows.Shell.WindowChrome {CaptionHeight=0,ResizeBorderThickness=new Thickness(24),CornerRadius=new CornerRadius(16),GlassFrameThickness=new Thickness(0)};
            System.Windows.Shell.WindowChrome.SetWindowChrome(this,chrome);
            PreviewKeyDown+=delegate(object s,KeyEventArgs e){if(e.Key==Key.Escape){Close();e.Handled=true;}};
            Loaded+=delegate { UI.Animate(this); };
        }
        Button Dot(string color,string name,Action action) { var b=UI.Button("",action); b.Width=12;b.Height=12;b.Padding=new Thickness(0); b.Margin=new Thickness(0,0,8,0);b.Background=UI.Brush(color);b.ToolTip=name;System.Windows.Automation.AutomationProperties.SetName(b,name);return b; }
    }
}
