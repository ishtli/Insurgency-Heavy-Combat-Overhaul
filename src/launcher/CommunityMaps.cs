using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

public sealed class MapFile {
    public string RelativePath, Source;
    public VpkEntry Entry;
}

// Map support is declared by cpsetup, not by a substring in the BSP name.
// Workshop files remain read-only; loose/extracted files belong to the session.
public static class CommunityMaps {
    public static bool SupportsCheckpoint(string text) {
        var document=TheaterNode.Parse(text);
        var setup=document.Child("cpsetup.txt")??document.Child("cpsetup")??document;
        var mode=setup.Child("checkpoint");
        return mode!=null&&mode.Children!=null&&mode.Children.Count>0;
    }
    public static bool SafeAsset(string path) {
        if(String.IsNullOrEmpty(path)||path.Contains('\\')||path.Contains(':')||path.StartsWith("/"))return false;
        if(path.Split('/').Any(p=>String.IsNullOrWhiteSpace(p)||p=="."||p==".."||p.EndsWith(".")||p.EndsWith(" ")||p.IndexOfAny(Path.GetInvalidFileNameChars())>=0))return false;
        string[] roots={"maps/","materials/","models/","sound/","particles/","resource/overviews/"};
        string[] extensions={".bsp",".nav",".txt",".res",".vtf",".vmt",".mdl",".vvd",".vtx",".phy",".ani",".wav",".mp3",".ogg",".dds",".pcf"};
        if(roots.Any(r=>path.StartsWith(r,StringComparison.OrdinalIgnoreCase))&&extensions.Contains(Path.GetExtension(path),StringComparer.OrdinalIgnoreCase))return true;
        return Regex.IsMatch(path,@"\Ascripts/(?:soundscapes_|level_sounds_)[A-Za-z0-9_.-]+\.txt\z",RegexOptions.IgnoreCase);
    }
    public static bool ForMap(string path,string map) {
        if(!SafeAsset(path))return false;
        if(!path.StartsWith("maps/",StringComparison.OrdinalIgnoreCase))return true;
        string name=path.Substring(5);
        return name.StartsWith(map+".",StringComparison.OrdinalIgnoreCase)||name.StartsWith(map+"_",StringComparison.OrdinalIgnoreCase);
    }
    static string Text(string path) {
        if(new FileInfo(path).Length>4*1024*1024)throw new InvalidDataException("Map metadata is too large");
        return File.ReadAllText(path);
    }
    static bool CompleteLoose(string bsp,string nav) {
        if(!File.Exists(nav)||new FileInfo(nav).Length<16)return false;
        using(var reader=new BinaryReader(File.OpenRead(nav)))if(reader.ReadUInt32()!=0xfeedface)return false;
        using(var stream=File.OpenRead(bsp))using(var reader=new BinaryReader(stream)) {
            if(stream.Length<1036||reader.ReadUInt32()!=0x50534256)return false;
            reader.ReadInt32();
            for(int i=0;i<64;i++) {
                int offset=reader.ReadInt32(),length=reader.ReadInt32();reader.ReadInt32();reader.ReadInt32();
                if(offset<0||length<0||(length>0&&(offset<1036||(long)offset+length>stream.Length)))return false;
            }
        }
        return true;
    }
    static IEnumerable<string> MapDirectories(string root) {
        var pending=new Stack<string>();pending.Push(root);
        while(pending.Count>0) {
            string dir=pending.Pop();
            if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0||Path.GetFileName(dir).StartsWith("zz_codex_lan",StringComparison.OrdinalIgnoreCase))continue;
            if(String.Equals(Path.GetFileName(dir),"maps",StringComparison.OrdinalIgnoreCase)){yield return dir;continue;}
            foreach(string child in Directory.GetDirectories(dir))pending.Push(child);
        }
    }
    public static void ScanLoose(LocalContent content,string root) {
        foreach(string maps in MapDirectories(root)) {
            string package=Path.GetDirectoryName(maps);
            foreach(string bsp in Directory.GetFiles(maps,"*.bsp")) {
                string map=Path.GetFileNameWithoutExtension(bsp);
                if(!LocalContent.SafeToken(map))continue;
                content.Maps.Add(map);
                if(content.MapArchives.ContainsKey(map)||content.MapFiles.ContainsKey(map))continue;
                try {
                    string metadata=Path.ChangeExtension(bsp,".txt");
                    if(!File.Exists(metadata)||!SupportsCheckpoint(Text(metadata)))continue;
                    if(!CompleteLoose(bsp,Path.ChangeExtension(bsp,".nav"))){content.Notes.Add(map+": 地图或导航尚未下载完整");continue;}
                    var files=new List<MapFile>();
                    foreach(string source in Directory.GetFiles(package,"*",SearchOption.AllDirectories)) {
                        string relative=source.Substring(package.Length+1).Replace('\\','/');
                        if(ForMap(relative,map))files.Add(new MapFile{RelativePath=relative,Source=source});
                    }
                    content.MapFiles[map]=files;content.CheckpointMaps.Add(map);
                }catch(Exception ex){content.Notes.Add(map+": "+ex.Message);}
            }
        }
    }
    public static void RegisterArchive(LocalContent content,string map,List<VpkEntry> entries,List<string> archives) {
        if(content.MapArchives.ContainsKey(map)||content.MapFiles.ContainsKey(map))return;
        var metadata=entries.FirstOrDefault(e=>String.Equals(e.Path.Replace('\\','/'),"maps/"+map+".txt",StringComparison.OrdinalIgnoreCase));
        if(metadata==null||!SupportsCheckpoint(Vpk.ReadText(metadata)))return;
        if(!entries.Any(e=>String.Equals(e.Path.Replace('\\','/'),"maps/"+map+".nav",StringComparison.OrdinalIgnoreCase)&&e.Length+e.Preload.Length>0))return;
        content.MapArchives[map]=archives;
        if(!LocalContent.IsMapArchive(entries)) {
            // Some maps also bundle weapon/global configuration. Extract only
            // map assets so the launcher's AI and gameplay presets stay intact.
            content.MapFiles[map]=entries.Where(e=>ForMap(e.Path.Replace('\\','/'),map)).Select(e=>new MapFile{RelativePath=e.Path.Replace('\\','/'),Source=e.Archive,Entry=e}).ToList();
        }
        content.CheckpointMaps.Add(map);
    }
    public static IEnumerable<string> Sources(LocalContent content,string map) {
        var paths=new List<string>();
        if(content.MapArchives.ContainsKey(map))paths.AddRange(content.MapArchives[map]);
        if(content.MapFiles.ContainsKey(map))paths.AddRange(content.MapFiles[map].Select(f=>f.Source));
        return paths.Distinct(StringComparer.OrdinalIgnoreCase);
    }
    static string Target(string dir,string relative) {
        if(!SafeAsset(relative))throw new IOException("临时地图资源路径无效");
        string target=Path.GetFullPath(Path.Combine(dir,relative.Replace('/',Path.DirectorySeparatorChar)));
        if(!target.StartsWith(Path.GetFullPath(dir).TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase))throw new IOException("临时地图资源超出范围");
        ResourceMount.NoLinks(target);return target;
    }
    static void Extract(MapFile file,string target,CancellationToken token) {
        var entry=file.Entry;string source=entry.Archive;long offset=entry.DataStart+entry.Offset;
        if(entry.ArchiveIndex!=0x7fff){source=source.Substring(0,source.Length-8)+"_"+entry.ArchiveIndex.ToString("D3")+".vpk";offset=entry.Offset;}
        bool created=false;
        try {
            using(var input=File.OpenRead(source))using(var output=new FileStream(target,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                created=true;if(offset<0||offset+entry.Length>input.Length)throw new EndOfStreamException("Map archive is incomplete");
                output.Write(entry.Preload,0,entry.Preload.Length);input.Position=offset;long left=entry.Length;var buffer=new byte[1024*1024];
                while(left>0){token.ThrowIfCancellationRequested();int count=input.Read(buffer,0,(int)Math.Min(buffer.Length,left));if(count==0)throw new EndOfStreamException();output.Write(buffer,0,count);left-=count;}
                output.Flush(true);
            }
            token.ThrowIfCancellationRequested();
        }catch{if(created&&File.Exists(target))File.Delete(target);throw;}
    }
    public static void MountFiles(string dir,IEnumerable<MapFile> files,CancellationToken token) {
        foreach(var file in files) {
            token.ThrowIfCancellationRequested();string destination=Target(dir,file.RelativePath);
            if(File.Exists(destination)||Directory.Exists(destination))throw new IOException("临时地图资源名称已存在："+file.RelativePath);
            File.AppendAllText(Path.Combine(dir,"map-files.txt"),file.RelativePath+"\n",new UTF8Encoding(false));
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            if(file.Entry==null)ResourceMount.Copy(file.Source,destination,token);else Extract(file,destination,token);
        }
    }
    public static List<string> MountedFiles(string dir) {
        string manifest=Path.Combine(dir,"map-files.txt");ResourceMount.NoLinks(manifest);
        if(!File.Exists(manifest))return new List<string>();
        if(new FileInfo(manifest).Length>4*1024*1024)throw new IOException("临时地图资源清单过大");
        return File.ReadAllLines(manifest).Where(s=>!String.IsNullOrWhiteSpace(s)).Select(s=>Target(dir,s)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
}
