using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;

static class InstallerTests {
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    static void Write(string file,string value){Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllText(file,value);}
    static void Reject(Action action,string message){bool rejected=false;try{action();}catch(IOException){rejected=true;}Check(rejected,message);}
    static ServerInstaller.Dependency Zip(string cache,string kind,Dictionary<string,string> files){
        string path=Path.Combine(cache,kind+".zip");using(var zip=ZipFile.Open(path,ZipArchiveMode.Create))foreach(var pair in files)using(var writer=new StreamWriter(zip.CreateEntry(pair.Key.Replace(Path.DirectorySeparatorChar,'/')).Open()))writer.Write(pair.Value);
        return new ServerInstaller.Dependency{url="https://example.invalid/"+kind+".zip",sha256=ServerInstaller.Hash(path)};
    }
    static void ValveFixture(string root){foreach(string file in ServerInstaller.ValveFiles)Write(Path.Combine(root,file),"Valve fixture");Write(Path.Combine(root,"insurgency","maps","contact_coop.bsp"),"map fixture");Write(Path.Combine(root,"steamapps","appmanifest_237410.acf"),"\"StateFlags\" \"4\"");}
    public static void Run(string target,List<string> log){
        string test=Path.Combine(target,"installer"),root=Path.Combine(test,"server"),cache=Path.Combine(test,"downloads"),bundle=AppDomain.CurrentDomain.BaseDirectory;Directory.CreateDirectory(cache);
        Check(!ServerInstaller.Check(root,bundle).Ready,"Empty server was declared ready");
        Reject(()=>ServerInstaller.ValidateTarget(Path.GetPathRoot(root),bundle,null),"Drive-root install was allowed");
        Reject(()=>ServerInstaller.ValidateTarget(bundle,bundle,null),"Installation may overwrite the launcher");
        string client=Path.Combine(test,"client");Reject(()=>ServerInstaller.ValidateTarget(client,bundle,client),"Installer may overwrite the game client");
        var dependencies=new Dictionary<string,ServerInstaller.Dependency>();
        dependencies["steamcmd"]=Zip(cache,"steamcmd",new Dictionary<string,string>{{"steamcmd.exe","fixture; never executed"}});
        foreach(var runtime in ServerInstaller.RuntimeFiles){var files=runtime.Value.ToDictionary(k=>k,k=>"official fixture "+k);files["cfg/sourcemod/custom.cfg"]="upstream defaults";if(runtime.Key=="sourcemod")files["addons/sourcemod/plugins/nextmap.smx"]="stock Nextmap fixture";dependencies[runtime.Key]=Zip(cache,runtime.Key,files);}
        string custom=Path.Combine(root,"insurgency","cfg","sourcemod","custom.cfg");Write(custom,"keep owner configuration");
        int launches=0;Func<string,string,CancellationToken,Action<string>,int> steam=(exe,folder,token,report)=>{launches++;ValveFixture(folder);Write(custom,"SteamCMD changed defaults");return 0;};
        ServerInstaller.InstallUsing(root,bundle,null,cache,true,CancellationToken.None,s=>{},dependencies,steam);
        Check(launches==1&&ServerInstaller.Check(root,bundle).Ready,"Native installation did not deploy a complete server");
        Check(File.ReadAllText(custom)=="keep owner configuration","Installer replaced an owner's config");
        Check(!File.Exists(Path.Combine(root,@"insurgency\addons\sourcemod\plugins\nextmap.smx"))&&File.ReadAllText(Path.Combine(root,@"insurgency\addons\sourcemod\plugins\disabled\nextmap.smx"))=="stock Nextmap fixture","Incompatible stock Nextmap was not disabled");
        string dhooks=Path.Combine(root,"insurgency","addons","sourcemod","extensions","dhooks.ext.dll");File.Delete(dhooks);Check(!ServerInstaller.Check(root,bundle).Ready,"Missing DHooks was accepted");
        string core=Path.Combine(root,"insurgency","addons","sourcemod","plugins","tactical_assist.smx");Write(core,"outdated plugin");
        ServerInstaller.InstallUsing(root,bundle,null,cache,false,CancellationToken.None,s=>{},dependencies,steam);
        Check(launches==1&&ServerInstaller.Check(root,bundle).Ready&&File.ReadAllText(custom)=="keep owner configuration","Repair failed or needlessly redownloaded the installed Valve server");
        Check(Directory.GetFiles(Path.Combine(root,"launcher-backups"),"*",SearchOption.AllDirectories).Any(p=>File.ReadAllText(p)=="outdated plugin"),"Replaced plugin was not backed up");
        using(var interrupted=new CancellationTokenSource()){
            bool stopped=false;try{ServerInstaller.InstallUsing(root,bundle,null,cache,true,interrupted.Token,s=>{},dependencies,(exe,folder,token,report)=>{Write(custom,"interrupted Steam write");interrupted.Cancel();token.ThrowIfCancellationRequested();return 0;});}catch(OperationCanceledException){stopped=true;}
            Check(stopped&&File.ReadAllText(custom)=="keep owner configuration","Cancellation during Steam validation failed to restore owner settings");
        }
        using(var cancellation=new CancellationTokenSource()){cancellation.Cancel();bool stopped=false;try{ServerInstaller.InstallUsing(Path.Combine(test,"cancelled"),bundle,null,cache,true,cancellation.Token,s=>{},dependencies,steam);}catch(OperationCanceledException){stopped=true;}Check(stopped&&!Directory.Exists(Path.Combine(test,"cancelled")),"Cancelled setup wrote files or ran SteamCMD");}
        Reject(()=>ServerInstaller.EntryTarget(root,"../escape.dll"),"ZIP traversal was allowed");Reject(()=>ServerInstaller.EntryTarget(root,"file:stream"),"ZIP alternate data stream was allowed");
        string badZip=Path.Combine(cache,"bad.zip");using(var zip=ZipFile.Open(badZip,ZipArchiveMode.Create))using(var writer=new StreamWriter(zip.CreateEntry("../escape.dll").Open()))writer.Write("blocked");
        Reject(()=>ServerInstaller.Extract(badZip,root,null,false,CancellationToken.None),"Unsafe archive extracted");Check(!File.Exists(Path.Combine(test,"escape.dll")),"Archive escaped its target");
        string pathBundle=Path.Combine(test,"location");Directory.CreateDirectory(pathBundle);ServerLocation.Save(pathBundle,root);Check(ServerLocation.Resolve(pathBundle,test,null,null)==Path.GetFullPath(root),"Installer and launcher resolved different server locations");
        log.Add("PASS: native installer checks files, installs/repairs verified cached archives and plugins, preserves owner configs, backs up replaced plugins, reuses Valve data, honors cancellation, rejects unsafe paths, and saves the shared server directory");
        ResourceChecks(test,log);
        var content=new LocalContent();content.Maps.Add("contact_coop");content.Maps.Add("custom_training_coop");content.CheckpointMaps.Add("custom_training_coop");content.Maps.Add("pvp_only");var maps=MapSpec.Create(content);
        Check(maps.Count==2&&maps.All(m=>content.Maps.Contains(m.Token)&&String.IsNullOrEmpty(m.Id))&&maps.Any(m=>m.Token=="custom_training_coop"),"Map selector includes recommendations/uninstalled maps or hides a downloaded cooperative map");
        log.Add("PASS: map catalog uses downloaded cooperative maps without fixed Workshop subscription entries");
    }
    static void ResourceChecks(string test,List<string> log){
        string source=Path.Combine(test,"workshop","sample_dir.vpk"),root=Path.Combine(test,"mount-root"),destination=Path.Combine(root,"insurgency","custom","zz_codex_lan_123_sample_dir.vpk");
        Write(source,"workshop source");Directory.CreateDirectory(Path.GetDirectoryName(destination));Func<string,string,bool> cannotLink=(d,s)=>false;
        ResourceMount.Mount(root,source,destination,CancellationToken.None,cannotLink);
        string cache=ResourceMount.CacheDirectory(root),copy=Path.Combine(cache,ResourceMount.Key(source)+".vpk"),stamp=Path.Combine(cache,ResourceMount.Key(source)+".stamp");
        Check(File.ReadAllText(destination)==File.ReadAllText(source)&&File.Exists(copy),"Cross-volume fallback did not preserve the resource");DateTime written=File.GetLastWriteTimeUtc(stamp);File.Delete(destination);
        ResourceMount.Mount(root,source,destination,CancellationToken.None,cannotLink);Check(File.GetLastWriteTimeUtc(stamp)==written,"Unchanged Workshop file was copied again");File.Delete(destination);
        Write(source,"updated Workshop content");ResourceMount.Mount(root,source,destination,CancellationToken.None,cannotLink);Check(File.ReadAllText(destination)=="updated Workshop content","Workshop update was ignored");
        Reject(()=>ResourceMount.Mount(root,source,destination,CancellationToken.None,cannotLink),"Mount overwrote an existing target");
        Reject(()=>ResourceMount.Copy(source,destination,CancellationToken.None),"Copy replaced an existing target");Check(File.ReadAllText(destination)=="updated Workshop content","Failed copy deleted an unowned existing file");
        using(var cancellation=new CancellationTokenSource()){cancellation.Cancel();bool stopped=false;try{ResourceMount.Mount(root,source,Path.Combine(Path.GetDirectoryName(destination),"cancelled.vpk"),cancellation.Token,cannotLink);}catch(OperationCanceledException){stopped=true;}Check(stopped,"Resource mounting ignored cancellation");}
        Check(!Directory.GetFiles(cache,"*.partial").Any(),"Incomplete cache files were left behind");
        log.Add("PASS: cross-volume resource fallback, persistent cache reuse, Workshop update invalidation, no overwrite/deletion of existing targets, and cancellation");
    }
}
