using System;
using System.IO;
using System.Windows;
using System.Threading;
using static FangDesk.L;
[assembly:System.Runtime.CompilerServices.InternalsVisibleTo("FangDesk.Verification")]

namespace FangDesk;

internal static class Program {
    [STAThread]
    public static int Main(string[] args) {
        string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FangDesk2027","Windows");
        var mode=args.Length>0?args[0]:"";
        try {
            string bin=AppDomain.CurrentDomain.BaseDirectory;
            if(mode=="--validate") {
                if(args.Length!=2)return 2;
                var file=Disk.Local(args[1]);
                Profile.Draft(Plan.ForReview(Disk.Json(file,65536)),Path.GetDirectoryName(file),Path.Combine(bin,"Cards"));
                return 0;
            }
            if(args.Length>0 && !(mode=="--review" && args.Length==2) && !(args.Length==1 && (mode=="--restore"||mode=="--setup")))return 2;
            using var single=new Mutex(true,@"Local\AFangTeam.FangDesk2027.Desktop",out bool first);
            if(!first) {
                if(mode=="") {
                    try{using var show=EventWaitHandle.OpenExisting(@"Local\AFangTeam.FangDesk2027.Show");show.Set();return 0;}catch{}
                }
                MessageBox.Show(T("FangDesk 已在运行。右键任务栏托盘图标，选择「找回山景和太阳…」「更换组件…」或「载入 Agent 方案…」。","FangDesk is running. Right-click its tray icon to bring back the mountains, choose widgets or load an agent plan."),"FangDesk2027");
                return 3;
            }
            var profiles=new Profiles(home,bin);
            var app=new Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
            var host=new Host(profiles);
            app.Startup+=(_,__)=>host.Start(mode,mode=="--review"?args[1]:null);
            app.Exit+=(_,__)=>host.Dispose();
            return app.Run();
        }catch(Exception e) {
            if(mode!="--validate")ShowError(e);
            return 2;
        }
    }
    internal static void ShowError(Exception e) {
        var why=e is InvalidDataException?e.Message:T("请检查方案、文件位置和访问权限，保留本机还原记录。","Check the plan, local paths and permissions. Keep the recovery record.");
        MessageBox.Show(why,"FangDesk2027",MessageBoxButton.OK,MessageBoxImage.Warning);
    }
}
