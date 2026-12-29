using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using static FangDesk.Check;
using static FangDesk.L;

namespace FangDesk;

internal enum EditKind { Setup, Colors, Widgets, Sun }

internal sealed partial class Plan {
    // A failed/declined picture replacement must not silently turn the requested sun into a glint.
    internal bool WantsSun => Sky && (Motif=="sun" || Motif=="auto" &&
        (Wall=="mountain" || IsClassic && Action=="focus"));
    internal string LinkedTool => Action switch {
        "progress"=>"wishes","plan"=>"hour","water" or "rest" or "habit"=>Action,_=>null
    };
    internal Plan SunsetDraft() {
        That(Sky,T("此方案没有时钟，请先启用壁纸互动。","Enable the clock before adding the sunset."));
        var copy=(JObject)Raw.DeepClone();
        copy["mode"]=Mode;copy["wallpaper"]="mountain";copy["organize"]="later";
        // A utility supplied by the old click binding should still be a visible card.
        if(LinkedTool!=null && Widgets)
            copy["tools"]=new JArray(ToolOrder().Where(k=>Tools.Split(' ').Contains(k)));
        copy["motif"]="sun";copy["action"]="focus";
        copy.Remove("target");copy.Remove("skyLines");
        return ForReview(copy);
    }
    internal string[] WidgetOrder(bool hasPhotos) {
        var keys=ToolOrder();
        if(IsClassic && Cards.Count==0 && Scope=="all" && LinkedTool==null) {
            if(Raw["tools"]==null && Fill.Length==0)
                keys=new[]{"calendar","hour","wishes","year",hasPhotos?"photo":"resume"};
            // An explicit wishes card is already part of the chosen order. Do not
            // promote it above the calendar when swapping a different card.
            else if(Preferred.Contains("wishes"))
                keys=Preferred.Concat(Fill).ToArray();
        }
        if(!hasPhotos && keys.Contains("photo") && !keys.Contains("resume") && Fill.Length==0)
            keys=keys.Select(s=>s=="photo"?"resume":s).ToArray();
        var omit=Raw["layout"]?["omit"]?.Values<string>().ToArray()??Array.Empty<string>();
        return keys.Where(key=>!omit.Contains(key) && (hasPhotos||key!="photo") &&
            (key!="milestone"||Raw["milestone"]!=null)).Distinct().ToArray();
    }
    internal string[] NativeWidgets(bool hasPhotos) =>
        WidgetOrder(hasPhotos).Where(key=>Tools.Split(' ').Contains(key)).ToArray();

    // The editor is a new, no-move profile. It never rewrites the live JSON or HTML.
    internal Plan WithWidgets(IEnumerable<string> choice,bool hasPhotos) {
        That(Widgets,"This profile has no widget chapter");
        var wanted=choice.Distinct().ToArray();
        That(wanted.All(k=>Tools.Split(' ').Contains(k)) && (!wanted.Contains("photo")||hasPhotos) &&
            (!wanted.Contains("milestone")||Raw["milestone"]!=null),"Missing widget or source");
        That(LinkedTool==null || wanted.Contains(LinkedTool),"Keep the tool bound to the wallpaper");
        var prior=WidgetOrder(hasPhotos);
        That(wanted.Length>0 || Sky || prior.Any(k=>Cards.Any(c=>c.File==k)),"Keep one visible widget");
        var copy=EditDraft().Raw;
        copy["tools"]=new JArray(wanted);
        // The chooser controls the entire native list, including tools supplied as fill.
        copy["fill"]=new JArray();
        var layout=(JObject)copy["layout"]??new JObject();
        var hidden=layout["omit"]?.Values<string>().Where(k=>!wanted.Contains(k)).ToList()??new List<string>();
        if(Scope=="all"&&!wanted.Contains("wishes")&&!hidden.Contains("wishes"))hidden.Add("wishes");
        if(hidden.Count>0)layout["omit"]=new JArray(hidden);
        else layout.Remove("omit");
        if(layout.HasValues)copy["layout"]=layout;else copy.Remove("layout");
        return ForReview(copy);
    }
}

internal static class WallpaperPolicy {
    // GetStatus describes slideshows. DSS_ENABLED by itself is not a static-image requirement.
    // If the bit is off, only a known picture setting may qualify, subject to decode and backup.
    internal static string Block(int? backgroundType,uint status,int position,bool localPicture) {
        if((status&4)!=0)return "remote";
        if((status&2)!=0)return "slideshow";
        if((status&~7u)!=0)return "unknown";
        if(position==1||position==5)return "tile-span";
        if(position<0||position>5)return "unknown";
        if(backgroundType.HasValue && backgroundType.Value!=0)return "managed";
        if(status==0 && !backgroundType.HasValue)return "unknown";
        return localPicture?null:"unreadable";
    }
    internal static string Reason(string reason)=>reason switch {
        "remote"=>T("当前是远程会话。","This is a remote session."),
        "slideshow"=>T("当前使用幻灯片。","The current background is a slideshow."),
        "tile-span"=>T("当前使用平铺或跨屏。","The current background is tiled or spanned."),
        "managed"=>T("系统没有使用普通图片模式。","Windows is not in picture mode."),
        "solid"=>T("系统没有返回壁纸文件。","Windows did not return an image file."),
        "unreadable"=>T("无法读取可备份的本机原图。","No readable local picture to back up."),
        "recovery"=>T("上一次还原记录与当前壁纸不一致。","The recovery record does not match this wallpaper."),
        _=>T("无法确认当前壁纸能安全还原。","Cannot verify that the current wallpaper can be restored.")
    };
    internal static string Scene(bool requested,bool mountain,bool clock,bool sun) =>
        !requested?"other":!clock||!sun?"needs-space":mountain?"mountain-sun":"sun-only";
}
