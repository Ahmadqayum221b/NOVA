using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Nova {
    internal class FileRow {public string Name{get;set;}public string Kind{get;set;}public string Modified{get;set;}public string Size{get;set;}public string Path{get;set;}public bool Folder{get;set;}}
    internal class FilesWindow : PanelWindow {
        internal int VisibleCount {get{return list.Items.Count;}}
        readonly App app;string current;readonly Stack<string> history=new Stack<string>();ListView list;TextBox address,filter;TextBlock status;List<FileRow> entries=new List<FileRow>();int requestId;
        public FilesWindow(App app,string path):base("Files",1000,680) {
            this.app=app;MinWidth=680;MinHeight=420;
            var layout=new Grid();layout.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(180)});layout.ColumnDefinitions.Add(new ColumnDefinition());Body.Children.Add(layout);
            var sidebar=new StackPanel {Margin=new Thickness(15,12,8,15)};layout.Children.Add(sidebar);
            var places=UI.Text("FAVORITES",10,UI.Muted);places.Margin=new Thickness(10,0,0,12);sidebar.Children.Add(places);
            Place(sidebar,"Home",Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));Place(sidebar,"Desktop",Environment.GetFolderPath(Environment.SpecialFolder.Desktop));Place(sidebar,"Documents",Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));Place(sidebar,"Downloads",Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads"));Place(sidebar,"Pictures",Environment.GetFolderPath(Environment.SpecialFolder.MyPictures));Place(sidebar,"Music",Environment.GetFolderPath(Environment.SpecialFolder.MyMusic));
            var drives=UI.Text("LOCATIONS",10,UI.Muted);drives.Margin=new Thickness(10,20,0,12);sidebar.Children.Add(drives);
            foreach(var drive in DriveInfo.GetDrives())Place(sidebar,drive.Name,drive.RootDirectory.FullName);
            var right=new Grid {Margin=new Thickness(4,8,18,14)};Grid.SetColumn(right,1);layout.Children.Add(right);right.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});right.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});right.RowDefinitions.Add(new RowDefinition());right.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            var toolbar=new DockPanel();right.Children.Add(toolbar);
            var back=UI.Glyph("\uE72B","Back",delegate{if(history.Count>0)Load(history.Pop(),false);});DockPanel.SetDock(back,Dock.Left);toolbar.Children.Add(back);
            var up=UI.Glyph("\uE74A","Parent folder",delegate{var parent=Directory.GetParent(current);if(parent!=null)Navigate(parent.FullName);});DockPanel.SetDock(up,Dock.Left);toolbar.Children.Add(up);
            var refresh=UI.Glyph("\uE72C","Refresh",delegate{Load(current,false);});DockPanel.SetDock(refresh,Dock.Right);toolbar.Children.Add(refresh);
            address=new TextBox {Text=path,FontSize=12,Padding=new Thickness(8),Margin=new Thickness(3),Foreground=UI.Ink,Background=UI.Surface,BorderThickness=new Thickness(0),VerticalContentAlignment=VerticalAlignment.Center};address.KeyDown+=delegate(object s,KeyEventArgs e){if(e.Key==Key.Enter){Navigate(address.Text);e.Handled=true;}};toolbar.Children.Add(address);
            var tools=new DockPanel {Margin=new Thickness(0,6,0,10)};Grid.SetRow(tools,1);right.Children.Add(tools);
            var explorer=UI.Button("Open in Explorer",delegate{app.Launch(current);});DockPanel.SetDock(explorer,Dock.Right);tools.Children.Add(explorer);
            filter=new TextBox {Padding=new Thickness(9),Margin=new Thickness(3),FontSize=12,Foreground=UI.Ink,Background=UI.Surface,BorderThickness=new Thickness(0),ToolTip="Filter this folder"};filter.TextChanged+=delegate{Filter();};tools.Children.Add(filter);
            list=new ListView {Background=System.Windows.Media.Brushes.Transparent,Foreground=UI.Ink,BorderThickness=new Thickness(0),HorizontalContentAlignment=HorizontalAlignment.Stretch};
            var view=new GridView();view.Columns.Add(Column("Name","Name",290));view.Columns.Add(Column("Date modified","Modified",140));view.Columns.Add(Column("Kind","Kind",100));view.Columns.Add(Column("Size","Size",75));list.View=view;
            list.MouseDoubleClick+=delegate{OpenSelected();};list.KeyDown+=delegate(object s,KeyEventArgs e){if(e.Key==Key.Enter)OpenSelected();};
            var menu=new ContextMenu();var copy=new MenuItem {Header="Copy path"};copy.Click+=delegate{var row=list.SelectedItem as FileRow;if(row!=null)Clipboard.SetText(row.Path);};menu.Items.Add(copy);list.ContextMenu=menu;
            Grid.SetRow(list,2);right.Children.Add(list);
            status=UI.Text("",11,UI.Muted);status.Margin=new Thickness(8,10,0,0);Grid.SetRow(status,3);right.Children.Add(status);
            Navigate(path);
        }
        static GridViewColumn Column(string header,string binding,double width){return new GridViewColumn {Header=header,DisplayMemberBinding=new System.Windows.Data.Binding(binding),Width=width};}
        void Place(StackPanel panel,string name,string path){if(String.IsNullOrEmpty(path))return;var b=UI.Button(name,delegate{Navigate(path);});b.HorizontalContentAlignment=HorizontalAlignment.Left;b.Background=System.Windows.Media.Brushes.Transparent;panel.Children.Add(b);}
        public void Navigate(string path){Load(path,true);}
        void Load(string path,bool remember) {
            string full;
            try{full=Path.GetFullPath(Environment.ExpandEnvironmentVariables(path.Trim('"')));if(!Directory.Exists(full)){status.Text="This folder is unavailable.";return;}}
            catch(Exception e){status.Text=e.Message;return;}
            if(remember && current!=null && !String.Equals(current,full,StringComparison.OrdinalIgnoreCase))history.Push(current);
            current=full;address.Text=full;filter.Text="";status.Text="Loading…";list.ItemsSource=null;
            int id=++requestId;
            Task.Run(delegate {
                var rows=new List<FileRow>();string error=null;int skipped=0;
                try{foreach(string entry in Directory.EnumerateFileSystemEntries(full)){
                    try{var info=new FileInfo(entry);bool dir=(info.Attributes&FileAttributes.Directory)!=0;rows.Add(new FileRow {Name=(dir?"▸  ":"")+info.Name,Path=entry,Folder=dir,Kind=dir?"Folder":(info.Extension.Length>0?info.Extension.Substring(1).ToUpperInvariant()+" file":"File"),Modified=info.LastWriteTime.ToString("dd MMM yyyy"),Size=dir?"—":SizeText(info.Length)});}
                    catch(IOException){skipped++;}catch(UnauthorizedAccessException){skipped++;}
                }}catch(Exception e){error=e.Message;}
                Dispatcher.BeginInvoke(new Action(delegate{if(id!=requestId)return;entries=rows.OrderBy(r=>r.Folder?0:1).ThenBy(r=>r.Name,StringComparer.CurrentCultureIgnoreCase).ToList();Filter();if(error!=null)status.Text="Could not read folder: "+error;else if(skipped>0)status.Text+=" • "+skipped+" inaccessible items omitted";}));
            });
        }
        void Filter(){if(list==null)return;string text=filter.Text;var visible=entries.Where(r=>r.Name.IndexOf(text,StringComparison.CurrentCultureIgnoreCase)>=0).ToList();list.ItemsSource=visible;status.Text=visible.Count+" items";}
        void OpenSelected(){var row=list.SelectedItem as FileRow;if(row==null)return;if(row.Folder)Navigate(row.Path);else app.Launch(row.Path);}
        static string SizeText(long bytes){if(bytes<1024)return bytes+" B";if(bytes<1024*1024)return (bytes/1024d).ToString("0.#")+" KB";if(bytes<1024L*1024*1024)return (bytes/1048576d).ToString("0.#")+" MB";return (bytes/1073741824d).ToString("0.#")+" GB";}
    }
}
