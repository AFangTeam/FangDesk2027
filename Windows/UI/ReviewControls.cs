using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using static FangDesk.UI;
using static FangDesk.L;

namespace FangDesk;

internal sealed partial class Review {
    readonly EditKind edit;
    internal Layout Proposed { get; private set; }
    internal string ProposedScene => WallpaperPolicy.Scene(profile.Plan.WantsSun,Sample.Mountain,
        Proposed.Clock.Shown,Proposed.Art.Shown && Proposed.Mark=="sun");
    readonly DispatcherTimer demo=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(50)};
    readonly Stopwatch elapsed=new Stopwatch();
    internal readonly Dictionary<string,CheckBox> Widgets=new Dictionary<string,CheckBox>();
    TextBlock widgetNote,sceneNote;
    Button trySun;
    DateTime demoOrigin;
    Func<Moments,ImageSource> frame;
    ImageSource still;
    string TryTitle => SystemParameters.ClientAreaAnimation?T("日落预演 · 12 秒","Preview sunset · 12s"):
        T("查看专注结束画面","Preview the finale");
    void AddSunDemo(StackPanel panel) {
        sceneNote=Text("",13,Teal,true,10);
        trySun=Button(TryTitle,ToggleDemo);
        trySun.Margin=new Thickness(0,8,0,0);
        trySun.HorizontalAlignment=HorizontalAlignment.Left;
        panel.Children.Add(sceneNote);
        panel.Children.Add(trySun);
        demo.Tick+=(_,__)=> {
            double time=elapsed.Elapsed.TotalSeconds;
            if(time>=12){StopDemo();return;}
            ShowDemo(Math.Min(1,time/9));
        };
    }
    void ToggleDemo() {
        if(still!=null){StopDemo();return;}
        if(frame==null)return;
        still=preview.Source;demoOrigin=DateTime.Now;
        trySun.Content=T("返回布局预览","Return to layout");
        if(!SystemParameters.ClientAreaAnimation){ShowDemo(1);return;}
        elapsed.Restart();ShowDemo(0);demo.Start();
    }
    internal void ShowDemo(double progress) {
        preview.Source=frame(Moments.Demonstration(demoOrigin==default?DateTime.Now:demoOrigin,profile.Plan.Minutes,progress));
    }
    void StopDemo() {
        demo.Stop();elapsed.Reset();
        if(still!=null){preview.Source=still;still=null;}
        if(trySun!=null)trySun.Content=TryTitle;
    }
    void AddWidgets(StackPanel panel) {
        var source=profile.Plan;
        bool photos=profile.Pictures.Count>0;
        var selected=source.NativeWidgets(photos).ToList();
        if(source.LinkedTool!=null && !selected.Contains(source.LinkedTool))selected.Add(source.LinkedTool);
        panel.Children.Add(Text(T("勾选要显示的组件，取消勾选只会隐藏。","Check the tools to display. Unchecking hides them."),14,Ink,true,10));
        var grid=new UniformGrid{Columns=2,Margin=new Thickness(0,5,0,0)};
        foreach(var key in Plan.Tools.Split(' ')) {
            bool available=(key!="photo"||photos)&&(key!="milestone"||source.Raw["milestone"]!=null);
            bool keep=source.LinkedTool==key;
            string title=Tiles.Title(key);
            var box=new CheckBox{IsChecked=selected.Contains(key),IsEnabled=available && !keep,
                Content=Text(title,13,Ink),VerticalContentAlignment=VerticalAlignment.Center,
                Margin=new Thickness(0,7,5,5)};
            System.Windows.Automation.AutomationProperties.SetName(box,title);
            box.Click+=(_,__)=> {
                var before=selected.ToArray();
                if(box.IsChecked==true)selected.Add(key);else selected.Remove(key);
                try {
                    profile.Plan=source.WithWidgets(selected,photos);
                }catch(System.IO.InvalidDataException) {
                    selected=before.ToList();box.IsChecked=selected.Contains(key);
                    widgetNote.Text=T("请保留至少一个组件。","Keep at least one widget.");return;
                }
                Update();Render();
            };
            grid.Children.Add(box);Widgets[key]=box;
        }
        panel.Children.Add(grid);
        panel.Children.Add(Text(T("关联壁纸动作的卡片会保留。相册和重要日子需要先有照片或日期。",
            "Linked tools stay on. Photos and milestones require a selection or date."),12,Gray,false,8));
        widgetNote=Text("",13,Teal,true,9);panel.Children.Add(widgetNote);
    }
    void ShowPlacement() {
        if(sceneNote!=null) {
            bool sun=Proposed.Art.Shown && Proposed.Mark=="sun";
            trySun.IsEnabled=sun;
            string result=ProposedScene=="sun-only"?T("保留现有背景，单独启用太阳。","Use the sun on the current wallpaper. "):"";
            sceneNote.Text=ProposedScene!="needs-space"?result+T($"点太阳或时钟开始 {profile.Plan.Minutes} 分钟专注。预演不会启动计时。",
                $"Click the sun or clock for {profile.Plan.Minutes} minutes of focus. Preview does not start the timer."):
                sun?T("太阳可用。时钟位置被挡住了，请移开中上方图标再检测。","The sun fits. Clear the upper center to make room for the clock."):
                T("太阳位置不足。请移开中上方图标，再重新检测位置。","Make room in the upper center for the sun, then refresh the layout.");
        }
        if(edit==EditKind.Sun) {
            apply.Content=Replace?T("应用山景和太阳","Apply mountains and sun"):
                isMountain?T("启用太阳专注","Enable sun focus"):T("只启用太阳","Enable sun only");
            apply.IsEnabled=Proposed.Art.Shown && Proposed.Mark=="sun";
        }
        if(widgetNote!=null) {
            var selected=Widgets.Where(w=>w.Value.IsChecked==true).Select(w=>w.Key).ToArray();
            var missing=selected.Except(Proposed.Tiles.Select(t=>t.Key)).Select(Tiles.Title).ToArray();
            widgetNote.Text=missing.Length==0?
                T($"预计显示 {selected.Length} 个内置组件。",$"{selected.Length} built-in widgets fit."):
                T("暂时放不下，先腾出侧边空间或取消勾选其他组件。","Free some space at the sides or uncheck another tool. ")+
                    string.Join(" · ",missing);
            bool any=Proposed.Tiles.Count>0 || Proposed.Clock.Shown || Proposed.Art.Shown;
            apply.IsEnabled=any && missing.Length==0;
        }
    }
}
