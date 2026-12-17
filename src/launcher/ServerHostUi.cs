using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

public sealed partial class LanForm {
    private readonly ServerHostSession serverSession=new ServerHostSession();
    private TabPage serverPage,sharingPage,logsPage;
    private Label serverSummary,serverState,serverMap,serverPlayers,serverUptime,serverPerformance,serverLastQuery;
    private TextBox serverDetails;
    private Button serverStartButton,serverStopButton,serverJoinButton,serverRefreshButton;
    private NotifyIcon tray;
    private ToolStripMenuItem trayOpen,trayStop,trayExit;
    private bool serverOnlyMode,clientPrepared;
    private int reportedServerRuns;
    private ServerHostState lastHostState;
    private Task<int> reportTask;
    private void BuildServerPage(Control page){
        L(page,"独立开服与服务器状态",18,14,898,34).Font=new Font(Font.FontFamily,14,FontStyle.Bold);
        L(page,"使用首页开局选项和第二页玩法配置，只运行专用服务器。好友可通过局域网或分享地址加入。\r\n关闭启动器窗口会转到托盘继续监控；需要结束房间时，请点击“停止服务器”。",18,54,898,54).ForeColor=Muted;
        serverSummary=L(page,"",18,116,898,52);serverSummary.Name="serverPresetSummary";
        var box=new GroupBox{Text="服务器状态",Left=18,Top=178,Width=898,Height=214};page.Controls.Add(box);
        serverState=L(box,"",18,28,856,34);serverState.Font=new Font(Font.FontFamily,13,FontStyle.Bold);serverState.Name="serverState";
        serverMap=L(box,"",18,76,410,27);serverPlayers=L(box,"",442,76,430,27);
        serverUptime=L(box,"",18,115,410,27);serverPerformance=L(box,"",442,115,430,27);
        serverLastQuery=L(box,"",18,157,856,40);serverLastQuery.ForeColor=Muted;
        serverDetails=new TextBox{Left=18,Top=404,Width=898,Height=90,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BackColor=Color.White,Name="serverDetails"};page.Controls.Add(serverDetails);
        serverStartButton=B(page,"仅启动服务器",18,512,240,40,StartServerOnly);serverStartButton.Name="startServerOnly";
        serverJoinButton=B(page,"启动游戏并加入",274,512,240,40,JoinOwnedServer);serverJoinButton.Name="joinOwnedServer";
        serverStopButton=B(page,"停止服务器",530,512,184,40,StopOwnedServer);serverStopButton.Name="stopServer";
        serverRefreshButton=B(page,"刷新状态",730,512,186,40,()=>serverSession.Refresh());serverRefreshButton.Name="refreshServer";
        B(page,"服务端日志文件夹",18,568,240,34,()=>OpenServerFolder("insurgency\\logs"));
        B(page,"局域网服务器设置",274,568,240,34,()=>{tabs.SelectedTab=sharingPage;RefreshSharing();});
        B(page,"服务端目录",530,568,184,34,()=>OpenServerFolder(""));
        B(page,"修改开局预设",730,568,186,34,()=>tabs.SelectedIndex=0);
    }
    private static void OpenServerFolder(string relative){string path=Path.Combine(ManagedServer.Root,relative);if(!Directory.Exists(path))throw new IOException("服务端目录尚未准备好，请打开“安装 / 修复”。");Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}
    private void InitializeTray(){
        var menu=new ContextMenuStrip();trayOpen=new ToolStripMenuItem();trayStop=new ToolStripMenuItem();trayExit=new ToolStripMenuItem();
        trayOpen.Click+=(s,e)=>ShowFromTray();trayStop.Click+=(s,e)=>StopOwnedServer();trayExit.Click+=(s,e)=>{hiddenAfterClose=true;CancelInstallation();StopOwnedServer();if(!sessionActive&&reportTask==null&&!InstallationBusy)Close();else Hide();};
        menu.Items.AddRange(new ToolStripItem[]{trayOpen,trayStop,new ToolStripSeparator(),trayExit});
        tray=new NotifyIcon{Icon=SystemIcons.Application,Text="Insurgency: Heavy Combat Overhaul",ContextMenuStrip=menu};tray.DoubleClick+=(s,e)=>ShowFromTray();
    }
    private void ShowFromTray(){hiddenAfterClose=false;Show();WindowState=FormWindowState.Normal;Activate();}
    private void ValidateSession(bool host,bool client){
        ReadControls();profile.Validate();if(!GameInstall.IsGameRoot(rootBox.Text))throw new IOException("请选择正确游戏目录。");
        if(client&&!File.Exists(install.SteamExe))throw new IOException("未找到 Steam。");
        if(!profile.Theater().Ready(content))throw new IOException("35AB 公开工坊包尚未下载完成，请到订阅列表打开条目并等待 Steam 下载。");
        if(host&&!content.Maps.Contains(profile.Map))throw new IOException("所选地图尚未下载完成。");
        string[] missing=AiWorkshopSources.Missing(profile,content);if(missing.Length>0)throw new IOException("请等待 Steam 完成这些工坊来源下载，再点击刷新下载："+String.Join("、",missing));
        if(host){if(!ManagedServer.ProfileReady(profile))throw new IOException(ManagedServer.ReadinessMessage(profile)+"。");ManagedServer.AssertBundle(profile,AppDomain.CurrentDomain.BaseDirectory);if(!LanSession.MapReady(ManagedServer.Root,profile.Map,content))throw new IOException("本地服务端没有所选地图的完整地图包与导航资源。请先准备完整工坊地图下载。");}
    }
    private void PrepareClient(SessionProfile selected){
        string root=rootBox.Text;activeRoot=root;clientPrepared=true;seenGame=false;launchTime=DateTime.UtcNow;
        LanSession.Install(root,selected.Map,selected.Theater(),new PlayPreset{FriendlyBots=selected.FriendlyBots},selected.Enemies,Math.Min(selected.Difficulty,3),selected.MaxRounds,selected.FriendlyFire);
        LanSession.Mount(root,selected.Theater(),content);AiEnhancements.Install(root,selected,content);LanSession.MountMap(root,selected.Map,content);LanSession.WriteWorkshopList(root,selected.Theater(),selected.Map,content);ClientUi.Install(root,selected.Enabled("botvote"));
    }
    private void CleanupClient(){if(!clientPrepared||LanSession.GameRunning())return;LanSession.Cleanup(activeRoot);clientPrepared=false;activeRoot=null;}
    private void StartServerOnly(){
        if(sessionActive||InstallationBusy)throw new InvalidOperationException("请先停止当前房间并结束本次客户端会话。");
        ValidateSession(true,false);serverOnlyMode=true;serverSession.Start(profile,content);sessionActive=true;SetSessionUi(false);RefreshServerPage();
        status.Text="正在独立开服，游戏客户端不会启动。";
    }
    private void JoinOwnedServer(){
        if(!serverOnlyMode||serverSession.State!=ServerHostState.Running)throw new IOException("请先等待独立服务器就绪。");
        if(LanSession.GameRunning())throw new IOException("游戏已经运行，请从游戏局域网列表或分享地址加入。");
        if(!File.Exists(install.SteamExe))throw new IOException("未找到 Steam。");
        try{PrepareClient(serverSession.Profile);Process.Start(new ProcessStartInfo(install.SteamExe,LanSession.ClientArguments(ManagedServer.HostAddress,ManagedServer.GamePort)){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(install.SteamExe)});status.Text="已交给 Steam 加入独立房间；退出客户端后服务器继续运行。";}
        catch{CleanupClient();throw;}finally{RefreshServerPage();}
    }
    private void StopOwnedServer(){serverSession.Stop();RefreshServerPage();}
    private void RefreshServerPage(){
        if(serverState==null)return;
        var selected=serverSession.Active?serverSession.Profile:profile;
        serverSummary.Text=String.Format(UiText.T("当前预设：{0}\r\n地图 {1} · 敌方 {2} · 友方 {3} · 枪法 {4} · 战术 {5}"),selected.Name,selected.Map,selected.Enemies,selected.FriendlyBots,selected.Difficulty,AiEnhancements.TacticalName(selected.EffectiveTacticalDifficulty));
        string[] stateNames={"已停止","正在启动","运行中","正在停止","异常"};serverState.Text=UiText.T(stateNames[(int)serverSession.State]);
        if(serverSession.State==ServerHostState.Running&&serverSession.QueryFailures>0)serverState.Text=UiText.T("运行中 · 状态查询暂不可用");
        serverState.ForeColor=serverSession.State==ServerHostState.Faulted?Color.Firebrick:serverSession.State==ServerHostState.Running?Accent:Muted;
        var sample=serverSession.Sample;bool live=serverSession.State==ServerHostState.Running;
        serverMap.Text=UiText.T("当前地图：")+(live?(sample==null||String.IsNullOrEmpty(sample.Map)?serverSession.Profile.Map:sample.Map):"—");
        serverPlayers.Text=UiText.T("在线情况：")+(live&&sample!=null?(sample.Humans<0?sample.Players:String.Format(UiText.T("真人 {0}/4 · 队友 {1} · 存活敌方 {2}"),sample.Humans,sample.Friendlies,sample.Enemies)):"—");
        var elapsed=serverSession.Active?DateTime.UtcNow-serverSession.StartedAt:TimeSpan.Zero;
        serverUptime.Text=UiText.T("本次开服时长：")+(serverSession.Active?((int)elapsed.TotalHours).ToString("00")+elapsed.ToString(@"\:mm\:ss"):"—");
        serverPerformance.Text=live&&sample!=null?String.Format(UiText.T("内存 {0:0} MB · 服务端 FPS {1} · PID {2}"),sample.MemoryMiB,sample.Fps,sample.ProcessId):UiText.T("内存 / 服务端 FPS：等待采样");
        serverLastQuery.Text=UiText.T("最近状态查询：")+(sample==null?"—":sample.At.ToLocalTime().ToString("HH:mm:ss"))+UiText.T("（约每 5 秒刷新；查询失败不会自动关服）");
        serverDetails.Text=UiText.T(serverSession.Message)+(serverSession.QueryError==null?"":"\r\n"+UiText.T("查询错误：")+UiText.T(serverSession.QueryError));
        if(clientPrepared)serverDetails.Text+="\r\n"+UiText.T(serverOnlyMode?"本机客户端由启动器准备；退出客户端后服务器继续运行。":"一键开局模式：退出本机游戏后自动停止房间。");
        serverStartButton.Enabled=!sessionActive&&!InstallationBusy;serverStopButton.Enabled=serverSession.CanStop;
        serverJoinButton.Enabled=serverOnlyMode&&live&&!clientPrepared&&!LanSession.GameRunning();serverRefreshButton.Enabled=live;
        if(tray!=null){tray.Visible=sessionActive||hiddenAfterClose||InstallationBusy;trayOpen.Text=UiText.T("打开启动器");trayStop.Text=UiText.T("停止服务器");trayStop.Enabled=serverSession.CanStop;trayExit.Text=UiText.T("停止房间并退出");}
    }
    private void TickOwnedSessions(){
        serverSession.Tick(DateTime.UtcNow);
        if(serverSession.State==ServerHostState.Faulted&&lastHostState!=ServerHostState.Faulted){tabs.SelectedTab=serverPage;ShowFromTray();}
        lastHostState=serverSession.State;
        bool gameRunning=LanSession.GameRunning();if(clientPrepared&&gameRunning)seenGame=true;
        if(clientPrepared&&!gameRunning&&(seenGame||(DateTime.UtcNow-launchTime).TotalSeconds>=180)){
            if(!serverOnlyMode)serverSession.Stop();CleanupClient();
            status.Text=seenGame?"游戏已退出，客户端临时配置已清理。":"未检测到游戏启动，请检查 Steam；已清理本次客户端配置。";
        }
        if(reportedServerRuns!=serverSession.CompletedRuns){
            reportedServerRuns=serverSession.CompletedRuns;var since=serverSession.StartedAt.AddSeconds(-5);
            if(reportTask==null)reportTask=Task.Factory.StartNew(()=>ReplayAnalysis.AnalyzeRecent(since));
            status.Text=serverSession.Message;
        }
        if(reportTask!=null&&reportTask.IsCompleted){var done=reportTask;reportTask=null;if(done.IsFaulted)status.Text="复盘生成失败："+done.Exception.GetBaseException().Message;else RefreshReplayFiles();}
        bool active=serverSession.Active||clientPrepared;if(sessionActive!=active){sessionActive=active;SetSessionUi(!active);}
        RefreshServerPage();
        if(hiddenAfterClose&&!sessionActive&&reportTask==null&&!InstallationBusy){timer.Stop();Application.Exit();}
    }
}
