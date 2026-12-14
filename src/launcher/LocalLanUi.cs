using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

public sealed partial class LanForm : Form {
    private readonly GameInstall install;
    private LocalContent content;
    private SessionProfile profile;
    private readonly string dataDir;
    private TextBox rootBox, profileName, instructions;
    private ComboBox mapBox, playerBox, difficultyBox, tacticsBox, savedBox, enemyCount,shareAddress;
    private NumericUpDown friendlyCount, maxRounds;
    private CheckBox friendlyFire, virtualLan, recordLog;
    private ListView moduleList;
    private Panel optionPanel;
    private Label status, selectionSummary, presetStatus;
    private Button startButton, clientButton, restoreButton, deletePresetButton;
    private TabControl tabs;
    private Panel hostContent;
    private GroupBox stageSection;
    private TableLayoutPanel stageTable;
    private CheckBox stageCarryMax;
    private static readonly string[] HomeStageKeys=PresetScopes.HomeStageKeys;
    private readonly Dictionary<string,Control> stageEditors=new Dictionary<string,Control>();
    private ListBox replayList;
    private TextBox replaySummary;
    private bool binding, settingQuick, sessionActive, seenGame, hiddenAfterClose;
    private string activeRoot;
    private DateTime launchTime;
    private readonly Timer timer=new Timer();
    private UiTextBinder textBinder;
    private ComboBox languageBox;
    private Label languageHint;
    private bool changingLanguage;
    private static readonly Color Ink=Color.FromArgb(27,45,49),Muted=Color.FromArgb(84,105,108),Accent=Color.FromArgb(0,103,94);
    public LanForm(GameInstall gameInstall,LocalContent scanned,string storage=null,SessionProfile initialProfile=null) {
        install=gameInstall;content=scanned;dataDir=storage??Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"presets");ProfileStore.MigrateReadableNames(dataDir);
        profile=initialProfile==null?SessionProfile.CreateMain(true):initialProfile.Clone();
        string mainPreset=Path.Combine(dataDir,ProfileStore.FileName(SessionProfile.MainName));if(File.Exists(mainPreset)){string text=File.ReadAllText(mainPreset);if(PresetScopes.Kind(text).Length==0)profile=ProfileStore.Decode(text);else OpeningPresetStore.Decode(text).Apply(profile);}
        Text="Insurgency: Heavy Combat Overhaul 1.1.0 · 叛乱：鏖战 · AI 0–10";ClientSize=new Size(1000,810);
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
        Font=new Font("Microsoft YaHei UI",9.5F);ForeColor=Ink;BackColor=Color.FromArgb(244,247,246);
        AutoScaleMode=AutoScaleMode.Dpi;AutoScaleDimensions=new SizeF(96,96);
        L(this,"设置战术预设，开始训练。",22,14,680,38).Font=new Font(Font.FontFamily,20,FontStyle.Bold);
        L(this,"Insurgency 2014  /  单人优先 · 1–4 人局域网  /  35AB 公开版 + 辅助模块",24,57,690,26).ForeColor=Muted;
        installEntry=B(this,"安装 / 修复",738,16,240,34,()=>tabs.SelectedTab=installerPage);installEntry.Name="openInstallation";installEntry.BackColor=Accent;installEntry.ForeColor=Color.White;installEntry.UseVisualStyleBackColor=false;
        languageHint=L(this,UiText.English?"语言：":"Language:",724,59,84,26);languageHint.Name="uiLanguageHint";languageHint.ForeColor=Muted;
        languageBox=C(this,814,57,164,"uiLanguage");languageBox.Items.AddRange(new[]{"简体中文","English"});languageBox.SelectedIndex=UiText.English?1:0;
        tabs=new TabControl {Left=16,Top=96,Width=968,Height=650};Controls.Add(tabs);
        var host=new TabPage("开局与预设"){BackColor=BackColor};var mods=new TabPage("玩法设置 / 依赖状态"){BackColor=BackColor};var join=new TabPage("局域网服务器设置"){BackColor=BackColor};var replay=new TabPage("日志 / 复盘"){BackColor=BackColor};
        serverPage=new TabPage("仅开服 / 服务器状态"){BackColor=BackColor};sharingPage=join;logsPage=replay;
        installerPage=new TabPage("安装 / 修复"){BackColor=BackColor};tabs.TabPages.AddRange(new[]{host,mods,serverPage,join,replay,installerPage});BuildHost(host);BuildMods(mods);BuildServerPage(serverPage);BuildJoin(join);BuildReplay(replay);BuildInstallerPage(installerPage);InitializeTray();
        status=L(this,"",24,759,770,44);status.ForeColor=Muted;
        restoreButton=B(this,"清理临时配置",814,758,164,34,()=>{EnsureIdle();LanSession.Cleanup(rootBox.Text);status.Text="本启动器的临时配置已清理。";});
        PlayerOptions.Normalize(profile);InitializeGameplay(profile);BindProfile();RefreshSaved();
        binding=true;try{textBinder=new UiTextBinder(this);}finally{binding=false;}
        languageBox.SelectedIndexChanged+=(s,e)=>{if(changingLanguage)return;try{SwitchLanguage(languageBox.SelectedIndex==1?"en":"zh-CN",true);}catch(Exception ex){MessageBox.Show(UiText.T(ex.Message),"UI language",MessageBoxButtons.OK,MessageBoxIcon.Information);}};
        timer.Interval=1500;timer.Tick+=TickSession;timer.Start();FormClosing+=OnClosing;
    }
    private static Label L(Control p,string t,int x,int y,int w,int h){var c=new Label{Text=t,Left=x,Top=y,Width=w,Height=h};p.Controls.Add(c);return c;}
    private static Button B(Control p,string t,int x,int y,int w,int h,Action a){var c=new Button{Text=t,Left=x,Top=y,Width=w,Height=h,UseVisualStyleBackColor=true};c.Click+=(s,e)=>{try{a();}catch(Exception ex){MessageBox.Show(UiText.T(ex.Message),UiText.T("本地战术启动器"),MessageBoxButtons.OK,MessageBoxIcon.Information);}};p.Controls.Add(c);return c;}
    private static ComboBox C(Control p,int x,int y,int w,string name){var c=new LocalizedComboBox{Left=x,Top=y,Width=w,DropDownStyle=ComboBoxStyle.DropDownList,Name=name};p.Controls.Add(c);return c;}
    private static NumericUpDown N(Control p,int x,int y,int w,int min,int max,string name){var c=new NumericUpDown{Left=x,Top=y,Width=w,Minimum=min,Maximum=max,Name=name};p.Controls.Add(c);return c;}
    private sealed class ReplayItem{public string Path;public override string ToString(){return System.IO.Path.GetFileName(Path);}}
    private void BuildReplay(Control p){
        L(p,"首页勾选“记录游玩日志”；每张地图自动记录，退出后生成复盘摘要。",18,15,890,28);
        L(p,"原始 JSONL + 摘要都保存在本地。之后直接读取文件，无需实时观察游戏。",18,46,890,25).ForeColor=Muted;
        replayList=new ListBox{Left=18,Top=87,Width=320,Height=386,HorizontalScrollbar=true,Name="replayFiles"};p.Controls.Add(replayList);
        replaySummary=new TextBox{Left=356,Top=87,Width=560,Height=518,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false,BackColor=Color.White,Name="replaySummary"};p.Controls.Add(replaySummary);
        B(p,"刷新列表",18,490,98,32,RefreshReplayFiles);B(p,"生成复盘摘要",126,490,212,32,AnalyzeSelectedReplay);
        B(p,"导出同局复盘包…",18,532,320,32,ExportReplay).Name="exportReplay";
        B(p,"读取其他日志…",18,574,150,32,()=>{using(var d=new OpenFileDialog{Filter=UiText.T("结构化复盘 (*.jsonl)|*.jsonl"),Title=UiText.T("读取离线复盘日志")})if(d.ShowDialog()==DialogResult.OK)ShowReplay(d.FileName);});
        B(p,"日志文件夹",178,574,160,32,()=>{Directory.CreateDirectory(ReplayAnalysis.LogDirectory);Process.Start(new ProcessStartInfo(ReplayAnalysis.LogDirectory){UseShellExecute=true});});
        replayList.SelectedIndexChanged+=(s,e)=>RefreshReplayPreview();RefreshReplayFiles();
    }
    private void RefreshReplayFiles(){string selected=(replayList.SelectedItem as ReplayItem??new ReplayItem()).Path;replayList.Items.Clear();foreach(string path in ReplayAnalysis.Files().Take(500))replayList.Items.Add(new ReplayItem{Path=path});int index=-1;for(int i=0;i<replayList.Items.Count;i++)if(((ReplayItem)replayList.Items[i]).Path==selected)index=i;if(index<0&&replayList.Items.Count>0)index=0;replayList.SelectedIndex=index;if(index<0)RefreshReplayPreview();}
    private void RefreshReplayPreview(){
        var selected=replayList.SelectedItem as ReplayItem;
        if(selected==null){replaySummary.Text=UiText.T("暂时没有结构化日志。\r\n\r\n启用“日志 / 离线复盘”模块后正常开局，每张地图会自动保存独立文件；关闭房间后自动生成 .review.txt 与 .review.json。\r\n\r\n这里也能读取其他电脑带回的日志。");return;}
        // Reformat from the raw log in the selected language. Viewing/switching
        // language never overwrites an existing exported report or its data.
        if(File.Exists(selected.Path+".review.txt")){
            try{replaySummary.Text=ReplayAnalysis.Text(ReplayAnalysis.Read(selected.Path));return;}
            catch(IOException){}catch(InvalidDataException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
        }
        replaySummary.Text=UiText.T("选中：")+selected+"\r\n\r\n"+UiText.T("点击“生成复盘摘要”。受击完整记录，AI 出枪轮流采样；仍在写入的文件可读取当前已完成部分。");
    }
    private void AnalyzeSelectedReplay(){var selected=replayList.SelectedItem as ReplayItem;if(selected==null)throw new IOException("请先选择一份日志。");ShowReplay(selected.Path);}
    private void ExportReplay(){var selected=replayList.SelectedItem as ReplayItem;if(selected==null)throw new IOException("请先选择一份日志。");using(var dialog=new SaveFileDialog{Filter=UiText.T("复盘包 (*.zip)|*.zip"),FileName=Path.GetFileNameWithoutExtension(selected.Path)+"-replay.zip"})if(dialog.ShowDialog()==DialogResult.OK){UseWaitCursor=true;try{int parts=ReplayExport.Bundle(selected.Path,dialog.FileName);status.Text="已导出 "+parts+" 段原始日志与摘要，可直接把 ZIP 交给我分析。";}finally{UseWaitCursor=false;}}}
    private void ShowReplay(string path){UseWaitCursor=true;try{var report=ReplayAnalysis.Analyze(path);replaySummary.Text=ReplayAnalysis.Text(report);status.Text="已生成离线复盘："+Path.GetFileName(report.TextPath);}finally{UseWaitCursor=false;}}
    private void BuildHost(Control page){
        var frame=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=Padding.Empty,Padding=Padding.Empty};frame.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));frame.RowStyles.Add(new RowStyle(SizeType.Percent,100));frame.RowStyles.Add(new RowStyle(SizeType.Absolute,136));page.Controls.Add(frame);
        hostContent=new Panel{Dock=DockStyle.Fill,AutoScroll=true,Margin=Padding.Empty,Name="hostSettingsScroll"};var footer=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty,Name="hostActions"};frame.Controls.Add(hostContent,0,0);frame.Controls.Add(footer,0,1);Control p=hostContent;
        L(p,"保存的开局预设",18,15,180,25);savedBox=C(p,18,42,262,"savedPreset");
        B(p,"加载",288,40,65,32,LoadPreset);B(p,"保存当前",359,40,92,32,SavePreset);deletePresetButton=B(p,"删除预设",457,40,92,32,DeletePreset);deletePresetButton.Name="deletePreset";deletePresetButton.Enabled=false;savedBox.SelectedIndexChanged+=(s,e)=>deletePresetButton.Enabled=savedBox.SelectedItem is PresetItem;B(p,"导入…",555,40,75,32,ImportPreset);B(p,"导出…",636,40,75,32,ExportPreset);B(p,"预设文件夹",717,40,199,32,()=>{Directory.CreateDirectory(dataDir);Process.Start(new ProcessStartInfo(dataDir){UseShellExecute=true});});
        L(p,"预设名称",18,85,95,25);profileName=new TextBox{Left=118,Top=82,Width=400,MaxLength=60,Name="profileName"};p.Controls.Add(profileName);
        presetStatus=L(p,"只保存首页选项；第二页玩法配置独立管理。",535,85,381,43);presetStatus.ForeColor=Muted;
        L(p,"游戏目录",18,134,110,24);rootBox=new TextBox{Left=118,Top=130,Width=628,ReadOnly=true,Text=install.Root??""};p.Controls.Add(rootBox);
        B(p,"选择目录…",758,128,158,32,()=>{EnsureIdle();using(var d=new FolderBrowserDialog{SelectedPath=rootBox.Text,Description=UiText.T("选择 insurgency2 游戏目录")})if(d.ShowDialog()==DialogResult.OK){if(!GameInstall.IsGameRoot(d.SelectedPath))throw new IOException("不是 Insurgency 2014 游戏目录。");rootBox.Text=d.SelectedPath;RefreshContent();}});
        L(p,"Checkpoint 地图",18,178,700,24);mapBox=C(p,18,205,728,"map");B(p,"刷新下载",758,203,158,32,RefreshContent);
        L(p,"人数快速配置",18,250,218,24);playerBox=C(p,18,277,218,"playerPreset");playerBox.DropDownWidth=320;playerBox.Items.Add("自定义（保持当前人数）");playerBox.Items.AddRange(PlayPreset.All);
        L(p,"敌方 bot",254,250,82,24);enemyCount=C(p,254,277,82,"enemyCount");foreach(int n in SessionProfile.EnemyChoices)enemyCount.Items.Add(n);
        L(p,"枪法难度（0–10）",354,250,190,24);difficultyBox=C(p,354,277,190,"aiDifficulty");difficultyBox.DropDownWidth=245;difficultyBox.Items.AddRange(AiEnhancements.Names);
        L(p,"战术（0–6）",562,250,108,24);tacticsBox=C(p,562,277,108,"aiTactics");tacticsBox.DropDownWidth=190;tacticsBox.Format+=(sender,e)=>{if(e.ListItem is int)e.Value=AiEnhancements.TacticalName((int)e.ListItem);};
        L(p,"友方 AI（0–2）",676,250,100,24);friendlyCount=N(p,676,277,100,0,SessionProfile.MaxFriendlyBots,"friendlyBots");
        L(p,"整图最多轮数",794,250,122,24);maxRounds=N(p,794,277,122,1,100,"attemptRounds");
        BuildStageSection(p);
        friendlyFire=new CheckBox{Text="友军伤害",Left=18,Top=4,Width=160,Height=28};footer.Controls.Add(friendlyFire);
        virtualLan=new CheckBox{Text="虚拟局域网兼容（Tailscale 等）",Left=190,Top=4,Width=292,Height=28,Name="virtualLan"};footer.Controls.Add(virtualLan);virtualLan.CheckedChanged+=(s,e)=>{UpdateStatus();RefreshSharing();};
        recordLog=new CheckBox{Text="记录游玩日志",Left=500,Top=4,Width=200,Height=28,Name="recordLog"};footer.Controls.Add(recordLog);
        recordLog.CheckedChanged+=(s,e)=>{if(binding)return;profile.Module("replay").Enabled=recordLog.Checked;RefreshModuleRows();ShowModule();UpdateStatus();};
        selectionSummary=L(footer,"",18,32,722,39);selectionSummary.ForeColor=Muted;
        B(footer,"调整其他模组",758,30,158,39,()=>tabs.SelectedIndex=1);
        startButton=B(footer,"开始本地游戏 / 开局域网房",18,80,400,44,()=>LaunchGame(true));startButton.BackColor=Accent;startButton.ForeColor=Color.White;startButton.UseVisualStyleBackColor=false;
        clientButton=B(footer,"仅加载资源 / 进入主菜单",434,80,285,44,()=>LaunchGame(false));
        B(footer,"导出本次配置",735,80,181,44,ExportConfig);
        instructions=new TextBox{Left=18,Top=stageSection.Bottom+12,Width=898,Height=68,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BackColor=Color.White,Name="roomInstructions"};p.Controls.Add(instructions);LayoutStageSection();
        playerBox.SelectedIndexChanged+=(s,e)=>{if(binding)return;var q=playerBox.SelectedItem as PlayPreset;if(q==null)return;settingQuick=true;try{enemyCount.SelectedItem=q.Enemies;friendlyCount.Value=q.FriendlyBots;}finally{settingQuick=false;}};
        enemyCount.SelectedIndexChanged+=(s,e)=>{if(!binding&&!settingQuick)playerBox.SelectedIndex=0;UpdateStatus();};friendlyCount.ValueChanged+=(s,e)=>{if(!binding&&!settingQuick)playerBox.SelectedIndex=0;};
        mapBox.SelectedIndexChanged+=(s,e)=>UpdateStatus();
        foreach(var c in new Control[]{friendlyCount,maxRounds})((NumericUpDown)c).ValueChanged+=(s,e)=>UpdateStatus();
        difficultyBox.SelectedIndexChanged+=(s,e)=>{if(binding)return;profile.Difficulty=difficultyBox.SelectedIndex;UpdateStatus();};
        difficultyBox.SelectionChangeCommitted+=(s,e)=>{if(binding)return;profile.Difficulty=difficultyBox.SelectedIndex;UpdateStatus();};
        tacticsBox.SelectedIndexChanged+=(s,e)=>{if(!binding)UpdateStatus();};friendlyFire.CheckedChanged+=(s,e)=>UpdateStatus();
    }
    private void BindTacticalChoices(){bool previous=binding;binding=true;try{int selected=Math.Max(4,profile.EffectiveTacticalDifficulty);profile.TacticalDifficulty=selected;tacticsBox.Items.Clear();foreach(int level in AiEnhancements.TacticalChoices(profile.Difficulty))tacticsBox.Items.Add(level);tacticsBox.SelectedItem=selected;}finally{binding=previous;}}
    private void BuildStageSection(Control parent){
        stageSection=new GroupBox{Text="复活点与重试设置",Name="stageSettings",Left=18,Top=312,Width=898,Height=100,Padding=new Padding(12,0,12,8),Anchor=AnchorStyles.Left|AnchorStyles.Top|AnchorStyles.Right};parent.Controls.Add(stageSection);
        stageTable=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=2,Margin=Padding.Empty,Padding=Padding.Empty};stageTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));stageTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));stageSection.Controls.Add(stageTable);
        var spec=ModuleSpec.Find("stage");int row=0;
        AddStagePair(spec,row++,"lives","开局额外复活次数","首次部署免费；0 表示没有额外复活。","retryBonus","每次失败重试增加","重试时增加并补满每人额度。");
        var mode=new TableLayoutPanel{AutoSize=true,Dock=DockStyle.Fill,ColumnCount=3,Margin=new Padding(8,4,8,4)};mode.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,42));mode.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,112));mode.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,58));
        var fixedBox=new CheckBox{Text="固定每阶段兜底次数",Name="stage_carryFixed",AutoSize=true,Anchor=AnchorStyles.Left,Margin=new Padding(0,4,8,4)};stageEditors["carryFixed"]=fixedBox;mode.Controls.Add(fixedBox,0,0);
        var fixedSpec=spec.Settings.Single(s=>s.Key=="carryLives");var count=new LocalizedComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Name="stage_carryLives",Width=104,Anchor=AnchorStyles.Top|AnchorStyles.Right,Margin=new Padding(4)};count.Items.AddRange(fixedSpec.Captions);stageEditors["carryLives"]=count;mode.Controls.Add(count,1,0);
        stageCarryMax=new CheckBox{Text="沿用先前最大复活次数",Name="stage_carryMax",AutoSize=true,Anchor=AnchorStyles.Left,Margin=new Padding(20,4,0,4)};mode.Controls.Add(stageCarryMax,2,0);
        var modeNote=StageNote("新目标补满固定次数，或沿用本图曾分配过的最高额度（含重试增加）；攻转守不补满。",820);mode.Controls.Add(modeNote,0,1);mode.SetColumnSpan(modeNote,3);stageTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));stageTable.Controls.Add(mode,0,row++);stageTable.SetColumnSpan(mode,2);
        fixedBox.CheckedChanged+=(s,e)=>{if(!binding)SetStageMode(fixedBox.Checked);};stageCarryMax.CheckedChanged+=(s,e)=>{if(!binding)SetStageMode(!stageCarryMax.Checked);};count.SelectedIndexChanged+=(s,e)=>{if(!binding&&count.SelectedIndex>=0){profile.Module("stage").Options["carryLives"]=fixedSpec.Values[count.SelectedIndex];UpdateStatus();}};
        stageTable.SizeChanged+=(s,e)=>LayoutStageSection();stageSection.SizeChanged+=(s,e)=>LayoutStageSection();
    }
    private Label StageNote(string text,int width){return new Label{Text=text,AutoSize=true,Dock=DockStyle.Fill,MaximumSize=new Size(width,0),ForeColor=Muted,Margin=new Padding(0,3,0,2)};}
    private void AddStagePair(ModuleSpec spec,int row,string left,string leftLabel,string leftNote,string right,string rightLabel,string rightNote){stageTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));stageTable.Controls.Add(StageField(spec.Settings.Single(s=>s.Key==left),leftLabel,leftNote),0,row);stageTable.Controls.Add(StageField(spec.Settings.Single(s=>s.Key==right),rightLabel,rightNote),1,row);}
    private Control StageField(SettingSpec setting,string label,string note){
        var field=new TableLayoutPanel{AutoSize=true,Dock=DockStyle.Fill,ColumnCount=2,Margin=new Padding(8,4,8,4),Name="stageField_"+setting.Key};field.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));field.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,112));
        var caption=new Label{Text=label,AutoSize=true,MaximumSize=new Size(260,0),Anchor=AnchorStyles.Left,Margin=new Padding(0,4,6,4),Name="stageLabel_"+setting.Key};field.Controls.Add(caption,0,0);Control editor;
        if(setting.Kind=="toggle"){var toggle=new CheckBox{Text="开启",AutoSize=true,Anchor=AnchorStyles.Right,Margin=new Padding(4)};toggle.CheckedChanged+=(s,e)=>{if(!binding){profile.Module("stage").Options[setting.Key]=toggle.Checked?"1":"0";UpdateStatus();}};editor=toggle;}
        else if(setting.Kind=="number"){var number=new NumericUpDown{Width=104,Minimum=setting.Min,Maximum=setting.Max,Anchor=AnchorStyles.Top|AnchorStyles.Right,Margin=new Padding(4)};number.ValueChanged+=(s,e)=>{if(!binding){profile.Module("stage").Options[setting.Key]=((int)number.Value).ToString();UpdateStatus();}};editor=number;}
        else{var choice=new LocalizedComboBox{Width=104,DropDownStyle=ComboBoxStyle.DropDownList,Anchor=AnchorStyles.Top|AnchorStyles.Right,Margin=new Padding(4)};choice.Items.AddRange(setting.Captions);choice.SelectedIndexChanged+=(s,e)=>{if(!binding&&choice.SelectedIndex>=0){profile.Module("stage").Options[setting.Key]=setting.Values[choice.SelectedIndex];UpdateStatus();}};editor=choice;}
        editor.Name="stage_"+setting.Key;stageEditors[setting.Key]=editor;field.Controls.Add(editor,1,0);var description=StageNote(note,400);field.Controls.Add(description,0,1);field.SetColumnSpan(description,2);return field;
    }
    private void LayoutStageSection(){if(stageSection==null||stageTable==null)return;int height=stageTable.Bottom+12;if(stageSection.Height!=height)stageSection.Height=height;if(instructions!=null)instructions.Top=stageSection.Bottom+12;}
    private void BindStageOptions(){bool previous=binding;binding=true;try{foreach(var setting in ModuleSpec.Find("stage").Settings.Where(s=>HomeStageKeys.Contains(s.Key))){Control editor=stageEditors[setting.Key];string value=profile.Value("stage",setting.Key);if(editor is CheckBox)((CheckBox)editor).Checked=value=="1";else if(editor is NumericUpDown)((NumericUpDown)editor).Value=Int32.Parse(value);else ((ComboBox)editor).SelectedIndex=Array.IndexOf(setting.Values,value);}stageCarryMax.Checked=!profile.Toggle("stage","carryFixed");}finally{binding=previous;}UpdateStageAvailability();}
    private void SetStageMode(bool fixedMode){bool previous=binding;binding=true;try{((CheckBox)stageEditors["carryFixed"]).Checked=fixedMode;stageCarryMax.Checked=!fixedMode;profile.Module("stage").Options["carryFixed"]=fixedMode?"1":"0";}finally{binding=previous;}UpdateStageAvailability();UpdateStatus();}
    private void UpdateStageAvailability(){if(stageSection==null)return;stageSection.Enabled=profile.Enabled("stage")&&!sessionActive;bool fixedMode=profile.Toggle("stage","carryFixed");stageEditors["carryLives"].Enabled=fixedMode;stageCarryMax.Enabled=true;}
    private void FocusStageSettings(){tabs.SelectedIndex=0;int logicalTop=stageSection.Top-hostContent.AutoScrollPosition.Y;hostContent.AutoScrollPosition=new Point(0,Math.Max(0,logicalTop-12));}
    private readonly Dictionary<string,Control> playerEditors=new Dictionary<string,Control>();
    private readonly Dictionary<string,CheckBox> playerToggles=new Dictionary<string,CheckBox>();
    private void BuildMods(Control p){
        BuildGameplayPresets(p);
        L(p,"订阅资源与插件",18,133,320,28).Font=new Font(Font,FontStyle.Bold);
        L(p,"点击依赖打开工坊 / 来源页面。\r\n安装状态会随“刷新下载”更新。",18,167,324,48).ForeColor=Muted;
        moduleList=new ListView{Left=18,Top=226,Width=324,Height=302,View=View.Details,FullRowSelect=true,HideSelection=false,MultiSelect=false,CheckBoxes=false,Name="modules"};
        moduleList.Columns.Add("依赖",205);moduleList.Columns.Add("状态",94);p.Controls.Add(moduleList);
        foreach(var spec in ModuleSpec.All.Where(s=>PlayerOptions.Mandatory(s.Id))){var row=new ListViewItem(spec.Name){Tag=spec.Id};row.SubItems.Add("");moduleList.Items.Add(row);}
        moduleList.MouseClick+=(s,e)=>{var row=moduleList.GetItemAt(e.X,e.Y);if(row!=null)OpenUrl(ModuleSpec.Find((string)row.Tag).Source);};
        moduleList.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter&&moduleList.SelectedItems.Count==1)OpenUrl(ModuleSpec.Find((string)moduleList.SelectedItems[0].Tag).Source);};
        L(p,"订阅与下载由 Steam 管理。\r\n点击依赖可打开对应来源页面。",18,544,324,66).ForeColor=Muted;
        optionPanel=new Panel{Left=360,Top=128,Width=564,Height=479,AutoScroll=true,Name="playerOptions"};p.Controls.Add(optionPanel);
        var stack=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,ColumnCount=1,Padding=new Padding(0,0,8,8),Name="playerSettingsTable"};stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));optionPanel.Controls.Add(stack);
        string[][] groups={new[]{"armory35","我方装备"},new[]{"br1loadout","敌方装备、投掷物与伤害"},new[]{"objectives","爆破目标"},new[]{"stage","复活与失败重试"},new[]{"hud","屏幕信息"},new[]{"feedback","击杀反馈"},new[]{"botvote","房间投票"},new[]{"replay","游玩日志"}};
        foreach(var group in groups){string id=group[0];var spec=ModuleSpec.Find(id);var box=new GroupBox{Text=group[1],Name="options_"+id,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Dock=DockStyle.Fill,Padding=new Padding(10,8,10,8),Margin=new Padding(0,0,0,12)};stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));stack.Controls.Add(box,0,stack.RowCount++);
            var table=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,ColumnCount=2,Margin=Padding.Empty};table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,60));table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,40));box.Controls.Add(table);int row=0;
            if(PresetScopes.GameplayToggle(id)){var toggle=new CheckBox{Text="启用"+group[1],Name="enable_"+id,AutoSize=true,Margin=new Padding(0,4,0,8)};playerToggles[id]=toggle;table.Controls.Add(toggle,0,row++);table.SetColumnSpan(toggle,2);toggle.CheckedChanged+=(s,e)=>{if(binding)return;profile.Module(id).Enabled=toggle.Checked;RefreshModuleRows();BindStageOptions();ShowModule();UpdateStatus();};}
            if(id=="stage"){var jump=B(table,"开局次数与额度分配 → 首页",0,0,285,32,FocusStageSettings);jump.Name="openStageSettings";table.SetCellPosition(jump,new TableLayoutPanelCellPosition(0,row++));table.SetColumnSpan(jump,2);}
            foreach(var setting in spec.Settings.Where(o=>PresetScopes.GameplayOption(id,o.Key))){var s=setting;var label=new Label{Text=id=="br1loadout"&&s.Key=="supply"?"敌方补给点数（增强战术）":id=="armory35"?"我方装备点数（玩家与 Bot）":s.Label,AutoSize=true,MaximumSize=new Size(295,0),Anchor=AnchorStyles.Left,Margin=new Padding(0,8,8,4)};table.Controls.Add(label,0,row);Control editor;
                if(s.Kind=="toggle"){var c=new CheckBox{Text="开启",AutoSize=true,Anchor=AnchorStyles.Right,Margin=new Padding(4,8,4,4)};c.CheckedChanged+=(o,e)=>{if(!binding){profile.Module(id).Options[s.Key]=c.Checked?"1":"0";UpdateStatus();}};editor=c;}
                else if(s.Kind=="number"){var c=new NumericUpDown{Width=150,Minimum=s.Min,Maximum=s.Max,Anchor=AnchorStyles.Right,Margin=new Padding(4,8,4,4)};c.ValueChanged+=(o,e)=>{if(!binding){profile.Module(id).Options[s.Key]=((int)c.Value).ToString();UpdateStatus();}};editor=c;}
                else{var c=new LocalizedComboBox{Width=180,DropDownStyle=ComboBoxStyle.DropDownList,Anchor=AnchorStyles.Right,Margin=new Padding(4,8,4,4)};c.Items.AddRange(s.Captions);c.SelectedIndexChanged+=(o,e)=>{if(!binding&&c.SelectedIndex>=0){profile.Module(id).Options[s.Key]=s.Values[c.SelectedIndex];UpdateStatus();}};editor=c;}
                editor.Name=id+"_"+s.Key;playerEditors[editor.Name]=editor;table.Controls.Add(editor,1,row++);
                string note=id=="br1loadout"&&s.Key=="supply"?"所有战术档位共用此敌方装备预算，默认 32 点；我方装备点数独立设置。":s.Description;
                var help=StageNote(note,495);table.Controls.Add(help,0,row++);table.SetColumnSpan(help,2);
            }
            if(id=="replay"){var note=StageNote(PlayerOptions.Overview(id),495);table.Controls.Add(note,0,row++);table.SetColumnSpan(note,2);}
        }
    }
    private void BuildJoin(Control p){
        L(p,"局域网服务器设置",18,20,898,34).Font=new Font(Font.FontFamily,14,FontStyle.Bold);
        L(p,"真实局域网：好友从游戏服务器浏览器的 LAN 列表加入。\r\nTailscale：在首页启用虚拟局域网兼容，并分享下方可访问的地址或加入链接。",18,70,898,70).ForeColor=Muted;
        L(p,"本机连接地址",18,162,898,28);
        shareAddress=C(p,18,204,500,"shareAddress");B(p,"刷新网卡",528,202,92,34,RefreshSharing);
        var copyAddress=B(p,"复制地址",630,202,130,34,()=>CopyRoom(false));copyAddress.Name="copyRoomAddress";
        var copyLink=B(p,"复制加入链接",770,202,146,34,()=>CopyRoom(true));copyLink.Name="copyJoinLink";
        L(p,"服务端端口：27016。选择好友可以访问的网卡地址；复制结果会包含端口。",18,252,898,44).ForeColor=Muted;
        L(p,"联机准备",18,324,898,30).Font=new Font(Font.FontFamily,13,FontStyle.Bold);
        L(p,"房主先在“仅开服 / 服务器状态”或首页启动房间，再让好友连接。\r\n好友需要拥有游戏并完成所需资源下载，无需运行本启动器。\r\n工坊订阅和地图下载在游戏或 Steam 中管理，下载完成后回到首页刷新地图。",18,374,898,100).ForeColor=Muted;
        B(p,"查看服务器状态",18,506,246,38,()=>tabs.SelectedTab=serverPage);
        B(p,"修改开局选项",282,506,246,38,()=>tabs.SelectedIndex=0);
        tabs.SelectedIndexChanged+=(s,e)=>{if(tabs.SelectedTab==sharingPage)RefreshSharing();};RefreshSharing();
    }
    private void RefreshSharing(){if(shareAddress==null)return;shareAddress.Items.Clear();foreach(var entry in LanSession.ShareEndpoints(virtualLan!=null&&virtualLan.Checked))shareAddress.Items.Add(entry);if(shareAddress.Items.Count>0)shareAddress.SelectedIndex=0;}
    private void CopyRoom(bool link){ReadControls();var entry=shareAddress.SelectedItem as ShareEndpoint;if(entry==null)throw new IOException("未检测到可分享的网卡地址，请连接局域网或 Tailscale 后刷新网卡。");int port=profile.NeedsServer?ManagedServer.GamePort:27015;string text=link?LanSession.JoinUrl(entry.Address,port):entry.Address+":"+port;Clipboard.SetText(text);status.Text="已复制"+(link?"加入链接":"房间地址")+"："+text;}
    private void ReadControls(){if(binding)return;profile.Name=profileName.Text.Trim();var map=mapBox.SelectedItem as MapSpec;if(map!=null)profile.Map=map.Token;if(enemyCount.SelectedItem!=null)profile.Enemies=(int)enemyCount.SelectedItem;profile.FriendlyBots=(int)friendlyCount.Value;profile.Difficulty=difficultyBox.SelectedIndex;if(tacticsBox.SelectedItem!=null){int tactical=(int)tacticsBox.SelectedItem;profile.TacticalDifficulty=tactical;}profile.MaxRounds=(int)maxRounds.Value;profile.FriendlyFire=friendlyFire.Checked;profile.VirtualLan=virtualLan.Checked;}
    private void BindProfile(){
        PlayerOptions.Normalize(profile);
        binding=true;try{profileName.Text=profile.Name;mapBox.Items.Clear();foreach(var m in MapSpec.Create(content))mapBox.Items.Add(m);int selected=0;for(int i=0;i<mapBox.Items.Count;i++)if(((MapSpec)mapBox.Items[i]).Token==profile.Map)selected=i;
            if(!mapBox.Items.Cast<MapSpec>().Any(m=>m.Token==profile.Map)){mapBox.Items.Add(new MapSpec{Name=profile.Map+" · 预设地图",Token=profile.Map});selected=mapBox.Items.Count-1;}mapBox.SelectedIndex=selected;
            enemyCount.Items.Clear();foreach(int n in SessionProfile.EnemyChoices)enemyCount.Items.Add(n);if(!enemyCount.Items.Contains(profile.Enemies))enemyCount.Items.Add(profile.Enemies);enemyCount.SelectedItem=profile.Enemies;friendlyCount.Value=profile.FriendlyBots;difficultyBox.SelectedIndex=profile.Difficulty;maxRounds.Value=profile.MaxRounds;friendlyFire.Checked=profile.FriendlyFire;virtualLan.Checked=profile.VirtualLan;
            playerBox.SelectedIndex=0;BindTacticalChoices();BindStageOptions();RefreshModuleRows();if(moduleList.SelectedItems.Count==0)moduleList.Items[0].Selected=true;
        }finally{binding=false;}ShowModule();UpdateStatus();
    }
    private string ModuleReadiness(ModuleSpec spec){
        if(spec.Id=="armory35")return content.WorkshopIds.Contains("859127166")?"资源已下载":"需订阅下载";
        if(AiEnhancements.Ids.Contains(spec.Id)&&!content.WorkshopIds.Contains(spec.WorkshopId))return "等待工坊下载";
        if(spec.Id=="feedback"&&!profile.RequiresPlugin("feedback"))return "原生播报就绪";
        if(spec.Id=="br1loadout")return "本地适配已集成";
        if(!spec.ServerPlugin)return "游戏自带";
        return ManagedServer.Installed(spec.Id)?"已安装":"待安装";
    }
    private void RefreshModuleRows(){bool previous=binding;binding=true;try{foreach(ListViewItem row in moduleList.Items){string id=(string)row.Tag;var spec=ModuleSpec.Find(id);string readiness=ModuleReadiness(spec);row.Text=UiText.T(spec.Name);row.SubItems[1].Text=UiText.T(readiness);row.ForeColor=readiness.Contains("等待")||readiness.Contains("需")?Color.Firebrick:Ink;}recordLog.Checked=profile.Enabled("replay");recordLog.Enabled=!sessionActive;}finally{binding=previous;}}
    private void ShowModule(){bool previous=binding;binding=true;try{
        foreach(var pair in playerToggles){pair.Value.Checked=profile.Enabled(pair.Key);pair.Value.Enabled=!sessionActive&&!GameplayLocked;}
        foreach(var spec in ModuleSpec.All)foreach(var setting in spec.Settings){Control editor;if(!playerEditors.TryGetValue(spec.Id+"_"+setting.Key,out editor))continue;string value=profile.Value(spec.Id,setting.Key);if(editor is CheckBox)((CheckBox)editor).Checked=value=="1";else if(editor is NumericUpDown)((NumericUpDown)editor).Value=Int32.Parse(value);else ((ComboBox)editor).SelectedIndex=Array.IndexOf(setting.Values,value);editor.Enabled=profile.Enabled(spec.Id)&&!sessionActive&&!GameplayLocked;}
    }finally{binding=previous;}}
    private void UpdateStatus(){if(binding||status==null)return;ReadControls();int enabled=ModuleSpec.All.Count(s=>profile.Enabled(s.Id));selectionSummary.Text=(enabled==0?"本次使用原版规则。":"本次启用 "+enabled+" 个模块；玩法在“玩法设置”调整。")+"\r\n"+(profile.Enabled("stage")?"开局每人 "+profile.Value("stage","lives")+" 次；新目标"+(profile.Toggle("stage","carryFixed")?"固定 "+profile.Value("stage","carryLives")+" 次":"沿用本图历史最大额度")+"；失败重试 +"+profile.Value("stage","retryBonus")+" 次；"+(profile.Value("stage","retryLimit")=="0"?"重试不限次数。":"每点最多重试 "+profile.Value("stage","retryLimit")+" 次。" ):"个人复活 / 阶段重试未启用。")+" 命中提示关闭。";
        var issues=new List<string>();if(!GameInstall.IsGameRoot(rootBox.Text))issues.Add("选择有效游戏目录");if(!profile.Theater().Ready(content))issues.Add("订阅并下载 35AB 公开包");if(!content.Maps.Contains(profile.Map))issues.Add("下载所选地图");if(profile.NeedsServer&&!LanSession.MapReady(ManagedServer.Root,profile.Map,content))issues.Add("准备所选地图的完整地图包及导航");if(profile.NeedsServer&&!ManagedServer.ProfileReady(profile))issues.Add(ManagedServer.ReadinessMessage(profile));
        string bundleIssue=ManagedServer.BundleIssue(profile,AppDomain.CurrentDomain.BaseDirectory);if(bundleIssue!=null)issues.Add(bundleIssue);
        string[] missingSources=AiWorkshopSources.Missing(profile,content);if(missingSources.Length>0)issues.Add("等待工坊来源下载："+String.Join("、",missingSources));
        startButton.Enabled=!sessionActive&&!InstallationBusy;clientButton.Enabled=!sessionActive&&!InstallationBusy;restoreButton.Enabled=!sessionActive&&!InstallationBusy;UpdateGameplayLock();
        if(!sessionActive)status.Text=issues.Count==0?"已准备好。可直接开始。":"开始前需要："+String.Join("；",issues)+"。";
        instructions.Text=(profile.VirtualLan?"虚拟局域网兼容已启用；Tailscale 使用 IP / 域名加入，房间不列入公开匹配列表。\r\n":"普通局域网模式；使用 Tailscale 等软件时请勾选虚拟局域网兼容。\r\n")+(profile.NeedsServer?"本机地址自动选择，无需填写主机 IP；连接地址见“局域网服务器设置”。\r\nEsc 投票面板可修改 AI 难度、数量和 AI 队友；进攻或守点失败均重新进攻该点。":"本模式使用游戏自带本地房间；由游戏处理服务器工坊下载。退出后清理临时配置。");RefreshServerPage();
    }
    private void RefreshContent(){EnsureIdle();ReadControls();UseWaitCursor=true;try{content=LocalContent.Scan(install,rootBox.Text);BindProfile();}finally{UseWaitCursor=false;}}
    private sealed class PresetItem{public string Name,File;public override string ToString(){if(String.IsNullOrEmpty(File))return Name;string file=Path.GetFileName(File);if(String.Equals(file,ProfileStore.FileName(Name),StringComparison.OrdinalIgnoreCase))return Name;string stem=Path.GetFileNameWithoutExtension(file);return Name+" [副本 "+stem.Substring(Math.Max(0,stem.Length-8))+"]";}}
    private void RefreshSaved(){ProfileStore.MigrateReadableNames(dataDir);savedBox.Items.Clear();
        if(Directory.Exists(dataDir))foreach(string file in Directory.GetFiles(dataDir,"preset-*.json")){try{var q=OpeningPresetStore.Load(file);savedBox.Items.Add(new PresetItem{Name=q.Name,File=file});}catch{}}
        savedBox.SelectedIndex=-1;int fallback=-1;for(int i=0;i<savedBox.Items.Count;i++){var item=(PresetItem)savedBox.Items[i];if(!String.Equals(item.Name,profile.Name,StringComparison.OrdinalIgnoreCase))continue;if(fallback<0)fallback=i;if(String.Equals(Path.GetFileName(item.File),ProfileStore.FileName(item.Name),StringComparison.OrdinalIgnoreCase)){savedBox.SelectedIndex=i;break;}}if(savedBox.SelectedIndex<0)savedBox.SelectedIndex=fallback;
    }
    private void LoadPreset(){EnsureIdle();var item=savedBox.SelectedItem as PresetItem;if(item==null)return;OpeningPresetStore.Load(item.File).Apply(profile);BindProfile();presetStatus.Text="已加载："+profile.Name;}
    private void SavePreset(){ReadControls();profile.Validate();string path=Path.Combine(dataDir,ProfileStore.FileName(profile.Name));OpeningPresetStore.Save(path,OpeningPreset.Capture(profile));RefreshSaved();for(int i=0;i<savedBox.Items.Count;i++)if(((PresetItem)savedBox.Items[i]).File==path)savedBox.SelectedIndex=i;presetStatus.Text="已保存开局设置："+profile.Name;}
    private void DeletePreset(){EnsureIdle();var item=savedBox.SelectedItem as PresetItem;if(item==null)return;if(MessageBox.Show(UiText.T("删除已保存预设“"+item.Name+"”？当前界面的设置仍可继续编辑。"),UiText.T("删除预设"),MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;File.Delete(item.File);RefreshSaved();presetStatus.Text="已删除预设："+item.Name;}
    private void ImportPreset(){EnsureIdle();using(var d=new OpenFileDialog{Filter=UiText.T("战术预设 (*.json)|*.json"),Title=UiText.T("导入启动器预设")})if(d.ShowDialog()==DialogResult.OK){var q=OpeningPresetStore.Load(d.FileName);OpeningPresetStore.Save(Path.Combine(dataDir,ProfileStore.FileName(q.Name)),q);q.Apply(profile);RefreshSaved();BindProfile();presetStatus.Text="已导入："+profile.Name;}}
    private void ExportPreset(){ReadControls();profile.Validate();using(var d=new SaveFileDialog{Filter=UiText.T("战术预设 (*.json)|*.json"),FileName=ProfileStore.FileName(profile.Name)})if(d.ShowDialog()==DialogResult.OK)OpeningPresetStore.Save(d.FileName,OpeningPreset.Capture(profile));}
    private void ExportConfig(){ReadControls();profile.Validate();using(var d=new SaveFileDialog{Filter=UiText.T("服务端配置 (*.cfg)|*.cfg"),FileName="tactical-session.cfg"})if(d.ShowDialog()==DialogResult.OK)File.WriteAllText(d.FileName,ProfileStore.Rules(profile),new UTF8Encoding(false));}
    private void EnsureIdle(){if(sessionActive||InstallationBusy||LanSession.GameRunning())throw new InvalidOperationException("请先退出本次游戏，再更换配置。");}
    private void LaunchGame(bool host){
        EnsureIdle();ValidateSession(host,true);serverOnlyMode=false;
        string root=rootBox.Text;try{
            PrepareClient(profile);
            if(host&&!profile.NeedsServer)File.WriteAllText(Path.Combine(LanSession.SessionDir(root),@"cfg\codex_lan_rules.cfg"),ProfileStore.Rules(profile),Encoding.ASCII);
            activeRoot=root;sessionActive=true;seenGame=false;launchTime=DateTime.UtcNow;
            string args=host&&!profile.NeedsServer?LanSession.Arguments(profile.VirtualLan):LanSession.ClientArguments(host?LanSession.LocalAddress():null,ManagedServer.GamePort);
            Process.Start(new ProcessStartInfo(install.SteamExe,args){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(install.SteamExe)});
            SetSessionUi(false);status.Text="已交给 Steam 启动，本次使用："+profile.Name;
            if(host&&profile.NeedsServer){
                status.Text="正在启动游戏，随后启动本地服务端…";UseWaitCursor=true;
                try{var deadline=DateTime.UtcNow.AddSeconds(45);while(!LanSession.GameRunning()&&DateTime.UtcNow<deadline){System.Threading.Thread.Sleep(250);Application.DoEvents();}if(!LanSession.GameRunning())throw new IOException("Steam 尚未启动游戏，请检查 Steam 是否等待操作。");seenGame=true;serverSession.Start(profile,content);status.Text="正在启动本地服务端，可在“仅开服 / 服务器状态”查看进度。";}finally{UseWaitCursor=false;}
            }
        }catch{serverSession.Stop();try{CleanupClient();}finally{sessionActive=serverSession.Active||clientPrepared;SetSessionUi(!sessionActive);UpdateStatus();}throw;}
    }
    private void SetSessionUi(bool enabled){foreach(TabPage tab in tabs.TabPages)tab.Enabled=enabled||tab==serverPage||tab==sharingPage||tab==logsPage||tab==installerPage;restoreButton.Enabled=enabled;startButton.Enabled=clientButton.Enabled=enabled;UpdateStageAvailability();RefreshServerPage();RefreshInstallationUi();}
    private void TickSession(object sender,EventArgs e){
        try{TickInstallation();TickOwnedSessions();}catch(Exception ex){status.Text="监控或清理未完成："+ex.Message;ShowFromTray();}
    }
    private void OnClosing(object sender,FormClosingEventArgs e){if(sessionActive||reportTask!=null||InstallationBusy){e.Cancel=true;hiddenAfterClose=true;tray.Visible=true;Hide();tray.ShowBalloonTip(2500,UiText.T("本地战术启动器"),UiText.T(InstallationBusy?"安装或修复会在后台继续，可从托盘重新打开或取消。":"启动器已转到托盘；房间继续运行，可从托盘重新打开或停止。"),ToolTipIcon.Info);}}
    private static void OpenUrl(string url){Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
    public SessionProfile Snapshot(){ReadControls();return profile.Clone();}
    public void SwitchLanguage(string language,bool persist=false){bool previous=binding;changingLanguage=true;binding=true;try{UiText.Select(language,persist);languageBox.SelectedIndex=UiText.English?1:0;languageHint.Text=UiText.English?"语言：":"Language:";textBinder.Refresh();RefreshModuleRows();RefreshReplayPreview();RefreshServerPage();LayoutStageSection();}finally{binding=previous;changingLanguage=false;}UpdateStatus();}
    public void Apply(SessionProfile p){p.Validate();profile=p.Clone();BindProfile();}
    public void SelectModule(string id){tabs.SelectedIndex=1;var handle=moduleList.Handle;var group=Controls.Find("options_"+id,true).FirstOrDefault();if(group!=null)optionPanel.ScrollControlIntoView(group);}
    public void SelectStageSettings(){FocusStageSettings();}
    public void Render(string file,int tab=0){tabs.SelectedIndex=tab;ShowInTaskbar=false;var handle=Handle;CreateChildren(this);RefreshSharing();PerformLayout();using(var bitmap=new Bitmap(Width,Height)){DrawToBitmap(bitmap,new Rectangle(0,0,Width,Height));bitmap.Save(file,ImageFormat.Png);}}
    private static void CreateChildren(Control c){foreach(Control child in c.Controls){var handle=child.Handle;CreateChildren(child);}}
    protected override void Dispose(bool disposing){if(disposing){timer.Stop();timer.Dispose();if(tray!=null){tray.Visible=false;tray.ContextMenuStrip.Dispose();tray.Dispose();}}base.Dispose(disposing);}
}

public static class Launcher {
    [STAThread]public static int Main(string[] args){try{
        string requestedLanguage=null;
        for(int index=0;index<args.Length;index++)if(args[index]=="--language"){
            if(index+1>=args.Length || (args[index+1]!="en" && args[index+1]!="zh-CN"))throw new ArgumentException("Use --language en or --language zh-CN");
            requestedLanguage=args[index+1];args=args.Take(index).Concat(args.Skip(index+2)).ToArray();break;
        }
        if(args.Length==2&&args[0]=="--self-test")UiText.Select("zh-CN",false);else UiText.Initialize(requestedLanguage);
        if(args.Length==2&&args[0]=="--analyze-log"){ReplayAnalysis.Analyze(args[1]);return 0;}
        if(args.Length==2&&(args[0]=="--seed-presets"||args[0]=="--seed-public-presets")){
            string path=Path.Combine(args[1],ProfileStore.FileName(SessionProfile.MainName));if(args[0]=="--seed-public-presets"||!File.Exists(path)){var main=SessionProfile.CreateMain(true);PlayerOptions.Normalize(main);OpeningPresetStore.Save(path,OpeningPreset.Capture(main));}return 0;
        }
        if(args.Length==2&&args[0]=="--self-test"){LanTests.Run(args[1]);return 0;}
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);var install=GameInstall.Discover();var content=String.IsNullOrEmpty(install.Root)?new LocalContent():LocalContent.Scan(install,install.Root);
        bool review=(args.Length==1&&args[0]=="--review")||(args.Length==2&&args[0]=="--preview-all")||File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"review-mode.txt"));
        using(var form=new LanForm(install,content,null,review?SessionProfile.CreateMain(true):null)){
            if(args.Length==2&&args[0]=="--preview-all"){Directory.CreateDirectory(args[1]);for(int i=0;i<6;i++)form.Render(Path.Combine(args[1],"preview-"+i+".png"),i);foreach(var mod in ModuleSpec.All){form.SelectModule(mod.Id);form.Render(Path.Combine(args[1],"module-"+mod.Id+".png"),1);}return 0;}
            Application.Run(form);
        }return 0;
    }catch(Exception ex){if(args.Length==2&&args[0]=="--self-test"){Directory.CreateDirectory(args[1]);File.WriteAllText(Path.Combine(args[1],"FAILED.txt"),ex.ToString());return 1;}MessageBox.Show(UiText.T(ex.Message),UiText.T("Insurgency 本地战术启动器"));return 1;}}
}


