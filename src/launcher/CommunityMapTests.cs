using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

static class CommunityMapTests {
    const string Checkpoint="\"cpsetup.txt\" { \"checkpoint\" { \"controlpoint\" \"a\" } }";
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
    static byte[] Bsp(){using(var m=new MemoryStream())using(var w=new BinaryWriter(m)){w.Write(0x50534256u);w.Write(20);w.Write(new byte[1028]);return m.ToArray();}}
    static byte[] Nav(){using(var m=new MemoryStream())using(var w=new BinaryWriter(m)){w.Write(0xfeedfaceu);w.Write(new byte[28]);return m.ToArray();}}
    static void Write(string path,byte[] data){Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,data);}
    static void Text(string path,string text){Write(path,Encoding.UTF8.GetBytes(text));}
    static void Loose(string root,string map,string modes,bool nav=true){Write(Path.Combine(root,"maps",map+".bsp"),Bsp());Text(Path.Combine(root,"maps",map+".txt"),modes);if(nav)Write(Path.Combine(root,"maps",map+".nav"),Nav());}
    static void Z(BinaryWriter writer,string text){writer.Write(Encoding.UTF8.GetBytes(text));writer.Write((byte)0);}
    static void Archive(string path,Dictionary<string,byte[]> files) {
        using(var tree=new MemoryStream())using(var writer=new BinaryWriter(tree))using(var data=new MemoryStream()) {
            foreach(var extension in files.GroupBy(p=>Path.GetExtension(p.Key).Substring(1))) {
                Z(writer,extension.Key);
                foreach(var directory in extension.GroupBy(p=>Path.GetDirectoryName(p.Key).Replace('\\','/'))) {
                    Z(writer,directory.Key.Length==0?" ":directory.Key);
                    foreach(var item in directory){Z(writer,Path.GetFileNameWithoutExtension(item.Key));writer.Write(0u);writer.Write((ushort)0);writer.Write((ushort)0x7fff);writer.Write((uint)data.Length);writer.Write((uint)item.Value.Length);writer.Write((ushort)0xffff);data.Write(item.Value,0,item.Value.Length);}
                    Z(writer,"");
                }
                Z(writer,"");
            }
            Z(writer,"");Directory.CreateDirectory(Path.GetDirectoryName(path));
            using(var output=new BinaryWriter(File.Create(path))){output.Write(0x55aa1234u);output.Write(1u);output.Write((uint)tree.Length);output.Write(tree.ToArray());output.Write(data.ToArray());}
        }
    }
    static Dictionary<string,byte[]> MapArchive(string map){return new Dictionary<string,byte[]>{{"maps/"+map+".bsp",Bsp()},{"maps/"+map+".nav",Nav()},{"maps/"+map+".txt",Encoding.UTF8.GetBytes(Checkpoint)}};}
    static void Install(string root,string map){LanSession.Install(root,map,ModSpec.Create().Single(m=>m.Theater.Length==0),new PlayPreset{FriendlyBots=0},15,1,10,true);}
    public static void Run(string target,List<string> log) {
        string test=Path.Combine(target,"community-maps"),library=Path.Combine(test,"library"),workshop=Path.Combine(library,"steamapps","workshop","content","222880"),game=Path.Combine(test,"client"),server=Path.Combine(test,"server");
        Directory.CreateDirectory(Path.Combine(game,"insurgency","maps"));Write(Path.Combine(game,"insurgency","maps","contact_coop.bsp"),Bsp());
        string loose=Path.Combine(workshop,"123456");Loose(loose,"dust2_checkpoint_b8",Checkpoint);Text(Path.Combine(loose,"materials","test","wall.vmt"),"material");Text(Path.Combine(loose,"scripts","soundscapes_test.txt"),"soundscape");Text(Path.Combine(loose,"cfg","server.cfg"),"must not execute");
        Loose(Path.Combine(workshop,"123457"),"pvp_coop_name","\"cpsetup.txt\" { /* checkpoint {} */ \"push\" {\"controlpoint\" \"a\"} }");
        Loose(Path.Combine(workshop,"123458"),"missing_navigation",Checkpoint,false);
        Loose(Path.Combine(workshop,"123459"),"unfinished",Checkpoint);Write(Path.Combine(workshop,"123459","maps","unfinished.bsp"),new byte[20]);
        var unsafeArchive=MapArchive("mixed_package");unsafeArchive["scripts/weapons/normal/penetrationdata.txt"]=Encoding.ASCII.GetBytes("do not replace gameplay");unsafeArchive["materials/test/large.vtf"]=new byte[5*1024*1024];
        Archive(Path.Combine(workshop,"123460","map.vpk"),unsafeArchive);
        Archive(Path.Combine(workshop,"123461","simple.vpk"),MapArchive("night_without_coop"));
        var install=new GameInstall();install.Libraries.Add(library);
        var content=LocalContent.Scan(install,game);var choices=MapSpec.Create(content).Select(m=>m.Token).ToArray();
        Check(choices.Length==4&&choices.Contains("contact_coop")&&choices.Contains("dust2_checkpoint_b8")&&choices.Contains("mixed_package")&&choices.Contains("night_without_coop"),"Checkpoint catalog missed loose/VPK maps or admitted a PvP/incomplete download");
        Check(!CommunityMaps.SupportsCheckpoint("\"cpsetup.txt\" {\"push\" {\"description\" \"checkpoint\"} }"),"Metadata values were mistaken for supported modes");
        Check(content.MapFiles.ContainsKey("mixed_package")&&!content.MapFiles.ContainsKey("night_without_coop"),"Mixed archive must extract assets; a pure map archive should remain mountable");
        Install(server,"dust2_checkpoint_b8");LanSession.MountMap(server,"dust2_checkpoint_b8",content);LanSession.WriteWorkshopList(server,ModSpec.Create()[0],"dust2_checkpoint_b8",content);
        string session=LanSession.SessionDir(server),nav=Path.Combine(session,"maps","dust2_checkpoint_b8.nav");
        Check(File.Exists(nav)&&File.Exists(Path.Combine(session,"scripts","soundscapes_test.txt"))&&!File.Exists(Path.Combine(session,"cfg","server.cfg")),"Loose map/navigation/sound assets were omitted or global config was copied");
        Check(File.ReadAllText(Path.Combine(session,"codex_subscribed_file_ids.txt"))=="859127166\n123456\n","Loose Workshop map ID was not announced to clients");
        Check(File.ReadAllText(Path.Combine(session,"codex_checkpoint_mapcycle.txt")).Contains("dust2_checkpoint_b8 checkpoint"),"Selected community map was omitted from the session map cycle");
        File.WriteAllText(nav,"server navigation update");Check(File.ReadAllBytes(Path.Combine(loose,"maps","dust2_checkpoint_b8.nav")).SequenceEqual(Nav()),"Session navigation edits changed subscribed files");
        Text(Path.Combine(session,"maps","keep-user.txt"),"keep");bool refused=false;try{LanSession.Cleanup(server);}catch(IOException){refused=true;}
        Check(refused&&File.Exists(nav),"Cleanup deleted files despite an untracked file");File.Delete(Path.Combine(session,"maps","keep-user.txt"));LanSession.Cleanup(server);Check(!Directory.Exists(session)&&File.Exists(Path.Combine(loose,"maps","dust2_checkpoint_b8.bsp")),"Cleanup left session assets or removed Workshop input");
        Install(server,"mixed_package");LanSession.MountMap(server,"mixed_package",content);LanSession.WriteWorkshopList(server,ModSpec.Create()[0],"mixed_package",content);
        Check(new FileInfo(Path.Combine(session,"materials","test","large.vtf")).Length==5*1024*1024&&!File.Exists(Path.Combine(session,"scripts","weapons","normal","penetrationdata.txt")),"Mixed map extraction omitted a large asset or replaced gameplay");
        Check(File.ReadAllText(Path.Combine(session,"codex_subscribed_file_ids.txt")).Contains("123460"),"Extracted map lost its Workshop dependency");LanSession.Cleanup(server);
        Install(server,"night_without_coop");LanSession.MountMap(server,"night_without_coop",content);Check(File.Exists(Path.Combine(server,"insurgency","custom","zz_codex_lan_map_night_without_coop_simple.vpk")),"Pure map VPK did not mount");LanSession.Cleanup(server);
        foreach(string path in new[]{"../outside.txt","maps/../../outside.txt","/maps/a.txt","maps/a.txt:stream","cfg/server.cfg","scripts/weapons/data.txt","maps/../a.txt"})Check(!CommunityMaps.SafeAsset(path),"Unsafe map asset was accepted: "+path);
        Install(server,"dust2_checkpoint_b8");using(var cancel=new CancellationTokenSource()){cancel.Cancel();bool stopped=false;try{LanSession.MountMap(server,"dust2_checkpoint_b8",content,cancel.Token);}catch(OperationCanceledException){stopped=true;}Check(stopped,"Map preparation ignored cancellation");}LanSession.Cleanup(server);
        Loose(Path.Combine(workshop,"123462"),"arrived_after_launch",Checkpoint);Check(MapSpec.Create(LocalContent.Scan(install,game)).Any(m=>m.Token=="arrived_after_launch"),"Refresh missed a newly downloaded map");
        log.Add("PASS: Workshop loose/VPK Checkpoint discovery without filename heuristics; incomplete/PvP exclusion; client/server assets, large mixed-package extraction without gameplay overrides, native Workshop IDs, cancellation, refresh, isolated navigation and guarded cleanup");
    }
}
