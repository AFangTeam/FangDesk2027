using System;
using Newtonsoft.Json.Linq;

namespace FangDesk;

internal sealed class Palette {
    internal string Paper,Wash,Ink,Accent,Sun,Back,Mid,Fore,Pattern="ridges";
    public Palette(string paper,string wash,string ink,string accent,string sun,string back,string mid,string fore) {
        Paper=paper;Wash=wash;Ink=ink;Accent=accent;Sun=sun;Back=back;Mid=mid;Fore=fore;
    }
    internal static Palette For(Plan plan,WallpaperSample sample,string key=null) {
        // Color is derived from actual pixels only for adaptation. User choices win last.
        var tint=plan.Mode=="create" && plan.Tone=="auto" && !sample.Mountain?sample.Tint:null;
        return Make(sample.Resolve(plan),key==null?null:plan.Styles[key],tint);
    }
    public static Palette Make(string tone,JToken style=null,double[] tint=null) {
        var p=tone switch {
            "night"=>new Palette("#243652","#141F33","#F0F7FF","#A1DEFF","#DBEAFF","#436684","#315578","#0D2540"){Pattern="orbit"},
            "coast"=>new Palette("#FBFFFE","#CBE7EC","#173D54","#21748A","#E7F8FF","#8DC1C8","#307987","#1E5379"){Pattern="waves"},
            "grove"=>new Palette("#FFFDF0","#DDE9D1","#193F39","#366F58","#FFE299","#9EBA92","#528C7B","#284A43"),
            "sunrise"=>new Palette("#FFFCF5","#FAE7CD","#392526","#9E4B24","#FFF0BE","#F2A764","#DB6F51","#68334E"),
            _=>new Palette("#F3F6F9","#D8E1EA","#243344","#365974","#E2EAF4","#7791AA","#456178","#253F58"){Pattern="plain"}
        };
        if(tint!=null) {
            // Constrain the luminance range instead of putting text on the raw average color.
            string tintAt(int floor,int span) {
                int c(int channel)=>floor+(int)Math.Round(span*tint[channel]);
                return $"#{c(0):X2}{c(1):X2}{c(2):X2}";
            }
            bool dark=tone=="night";
            p.Paper=dark?tintAt(31,43):tintAt(245,9);
            p.Wash=dark?tintAt(16,30):tintAt(206,37);
            p.Ink=dark?tintAt(243,12):tintAt(20,32);
            p.Accent=dark?tintAt(171,83):tintAt(15,67);
            p.Sun=tintAt(218,36);p.Back=tintAt(66,52);
            p.Mid=tintAt(42,66);p.Fore=tintAt(19,50);
            if(tone=="neutral")p.Pattern="plain";
        }
        if(style!=null) {
            p.Paper=(string)style["paper"]?[0]??p.Paper;p.Wash=(string)style["paper"]?[1]??p.Wash;
            p.Ink=(string)style["ink"]??p.Ink;p.Accent=(string)style["accent"]??p.Accent;
            p.Pattern=(string)style["pattern"]??p.Pattern;
        }
        return p;
    }
}
