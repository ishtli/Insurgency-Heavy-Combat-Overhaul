using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

public sealed class GameInstall {
    public string Root, SteamExe;
    public static string ActiveSteamId(){try{using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam\ActiveProcess")){object value=key==null?null:key.GetValue("ActiveUser");if(value==null)return "";uint account=value is int?unchecked((uint)(int)value):Convert.ToUInt32(value);return account==0?"":(76561197960265728UL+account).ToString(System.Globalization.CultureInfo.InvariantCulture);}}catch{return "";}}
    public readonly List<string> Libraries = new List<string>();
    public static GameInstall Discover() {
        var result = new GameInstall();
        using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam")) {
            string steam = key == null ? null : key.GetValue("SteamPath") as string;
            if (String.IsNullOrEmpty(steam)) return result;
            steam = steam.Replace('/', '\\'); result.SteamExe = Path.Combine(steam, "steam.exe");
            result.Libraries.Add(steam);
            string file = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
            if (File.Exists(file)) foreach (Match m in Regex.Matches(File.ReadAllText(file), "\"path\"\\s+\"([^\"]+)\"")) {
                string p = m.Groups[1].Value.Replace(@"\\", @"\");
                if (!result.Libraries.Contains(p, StringComparer.OrdinalIgnoreCase)) result.Libraries.Add(p);
            }
            foreach (string library in result.Libraries) {
                file = Path.Combine(library, @"steamapps\appmanifest_222880.acf");
                if (!File.Exists(file)) continue;
                Match m = Regex.Match(File.ReadAllText(file), "\"installdir\"\\s+\"([^\"]+)\"");
                if (m.Success && m.Groups[1].Value == Path.GetFileName(m.Groups[1].Value)) {
                    string root = Path.Combine(library, "steamapps", "common", m.Groups[1].Value);
                    if (IsGameRoot(root)) { result.Root = root; break; }
                }
            }
        }
        return result;
    }
    public static bool IsGameRoot(string root) {
        if (String.IsNullOrWhiteSpace(root)) return false;
        try {
            string info = Path.Combine(root, @"insurgency\gameinfo.txt");
            return File.Exists(info) && Regex.IsMatch(File.ReadAllText(info), @"SteamAppId\s+222880", RegexOptions.IgnoreCase)
                && (File.Exists(Path.Combine(root, "insurgency_x64.exe")) || File.Exists(Path.Combine(root, "insurgency.exe")));
        } catch { return false; }
    }
}

public sealed class LocalContent {
    public readonly HashSet<string> Theaters = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public readonly HashSet<string> Maps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public readonly HashSet<string> CheckpointMaps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public readonly HashSet<string> WorkshopIds = new HashSet<string>();
    public readonly Dictionary<string,List<string>> Packages = new Dictionary<string,List<string>>();
    public readonly Dictionary<string,List<string>> MapArchives = new Dictionary<string,List<string>>(StringComparer.OrdinalIgnoreCase);
    public readonly Dictionary<string,List<MapFile>> MapFiles = new Dictionary<string,List<MapFile>>(StringComparer.OrdinalIgnoreCase);
    public readonly List<string> Notes = new List<string>();
    public static LocalContent Scan(GameInstall install, string root) {
        var content = new LocalContent();
        var dirs = new List<string>();
        var supportedIds = new HashSet<string>(ModSpec.Create().SelectMany(m=>m.Requirements).Concat(AiWorkshopSources.AllIds));
        foreach (string library in install.Libraries) {
            string workshop = Path.Combine(library, @"steamapps\workshop\content\222880");
            if (!Directory.Exists(workshop)) continue;
            dirs.Add(workshop);
        }
        foreach (string relative in new[] { @"insurgency\custom", @"insurgency\download", @"insurgency\content" }) {
            string p = Path.Combine(root, relative); if (Directory.Exists(p)) dirs.Add(p);
        }
        foreach (string p in new[] { Path.Combine(root, @"insurgency\maps"), Path.Combine(root, @"insurgency\download\maps") }) {
            if (!Directory.Exists(p)) continue;
            foreach (string bsp in Directory.GetFiles(p, "*.bsp", SearchOption.AllDirectories)) {
                string name = Path.GetFileNameWithoutExtension(bsp);
                if (SafeToken(name)) content.Maps.Add(name);
            }
        }
        foreach (string dir in dirs) {
            foreach (string archive in Directory.GetFiles(dir, "*.vpk", SearchOption.AllDirectories)) {
                if (Regex.IsMatch(archive, @"_\d{3}\.vpk$", RegexOptions.IgnoreCase)) continue;
                try {
                    List<VpkEntry> entries = Vpk.Read(archive);
                    long archiveLength=new FileInfo(archive).Length;
                    if(entries.Any(e=>e.ArchiveIndex==0x7fff&&e.DataStart+(long)e.Offset+e.Length>archiveLength))throw new IOException("地图/资源包尚未下载完整");
                    var archiveFiles=new List<string>{archive};
                    foreach (ushort index in entries.Where(e => e.Length > 0 && e.ArchiveIndex != 0x7fff).Select(e => e.ArchiveIndex).Distinct()) {
                        string shard = archive.EndsWith("_dir.vpk", StringComparison.OrdinalIgnoreCase)
                            ? archive.Substring(0, archive.Length - 8) + "_" + index.ToString("D3") + ".vpk" : "";
                        if (!File.Exists(shard)) throw new IOException("下载尚未完成");
                        long end = entries.Where(e => e.ArchiveIndex == index).Max(e => (long)e.Offset + e.Length);
                        if (new FileInfo(shard).Length < end) throw new IOException("分卷尚未下载完成");
                        archiveFiles.Add(shard);
                    }
                    Match item = Regex.Match(archive, @"[\\/]steamapps[\\/]workshop[\\/]content[\\/]222880[\\/](\d+)[\\/]");
                    bool supported = item.Success && supportedIds.Contains(item.Groups[1].Value);
                    if (supported) {
                        string id=item.Groups[1].Value;
                        content.WorkshopIds.Add(id);
                        if(!content.Packages.ContainsKey(id))content.Packages[id]=new List<string>();
                        if(!content.Packages[id].Contains(archive))content.Packages[id].Add(archive);
                        foreach(ushort index in entries.Where(e=>e.Length>0&&e.ArchiveIndex!=0x7fff).Select(e=>e.ArchiveIndex).Distinct()) {
                            string shard=archive.Substring(0,archive.Length-8)+"_"+index.ToString("D3")+".vpk";
                            if(!content.Packages[id].Contains(shard))content.Packages[id].Add(shard);
                        }
                    }
                    foreach (VpkEntry e in entries) {
                        string p = e.Path.Replace('\\', '/');
                        if (supported && p.StartsWith("scripts/theaters/", StringComparison.OrdinalIgnoreCase) && p.EndsWith(".theater", StringComparison.OrdinalIgnoreCase)) {
                            string name = p.Substring("scripts/theaters/".Length);
                            name = name.Substring(0, name.Length - ".theater".Length);
                            if (SafeToken(name)) content.Theaters.Add(name);
                        }
                        if (p.StartsWith("maps/", StringComparison.OrdinalIgnoreCase) && p.EndsWith(".bsp", StringComparison.OrdinalIgnoreCase)) {
                            string name = Path.GetFileNameWithoutExtension(p); if (SafeToken(name)) {
                                content.Maps.Add(name);
                                CommunityMaps.RegisterArchive(content,name,entries,archiveFiles);
                            }
                        }
                    }
                } catch (Exception ex) { content.Notes.Add(Path.GetFileName(archive) + ": " + ex.Message); }
            }
        }
        foreach(string dir in dirs.Distinct(StringComparer.OrdinalIgnoreCase)) {
            try{CommunityMaps.ScanLoose(content,dir);}catch(Exception ex){content.Notes.Add(Path.GetFileName(dir)+": "+ex.Message);}
        }
        return content;
    }
    public static bool SafeToken(string s) { return s != null && Regex.IsMatch(s, @"^[A-Za-z0-9_][A-Za-z0-9_.-]{0,110}$") && !s.Contains(".."); }
    public static bool IsMapArchive(IEnumerable<VpkEntry> entries){
        return entries.All(e=>CommunityMaps.SafeAsset(e.Path.Replace('\\','/')));
    }
}

public sealed class ModSpec {
    public string Name, Theater, Description, Id;
    public string[] Requirements;
    public bool Ready(LocalContent c) { return Theater.Length == 0 || (c.Theaters.Contains(Theater) && Requirements.All(c.WorkshopIds.Contains)); }
    public string Url { get { return "https://steamcommunity.com/sharedfiles/filedetails/?id=" + Id; } }
    public static List<ModSpec> Create() {
        return new List<ModSpec> {
            new ModSpec { Name="35 Angry Bots · 工坊公开版 [859127166]", Theater="theater_35angrybots8p_modern_default", Id="859127166", Requirements=new[]{"859127166"}, Description="AgentDelta 的 The Armory: Expanded - 35 Angry Bots Version；本工具采用现代武器基础玩法。自爆兵需要服务器插件；原生 AI、人数、地图和重开投票由游戏提供。" },
            new ModSpec { Name="原版 Checkpoint · 轻量基线", Theater="", Id="", Requirements=new string[0], Description="无需额外玩法模组。适合先检查局域网联通，或练习掩体、压制与交叉掩护。已订阅的外观模组仍可能影响画面。" },
        };
    }
    public override string ToString() { return Name; }
}

public sealed class MapSpec {
    public string Name, Token, Id;
    public override string ToString() { return Name; }
    public static List<MapSpec> Create(LocalContent c) {
        var maps = new List<MapSpec> {
            new MapSpec {Name="Ministry · 室内 / 办公楼", Token="ministry_coop"},
            new MapSpec {Name="Contact · 街道 / 建筑推进", Token="contact_coop"},
            new MapSpec {Name="District · 街区", Token="district_coop"},
            new MapSpec {Name="Market · 市场巷战", Token="market_coop"},
            new MapSpec {Name="Siege · 街区攻坚", Token="siege_coop"},
            new MapSpec {Name="Revolt · 城区", Token="revolt_coop"},
            new MapSpec {Name="Tell · 巷道", Token="tell_coop"},
            new MapSpec {Name="Verticality · 高低差", Token="verticality_coop"},
            new MapSpec {Name="Embassy", Token="embassy_coop"},
            new MapSpec {Name="Buhriz", Token="buhriz_coop"},
            new MapSpec {Name="Dry Canal", Token="drycanal_coop"},
            new MapSpec {Name="Heights", Token="heights_coop"},
            new MapSpec {Name="Sinjar", Token="sinjar_coop"},
        };
        maps.RemoveAll(m=>!c.Maps.Contains(m.Token));
        var existing = new HashSet<string>(maps.Select(m => m.Token), StringComparer.OrdinalIgnoreCase);
        foreach (string token in c.CheckpointMaps.OrderBy(x=>x,StringComparer.OrdinalIgnoreCase)) if(c.Maps.Contains(token)&&existing.Add(token)) maps.Add(new MapSpec {Name=token + " · 已下载", Token=token});
        return maps;
    }
}

public sealed class ShareEndpoint {
    public string Address,Label;
    public int Priority;
    public override string ToString(){return Label;}
}

public sealed class PlayPreset {
    public string Name;
    public int Enemies, FriendlyBots;
    public override string ToString() { return Name; }
    public static PlayPreset[] All = {
        new PlayPreset {Name="单人 + 2 个 AI 队友 · 10 敌人", Enemies=10, FriendlyBots=SessionProfile.MaxFriendlyBots},
        new PlayPreset {Name="2 人协作 · 15 敌人", Enemies=15, FriendlyBots=0},
        new PlayPreset {Name="3–4 人推进 · 25 敌人", Enemies=25, FriendlyBots=0},
        new PlayPreset {Name="35 Angry Bots · 35 敌人", Enemies=35, FriendlyBots=0}
    };
}

public static class ClientUi {
    // Derive vote labels from this user's installed game; retain all native strings.
    private static Tuple<int,int> Block(string text,string name){
        Match match=Regex.Match(text,"(?m)^\\s*\"?"+Regex.Escape(name)+"\"?\\s*\\{");
        if(!match.Success)throw new IOException("未找到游戏界面定义："+name);
        int open=text.IndexOf('{',match.Index),depth=1;bool quoted=false;
        for(int i=open+1;i<text.Length;i++){
            char c=text[i];if(quoted){if(c=='\\'){i++;continue;}if(c=='\"')quoted=false;continue;}
            if(c=='\"'){quoted=true;continue;}if(c=='/'&&i+1<text.Length&&text[i+1]=='/'){while(i<text.Length&&text[i]!='\n')i++;continue;}
            if(c=='{')depth++;else if(c=='}'&&--depth==0)return Tuple.Create(open,i);
        }throw new IOException("游戏界面定义不完整："+name);
    }
    public static string VoteLabels(string text){
        var block=Block(text,"Tokens");string tokens="\n\t\t\"GameUI_vote_title_AddFriendlyAI\" \"队友+ / Bot +\"\n\t\t\"GameUI_vote_title_RemoveFriendlyAI\" \"队友− / Bot −\"\n\t\t\"GameUI_vote_title_LocalBotDifficulty\" \"枪法 / Aim (0–10)\"\n\t\t\"GameUI_vote_title_LocalBotTactics\" \"战术 / Tactics (0–6)\"\n\t\t\"GameUI_vote_title_LocalBotCount\" \"敌人数 / Enemies\"\n";
        return text.Insert(block.Item2,tokens);
    }
    public static void Install(string root,bool vote){
        if(!vote)return;string dir=LanSession.SessionDir(root),owner=Path.Combine(dir,"owner.txt");
        if(!File.Exists(owner)||File.ReadAllText(owner)!="InsurgencyLocalLan-v1")throw new IOException("界面资源目录不属于本启动器。");
        var entries=Vpk.Read(Path.Combine(root,@"insurgency\insurgency_misc_dir.vpk"));
        var requested=new List<string>();foreach(string language in new[]{"english","schinese","tchinese"})requested.Add("resource/gameui_"+language+".txt");
        foreach(string path in requested){var entry=entries.SingleOrDefault(e=>e.Path==path);if(entry==null)throw new IOException("游戏缺少界面文件："+path);string target=Path.Combine(dir,path.Replace('/',Path.DirectorySeparatorChar));
            if(Directory.Exists(Path.GetDirectoryName(target))&&(File.GetAttributes(Path.GetDirectoryName(target))&FileAttributes.ReparsePoint)!=0)throw new IOException("界面资源目录不能是链接。");
            if(File.Exists(target)&&(File.GetAttributes(target)&FileAttributes.ReparsePoint)!=0)throw new IOException("界面资源文件不能是链接。");
            string text=Vpk.ReadText(entry);Directory.CreateDirectory(Path.GetDirectoryName(target));File.WriteAllText(target,VoteLabels(text),Encoding.Unicode);
        }
    }
}

public static class LanSession {
    private const string Marker = "InsurgencyLocalLan-v1";
    public static readonly string[] ManagedFiles = { "owner.txt", "mounts.txt", "map-files.txt", "codex_checkpoint_mapcycle.txt", "codex_subscribed_file_ids.txt", @"cfg\codex_lan_rules.cfg", @"cfg\codex_lan_boot.cfg", @"cfg\server_checkpoint.cfg", @"cfg\codex_ai_sources.cfg", @"cfg\codex_live_ai.cfg", @"sound\sound.cache", @"scripts\hudlayout.res", @"scripts\theaters\codex_ai.theater", @"scripts\theaters\codex_ai_checkpoint.theater", @"scripts\theaters\codex_ai_coop_shared.theater", @"scripts\theaters\codex_native.theater", @"scripts\theaters\codex_native_checkpoint.theater", @"scripts\theaters\codex_native_coop_shared.theater", @"resource\clientscheme.res", @"resource\gameui_english.txt", @"resource\gameui_schinese.txt", @"resource\gameui_tchinese.txt" };
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    private static extern bool CreateHardLink(string newFile,string existingFile,IntPtr reserved);
    public static bool GameRunning() { return Process.GetProcessesByName("insurgency").Length > 0 || Process.GetProcessesByName("insurgency_x64").Length > 0; }
    public static string SessionDir(string root) { return Path.GetFullPath(Path.Combine(root, @"insurgency\custom\zz_codex_lan")); }
    public static string Rules(ModSpec mod, PlayPreset preset, int enemies, int difficulty, int maxRounds, bool friendlyFire, bool virtualLan=false) {
        if (mod.Theater.Length > 0 && !LocalContent.SafeToken(mod.Theater)) throw new ArgumentException("模组名称无效");
        if (enemies < 1 || enemies > 40 || preset.FriendlyBots < 0 || preset.FriendlyBots > SessionProfile.MaxFriendlyBots) throw new ArgumentException("人数超出范围");
        if (difficulty < 0 || difficulty > 3) throw new ArgumentException("AI 难度范围为 0–3");
        if (maxRounds < 1 || maxRounds > 100) throw new ArgumentException("最多尝试轮数范围为 1–100（包含首轮）");
        var b = new StringBuilder();
        b.AppendLine("// Temporary local LAN rules, generated by Insurgency LAN Launcher");
        b.AppendLine("hostname \"Local Tactical LAN\"");
        b.AppendLine("sv_lan "+(virtualLan?"0":"1")+"\nhide_server 0\nsv_master_legacy_mode 1\nsetmaster disable\nsv_hibernate_when_empty 0\nsv_playlist custom\nsv_pure 0\nsv_password \"\"");
        b.AppendLine("mapcyclefile codex_checkpoint_mapcycle.txt\nmapcycledisabled 0\nsv_map_voting 1\nsv_map_voting_shuffle 0\nsv_workshop_mapcycle_start 0\nsv_vote_issue_changegamemode_allowed 0");
        b.AppendLine("mp_theater_override \"" + mod.Theater + "\"");
        b.AppendLine("mp_minteamplayers 1\nmp_coop_lobbysize 4\nsv_visiblemaxplayers 4\nins_bot_quota 0");
        b.AppendLine("mp_coop_ai_teammates " + (preset.FriendlyBots > 0 ? "1" : "0"));
        b.AppendLine("mp_coop_ai_teammate_count " + preset.FriendlyBots);
        b.AppendLine("ins_bot_difficulty " + difficulty);
        b.AppendLine("ins_bot_count_checkpoint_min " + enemies);
        b.AppendLine("ins_bot_count_checkpoint_max " + enemies);
        b.AppendLine("ins_bot_count_checkpoint_default " + enemies);
        b.AppendLine("mp_friendlyfire " + (friendlyFire ? "1" : "0"));
        b.AppendLine("mp_tkpunish 1\nmp_supply_token_base 16\nmp_supply_token_bot_base 18");
        b.AppendLine("mp_maxrounds " + maxRounds);
        b.AppendLine("mp_winlimit_coop 1\nmp_roundtime 1800");
        return b.ToString();
    }
    private static void CheckLocation(string root, string dir) {
        string expected = Path.GetFullPath(Path.Combine(root, @"insurgency\custom\zz_codex_lan"));
        if (!String.Equals(expected, dir, StringComparison.OrdinalIgnoreCase)) throw new IOException("配置目录不匹配");
        string p = dir;
        string stop = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar);
        while (p.Length >= stop.Length) {
            if (Directory.Exists(p) && (File.GetAttributes(p) & FileAttributes.ReparsePoint) != 0) throw new IOException("配置目录不能是符号链接或目录联接");
            if (String.Equals(p.TrimEnd(Path.DirectorySeparatorChar), stop, StringComparison.OrdinalIgnoreCase)) break;
            p = Path.GetDirectoryName(p); if (p == null) break;
        }
        foreach(string name in new[]{"cfg","sound","scripts","resource",@"scripts\theaters"}){string child=Path.Combine(dir,name);if(Directory.Exists(child)&&(File.GetAttributes(child)&FileAttributes.ReparsePoint)!=0)throw new IOException("配置子目录不能是符号链接或目录联接");}
    }
    public static void Install(string root, string map, ModSpec mod, PlayPreset preset, int enemies, int difficulty, int maxRounds, bool friendlyFire) {
        if (!LocalContent.SafeToken(map)) throw new ArgumentException("地图名称无效");
        string rules = Rules(mod, preset, enemies, difficulty, maxRounds, friendlyFire);
        string dir = SessionDir(root); CheckLocation(root, dir);
        if (Directory.Exists(dir)) Cleanup(root);
        Directory.CreateDirectory(Path.Combine(dir, "cfg"));
        File.WriteAllText(Path.Combine(dir, "owner.txt"), Marker, Encoding.ASCII);
        File.WriteAllText(Path.Combine(dir,"codex_checkpoint_mapcycle.txt"),CheckpointCycle(root),Encoding.ASCII);
        WriteWorkshopList(root,mod,map,null);
        File.WriteAllText(Path.Combine(dir, @"cfg\codex_lan_rules.cfg"), rules, Encoding.ASCII);
        string previous = Path.Combine(root, @"insurgency\cfg\server_checkpoint.cfg");
        string checkpoint = "// Temporary Checkpoint config\n";
        if (File.Exists(previous)) checkpoint += File.ReadAllText(previous) + "\n";
        checkpoint += "exec codex_lan_rules.cfg\n";
        File.WriteAllText(Path.Combine(dir, @"cfg\server_checkpoint.cfg"), checkpoint, new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(dir, @"cfg\codex_lan_boot.cfg"), "exec codex_lan_rules.cfg\nmap " + map + " checkpoint\n", Encoding.ASCII);
    }
    public static string CheckpointCycle(string root){
        string source=Path.Combine(root,@"insurgency\mapcycle_checkpoint.txt");var maps=new List<string>();
        if(File.Exists(source))foreach(string line in File.ReadAllLines(source)){
            Match match=Regex.Match(line,@"^\s*(?<map>[A-Za-z0-9_.-]+)\s+checkpoint\s*(?://.*)?$",RegexOptions.IgnoreCase);if(!match.Success)continue;string map=match.Groups["map"].Value;
            if(LocalContent.SafeToken(map)&&File.Exists(Path.Combine(root,@"insurgency\maps",map+".bsp"))&&!maps.Contains(map,StringComparer.OrdinalIgnoreCase))maps.Add(map);
        }
        return String.Join("\n",maps.Select(m=>m+" checkpoint"))+(maps.Count>0?"\n":"");
    }
    public static void WriteWorkshopList(string root,ModSpec mod,string map,LocalContent content){
        string dir=SessionDir(root);CheckLocation(root,dir);var ids=new List<string>();
        foreach(string id in mod.Requirements){if(!Regex.IsMatch(id,@"\A[0-9]{1,20}\z"))throw new IOException("无效工坊依赖编号。");if(!ids.Contains(id))ids.Add(id);}
        if(content!=null)foreach(string path in CommunityMaps.Sources(content,map)){
            Match item=Regex.Match(Path.GetFullPath(path),@"[\\/]workshop[\\/]content[\\/]222880[\\/](?<id>[0-9]{1,20})[\\/]",RegexOptions.IgnoreCase);if(item.Success&&!ids.Contains(item.Groups["id"].Value))ids.Add(item.Groups["id"].Value);
        }
        File.WriteAllText(Path.Combine(dir,"codex_subscribed_file_ids.txt"),String.Join("\n",ids)+(ids.Count>0?"\n":""),Encoding.ASCII);
    }
    public static void Mount(string root,ModSpec mod,LocalContent content,System.Threading.CancellationToken cancellation=default(System.Threading.CancellationToken)) {
        string dir=SessionDir(root);CheckLocation(root,dir);
        if(!File.Exists(Path.Combine(dir,"owner.txt"))||File.ReadAllText(Path.Combine(dir,"owner.txt"))!=Marker)throw new IOException("本次配置尚未准备完成");
        string custom=Path.GetDirectoryName(dir),list=Path.Combine(dir,"mounts.txt");
        foreach(string id in mod.Requirements) {
            if(!content.Packages.ContainsKey(id))throw new IOException("缺少本地模组文件："+id);
            foreach(string source in content.Packages[id]) {
                string name="zz_codex_lan_"+id+"_"+Path.GetFileName(source);
                string destination=Path.Combine(custom,name);
                if(File.Exists(destination))throw new IOException("临时资源名称已存在，请先清理上次配置："+name);
                File.AppendAllText(list,name+"\n",Encoding.UTF8);
                ResourceMount.Mount(root,source,destination,cancellation);
            }
        }
    }
    public static bool MapReady(string root,string map,LocalContent content){
        if(!LocalContent.SafeToken(map))return false;
        if(File.Exists(Path.Combine(root,@"insurgency\maps",map+".bsp")))return true;
        var sources=CommunityMaps.Sources(content,map).ToArray();
        return sources.Length>0&&sources.All(File.Exists);
    }
    public static void MountMap(string root,string map,LocalContent content,System.Threading.CancellationToken cancellation=default(System.Threading.CancellationToken)){
        if(!LocalContent.SafeToken(map))throw new ArgumentException("地图名称无效");
        if(!MapReady(root,map,content))throw new IOException("服务端缺少这张地图的完整地图包和导航资源："+map);
        string dir=SessionDir(root);CheckLocation(root,dir);
        if(!File.Exists(Path.Combine(dir,"owner.txt"))||File.ReadAllText(Path.Combine(dir,"owner.txt"))!=Marker)throw new IOException("本次配置尚未准备完成");
        if(!File.Exists(Path.Combine(root,@"insurgency\maps",map+".bsp"))) {
            if(content.MapFiles.ContainsKey(map))CommunityMaps.MountFiles(dir,content.MapFiles[map],cancellation);
            else foreach(string source in content.MapArchives[map]){
                string name="zz_codex_lan_map_"+map+"_"+Path.GetFileName(source),destination=Path.Combine(Path.GetDirectoryName(dir),name);
                if(File.Exists(destination))throw new IOException("临时地图资源名称已存在，请先清理："+name);
                File.AppendAllText(Path.Combine(dir,"mounts.txt"),name+"\n",Encoding.UTF8);
                ResourceMount.Mount(root,source,destination,cancellation);
            }
        }
        string cycle=Path.Combine(dir,"codex_checkpoint_mapcycle.txt"),entry=map+" checkpoint";
        if(!File.ReadAllLines(cycle).Contains(entry,StringComparer.OrdinalIgnoreCase))File.AppendAllText(cycle,entry+"\n",Encoding.ASCII);
    }
    public static void Cleanup(string root) {
        string dir = SessionDir(root); CheckLocation(root, dir);
        if (!Directory.Exists(dir)) return;
        string owner = Path.Combine(dir, "owner.txt");
        if (!File.Exists(owner) || File.ReadAllText(owner) != Marker) throw new IOException("目录不属于本启动器，未执行清理：" + dir);
        var allowed = new HashSet<string>(ManagedFiles.Select(p=>Path.GetFullPath(Path.Combine(dir,p))), StringComparer.OrdinalIgnoreCase);
        var mapFiles=CommunityMaps.MountedFiles(dir);allowed.UnionWith(mapFiles);
        foreach (string file in Directory.GetFiles(dir, "*", SearchOption.AllDirectories)) {
            if (!allowed.Contains(Path.GetFullPath(file)) || (File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0) throw new IOException("配置目录中有其他文件，保留原目录：" + dir);
        }
        var managedDirs=new HashSet<string>(new[]{"cfg","sound",@"scripts\theaters","scripts","resource"}.Select(n=>Path.Combine(dir,n)),StringComparer.OrdinalIgnoreCase);
        foreach(string file in mapFiles)for(string parent=Path.GetDirectoryName(file);!String.Equals(parent,dir,StringComparison.OrdinalIgnoreCase);parent=Path.GetDirectoryName(parent))managedDirs.Add(parent);
        foreach(string child in Directory.GetDirectories(dir,"*",SearchOption.AllDirectories))if(!managedDirs.Contains(child,StringComparer.OrdinalIgnoreCase)||(File.GetAttributes(child)&FileAttributes.ReparsePoint)!=0)throw new IOException("发现其他目录或链接，未执行清理");
        string mounts=Path.Combine(dir,"mounts.txt"),custom=Path.GetDirectoryName(dir);
        var links=new List<string>();
        if(File.Exists(mounts))foreach(string line in File.ReadAllLines(mounts)) {
            if(String.IsNullOrWhiteSpace(line))continue;
            if(line!=Path.GetFileName(line)||!line.StartsWith("zz_codex_lan_",StringComparison.Ordinal)||!line.EndsWith(".vpk",StringComparison.OrdinalIgnoreCase))throw new IOException("临时资源清单无效，未执行清理");
            string link=Path.GetFullPath(Path.Combine(custom,line));
            if(!String.Equals(Path.GetDirectoryName(link),custom,StringComparison.OrdinalIgnoreCase))throw new IOException("临时资源清单超出范围");
            if(File.Exists(link)&&(File.GetAttributes(link)&FileAttributes.ReparsePoint)!=0)throw new IOException("临时资源不能是符号链接");
            links.Add(link);
            string cache=link.EndsWith("_dir.vpk",StringComparison.OrdinalIgnoreCase)?link.Substring(0,link.Length-8)+".vpk.sound.cache":link+".sound.cache";
            if(File.Exists(cache)&&(File.GetAttributes(cache)&FileAttributes.ReparsePoint)!=0)throw new IOException("临时声音缓存不能是符号链接");
            links.Add(cache);
        }
        foreach(string link in links)if(File.Exists(link))File.Delete(link);
        foreach(string file in mapFiles)if(File.Exists(file))File.Delete(file);
        foreach (string relative in ManagedFiles) { string file=Path.Combine(dir,relative); if (File.Exists(file)) File.Delete(file); }
        foreach(string child in managedDirs.OrderByDescending(p=>p.Length))if(Directory.Exists(child))Directory.Delete(child,false);
        Directory.Delete(dir, false);
    }
    public static string Arguments(bool virtualLan=false) { return "-applaunch 222880 -novid -maxplayers 48 -port 27015 +setmaster disable +sv_lan "+(virtualLan?"0":"1")+" +exec codex_lan_boot.cfg"; }
    public static string ClientArguments(string address,int port=27015) {
        if(String.IsNullOrEmpty(address))return "-applaunch 222880 -novid -port 27017";
        string url=JoinUrl(address,port);return "-applaunch 222880 -novid -port 27017 +connect "+url.Substring("steam://connect/".Length);
    }
    public static string JoinUrl(string host, int port) {
        if(host==null||port<1||port>65535)throw new ArgumentException("请输入主机 IP 或域名，并单独填写端口。");
        host=host.Trim().TrimEnd('.');IPAddress address;
        if(IPAddress.TryParse(host,out address)){
            if(address.AddressFamily!=AddressFamily.InterNetwork)throw new ArgumentException("此版本服务端使用 IPv4；请填 IPv4 地址或有 IPv4 解析的域名。");
            host=address.ToString();
        }else if(host.Length>253||!host.Any(Char.IsLetter)||!Regex.IsMatch(host,@"\A[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?(?:\.[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?)*\z"))throw new ArgumentException("请输入有效的主机 IP 或域名；不要带协议、路径或端口。");
        return "steam://connect/"+host.ToLowerInvariant()+":"+port;
    }
    public static string LocalAddress(){
        var candidates=new List<Tuple<int,string>>();
        foreach(var adapter in NetworkInterface.GetAllNetworkInterfaces())if(adapter.OperationalStatus==OperationalStatus.Up&&adapter.NetworkInterfaceType!=NetworkInterfaceType.Loopback){var props=adapter.GetIPProperties();bool gateway=props.GatewayAddresses.Any(g=>g.Address.AddressFamily==AddressFamily.InterNetwork&&!g.Address.Equals(IPAddress.Any));foreach(var u in props.UnicastAddresses)if(u.Address.AddressFamily==AddressFamily.InterNetwork){byte[] b=u.Address.GetAddressBytes();if(b[0]==0||b[0]==127||b[0]==169&&b[1]==254)continue;bool local=b[0]==10||(b[0]==192&&b[1]==168)||(b[0]==172&&b[1]>=16&&b[1]<=31),tail=b[0]==100&&b[1]>=64&&b[1]<=127;candidates.Add(Tuple.Create(local?(gateway?0:1):tail?2:3,u.Address.ToString()));}}
        return candidates.OrderBy(c=>c.Item1).Select(c=>c.Item2).FirstOrDefault()??"127.0.0.1";
    }
    public static string NetworkInfo(int port=27015) {
        var lines = new List<string>();var other=new List<string>();
        foreach (NetworkInterface adapter in NetworkInterface.GetAllNetworkInterfaces()) {
            if (adapter.OperationalStatus != OperationalStatus.Up || adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
            foreach (var unicast in adapter.GetIPProperties().UnicastAddresses) if (unicast.Address.AddressFamily == AddressFamily.InterNetwork) {
                byte[] b=unicast.Address.GetAddressBytes();if(b[0]==169&&b[1]==254)continue;
                string line=adapter.Name+"："+unicast.Address+":"+port;
                if(b[0]==10||(b[0]==192&&b[1]==168)||(b[0]==172&&b[1]>=16&&b[1]<=31))lines.Add(line);
                else other.Add(line+"（其他 / 虚拟网络）");
            }
        }
        lines.AddRange(other);
        return lines.Count == 0 ? "未检测到 IPv4 地址，请先连接局域网。" : String.Join("\r\n", lines);
    }
    public static List<ShareEndpoint> ShareEndpoints(bool preferVirtual){
        var entries=new List<ShareEndpoint>();string primary=LocalAddress();
        foreach(var adapter in NetworkInterface.GetAllNetworkInterfaces())if(adapter.OperationalStatus==OperationalStatus.Up&&adapter.NetworkInterfaceType!=NetworkInterfaceType.Loopback)foreach(var item in adapter.GetIPProperties().UnicastAddresses)if(item.Address.AddressFamily==AddressFamily.InterNetwork){
            byte[] b=item.Address.GetAddressBytes();if(b[0]==0||b[0]==127||b[0]==169&&b[1]==254)continue;string ip=item.Address.ToString();if(entries.Any(e=>e.Address==ip))continue;bool tail=b[0]==100&&b[1]>=64&&b[1]<=127;entries.Add(new ShareEndpoint{Address=ip,Label=adapter.Name+" · "+ip+(tail?" · Tailscale 地址段":""),Priority=preferVirtual&&tail?0:ip==primary?1:2});
        }
        return entries.OrderBy(e=>e.Priority).ThenBy(e=>e.Label).ToList();
    }
}
