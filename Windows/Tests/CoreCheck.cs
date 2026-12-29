using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;

namespace FangDesk;
internal static class CoreCheck {
    internal static int Passed;
    internal static void Assert(bool ok,string label) {
        if(!ok)throw new ApplicationException(label);
        Passed++;
    }
    internal static void Reject(Action act,string label) {
        try {act();}catch(Exception e) when(e is InvalidDataException||e is Newtonsoft.Json.JsonException||e is OverflowException||e is IOException){Passed++;return;}
        throw new ApplicationException(label);
    }
    static void Recipes(string repo) {
        string ex=Path.Combine(repo,"Example");
        foreach(var name in "Classic Adaptive Writer Photographer Tailored Creative Surprise PaperPlane CallHome".Split(' ')) {
            var p=Plan.Read(Disk.Json(Path.Combine(ex,name+".json")));
            foreach(var card in p.Cards) {
                var html=HtmlCard.Document(card.Load(ex,ex));
                Assert(html.Contains("default-src 'none'") && html.Contains("window.chrome.webview"),"card policy");
                if(name=="PaperPlane")Assert(html.Contains("留几分钟给自己") && p.HasArt && p.Target==card.File,"paper plane");
            }
            Assert(p.Folders==(name!="CallHome"),"folder scope "+name);
        }
        var a=Plan.Initial("create");a["theme"]=Disk.Json(Path.Combine(ex,"Theme.json"));
        Assert(Plan.Read(a).Styles.Count==5,"shared theme");
        var c=Disk.Parse(@"{""template"":""Letter"",""data"":{""title"":""Fold"",""lines"":[""</script>$&""]}}");
        Assert(HtmlCard.Read(c).Load(ex,ex).Contains(@"\u003c/script\u003e$\u0026"),"literal recipe data");
        foreach(var s in new[]{@"{""mode"":""none""}",@"{""motif"":""lantern""}",@"{""wallpaper"":""../""}",
            @"{""mode"":""gift"",""cards"":[{""file"":""../file.html""}]}",
            @"{""action"":""card"",""target"":""X.html""}",@"{""minutes"":0}",@"{""mode"":""gift"",""mode"":""classic""}",
            @"{""motif"":""ink"",""skyLines"":[[[0,0],[1,101]]]}",@"{""folders"":[{""name"":""a""},{""name"":""b""},{""name"":""A""}]}",
            @"{""layout"":{""basis"":[90,90],""reserved"":[[20,20,90,90]]}}", @"{""target"":""cmd.exe"",""action"":""shell""}"})
            Reject(()=>Plan.Read(Disk.Parse(s)),"invalid input accepted");
        foreach(var leaf in new[]{"../file","a/b","a\\b","NUL","COM2.lnk","x:stream","folder.","PRN","A?","lpt9","x ",".hidden","desktop.ini","foo\u202eexe"})
            Assert(!Check.Leaf(leaf),"forbidden leaf");
        var p0=Plan.Read(Plan.Initial("classic"));
        var groups=Categories.Groups.Split(' ');
        for(int mask=0;mask<512;mask++) {
            var items=groups.Where((_,i)=>(mask&(1<<i))!=0).Select(t=>new Entry{Name="Item",Group=t}).ToList();
            var bins=Categories.Choose(p0,items,new[]{"Projects","个人项目"});
            Categories.Match(items,bins);
            Assert(bins.Length>=3 && bins.Length<=5 && bins.All(x=>Check.Leaf(x.Name)) && bins.Select(b=>b.Name).Distinct().Count()==bins.Length &&
               items.All(f=>bins.Count(x=>x.Name==f.Destination)==1),"family routing");
            if(items.Count>=3 && items.Count<=5 && items.All(v=>v.Group!="other"))
                Assert(items.Select(v=>v.Destination).Distinct().Count()==items.Count,"distinct useful category labels");
        }
    }
    static void Colors(string repo) {
        var create=Plan.ForReview(Plan.Initial("create"));
        var classic=Plan.ForReview(Plan.Initial("classic"));
        Assert(!create.IsClassic && create.Wall=="keep" && create.Tone=="auto","choice two stays independent");
        Assert(classic.IsClassic && classic.Wall=="mountain","choice one stays classic");
        Reject(()=>Plan.ForReview(new JObject{["wallpaper"]="keep"}),"agent plan silently became classic");
        Assert(Plan.Read(new JObject()).IsClassic,"old installed plan remains readable");
        var missing=new WallpaperSample();
        Assert(missing.Source=="fallback" && !missing.HasImage && missing.Resolve(create)=="neutral","unknown is not a warm photo");
        Assert(missing.Resolve(classic)=="sunrise" && !missing.Mountain && missing.ColorSource(classic)=="classic","classic styling does not imply a verified mountain");
        var original=new WallpaperSample {Mountain=true,Width=1,Height=1,Bgra=new byte[]{68,48,36,255}};
        Assert(original.Resolve(classic)=="sunrise" && original.Source=="mountain","verified original");
        Assert(Palette.Make(missing.Resolve(create)).Pattern=="plain","no fallback ridges");
        foreach(var item in new[]{(36,48,68,"night"),(94,180,228,"coast"),(122,120,232,"coast"),
            (175,175,175,"neutral"),(55,139,96,"grove"),(251,161,121,"sunrise")}) {
            var (r,g,b,tone)=item;
            var color=WallpaperSample.FromColor((uint)(r | g<<8 | b<<16));
            var image=new WallpaperSample {Width=1,Height=1,Bgra=new byte[]{(byte)b,(byte)g,(byte)r,255}};
            image.Analyze();
            Assert(color.Source=="system-color" && !color.HasImage && color.Background==$"#{r:X2}{g:X2}{b:X2}","system COLORREF");
            Assert(image.Source=="wallpaper" && image.HasImage && color.Resolve(create)==tone && image.Resolve(create)==tone,"auto "+tone);
        }
        var navy=WallpaperSample.FromColor(0x443024);
        var indigo=WallpaperSample.FromColor(0x442524);
        var navyColors=Palette.For(create,navy);var indigoColors=Palette.For(create,indigo);
        Assert(navy.Tone==indigo.Tone && navyColors.Paper!=indigoColors.Paper && navyColors.Accent!=indigoColors.Accent,
            "distinct blue backgrounds produce distinct hues in auto");
        var fixedNight=create.EditDraft();fixedNight.SetTone("night");
        Assert(Palette.For(fixedNight,navy).Paper==Palette.For(fixedNight,indigo).Paper &&
            Palette.For(fixedNight,navy).Accent==Palette.For(fixedNight,missing).Accent,"stable manual night");
        Assert(Palette.For(create,original).Paper==Palette.Make("sunrise").Paper &&
            Palette.For(create,missing).Paper==Palette.Make("neutral").Paper,"no sampling of the placeholder");
        var demo=Plan.ForReview(Disk.Json(Path.Combine(repo,"Windows","Examples","Night.json")));
        var custom=demo.EditDraft();custom.SetTone("auto");
        Assert(Palette.For(custom,indigo,"calendar").Paper=="#263E5C" &&
            Palette.For(custom,indigo,"calendar").Accent=="#9BD9FF" &&
            Palette.For(custom,indigo,"calendar").Pattern=="orbit","card override outranks wallpaper hue");
        Assert(demo.Mode=="create" && demo.Wall=="keep" && !demo.Organize && demo.Sky && demo.Widgets &&
            demo.Cards.Count==0 && demo.HasCustomPaint && demo.Tone=="night","blue plan with no moves");
        foreach(var sample in new[]{missing,original,WallpaperSample.FromColor(0x443024)}) {
            Assert(sample.ColorSource(demo)=="manual" && sample.Resolve(demo)=="night","explicit tone wins");
            foreach(var key in new[]{"calendar","hour","year","wishes"}) {
                var p=Palette.For(demo,sample,key);
                Assert(p.Pattern!="ridges" && Convert.ToInt32(p.Paper.Substring(5,2),16)>
                    Convert.ToInt32(p.Paper.Substring(1,2),16),"blue "+key);
            }
        }
        var raw=(JObject)demo.Raw.DeepClone();
        var copy=demo.EditDraft();
        var old=(JObject)copy.Raw["theme"].DeepClone();
        copy.SetTone("coast");copy.RestorePaint(old,false);
        var reopened=Plan.ForReview(copy.Raw);
        Assert(!reopened.HasCustomPaint && reopened.Tone=="coast" && (string)reopened.Styles["hour"]["side"]=="right",
            "recolor without losing layout");
        copy.RestorePaint(old,true);
        Assert(copy.HasCustomPaint && JToken.DeepEquals(demo.Raw,raw),"preview is isolated and reversible");
        var noMoves=classic.EditDraft();
        Assert(noMoves.Wall=="keep" && !noMoves.Organize && classic.Organize && classic.Wall=="mountain",
            "restyle never replays wallpaper or folders");
        Reject(()=>copy.SetTone("invalid"),"unknown manual color");
    }
    static void Recovery(string repo) {
        var classic=Plan.ForReview(Plan.Initial("classic"));
        var adaptive=Plan.ForReview(Plan.Initial("create"));
        var empty=new WallpaperSample();
        var navy=WallpaperSample.FromColor(0x443024);
        var real=new WallpaperSample{Mountain=true};
        var screen=new Box(0,0,1440,852);
        Layout Show(Plan p,WallpaperSample sample,params Box[] used) =>
            Layout.Make(p,sample,1440,900,screen,used,false);
        foreach(var view in new[]{empty,navy,real}) {
            var scene=Show(classic,view);
            Assert(scene.Clock.Shown && scene.Art.Shown && scene.Mark=="sun","classic keeps an interactive sun");
            Assert(WallpaperPolicy.Scene(classic.WantsSun,view.Mountain,true,true)==
                (view.Mountain?"mountain-sun":"sun-only"),"do not report the mountain without evidence");
        }
        Assert(!adaptive.WantsSun && empty.Pick(adaptive)=="glint","adaptive choice stays independent");
        var custom=Plan.ForReview(new JObject{["mode"]="classic",["motif"]="moon"});
        Assert(!custom.WantsSun && Show(custom,empty).Mark=="moon","explicit motif has priority");
        var narrow=new Box(690,0,60,400);
        var partial=Show(classic,empty,narrow);
        Assert(!partial.Clock.Shown && partial.Art.Shown && partial.Mark=="sun" && !partial.Art.Hits(narrow),
            "sun can move when center clock is blocked");
        var blocked=Show(classic,empty,screen);
        Assert(!blocked.Clock.Shown && !blocked.Art.Shown && blocked.Mark=="none" &&
            WallpaperPolicy.Scene(true,true,false,false)=="needs-space","no fake success in occupied space");
        Assert(WallpaperPolicy.Scene(false,false,false,false)=="other","unrelated interaction");
        foreach(int position in new[]{0,2,3,4})foreach(uint status in new uint[]{0,1}) {
            Assert(WallpaperPolicy.Block(0,status,position,true)==null,"known static picture");
            Assert(WallpaperPolicy.Block(0,status,position,false)=="unreadable","no readable image");
            Assert(WallpaperPolicy.Block(1,status,position,true)=="managed","unknown background providers stay untouched");
        }
        Assert(WallpaperPolicy.Block(null,0,4,true)=="unknown","unknown mode requires a backup-safe source");
        Assert(WallpaperPolicy.Block(0,2,4,true)=="slideshow" && WallpaperPolicy.Block(0,3,4,true)=="slideshow","slideshows");
        Assert(WallpaperPolicy.Block(0,5,4,true)=="remote" && WallpaperPolicy.Block(0,8,4,true)=="unknown","remote or unknown");
        foreach(int position in new[]{-1,1,5,6})Assert(WallpaperPolicy.Block(0,1,position,true)!=null,"unsupported position");
        var before=classic.Raw.ToString();
        var list=classic.NativeWidgets(false);
        Assert(list.SequenceEqual(new[]{"calendar","hour","wishes","year","resume"}) &&
            classic.NativeWidgets(true).Contains("photo"),"existing album and default cards");
        var swap=classic.WithWidgets(list.Except(new[]{"resume"}).Append("water"),false);
        Assert(swap.NativeWidgets(false).SequenceEqual(new[]{"calendar","hour","wishes","year","water"}),
            "swapping the last card preserves the other four in order");
        var customMountain=Plan.ForReview(new JObject{["mode"]="create",["wallpaper"]="mountain"});
        Assert(customMountain.EditDraft().WantsSun && customMountain.EditDraft().Wall=="keep","preserve the requested interaction on later edits");
        var changed=classic.WithWidgets(list.Except(new[]{"resume","wishes"}).Append("water"),false);
        Assert(changed.NativeWidgets(false).OrderBy(k=>k).SequenceEqual(new[]{"calendar","hour","water","year"}) &&
            changed.Wall=="keep" && !changed.Organize && changed.WantsSun && classic.Raw.ToString()==before,
            "swap utility and explicitly uncheck goals without changing the original");
        var again=changed.WithWidgets(list,true);
        Assert(again.NativeWidgets(true).Contains("wishes") && !again.NativeWidgets(true).Contains("water"),"show goals again");
        Reject(()=>classic.WithWidgets(new[]{"photo"},false),"no unselected photos");
        Reject(()=>classic.WithWidgets(new[]{"milestone"},true),"no missing dates");
        var linked=Plan.ForReview(new JObject{["mode"]="classic",["action"]="water"});
        Assert(linked.NativeWidgets(false).Contains("water"),"keep wallpaper-linked tools");
        Assert(linked.SunsetDraft().NativeWidgets(false).Contains("water"),"sun does not drop a previously linked utility");
        Reject(()=>linked.WithWidgets(list,false),"do not break wallpaper link");
        var paper=Plan.ForReview(Disk.Json(Path.Combine(repo,"Example","PaperPlane.json")));
        var preserve=paper.WithWidgets(new[]{"habit","hour"},false);
        Assert(preserve.Target==paper.Target && preserve.WidgetOrder(false).Contains("Letter.html") &&
            JToken.DeepEquals(preserve.Goals,paper.Goals) && !preserve.Organize,"keep linked HTML and wishes data");
        var sun=paper.SunsetDraft();
        Assert(sun.WantsSun && sun.Wall=="mountain" && sun.Action=="focus" && sun.Target==null && !sun.Organize &&
            sun.Cards.Count==paper.Cards.Count && paper.Action=="card" && JToken.DeepEquals(paper.Goals,sun.Goals),
            "sun edit changes only interaction and wallpaper request");
        Assert(sun.EditDraft().WantsSun && sun.EditDraft().Wall=="keep","sun-only result requests no future replacement");
        foreach(string name in new[]{"Sun","SunWater"}) {
            var p=Plan.ForReview(Disk.Json(Path.Combine(repo,"Windows","Examples",name+".json")));
            var keys=Show(p,empty).Tiles.Select(t=>t.Key).ToArray();
            Assert(!p.Organize && p.Wall=="keep" && p.Minutes==25 && p.WantsSun && keys.Length==5 &&
                keys.Contains(name=="Sun"?"resume":"water"),"shipped-compatible example "+name);
        }
        var origin=new DateTime(2027,1,1,9,0,0);
        var current=new Moments{Now=origin};
        current.Start(25);current.Tick(origin.AddMinutes(1));current.Toggle();
        Assert(Moments.Demonstration(origin,25,0).SunProgress==0 &&
            Math.Abs(Moments.Demonstration(origin,25,.5).SunProgress-.5)<.0001,"isolated sunset start and midpoint");
        var end=Moments.Demonstration(origin,25,1);
        Assert(end.Finish && end.SunProgress==1 && !end.Focus && current.Focus && current.PausedAt!=null &&
            current.Remaining==1440,"preview cannot seek a live paused focus session");
        end.Tick(end.Now.AddSeconds(35));
        Assert(!end.Finish && end.SunProgress==0,"sun returns after finale");
    }
    static void Geometry(string repo) {
        string ex=Path.Combine(repo,"Example");
        foreach(string choice in "Classic Writer PaperPlane Photographer Creative Surprise".Split(' ')) {
            var p=Plan.Read(Disk.Json(Path.Combine(ex,choice+".json")));
            foreach(var d in new[]{(1024,640),(1280,720),(1366,768),(1536,864),(1920,1080),(2560,1440),(3440,1440),(1080,1920)}) {
                int w=d.Item1,h=d.Item2;
                foreach(int offset in new[]{0,56,-56})foreach(bool left in new[]{false,true}) {
                    var available=new Box(Math.Max(0,offset),0,w-Math.Abs(offset),h-48);
                    var used=left?new[]{new Box(0,0,98,h-48),new Box(w-220,25,220,182)}:Array.Empty<Box>();
                    var r=Layout.Make(p,new WallpaperSample{Mountain=p.Wall=="mountain"},w,h,available,used,false);
                    Assert(r.Clock.Shown && r.Clock.CX==w*.5,"center at "+w);
                    var frames=r.Frames().ToArray();
                    Assert(frames.All(b=>b.Inside(available) && !used.Any(a=>a.Hits(b))),"work area and occupied positions");
                    Assert(frames.Select((f,i)=>!frames.Skip(i+1).Any(a=>a.Hits(f))).All(b=>b),"no overlap");
                    if(!left && offset==0 && w>=1280 && w<3000) {
                        Assert(r.Art.Shown,choice+" independent mark");
                        Assert(r.Tiles.Any(t=>t.Side=="left") && r.Tiles.Any(t=>t.Side=="right"),choice+" side balance");
                        if(p.Target!=null)Assert(r.Tiles.Any(t=>t.Key==p.Target),"kept action target");
                    }
                    for(int n=3;n<=5;n++) {
                        var boxes=Layout.FolderRow(n,available,82,96,used);
                        Assert(boxes.Length==n && boxes.All(b=>b.Inside(available) && !used.Any(u=>u.Hits(b))),"folder row");
                    }
                }
            }
        }
        var all=Plan.Read(Plan.Initial("classic"));
        var full=Layout.Make(all,new WallpaperSample(),1366,768,new Box(0,0,1366,726),new[]{new Box(0,0,1366,726)},false);
        Assert(!full.Frames().Any(),"do not cover a full desktop");
    }
    static void Shortcuts(string root) {
        var desktop=Path.Combine(root,"shortcut-offer","Desk");
        var store=Path.Combine(root,"shortcut-offer","Local");
        Directory.CreateDirectory(desktop);
        foreach(var name in new[]{"mail.lnk","guide.url","app.exe","work.txt"})
            File.WriteAllText(Path.Combine(desktop,name),"synthetic "+name);
        var rows=Categories.Scan(desktop,Array.Empty<string>(),offerShortcuts:true);
        Assert(rows.Count(f=>f.Selected)==1 && rows.Where(f=>f.Shortcut).All(f=>f.Eligible&&!f.Selected),"personal shortcuts opt in");
        Assert(!rows.Single(f=>f.Name=="app.exe").Eligible,"applications stay protected");
        var bins=Categories.Choose(Plan.Read(Plan.Initial("classic")),rows,rows.Select(f=>f.Name));
        Categories.Match(rows,bins);
        var selected=rows.Single(f=>f.Name=="mail.lnk");
        selected.Selected=true;
        var engine=new Organizer(desktop,store);
        Assert(engine.Apply(bins,rows).Moved==2,"only the chosen shortcut moves");
        Assert(File.Exists(Path.Combine(desktop,"guide.url")) && File.ReadAllText(Path.Combine(desktop,selected.Destination,"mail.lnk"))=="synthetic mail.lnk","shortcut contents preserved");
        Assert(new Organizer(desktop,store).Restore().Returned==2 && File.Exists(Path.Combine(desktop,"mail.lnk")),"shortcut undo");
    }
    static void Scratch(string root) {
        var plan=Plan.Read(Plan.Initial("classic"));
        foreach(var scenario in new[]{"ordinary","planned","moved","restored","collision","edited","added","replaced","changed","rescan","declined","locked"}) {
            var desktop=Path.Combine(root,scenario,"Desk");var state=Path.Combine(root,scenario,"state");
            Directory.CreateDirectory(desktop);
            string file=Path.Combine(desktop,"提案 & note.docx"), folder=Path.Combine(desktop,"Spring photos");
            File.WriteAllText(file,"abcd");Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder,"image.jpg"),"art");
            foreach(var leaf in new[]{"app.exe","keep.lnk","link.url",".hidden","partial.part","desktop.ini"})
                File.WriteAllText(Path.Combine(desktop,leaf),"still here");
            var arr=Categories.Scan(desktop,Array.Empty<string>());
            var bins=Categories.Choose(plan,arr,arr.Select(a=>a.Name)); Categories.Match(arr,bins);
            Assert(arr.Count(i=>i.Selected)==2,"eligible");
            var sheet=arr.Single(i=>i.Name==Path.GetFileName(file));
            var dir=arr.Single(i=>i.Name==Path.GetFileName(folder));
            string movedFile=Path.Combine(desktop,sheet.Destination,sheet.Name);
            string movedDir=Path.Combine(desktop,dir.Destination,dir.Name);
            var engine=new Organizer(desktop,state);
            engine.Diagnosis=m=>Console.WriteLine("Fixture "+scenario+" "+m);
            engine.RememberPoints(new Dictionary<string,int[]>{{sheet.Name,new[]{36,15}},{dir.Name,new[]{36,114}}});
            Action<string> terminate=point=>{if(point==scenario)throw new OperationCanceledException("test");};
            engine.Checkpoint=terminate;
            if(scenario=="changed") File.AppendAllText(file,"more");
            if(scenario=="declined") sheet.Selected=false;
            FileStream hold=null;
            if(scenario=="locked")hold=File.Open(file,FileMode.Open,FileAccess.ReadWrite,FileShare.None);
            try {
                var init=engine.Apply(bins,arr);
                int expected=(scenario=="locked"||scenario=="declined"||scenario=="changed")?1:2;
                Assert(init.Moved==expected,"first cleanup "+scenario+" moved "+init.Moved+", skipped "+init.Skipped+", identity issue "+init.Problem);
            }catch(OperationCanceledException){} finally{hold?.Dispose();}
            engine=new Organizer(desktop,state);
            Assert(engine.ValidSet(),"stable roots "+scenario);
            if(scenario=="ordinary") {
                Assert(File.Exists(movedFile) && File.Exists(Path.Combine(movedDir,"image.jpg")) && !File.Exists(file) && !Directory.Exists(folder),"real moves");
                File.WriteAllText(Path.Combine(movedDir,"extra.txt"),"new");
            }
            if(scenario=="collision") File.WriteAllText(file,"new");
            if(scenario=="edited") {
                var stamp=File.GetLastWriteTimeUtc(movedFile);
                File.WriteAllText(movedFile,"1234");File.SetLastWriteTimeUtc(movedFile,stamp);
            }
            if(scenario=="added")File.WriteAllText(Path.Combine(desktop,bins[0].Name,"extra.txt"),"owned by user");
            if(scenario=="replaced") {
                string path=Path.GetDirectoryName(movedFile);
                Directory.Move(path,path+".old");Directory.CreateDirectory(path);
                File.WriteAllText(movedFile,"do not touch");Assert(!engine.ValidSet(),"substituted folder");
            }
            if(scenario=="changed" || scenario=="declined" || scenario=="locked") Assert(File.Exists(file),"changed/declined/unavailable preserved");
            if(scenario=="rescan") {
                File.WriteAllText(Path.Combine(desktop,"Two.txt"),"two");
                var extra=Categories.Scan(desktop,Array.Empty<string>(),engine.Log.Categories);Categories.Match(extra,engine.Log.Categories);
                engine.Diagnosis=m=>Console.WriteLine("Fixture second pass "+m);
                var second=engine.Apply(bins,extra);
                Assert(second.Moved==1 && second.Skipped==0,"repeated cleanup, candidates "+extra.Count(a=>a.Selected)+", moved "+second.Moved+", skipped "+second.Skipped+", identity issue "+second.Problem);
            }
            engine.Checkpoint=terminate;
            try {
                var undo=engine.Restore();
                if(scenario=="collision"||scenario=="changed"||scenario=="edited"||scenario=="replaced"||scenario=="declined"||scenario=="locked")
                    Assert(!undo.Positions.ContainsKey(sheet.Name),"do not move unrelated icons");
                if(scenario=="ordinary")Assert(undo.Positions.Count==2 && undo.Positions[sheet.Name][1]==15,"return positions for owned items only");
            }catch(OperationCanceledException) {}
            engine=new Organizer(desktop,state);var again=engine.Restore();
            Assert(arr.Where(a=>!a.Eligible).All(a=>File.ReadAllText(Path.Combine(desktop,a.Name))=="still here"),"protected items");
            if(scenario=="collision")Assert(File.ReadAllText(file)=="new" && File.ReadAllText(movedFile)=="abcd","no overwrite");
            else if(scenario=="edited")Assert(File.ReadAllText(movedFile)=="1234" && !File.Exists(file),"same-length edit retained");
            else if(scenario=="replaced")Assert(File.ReadAllText(movedFile)=="do not touch","replacement preserved");
            else {
                Assert(Directory.Exists(folder) && File.Exists(file) && File.ReadAllText(file).StartsWith("abcd"),"restored "+scenario);
                if(scenario=="added")Assert(File.Exists(Path.Combine(desktop,bins[0].Name,"extra.txt")),"new item preserved");
                else Assert(!engine.Log.HasPending && !bins.Any(b=>Directory.Exists(Path.Combine(desktop,b.Name))),"clean rollback "+scenario);
                if(scenario=="ordinary")Assert(File.Exists(Path.Combine(folder,"extra.txt")),"folder carries new work");
                if(scenario=="rescan")Assert(File.Exists(Path.Combine(desktop,"Two.txt")),"second pass restored");
            }
        }
    }
    public static int Main(string[] args) {
        var root=Path.Combine(Path.GetTempPath(),"FangDesk-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            string repo=Path.GetFullPath(args.Length==0?".":args[0]);
            Recipes(repo);Colors(repo);Recovery(repo);Geometry(repo);Scratch(root);Shortcuts(root);
            Console.WriteLine("PASS "+Passed+" portable checks with isolated files");
            return 0;
        } finally { Directory.Delete(root,true); }
    }
}
