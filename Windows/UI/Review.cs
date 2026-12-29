using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using static FangDesk.L;
using static FangDesk.UI;

namespace FangDesk;

internal sealed class ReviewRow:INotifyPropertyChanged {
    readonly Entry source;
    readonly Action update;
    public ReviewRow(Entry f,Action a){source=f;update=a;}
    public bool Shortcut=>source.Shortcut;
    public string Name=>(source.Folder?"▰  ":source.Shortcut?"↗  ":"     ")+source.Name;
    public bool Selected {get=>source.Selected;set{source.Selected=value;PropertyChanged?.Invoke(this,new PropertyChangedEventArgs("Selected"));update();}}
    public string Destination {get=>source.Destination;set{if(value!=null)source.Destination=value;}}
    public event PropertyChangedEventHandler PropertyChanged;
}

internal sealed partial class Review {
    public Window Window;
    public bool Sort,Replace,Icons;
    public List<AlbumEntry> Pictures=new List<AlbumEntry>();
    public Picture Requested;
    TextBlock stats;
    Button apply;
    CheckBox changeWall,sortFiles,icons;
    DataGrid list;
    internal bool ClearNames=>list==null || rows.Count==0 || list.Columns[1].ActualWidth>=180;
    bool bulk;
    List<ReviewRow> rows;
    List<Entry> entries;
    Bucket[] bins;
    Image preview;
    Profile profile;
    Picture seen;
    readonly bool sweep;
    readonly Icons existing;
    readonly bool isMountain,colorsOnly,requestedMountain;
    TextBlock paletteNote;
    internal ComboBox ToneChoices;
    internal WallpaperSample Sample { get; private set; }
    internal Action OnChange;
    internal object Receipt => new {
        mode=profile.Plan.Mode, colorsOnly, edit=edit.ToString().ToLowerInvariant(),
        requestedWallpaper=profile.Plan.Wall, wallpaper=Replace?profile.Plan.Wall:"keep",
        scene=ProposedScene, motif=Proposed.Art.Shown?Proposed.Mark:"none",
        visibleTools=Proposed.Tiles.Where(t=>!profile.Html.ContainsKey(t.Key)).Select(t=>t.Key).ToArray(),
        sort=Sort, selected=Sort?entries.Count(e=>e.Eligible && e.Selected):0,
        wallpaperReadable=Sample.HasImage,wallpaperSource=Sample.Source,
        widgetPaletteSource=Sample.ColorSource(profile.Plan),resolvedTone=Sample.Resolve(profile.Plan),
        customPaint=profile.Plan.HasCustomPaint
    };
    readonly System.Windows.Threading.DispatcherTimer changed=new System.Windows.Threading.DispatcherTimer {Interval=TimeSpan.FromMilliseconds(200)};
    internal Review(Profile draft,Picture previous,Picture desired,List<Entry> items,Bucket[] buckets,bool cloud,bool auto,bool canSort,string reason=null,bool sweep=false,Icons existing=null,bool reuse=false,bool currentMountain=false,EditKind kind=EditKind.Setup,bool pickedMountain=false,string wallBlock=null,Action openOriginal=null) {
        this.sweep=sweep;this.existing=existing;this.isMountain=currentMountain;edit=kind;colorsOnly=kind==EditKind.Colors;
        bool widgetsOnly=edit==EditKind.Widgets,sceneOnly=edit==EditKind.Sun;
        entries=items;bins=buckets;profile=draft;seen=previous;Requested=desired;
        var p=draft.Plan;
        requestedMountain=p.Wall=="mountain" || (p.Wall=="pick" && pickedMountain);
        bool already=requestedMountain && currentMountain;
        bool wantsWall=!sweep && p.Sky && p.Wall!="keep" && !already;
        Replace=wantsWall && previous.Static && wallBlock==null && desired.Path!=null;
        bool blocked=wantsWall&&!Replace;
        Sort=kind==EditKind.Setup && (sweep||p.Organize) && canSort && !blocked;
        Icons=!reuse && !cloud && Sort;
        Window=Shell("FangDesk2027",976,sweep?680:785);
        Window.MinWidth=Math.Min(710,ScreenInfo.Work.W-20);
        bool compact=Window.Height<735;
        var root=new DockPanel{Margin=new Thickness(24,compact?10:15,24,compact?11:16)};
        Window.Content=root;
        var controls=new DockPanel{Margin=new Thickness(0,13,0,0)};
        DockPanel.SetDock(controls,Dock.Bottom);root.Children.Add(controls);
        var buttons=Row();DockPanel.SetDock(buttons,Dock.Right);controls.Children.Add(buttons);
        Pair(buttons,Button(T("取消","Cancel"),()=>Window.DialogResult=false));
        apply=Button(widgetsOnly?T("应用组件","Apply widgets"):colorsOnly?T("应用配色","Apply colors"):T("应用到桌面","Apply to desktop"),()=> {list?.CommitEdit();Window.DialogResult=true;},true);
        Pair(buttons,apply);
        stats=Text("",13,Gray);controls.Children.Add(stats);
        var stack=new StackPanel();
        root.Children.Add(new ScrollViewer{Content=stack,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
        stack.Children.Add(Text(sceneOnly?T("找回山景和太阳","Bring back mountains and sun"):widgetsOnly?T("更换组件","Choose widgets"):colorsOnly?T("只改组件配色","Change widget colors"):sweep?T("把新增文件放回常用分类","Review new files"):T("先看看你的新桌面","Review your desktop"),23,Ink,true));
        stack.Children.Add(Text(sceneOnly?T("保留现有卡片和文件。壁纸互动将设为太阳专注。","Keep cards and files. Set the wallpaper interaction to sun focus."):
            widgetsOnly?T("保留壁纸、互动、相册和卡片数据。可从托盘切回上一套。","Keep the wallpaper, action, album and data. Switch back from the tray."):
            sweep?T("只整理本次勾选的项目，保留原有的壁纸、组件和文件夹位置。","Only checked items move. Keep the current wallpaper, widgets and folder positions."):
            T("这是布局预览。系统图标和个性卡片以实际显示为准。","Layout preview. Explorer positions and personal HTML cards may differ."),13,Gray,false,3));
        var columns=new Grid{Margin=new Thickness(0,14,0,13)};
        columns.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1.14,GridUnitType.Star)});
        columns.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        stack.Children.Add(columns);
        preview=new Image{Stretch=Stretch.Uniform,MaxHeight=sweep?148:compact?179:252,VerticalAlignment=VerticalAlignment.Top};
        RenderOptions.SetBitmapScalingMode(preview,BitmapScalingMode.HighQuality);
        var picturePanel=new StackPanel();
        picturePanel.Children.Add(preview);columns.Children.Add(picturePanel);
        if(!sweep && !widgetsOnly && !colorsOnly && p.WantsSun && p.Action=="focus")AddSunDemo(picturePanel);
        var choices=new StackPanel{Margin=new Thickness(23,0,4,0)};
        Grid.SetColumn(choices,1);columns.Children.Add(choices);
        choices.Children.Add(Text(widgetsOnly?T("内置组件","Built-in widgets"):sceneOnly?T("阿方山景 · 太阳专注","Mountains · Sun focus"):colorsOnly?T("沿用现有组件","Keep your widgets"):sweep?T("沿用原分类","Keep your categories"):p.IsClassic?T("阿方同款","AFang’s setup"):p.Mode=="gift"?T("为你定制","Made for you"):T("改造我的桌面","Adapt my desktop"),18,Teal,true));
        CheckBox Add(string title,bool value,bool enabled,Action<bool> action) {
            var check=new CheckBox{Content=Text(title,14,Ink,true),Margin=new Thickness(0,10,0,0),IsChecked=value,IsEnabled=enabled,VerticalContentAlignment=VerticalAlignment.Center};
            check.Click+=(_,__)=>{action(check.IsChecked==true);Update();Render();};choices.Children.Add(check);return check;
        }
        if(wantsWall && !blocked) {
            changeWall=Add(T("替换主屏壁纸并备份原图","Back up and replace the main wallpaper"),true,true,v=>Replace=v);
        }else if(blocked) {
            choices.Children.Add(Text(T("保留原壁纸","Original wallpaper stays"),15,"#97511F",true,6));
            choices.Children.Add(Text(WallpaperPolicy.Reason(wallBlock??previous.Blocked),13,"#97511F",false,4));
            if(requestedMountain) {
                choices.Children.Add(Text(T("可先启用太阳。要换山景，请记下原背景，在系统里把 Mountain.jpg 设为主屏背景，再从托盘重新检测位置。",
                    "The sun works on its own. Note the old background, set Mountain.jpg on the primary screen in Windows, then refresh the layout."),13,Gray,false,5));
                if(openOriginal!=null) {
                    var show=Button(T("打开山景所在文件夹","Show original picture"),openOriginal);
                    show.HorizontalAlignment=HorizontalAlignment.Left;show.Margin=new Thickness(0,9,0,0);choices.Children.Add(show);
                }
            }
            if(canSort && p.Organize)choices.Children.Add(Text(T("本次默认不移动文件。","No file moves by default this time."),13,Teal,true,7));
        }else if(!sweep)choices.Children.Add(Text(already?T("山景已在主屏，无需再次替换。","Mountains already detected on the primary display."):
            T("保留当前壁纸","Keep the current wallpaper"),14,Gray,false,6));
        if(widgetsOnly)AddWidgets(choices);
        if(!sweep && p.Widgets && !widgetsOnly && !sceneOnly) {
            paletteNote=Text("",13,Gray,false,6);choices.Children.Add(paletteNote);
            var tones=new[]{"auto","night","coast","sunrise"};
            ToneChoices=new ComboBox {
                ItemsSource=new[]{p.IsClassic && p.WantsSun?T("同款默认 · 暖阳","Classic · Sunrise"):T("跟随壁纸","Match wallpaper"),
                    T("深蓝","Night blue"),T("海岸","Coast"),T("暖阳","Sunrise")},
                SelectedIndex=Array.IndexOf(tones,p.Tone),MinHeight=27,FontSize=14,Margin=new Thickness(0,6,0,0)
            };
            System.Windows.Automation.AutomationProperties.SetName(ToneChoices,T("组件配色","Widget colors"));
            ToneChoices.SelectionChanged+=(_,__)=> {
                if(ToneChoices.SelectedIndex<0)return;
                p.SetTone(tones[ToneChoices.SelectedIndex]);Render();
            };
            choices.Children.Add(ToneChoices);
            if(p.HasCustomPaint) {
                var original=(Newtonsoft.Json.Linq.JObject)p.Raw["theme"].DeepClone();
                Add(T("保留单卡自定义配色和图案","Keep individual colors and patterns"),true,true,
                    keep=>p.RestorePaint(original,keep));
            }
        }
        if(sweep||p.Organize) {
            if(!sweep)sortFiles=Add(T("整理勾选的文件和文件夹","Move checked files and folders"),Sort,canSort,v=>Sort=v);
            if(!canSort)choices.Children.Add(Text(reason??T("未能访问本地桌面，跳过整理。","Desktop unavailable. Sorting is off."),13,"#9E4725",false,5));
            else {
                if(!cloud&&!reuse)icons=Add(T("给新建文件夹配色","Color new folder icons"),Icons,true,v=>Icons=v);
                choices.Children.Add(Text(string.Join("   /   ",bins.Select(b=>b.Name)),13,Teal,true,9));
                if(auto)choices.Children.Add(Text(T("保留自动排列，位置由资源管理器决定。","Auto-arrange stays on. Explorer chooses the positions."),12,Gray,false,6));
            }
        }
        if(!sweep && p.Widgets && bins!=null && items.Count>0 && (p.Preferred.Contains("photo")||p.Fill.Contains("photo")||p.IsClassic)) {
            var candidates=items.Where(f=>!f.Folder && f.Eligible && f.Group=="images" &&
                new[]{"jpg","jpeg","png","bmp"}.Contains(Categories.Ext(f.Name)) && !IsPrivate(f.Name))
                .OrderByDescending(f=>f.Stamp).Take(5).ToArray();
            if(candidates.Length>0){
                var pics=Button(T("预览并勾选我的作品","Choose personal photos"),()=>SelectPhotos(candidates));
                pics.HorizontalAlignment=HorizontalAlignment.Left;
                pics.Margin=new Thickness(0,11,0,0);choices.Children.Add(pics);
            }
        }
        if(!sweep && p.Cards.Count>0)choices.Children.Add(Text(T($"含 {p.Cards.Count} 张本地 HTML 卡片。仅应用信任的方案。",$"{p.Cards.Count} local HTML card(s). Only use a plan you trust."),12,Gray,false,8));
        if((sweep||p.Organize) && canSort) {
            stack.Children.Add(Text(cloud?T("这是 OneDrive 桌面，移动会同步到其他设备。","This OneDrive desktop syncs changes to other devices."):
                T("文件会真正移动，项目内的路径和引用可能失效。","These are real moves. Paths and project links may break."),14,"#92451C",true));
            stack.Children.Add(Text(T("原文件夹整夹移动。取消勾选仍在使用的工程。退出会保留改动，撤销请从托盘选择「还原原桌面」。",
                "Folders move as units. Uncheck linked work. Quit keeps changes. Use Restore in the tray to undo."),13,Gray,false,4));
            bool shortcuts=entries.Any(f=>f.Eligible&&f.Shortcut);
            if(shortcuts)stack.Children.Add(Text(T("↗ 个人快捷方式默认保留。勾选时只移动快捷方式本身，程序不动。",
                "↗ Personal shortcuts start unchecked. Moving one leaves the program in place."),13,Gray,false,4));
            var header=new DockPanel{Margin=new Thickness(0,compact?7:12,0,5)};
            var quick=Row();DockPanel.SetDock(quick,Dock.Right);header.Children.Add(quick);
            if(shortcuts)Pair(quick,Button(T("选中快捷方式","Select shortcuts"),()=>SetAll(true,true),false,94));
            Pair(quick,Button(shortcuts?T("选中普通项","Select files"):T("全选","All"),()=>SetAll(true),false,59));
            Pair(quick,Button(T("全不选","None"),()=>SetAll(false),false,68));
            header.Children.Add(Text(T("本机整理清单","Local move list"),16,Ink,true));
            stack.Children.Add(header);
            rows=entries.Where(e=>e.Eligible).Select(e=>new ReviewRow(e,Update)).ToList();
            list=new DataGrid {AutoGenerateColumns=false,CanUserAddRows=false,CanUserDeleteRows=false,CanUserResizeRows=false,CanUserReorderColumns=false,
                HeadersVisibility=DataGridHeadersVisibility.Column,GridLinesVisibility=DataGridGridLinesVisibility.Horizontal,
                HorizontalGridLinesBrush=Paint.B("#EAECE8"),BorderBrush=Paint.B("#E5E7E4"),Background=Brushes.White,
                RowHeight=31,ColumnHeaderHeight=29,FontSize=13,IsReadOnly=false,MaxHeight=174,MinHeight=rows.Count==0?0:62,ItemsSource=rows,
                EnableRowVirtualization=true,SelectionUnit=DataGridSelectionUnit.Cell};
            var cc=new DataGridTemplateColumn {Header=T("移动","Move"),Width=61,CellTemplate=new DataTemplate()};
            var f=new FrameworkElementFactory(typeof(CheckBox));f.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
            f.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
            f.SetBinding(CheckBox.IsCheckedProperty,new Binding("Selected"){Mode=BindingMode.TwoWay,UpdateSourceTrigger=UpdateSourceTrigger.PropertyChanged});
            cc.CellTemplate.VisualTree=f;list.Columns.Add(cc);
            var names=new DataGridTextColumn {Header=T("桌面项目","Desktop item"),Binding=new Binding("Name"),IsReadOnly=true,MinWidth=185,Width=355};
            var cell=new Style(typeof(TextBlock));
            cell.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center));
            cell.Setters.Add(new Setter(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis));
            cell.Setters.Add(new Setter(FrameworkElement.ToolTipProperty,new Binding("Name")));
            names.ElementStyle=cell;list.Columns.Add(names);
            list.SizeChanged+=(_,e)=>names.Width=Math.Max(185,e.NewSize.Width-61-200-SystemParameters.VerticalScrollBarWidth-4);
            var dest=new DataGridTemplateColumn {Header=T("移入","Move into"),Width=200,CellTemplate=new DataTemplate()};
            var cb=new FrameworkElementFactory(typeof(ComboBox));
            cb.SetValue(ItemsControl.ItemsSourceProperty,bins.Select(b=>b.Name).ToArray());
            cb.SetBinding(ComboBox.SelectedItemProperty,new Binding("Destination"){Mode=BindingMode.TwoWay,UpdateSourceTrigger=UpdateSourceTrigger.PropertyChanged});
            dest.CellTemplate.VisualTree=cb;list.Columns.Add(dest);
            if(rows.Count!=0) stack.Children.Add(list);
            else stack.Children.Add(Text(T("没有可移动项目。继续会创建分类文件夹。","No eligible files. Continuing creates the category folders."),13,Gray));
            var left=entries.Where(e=>!e.Eligible).ToList();
            if(left.Count>0) {
                var details=new Expander {Header=T($"保留原位的项目 · {left.Count}",$"Kept in place · {left.Count}"),Margin=new Thickness(0,6,0,6)};
                details.Content=new ListBox {MaxHeight=130,ItemsSource=left.Select(f=>f.Name+"    ·    "+f.Reason).ToList()};
                stack.Children.Add(details);
            }
            stack.Children.Add(Text(T("公共桌面和系统图标始终留在原处。","Public Desktop items and system icons stay in place."),12,Gray,false,4));
        }
        changed.Tick+=(_,__)=>{changed.Stop();if(Window.IsVisible)Render();};
        Window.Closed+=(_,__)=>{changed.Stop();StopDemo();frame=null;};
        Window.PreviewKeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Escape)Window.Close();};
        Update();Render();
    }
    static bool IsPrivate(string x)=>System.Text.RegularExpressions.Regex.IsMatch(x,"证件|身份证|护照|合同|发票|住址|账单|费用|保单|体检|收款|银行卡|微信|二维码|QR|passport|invoice|private|screenshot|license|receipt|salary|ID.card|bank",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    public string Desktop;
    void SelectPhotos(Entry[] options) {
        if(string.IsNullOrEmpty(Desktop))return;
        var win=Shell(T("选择作品","Choose photos"),780,370);win.Owner=Window;
        var stack=new StackPanel {Margin=new Thickness(22)};win.Content=stack;
        stack.Children.Add(Text(T("只把勾选的作品放在桌面上","Only selected photos will appear on the desktop"),18,Ink,true));
        stack.Children.Add(Text(T("展示会持续到你取消。原图留在本机，文件被改动后停止展示。","These remain visible until removed. Originals stay local and edits stop display."),13,Gray,false,6));
        var thumbs=Row();thumbs.Margin=new Thickness(0,22,0,25);
        var selected=new Dictionary<CheckBox,AlbumEntry>();
        foreach(var entry in options){
            try {
                var full=Check.Join(Desktop,entry.Name);
                if(!Organizer.Unchanged(entry,full))continue;
                var image=Photos.Decode(full,264);if(image==null)continue;
                var label=new StackPanel();
                label.Children.Add(new Image{Source=image,Width=114,Height=129,Stretch=Stretch.UniformToFill});
                var title=Text(entry.Name,12,Ink,false,5);title.Width=114;title.MaxHeight=34;label.Children.Add(title);
                var c=new CheckBox{Content=label,Margin=new Thickness(0,0,9,0),IsChecked=Pictures.Any(p=>p.Path==full)};
                thumbs.Children.Add(c);selected[c]=AlbumEntry.From(full);
            }catch{}
        }
        stack.Children.Add(new ScrollViewer{Content=thumbs,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled});
        var use=Button(T("使用所选照片","Use selection"),()=>win.DialogResult=true,true);
        use.HorizontalAlignment=HorizontalAlignment.Right;stack.Children.Add(use);
        if(win.ShowDialog()!=true)return;
        Pictures=selected.Where(v=>v.Key.IsChecked==true).Select(v=>v.Value).ToList();
        Update();Render();
    }
    void SetAll(bool yes,bool shortcuts=false) {
        bulk=true;
        try{foreach(var row in rows)if(!yes || row.Shortcut==shortcuts)row.Selected=yes;}
        finally{bulk=false;Update();}
    }
    void Render() {
        changed.Stop();
        StopDemo();
        var picture=Replace?Requested:seen;
        int w=existing==null?1440:(int)Math.Min(1920,ScreenInfo.W);
        int h=existing==null?810:(int)Math.Max(320,w*ScreenInfo.H/ScreenInfo.W);
        var ignore=new HashSet<string>(entries.Where(e=>Sort && e.Eligible && e.Selected).Select(e=>e.Name),Disk.Names);
        var areas=new List<Box>();
        Box? work=null;
        if(existing!=null) {
            var screen=ScreenInfo.Work;
            double k=w/ScreenInfo.W;
            work=new Box(screen.X*k,screen.Y*k,screen.W*k,screen.H*k);
            if(Sort)foreach(var b in bins)ignore.Add(b.Name);
            foreach(var r in existing.Other.Concat(existing.Local.Where(i=>!ignore.Contains(i.Key)).Select(i=>i.Value)))
                areas.Add(new Box(r.X*k,r.Y*k,r.W*k,r.H*k));
        }
        var selected=(sweep||edit!=EditKind.Setup?profile.Album:Pictures).FirstOrDefault(a=>a.Valid());
        var photo=selected==null?null:Photos.Decode(selected.Path,420);
        preview.Source=Preview.Image(w,h,profile,picture,Sort?bins.Select(b=>b.Name).ToArray():null,null,areas,photo,work,
            Replace?requestedMountain:isMountain,observed:value=>Sample=value,review:(layout,render)=>{Proposed=layout;frame=render;});
        if(paletteNote!=null) {
            var plan=profile.Plan;
            string origin=Sample.Source switch {
                "fallback"=>T("未读取到壁纸，灰底仅为示意。","No readable wallpaper. Gray is a placeholder."),
                "system-color"=>T("已读取系统背景色。","Using the system background color."),
                "mountain"=>T("已识别阿方山景。","AFang’s mountains detected."),
                _=>T("已读取壁纸。","Wallpaper sampled.")
            };
            string color=Sample.Resolve(plan) switch {
                "coast"=>T("海岸","Coast"),"night"=>T("深蓝","Night blue"),"grove"=>T("林绿","Grove"),
                "sunrise"=>T("暖阳","Sunrise"),_=>T("中性灰蓝","Neutral blue-gray")
            };
            bool matched=plan.Mode=="create" && plan.Tone=="auto" && Sample.Tint!=null && !Sample.Mountain;
            paletteNote.Text=origin+"  "+(matched?T("按画面取色","Matched to the background"):T("基础配色 · ","Base palette · ")+color)
                +(plan.HasCustomPaint?T(" · 单卡设置优先"," · Individual styles take priority"):"");
        }
        ShowPlacement();
        OnChange?.Invoke();
    }
    void Update() {
        if(bulk)return;
        if(Window.IsVisible && existing!=null){changed.Stop();changed.Start();}
        if(list!=null)list.IsEnabled=Sort;
        if(icons!=null)icons.IsEnabled=Sort;
        int n=Sort?entries.Count(e=>e.Eligible&&e.Selected):0;
        stats.Text=Sort?T($"移入 {n} 项  ·  保留 {entries.Count-n} 项",$"Move {n}  ·  Leave {entries.Count-n}"):
            T("不移动文件","No file moves");
        if(Pictures.Count>0)stats.Text+=T($"  ·  展示 {Pictures.Count} 张照片",$"  ·  Show {Pictures.Count} photos");
        if(edit==EditKind.Setup || colorsOnly)apply.IsEnabled=sweep?n>0:Sort||profile.Plan.Sky||profile.Plan.Widgets;
    }
}
