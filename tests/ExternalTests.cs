using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Threading;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using PadLauncher;
class ExternalTests {
    static int checks;
    static void Check(bool value,string name) {if(!value) throw new Exception(name); checks++;}
    public static void Main() {
        string root=Path.Combine(Path.GetTempPath(),"EpicTests-"+Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
        Storage.Root=root;
        try {
            var reimportSettings=new Settings();
            foreach(string provider in new[]{"steam","epic","gog","ea","ubisoft","rockstar","battlenet"}) {
                string restoredId=provider+":restore";
                var restoreSettings=new Settings {ReplacedGameIds=new List<string>{restoredId,"other:keep"},EnabledCollectionIds=new List<string>{"all"},ArtworkOverrides=new Dictionary<string,string>{{restoredId,"chosen.png"}}};
                var restoreLibrary=new Library {Games=new List<Game>{new Game {Id="custom:keep",Source="custom"}}};
                var detectedLibrary=new Library {Games=new List<Game>{new Game {Id=restoredId,Source=provider}},Collections=new List<Collection>{new Collection {Id="source:"+provider,Source=provider,Games=new List<string>{restoredId}}}};
                LauncherLibrary.RestoreSource(restoreLibrary,detectedLibrary,restoreSettings,provider);
                LauncherLibrary.RestoreSource(restoreLibrary,detectedLibrary,restoreSettings,provider);
                Check(restoreLibrary.Games.Count==2 && restoreLibrary.Games.Count(g => g.Id==restoredId)==1 && restoreLibrary.Collections.Count==1,"Repeated restore recovers "+provider+" games without duplicates");
                Check(restoreSettings.ReplacedGameIds.SequenceEqual(new[]{"other:keep"}) && restoreSettings.EnabledCollectionIds.SequenceEqual(new[]{"all"}) && restoreSettings.ArtworkOverrides[restoredId]=="chosen.png","Restore preserves other exclusions, hidden lists and artwork for "+provider);
            }
            var currentSource=new Library {Games=new List<Game>{new Game {Id="epic:old",Source="epic",Name="Old"},new Game {Id="custom:keep",Source="custom",Name="Keep"}},Collections=new List<Collection>{new Collection {Id="source:epic",Name="Epic",Source="epic"}}};
            var freshSource=new Library {Games=new List<Game>{new Game {Id="epic:new",Source="epic",Name="New"}},Collections=new List<Collection>{new Collection {Id="source:epic",Name="Epic",Source="epic",Games=new List<string>{"epic:new"}}}};
            LauncherLibrary.MergeSource(currentSource,freshSource,reimportSettings,"epic"); LauncherLibrary.MergeSource(currentSource,freshSource,reimportSettings,"epic");
            Check(currentSource.Games.Count==2 && currentSource.Games.Any(g => g.Id=="custom:keep") && !currentSource.Games.Any(g => g.Id=="epic:old"),"Launcher reimport replaces only target source and preserves other games");
            Check(currentSource.Collections.Count==1 && currentSource.Games.Count(g => g.Id=="epic:new")==1,"Repeated launcher reimport creates no game or list duplicates");
            var steamSettings=new Settings {CustomGames=new List<CustomGame>{new CustomGame {Id="custom:steam",SteamShortcutKey="42:123"}},ListGameAdditions=new Dictionary<string,List<string>>{{"tag:old",new List<string>{"custom:steam"}}}};
            var steamCurrent=new Library {Collections=new List<Collection>{new Collection {Id="tag:old",Source="steam",Name="Old"}}};
            var steamFresh=new Library {UserId="42",Collections=new List<Collection>{new Collection {Id="tag:new",Name="New",Source="steam",Games=new List<string>{"123"}}}};
            LauncherLibrary.MergeSource(steamCurrent,steamFresh,steamSettings,"steam"); LauncherLibrary.MergeSource(steamCurrent,steamFresh,steamSettings,"steam");
            Check(steamCurrent.Collections.Count==1 && steamCurrent.Collections[0].Id=="tag:new","Steam collection reimport updates stable lists and removes deleted collections");
            Check(steamSettings.ListGameAdditions["tag:new"].SequenceEqual(new[]{"custom:steam"}) && steamSettings.ListGameAdditions["tag:old"].Count==0,"Steam reimport updates imported shortcut membership without duplicate or stale links");
            string steamGameFolder=Path.Combine(root,"SteamLibrary","steamapps","common","GRID Legends");
            var gridLibrary=new Library {
                Games=new List<Game>{
                    new Game {Id="1307710",Name="GRID Legends",SteamInstallDirectory=steamGameFolder},
                    new Game {Id="steam-shortcut",Shortcut=true,SteamInstallDirectory=Path.Combine(root,"EA","GRID Legends")}
                }
            };
            var gridEaScan=new Library {
                Games=new List<Game>{
                    new Game {Id="ea:duplicate",Name="GRID Legends",Source="ea",WorkingDirectory=steamGameFolder.ToLowerInvariant().Replace('\\','/')+"/"},
                    new Game {Id="ea:separate",Name="GRID Legends",Source="ea",WorkingDirectory=Path.Combine(root,"EA","GRID Legends")}
                },
                Collections=new List<Collection>{new Collection {Id="source:ea",Games=new List<string>{"ea:duplicate","ea:separate"}}}
            };
            LauncherLibrary.MergeSource(gridLibrary,gridEaScan,new Settings(),"ea");
            Check(gridLibrary.Games.Any(g => g.Id=="1307710") && gridLibrary.Games.All(g => g.Id!="ea:duplicate") &&
                gridLibrary.Games.Any(g => g.Id=="ea:separate") && gridLibrary.Collections.Single().Games.SequenceEqual(new[]{"ea:separate"}),
                "EA reimport excludes the Steam install while keeping a separate same-title EA copy and its list membership");
            string install=Path.Combine(root,"game"); Directory.CreateDirectory(install); File.WriteAllText(Path.Combine(install,"game.exe"),"");
            var manifest=new Dictionary<string,object>{{"DisplayName","Amnesia:  The Dark Descent"},{"AppName","app"},{"CatalogNamespace","ns"},{"CatalogItemId","item"},{"InstallLocation",install},{"LaunchExecutable","game.exe"},{"AppCategories",new[]{"games"}}};
            string file=Path.Combine(root,"game.item"); File.WriteAllText(file,Storage.Json().Serialize(manifest));
            string catalog=Path.Combine(root,"catalog"); File.WriteAllText(catalog,Convert.ToBase64String(Encoding.UTF8.GetBytes("[{\"namespace\":\"ns\",\"id\":\"item\",\"keyImages\":[{\"url\":\"https://cdn1.epicgames.com/cover.jpg\",\"width\":860,\"height\":1148}]}]")));
            var warnings=new List<string>(); var games=EpicLibrary.Scan(root,catalog,warnings);
            Check(games.Count==1 && games[0].Name=="Amnesia: The Dark Descent","Installed Epic game and normalized name");
            Check(games[0].ArtworkUrl.EndsWith("cover.jpg"),"Base64 catalog portrait");
            Check(GameLaunch.UriFor(games[0]).Contains("ns%3Aitem%3Aapp"),"Epic launch identifiers escaped");
            string epicLauncher=Path.Combine(root,"EpicGamesLauncher.exe"); File.WriteAllText(epicLauncher,"");
            var epicSettings=new Settings {EpicLauncherPath=epicLauncher}; var epicStart=GameLaunch.StartInfo(games[0],epicSettings);
            Check(epicStart.FileName==epicLauncher && epicStart.Arguments.Contains("com.epicgames.launcher://apps/ns%3Aitem%3Aapp") && epicStart.UseShellExecute,"Saved Epic executable receives the native game URI");
            Check(EpicLibrary.ValidateLauncher(" ")==null,"Empty Epic launcher path restores automatic detection");
            bool invalidEpic=false; try {EpicLibrary.ValidateLauncher(Path.Combine(install,"game.exe"));} catch(ArgumentException) {invalidEpic=true;} Check(invalidEpic,"Epic path override rejects unrelated executables");
            Check(Storage.Json().Deserialize<Settings>(Storage.Json().Serialize(epicSettings)).EpicLauncherPath==epicLauncher,"Epic path override persists in settings");
            Check(GameLaunch.UriFor(new Game {LaunchId="18446744073709551615"}).EndsWith("18446744073709551615"),"64 bit Steam shortcut preserved");
            manifest["bIsIncompleteInstall"]=true; File.WriteAllText(file,Storage.Json().Serialize(manifest)); Check(EpicLibrary.Scan(root,catalog,warnings).Count==0,"Incomplete excluded");
            manifest["bIsIncompleteInstall"]=false; manifest["LaunchExecutable"]="../outside.exe"; File.WriteAllText(Path.Combine(root,"outside.exe"),""); File.WriteAllText(file,Storage.Json().Serialize(manifest)); Check(EpicLibrary.Scan(root,catalog,warnings).Count==0,"Traversal rejected");
            Check(!ArtworkNetwork.AllowedImageUrl("https://cdn1.epicgames.com.evil.test/x") && !ArtworkNetwork.AllowedImageUrl("http://cdn1.epicgames.com/x"),"Image host and HTTPS boundaries");
            ArtworkKey.Save("secret-test-key"); Check(ArtworkKey.Load()=="secret-test-key","DPAPI roundtrip"); Check(!Encoding.UTF8.GetString(File.ReadAllBytes(Path.Combine(root,"steamgriddb.key"))).Contains("secret-test-key"),"Key encrypted at rest"); ArtworkKey.Clear(); Check(ArtworkKey.Load()==null,"Key removal");
            string steamArt=Path.Combine(root,"custom-wide.png");
            using(var image=new System.Drawing.Bitmap(100,50)) image.Save(steamArt,System.Drawing.Imaging.ImageFormat.Png);
            var shortcutArt=new Game {Id="custom",Shortcut=true,Art=steamArt};
            Check(ArtworkService.KeepArtwork(shortcutArt),"Custom Steam shortcut artwork preserved regardless of dimensions");
            ArtworkService.ApplyCached(shortcutArt,new Settings());
            Check(shortcutArt.Art==steamArt,"Artwork cache never replaces existing Steam custom art");
            Check(!ArtworkService.KeepArtwork(new Game {Source="epic",Art=steamArt}),"Unsuitable Epic artwork can still use portrait fallback");
            Check(!ArtworkService.KeepArtwork(new Game {Id="missing",Art=Path.Combine(root,"missing.png")}),"Missing Steam artwork still eligible for fallback");
            int calls=0;
            ArtworkService.Fetch=(url,key,token) => {calls++; Check(key=="test","API bearer passed"); return Encoding.UTF8.GetBytes(url.Contains("autocomplete") ? "{\"success\":true,\"data\":[{\"id\":42,\"name\":\"Amnesia: The Dark Descent\"}]}" : "{\"success\":true,\"data\":[{\"url\":\"https://cdn2.steamgriddb.com/grid/test.png\"}]}");};
            Check(ArtworkService.FindGrid(games[0],"test",CancellationToken.None).Contains("test.png") && calls==2,"Exact SGDB match and portrait lookup");
            ArtworkService.Fetch=(url,key,token) => Encoding.UTF8.GetBytes("{\"success\":true,\"data\":[{\"id\":42,\"name\":\"Amnesia Collection\"}]}");
            Check(ArtworkService.FindGrid(games[0],"test",CancellationToken.None)==null,"Different edition never guessed");
            Console.WriteLine(checks+" external integration checks passed");
            var combinedSettings=new Settings {EnabledCollectionIds=new List<string>{"a","b"}};
            var collectionLibrary=new Library {Games=new List<Game>{new Game {Id="1"},new Game {Id="2"},new Game {Id="3"}},Collections=new List<Collection>{new Collection {Id="a",Name="First",Games=new List<string>{"1","2"}},new Collection {Id="b",Name="Second",Games=new List<string>{"2","3"}}}};
            string combinedId=CombinedCollections.Save(combinedSettings,collectionLibrary,null,"Together",new[]{"a","b"});
            Check(CombinedCollections.Options(collectionLibrary,combinedSettings).Last().Games.SequenceEqual(new[]{"1","2","3"}),"Union deduplicates shared games");
            Check(combinedSettings.EnabledCollectionIds.Contains(combinedId),"New combined collection automatically enabled");
            collectionLibrary.Collections[0].Games=new List<string>{"3"};
            Check(!CombinedCollections.Options(collectionLibrary,combinedSettings).Last().Games.Contains("1"),"Combined membership follows refreshed sources");
            CombinedCollections.Save(combinedSettings,collectionLibrary,combinedId,"Renamed",new[]{"a","all"});
            Check(combinedSettings.CombinedCollections.Count==1 && combinedSettings.CombinedCollections[0].Name=="Renamed","Editing keeps identity and replaces definition");
            var hiddenSettings=Storage.Json().Deserialize<Settings>(Storage.Json().Serialize(combinedSettings));
            hiddenSettings.EnabledCollectionIds.Remove(combinedId);
            CombinedCollections.Save(hiddenSettings,collectionLibrary,combinedId,"Renamed",new[]{"a","all"});
            Check(!hiddenSettings.EnabledCollectionIds.Contains(combinedId),"Editing a hidden combined list keeps it hidden");
            hiddenSettings.ListGameAdditions=new Dictionary<string,List<string>>{{combinedId,new List<string>{"1","2"}}};
            hiddenSettings.CombinedCollections[0].ExcludedGames=new List<string>{"2"};
            Check(!CombinedCollections.Options(collectionLibrary,hiddenSettings).Single(c => c.Id==combinedId).Games.Contains("2"),"Combined list exclusions also apply to saved additions");
            CustomLists.Save(hiddenSettings,collectionLibrary,combinedId,"Renamed",new[]{"3"});
            Check(CombinedCollections.Options(collectionLibrary,hiddenSettings).Single(c => c.Id==combinedId).Games.SequenceEqual(new[]{"3"}),"Removing a saved addition from a combined list stays removed");
            var restored=Storage.Json().Deserialize<Settings>(Storage.Json().Serialize(combinedSettings));
            Check(CombinedCollections.Options(collectionLibrary,restored).Last().Games.Count==3,"Definition persists and supports All games");
            bool rejected=false; try {CombinedCollections.Save(combinedSettings,collectionLibrary,null,"Bad",new[]{"a"});} catch(ArgumentException) {rejected=true;} Check(rejected,"At least two sources required");
            rejected=false; try {CombinedCollections.Save(combinedSettings,collectionLibrary,null,"Renamed",new[]{"a","b"});} catch(ArgumentException) {rejected=true;} Check(rejected,"Duplicate names rejected");
            rejected=false; try {CombinedCollections.Save(combinedSettings,collectionLibrary,combinedId,"Cycle",new[]{combinedId,"a"});} catch(ArgumentException) {rejected=true;} Check(rejected,"Combined sources cannot introduce cycles");
            collectionLibrary.Collections.Clear(); Check(CombinedCollections.Options(collectionLibrary,restored).Last().Games.Count==3,"Missing sources handled safely");
            Console.WriteLine("9 combined collection checks passed");
            var namedLists=new Library {Collections=new List<Collection>{new Collection {Id="user-collections.cached",Name="Installed",Games=new List<string>{"1"}},new Collection {Id="tag:Arcade",Name="Arcade"},new Collection {Id="source:epic",Name="Epic Games Store"},new Collection {Id="source:steam",Name="Steam",Source="steam"}}};
            var displayedLists=CombinedCollections.Options(namedLists,new Settings());
            Check(displayedLists.Single(c => c.Id=="user-collections.cached").Name=="Installed (Steam collection)" && displayedLists.Single(c => c.Id=="tag:Arcade").Name=="Arcade (Steam collection)","Cached Steam lists and shortcut tags get Steam labels");
            Check(namedLists.Collections[0].Name=="Installed" && displayedLists.Single(c => c.Id=="user-collections.cached").Games.Contains("1"),"Steam labels preserve source names, IDs and membership");
            Check(displayedLists.Single(c => c.Id=="source:epic").Name=="Epic Games Store" && displayedLists.Single(c => c.Id=="source:steam").Name=="Steam","Other launchers and the Steam source list keep clear names");
            Check(CombinedCollections.SteamListName(new Collection {Id="tag:test",Name="Arcade (Steam)"})=="Arcade (Steam collection)","Steam suffix is never duplicated");
            Console.WriteLine("4 list label checks passed");
            var emptySources=CombinedCollections.Options(new Library(),new Settings());
            Check(emptySources.Any(c => c.Id=="source:custom" && c.Games.Count==0) && emptySources.Any(c => c.Id=="source:gog" && c.Games.Count==0),"Empty Custom games and GOG lists remain available to combine");
            var futureSettings=new Settings(); string futureId=CombinedCollections.Save(futureSettings,new Library(),null,"PC future",new[]{"source:custom","source:gog"});
            var futureLibrary=new Library {Games=new List<Game>{new Game {Id="custom:later",Source="custom"},new Game {Id="gog:later",Source="gog"}}};
            Check(CombinedCollections.Options(futureLibrary,futureSettings).Single(c => c.Id==futureId).Games.Count==2,"Combining empty source lists automatically includes future detected games");
            Check(CombinedCollections.Options(namedLists,new Settings()).Count(c => c.Id=="source:steam")==1,"Permanent source lists never duplicate detected source entries");
            Console.WriteLine("3 empty source list checks passed");
            var countLibrary=new Library {Games=new List<Game>{new Game {Id="1"},new Game {Id="2"}}};
            var countList=new Collection {Id="sample",Name="Steam",Games=new List<string>{"1","1","not-installed"}};
            Check(CombinedCollections.Label(countList,countLibrary)=="Steam (1 game)","List labels count unique currently available games, excluding stale memberships");
            Check(CombinedCollections.Label(new Collection {Id="all",Name="All games"},countLibrary)=="All games (2 games)" && CombinedCollections.Label(new Collection {Id="empty",Name="Custom games"},countLibrary)=="Custom games (0 games)","All games and empty lists show correct counts");
            Check(countList.Name=="Steam","Game counts never modify the stored list name");
            Console.WriteLine("3 list game-count checks passed");
            var customSettings=new Settings();
            var custom=new CustomGame {Name="Standalone",Target=Path.Combine(install,"game.exe"),Arguments="--test \"two words\"",Artwork=steamArt};
            string customId=CustomGameLibrary.Save(customSettings,custom);
            var customLibrary=new Library(); CustomGameLibrary.Apply(customLibrary,customSettings);
            Check(customLibrary.Collections.Single().Id=="source:custom" && customLibrary.Games.Single().Source=="custom","Custom games get their own collection");
            var start=GameLaunch.StartInfo(customLibrary.Games.Single());
            Check(start.FileName==custom.Target && start.Arguments==custom.Arguments && start.WorkingDirectory==install,"Custom launch retains arguments and defaults working directory");
            Check(ArtworkService.KeepArtwork(customLibrary.Games.Single()),"Custom local artwork always preserved");
            custom=new CustomGame {Id=customId,Name="Renamed standalone",Target=custom.Target,WorkingDirectory=root}; CustomGameLibrary.Save(customSettings,custom); CustomGameLibrary.Apply(customLibrary,customSettings);
            Check(customLibrary.Games.Count==1 && customLibrary.Games[0].Id==customId && GameLaunch.StartInfo(customLibrary.Games[0]).WorkingDirectory==root,"Editing retains identity and replaces previous entry");
            var customRestored=Storage.Json().Deserialize<Settings>(Storage.Json().Serialize(customSettings)); Check(customRestored.CustomGames.Single().Name=="Renamed standalone","Custom games persist in settings");
            bool invalid=false; try {CustomGameLibrary.Save(customSettings,new CustomGame {Name="Invalid",Target=catalog});} catch(ArgumentException) {invalid=true;} Check(invalid,"Nonlaunchable target rejected");
            invalid=false; try {CustomGameLibrary.Save(customSettings,new CustomGame {Name="Invalid",Target=custom.Target,WorkingDirectory=Path.Combine(root,"absent")});} catch(ArgumentException) {invalid=true;} Check(invalid,"Missing working directory rejected");
            Check(!CustomGameLibrary.MissingTarget(custom),"Existing custom-game target is preserved");
            Check(CustomGameLibrary.MissingTarget(new CustomGame {Target=Path.Combine(install,"missing.exe")}),"Missing custom executable in a readable folder is detected");
            Check(CustomGameLibrary.MissingTarget(new CustomGame {Target=Path.Combine(root,"deleted-folder","missing.exe")}),"Custom games in deleted folders are detected");
            string offlineDrive=Enumerable.Range('D',23).Select(letter => ((char)letter)+@":\").First(drive => !DriveInfo.GetDrives().Any(existing => existing.Name.Equals(drive,StringComparison.OrdinalIgnoreCase)));
            Check(!CustomGameLibrary.MissingTarget(new CustomGame {Target=Path.Combine(offlineDrive,"Offline","missing.exe")}),"Custom games on disconnected drives are preserved");
            Check(!CustomGameLibrary.MissingTarget(new CustomGame {Target="steam://rungameid/123"}) && !CustomGameLibrary.MissingTarget(new CustomGame {Target=""}),"Non-file custom targets cannot be removed as missing files");
            var repairEntry=customSettings.CustomGames.Single();
            repairEntry.Arguments="--keep-arguments"; repairEntry.Artwork="artwork/manual.img";
            customSettings.CustomLists=new List<CustomList> {new CustomList {Id="repair-list",Name="Repair list",Games=new List<string>{customId}}};
            string repairedTarget=Path.Combine(root,"relocated.exe"); File.WriteAllText(repairedTarget,"");
            GameLaunch.RepairPath(customSettings,new Game {Id=customId,Source="custom"},repairedTarget);
            Check(repairEntry.Target==repairedTarget && repairEntry.Arguments=="--keep-arguments" && repairEntry.Artwork=="artwork/manual.img" && customSettings.CustomLists.Single().Games.Contains(customId),"Repairing a custom target preserves arguments, artwork, and list membership");
            customSettings.CustomGames.Clear(); CustomGameLibrary.Apply(customLibrary,customSettings);
            Check(customLibrary.Games.Count==0 && customLibrary.Collections.Count==0 && File.Exists(custom.Target),"Removing entry keeps game files");
            string shortcutTarget=Path.Combine(install,"shortcut-game.exe"); File.WriteAllText(shortcutTarget,"");
            string shortcutWork=Path.Combine(root,"shortcut-work"); Directory.CreateDirectory(shortcutWork);
            string shortcutPath=Path.Combine(root,"Shortcut game.lnk");
            object shortcutShell=null,shortcutLink=null;
            try {
                var type=Type.GetTypeFromProgID("WScript.Shell"); if(type==null) throw new Exception("WScript.Shell is unavailable");
                shortcutShell=Activator.CreateInstance(type);
                shortcutLink=type.InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shortcutShell,new object[]{shortcutPath});
                shortcutLink.GetType().InvokeMember("TargetPath",BindingFlags.SetProperty,null,shortcutLink,new object[]{shortcutTarget});
                shortcutLink.GetType().InvokeMember("Arguments",BindingFlags.SetProperty,null,shortcutLink,new object[]{"--from-shortcut"});
                shortcutLink.GetType().InvokeMember("WorkingDirectory",BindingFlags.SetProperty,null,shortcutLink,new object[]{shortcutWork});
                shortcutLink.GetType().InvokeMember("Save",BindingFlags.InvokeMethod,null,shortcutLink,null);
            } finally {if(shortcutLink!=null && Marshal.IsComObject(shortcutLink)) Marshal.FinalReleaseComObject(shortcutLink); if(shortcutShell!=null && Marshal.IsComObject(shortcutShell)) Marshal.FinalReleaseComObject(shortcutShell);}
            var shortcutSettings=new Settings();
            CustomGameLibrary.Save(shortcutSettings,new CustomGame {Name="Shortcut game",Target=shortcutPath});
            var shortcutEntry=shortcutSettings.CustomGames.Single();
            Check(String.Equals(shortcutEntry.Target,Path.GetFullPath(shortcutTarget),StringComparison.OrdinalIgnoreCase) && shortcutEntry.Arguments=="--from-shortcut" && String.Equals(shortcutEntry.WorkingDirectory,shortcutWork,StringComparison.OrdinalIgnoreCase),"Adding a Windows shortcut stores its target executable, arguments and working folder instead of the .lnk file");
            var shortcutLibrary=new Library(); CustomGameLibrary.Apply(shortcutLibrary,shortcutSettings);
            var shortcutStart=GameLaunch.StartInfo(shortcutLibrary.Games.Single());
            Check(String.Equals(shortcutStart.FileName,shortcutTarget,StringComparison.OrdinalIgnoreCase) && shortcutStart.Arguments=="--from-shortcut","A shortcut-based custom game launches the target executable");
            Console.WriteLine("10 custom game checks passed");
            var featureSettings=new Settings {LaunchHistory=new Dictionary<string,long>{{"epic:one",300},{"steam:one",50}}};
            var featureLibrary=new Library {Games=new List<Game>{new Game {Id="steam:one",Name="Steam",LastPlayed=200},new Game {Id="steam:only",Name="Steam only",LastPlayed=400},new Game {Id="epic:one",Name="Epic"},new Game {Id="custom:none",Name="Unplayed"}}};
            var recent=CombinedCollections.Options(featureLibrary,featureSettings).Single(c => c.Id=="recent");
            Check(recent.Games.SequenceEqual(new[]{"epic:one","steam:one"}),"Recent collection includes only games launched through Pad Launcher, newest first");
            long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var smartSettings=new Settings {
                LaunchHistory=new Dictionary<string,long>{{"dominant",now-30*86400},{"recent",now-86400},{"stale",now-90*86400}},
                LaunchCounts=new Dictionary<string,long>{{"dominant",100},{"recent",2},{"stale",10}},
                PlayedLatelySeconds=new Dictionary<string,double>{{"dominant",10*3600},{"recent",8*3600},{"stale",2*3600}},
                PlayedLatelyUpdatedAt=new Dictionary<string,long>{{"dominant",now-30*86400},{"recent",now-86400},{"stale",now-90*86400}}
            };
            var smartLibrary=new Library {Games=new List<Game>{new Game {Id="stale",Name="Stale"},new Game {Id="recent",Name="Recent"},new Game {Id="dominant",Name="Dominant"},new Game {Id="unplayed",Name="Unplayed"}}};
            var playedLately=CombinedCollections.Options(smartLibrary,smartSettings).Single(c => c.Id=="most-played-lately");
            Check(playedLately.Games.SequenceEqual(new[]{"recent","dominant","stale"}),"Most played lately decays stored play time and boosts games launched repeatedly this week");
            var playTimeSettings=new Settings {
                LaunchHistory=new Dictionary<string,long>{{"long-session",now-1000},{"frequent-short",now-1000},{"short-session",now-1000}},
                LaunchCounts=new Dictionary<string,long>{{"long-session",2},{"frequent-short",6},{"short-session",2}},
                PlayTimeSeconds=new Dictionary<string,long>{{"long-session",20*3600},{"frequent-short",0},{"short-session",0}}
            };
            var longSession=CombinedCollections.PlayedLatelyScore(playTimeSettings,new Game {Id="long-session"},now);
            var frequentShort=CombinedCollections.PlayedLatelyScore(playTimeSettings,new Game {Id="frequent-short"},now);
            var shortSession=CombinedCollections.PlayedLatelyScore(playTimeSettings,new Game {Id="short-session"},now);
            Check(longSession>shortSession && longSession>frequentShort,"Play time is the main weight in Most played lately, ahead of launch count");
            var exampleSettings=new Settings {
                LaunchHistory=new Dictionary<string,long>{{"short-frequent",now-5*86400},{"long-rare",now-5*86400}},
                LaunchCounts=new Dictionary<string,long>{{"short-frequent",5},{"long-rare",3}},
                PlayTimeSeconds=new Dictionary<string,long>{{"short-frequent",28*60},{"long-rare",4*3600}}
            };
            Check(CombinedCollections.PlayedLatelyScore(exampleSettings,new Game {Id="long-rare"},now)>CombinedCollections.PlayedLatelyScore(exampleSettings,new Game {Id="short-frequent"},now),"Four hours across three launches outranks twenty-eight minutes across five launches");
            var jumpSettings=new Settings {
                LaunchHistory=new Dictionary<string,long>{{"small-new",now-10*86400},{"young-once",now-86400},{"young-frequent",now-86400},{"large-old",now-3*86400},{"medium-old",now-3*86400}},
                LaunchCounts=new Dictionary<string,long>{{"small-new",1},{"young-once",1},{"young-frequent",4},{"large-old",7},{"medium-old",4}},
                PlayTimeSeconds=new Dictionary<string,long>{{"small-new",349},{"young-once",349},{"young-frequent",349},{"large-old",2512},{"medium-old",1962}}
            };
            var smallNew=CombinedCollections.PlayedLatelyScore(jumpSettings,new Game {Id="small-new"},now);
            var youngOnce=CombinedCollections.PlayedLatelyScore(jumpSettings,new Game {Id="young-once"},now);
            var youngFrequent=CombinedCollections.PlayedLatelyScore(jumpSettings,new Game {Id="young-frequent"},now);
            var largeOld=CombinedCollections.PlayedLatelyScore(jumpSettings,new Game {Id="large-old"},now);
            var mediumOld=CombinedCollections.PlayedLatelyScore(jumpSettings,new Game {Id="medium-old"},now);
            Check(youngFrequent>youngOnce,"Frequent recent launches boost a new game ahead of a single launch");
            Check(youngFrequent>smallNew,"The frequent-launch boost decays over time");
            Check(largeOld>mediumOld && mediumOld>smallNew,"An old one-launch game does not outrank longer sessions");
            var testSettings=new Settings {
                LaunchHistory=new Dictionary<string,long>{{"brief-1",now-5*86400},{"brief-5",now-7*86400},{"brief-10",now-10*86400},{"real-play",now-3*86400}},
                LaunchCounts=new Dictionary<string,long>{{"brief-1",2},{"brief-5",3},{"brief-10",3},{"real-play",1}},
                PlayTimeSeconds=new Dictionary<string,long>{{"brief-1",60},{"brief-5",300},{"brief-10",600},{"real-play",2400}}
            };
            var realPlay=CombinedCollections.PlayedLatelyScore(testSettings,new Game {Id="real-play"},now);
            Check(realPlay>CombinedCollections.PlayedLatelyScore(testSettings,new Game {Id="brief-1"},now)
                && realPlay>CombinedCollections.PlayedLatelyScore(testSettings,new Game {Id="brief-5"},now)
                && realPlay>CombinedCollections.PlayedLatelyScore(testSettings,new Game {Id="brief-10"},now),
                "Five- to ten-day-old test launches do not outrank games with substantially more play time");
            var burstSettings=new Settings {
                LaunchHistory=new Dictionary<string,long>{{"burst",now},{"steady",now},{"burst-old",now-28*86400}},
                LaunchCounts=new Dictionary<string,long>{{"burst",10},{"steady",2},{"burst-old",10}},
                PlayTimeSeconds=new Dictionary<string,long>{{"burst",120},{"steady",3600},{"burst-old",120}}
            };
            Check(CombinedCollections.PlayedLatelyScore(burstSettings,new Game {Id="steady"},now)>CombinedCollections.PlayedLatelyScore(burstSettings,new Game {Id="burst"},now)
                && CombinedCollections.PlayedLatelyScore(burstSettings,new Game {Id="steady"},now)>CombinedCollections.PlayedLatelyScore(burstSettings,new Game {Id="burst-old"},now),
                "Brief test launches do not outrank a full hour of meaningful play");
            var freshnessSettings=new Settings {
                LaunchHistory=new Dictionary<string,long>{{"idle-heavy",now-10*86400},{"fresh-light",now-86400},{"fresh-heavy",now-86400}},
                LaunchCounts=new Dictionary<string,long>{{"idle-heavy",2},{"fresh-light",2},{"fresh-heavy",2}},
                PlayTimeSeconds=new Dictionary<string,long>{{"idle-heavy",20*3600},{"fresh-light",60},{"fresh-heavy",2*3600}}
            };
            var freshnessLibrary=new Library {Games=new List<Game>{new Game {Id="idle-heavy",Name="Idle heavy"},new Game {Id="fresh-light",Name="Fresh light"},new Game {Id="fresh-heavy",Name="Fresh heavy"}}};
            var freshness=CombinedCollections.Options(freshnessLibrary,freshnessSettings).Single(c => c.Id=="most-played-lately");
            Check(freshness.Games.SequenceEqual(new[]{"fresh-heavy","idle-heavy","fresh-light"}),
                "A large idle play history stays above tiny fresh sessions but a substantial fresh game can overtake it");
            var rampSettings=new Settings {
                LaunchHistory=new Dictionary<string,long>{{"ramp-eight",now-8*86400},{"ramp-ten",now-10*86400}},
                LaunchCounts=new Dictionary<string,long>{{"ramp-eight",2},{"ramp-ten",2}},
                PlayTimeSeconds=new Dictionary<string,long>{{"ramp-eight",20*3600},{"ramp-ten",20*3600}}
            };
            Check(CombinedCollections.PlayedLatelyScore(rampSettings,new Game {Id="ramp-eight"},now)>CombinedCollections.PlayedLatelyScore(rampSettings,new Game {Id="ramp-ten"},now),
                "The stale penalty ramps in gradually after the seven-day window");
            var meaningfulSettings=new Settings {
                LaunchHistory=new Dictionary<string,long>{{"short-session",now-86400},{"long-session",now-86400}},
                LaunchCounts=new Dictionary<string,long>{{"short-session",3},{"long-session",2}}
            };
            CombinedCollections.AddPlayedLately(meaningfulSettings,"short-session",120,now);
            CombinedCollections.AddPlayedLately(meaningfulSettings,"short-session",120,now);
            CombinedCollections.AddPlayedLately(meaningfulSettings,"short-session",120,now);
            CombinedCollections.AddPlayedLately(meaningfulSettings,"long-session",300,now);
            meaningfulSettings.PlayTimeSeconds=new Dictionary<string,long>{{"short-session",360},{"long-session",300}};
            Check(!CombinedCollections.PlayedLatelyFresh(meaningfulSettings,new Game {Id="short-session"},now)
                && CombinedCollections.PlayedLatelyFresh(meaningfulSettings,new Game {Id="long-session"},now),
                "Only sessions of five minutes or more reset Most played lately freshness, even when short sessions add up");
            var legacySettings=new Settings {
                LaunchHistory=new Dictionary<string,long>{{"legacy",now-86400}},
                PlayTimeSeconds=new Dictionary<string,long>{{"legacy",600}}
            };
            CombinedCollections.AddPlayedLately(legacySettings,"short",60,now);
            Check(CombinedCollections.PlayedLatelyFresh(legacySettings,new Game {Id="legacy"},now),
                "Existing play history keeps its freshness when meaningful-session tracking starts");
            featureSettings.PlayTimeSeconds=new Dictionary<string,long>{{"epic:one",90}};
            featureSettings.GameAddedAt=new Dictionary<string,long>{{"custom:none",10}};
            featureLibrary.Games.Single(g => g.Id=="epic:one").ImportedPlayTimeSeconds=30;
            File.WriteAllText(Path.Combine(Storage.Root,PlayTimeTracker.SessionFile), "epic:one\t1000\t1060\r\nsteam:one\t1000\t1025\r\n");
            bool consumed=PlayTimeTracker.Consume(featureSettings,Storage.Root);
            Check(consumed && featureSettings.PlayTimeSeconds["epic:one"]==150 && featureSettings.PlayTimeSeconds["steam:one"]==25 && PlayTimeTracker.Total(featureSettings,featureLibrary.Games.Single(g => g.Id=="epic:one"))==180,"Playtime sessions accumulate and add imported Steam playtime");
            string sessionPath=Path.Combine(Storage.Root,PlayTimeTracker.SessionFile);
            string tempSettings=Path.Combine(Storage.Root,"settings.json.tmp");
            const string retrySession="epic:one\t2000\t2030\r\n";
            File.WriteAllText(sessionPath+".processing",retrySession);
            Directory.CreateDirectory(tempSettings);
            try {
                Check(!PlayTimeTracker.Consume(featureSettings,Storage.Root) && featureSettings.PlayTimeSeconds["epic:one"]==150,
                    "A failed settings write leaves playtime totals unchanged");
            } finally {Directory.Delete(tempSettings);}
            Check(PlayTimeTracker.Consume(featureSettings,Storage.Root) && featureSettings.PlayTimeSeconds["epic:one"]==180,
                "The next save recovers the pending playtime batch");
            var restartedSettings=Storage.Read<Settings>("settings.json");
            string recoveredLog=Path.Combine(Storage.Root,restartedSettings.LastAppliedPlayTimeBatch);
            File.WriteAllText(recoveredLog,retrySession);
            Check(!PlayTimeTracker.Consume(restartedSettings,Storage.Root) && restartedSettings.PlayTimeSeconds["epic:one"]==180 && !File.Exists(recoveredLog),
                "Restart after saving but before cleanup does not count a batch twice");
            string steamRoot=Path.Combine(root,"steam-time");
            string steamConfig=Path.Combine(steamRoot,"userdata","123","config");
            Directory.CreateDirectory(steamConfig);
            string localConfig=Path.Combine(steamConfig,"localconfig.vdf");
            string steamVdf="\"UserLocalConfigStore\"\n{\n\"Software\"\n{\n\"Valve\"\n{\n\"Steam\"\n{\n\"apps\"\n{\n\"100\"\n{\n\"Playtime\" \"10\"\n}\n}\n}\n}\n}\n}\n";
            File.WriteAllText(localConfig,steamVdf);
            var steamTimeSettings=new Settings {SteamPath=steamRoot,UserId="123"};
            var steamGame=new Game {Id="100",Name="Steam game"};
            Check(PlayTimeTracker.SteamPlayTimeSeconds(steamTimeSettings,"100")==600 && PlayTimeTracker.CaptureSteamPlayTime(steamTimeSettings,steamGame),"Steam playtime baseline reads Steam's own play time");
            File.WriteAllText(localConfig,steamVdf.Replace("\"Playtime\" \"10\"","\"Playtime\" \"14\""));
            Check(PlayTimeTracker.ConsumeSteam(steamTimeSettings) && steamTimeSettings.PlayTimeSeconds["100"]==240 && steamTimeSettings.SteamPlayTimeAtLaunch.Count==0,"Steam sessions record the play time gained since Pad Launcher launched the game");
            var shortTimeSettings=new Settings {PlayTimeSeconds=new Dictionary<string,long>{{"short",900},{"long",5400}}};
            Check(PlayTimeTracker.Hours(shortTimeSettings,new Game {Id="short"})=="15m" && PlayTimeTracker.Hours(shortTimeSettings,new Game {Id="long"})=="1h" && PlayTimeTracker.Hours(shortTimeSettings,new Game {Id="none"})=="0m","Play time shows minutes below an hour and whole hours above it");
            string livePath=Path.Combine(root,PlayTimeTracker.LivePrefix+"test.log");
            long liveNow=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            File.WriteAllText(livePath,"live%3Agame\t"+(liveNow-120)+"\t"+liveNow+Environment.NewLine);
            PlayTimeTracker.InvalidateLiveCache();
            Check(PlayTimeTracker.LiveSeconds(new Game {Id="live:game"})>=118 && PlayTimeTracker.Hours(new Settings(),new Game {Id="live:game"})=="2m","Running games contribute live play time to the overlay and Activity");
            string freshLivePath=Path.Combine(root,PlayTimeTracker.LivePrefix+"fresh.log");
            File.WriteAllText(freshLivePath,"live%3Afresh\t"+(liveNow-360)+"\t"+liveNow+Environment.NewLine);
            PlayTimeTracker.InvalidateLiveCache();
            Check(CombinedCollections.PlayedLatelyFresh(new Settings(),new Game {Id="live:fresh"},liveNow),
                "A running five-minute session counts as fresh before the session ends");
            try {File.Delete(freshLivePath);} catch(IOException) {}
            PlayTimeTracker.InvalidateLiveCache();
            Check(PlayTimeTracker.LiveSessionActive(),"An active game session suppresses the desktop Arc during gameplay");
            File.WriteAllText(livePath,"live%3Agame\t"+(liveNow-1200)+"\t"+(liveNow-120)+Environment.NewLine);
            PlayTimeTracker.InvalidateLiveCache();
            Check(PlayTimeTracker.LiveSeconds(new Game {Id="live:game"})==0,"Stale live play-time markers are ignored");
            Check(!PlayTimeTracker.LiveSessionActive(),"An ended game session allows the desktop Arc again");
            try {File.Delete(livePath);} catch(IOException) {}
            PlayTimeTracker.InvalidateLiveCache();
            string crashRoot=Path.Combine(root,"crash-recovery"); Directory.CreateDirectory(crashRoot);
            string crashMarker=Path.Combine(crashRoot,PlayTimeTracker.LivePrefix+"dead.log");
            File.WriteAllText(crashMarker,"live%3Agame\t"+(liveNow-1200)+"\t"+(liveNow-120)+Environment.NewLine);
            var crashSettings=new Settings {PlayTimeSeconds=new Dictionary<string,long>()};
            Check(PlayTimeTracker.Consume(crashSettings,crashRoot) && crashSettings.PlayTimeSeconds["live:game"]==1080 && !File.Exists(crashMarker),"Crash recovery turns a stale live session into completed play time");
            string watchRoot=Path.Combine(root,"ea-game"); Directory.CreateDirectory(watchRoot);
            var eaGame=new Game {Id="ea:test",Source="ea",WorkingDirectory=watchRoot};
            Check(PlayTimeTracker.DirectoryToWatch(eaGame)==watchRoot && PlayTimeTracker.DirectoryToWatch(new Game {Source="xbox",WorkingDirectory=watchRoot})==watchRoot && PlayTimeTracker.DirectoryToWatch(new Game {Source="steam",WorkingDirectory=watchRoot})==null && PlayTimeTracker.DirectoryToWatch(new Game {Source="custom",WorkingDirectory=watchRoot})==null,"Launcher and Xbox games with an install folder are watched without double-counting Steam or custom launches");
            string copiedCommand=Path.Combine(watchRoot,"cmd.exe"); File.Copy(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),"cmd.exe"),copiedCommand,true);
            long watchStart=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            using(var watched=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(copiedCommand,"/c ping -n 3 127.0.0.1 >nul") {UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=watchRoot})) {
                PlayTimeTracker.Run(new[]{"--track-playtime","--data",root,"--game","ea:test","--dir",watchRoot,"--start",watchStart.ToString(),"--grace","1","--wait","10"});
            }
            string[] watchedSessions=File.Exists(Path.Combine(root,PlayTimeTracker.SessionFile)) ? File.ReadAllLines(Path.Combine(root,PlayTimeTracker.SessionFile)) : new string[0];
            string[] watchedParts=watchedSessions.Select(line => line.Split('\t')).FirstOrDefault(parts => parts.Length>=3 && Uri.UnescapeDataString(parts[0])=="ea:test");
            long watchedEnd=0;
            Check(watchedParts!=null && Int64.TryParse(watchedParts[2],out watchedEnd) && watchedEnd>watchStart,"Launcher sessions start when the game executable appears and stop when it exits");
            Check(Directory.GetFiles(root,PlayTimeTracker.LivePrefix+"*.log").Length==0,"Finished sessions remove the live play-time marker");
            Check(featureSettings.RightStickSpeed==5,"Settings without a saved speed default to 5x right stick speed");
            Check(StartupSetting.Command(Path.Combine(root,"Folder with spaces","Launcher.exe")).StartsWith("\"") && StartupSetting.Command(Path.Combine(root,"Folder with spaces","Launcher.exe")).EndsWith("\""),"Windows startup executable path is quoted");
            byte[] coverBytes;
            using(var cover=new System.Drawing.Bitmap(600,900)) using(var stream=new MemoryStream()) {cover.Save(stream,System.Drawing.Imaging.ImageFormat.Png); coverBytes=stream.ToArray();}
            ArtworkService.Fetch=(url,bearer,token) => {Check(bearer==null,"Artwork download never sends API key to image host"); return coverBytes;};
            var selectedGame=new Game {Id="pick",Art=steamArt}; string relativeCover=ArtworkService.SaveChoice(selectedGame,"https://cdn2.steamgriddb.com/grid/chosen.png",CancellationToken.None);
            featureSettings.ArtworkOverrides=new Dictionary<string,string>{{selectedGame.Id,relativeCover}};
            ArtworkService.ApplyCached(selectedGame,featureSettings);
            Check(selectedGame.Art==Path.Combine(Storage.Root,relativeCover) && selectedGame.ArtworkProvider=="chosen" && !Path.IsPathRooted(relativeCover),"Explicit artwork selection overrides existing art and stores a portable relative path");
            Check(File.Exists(steamArt),"Selecting artwork preserves original image");
            featureSettings.ArtworkOverrides.Clear(); selectedGame.Art=steamArt; ArtworkService.ApplyCached(selectedGame,featureSettings); Check(selectedGame.Art==steamArt,"Reset returns priority to original artwork");
            string webpPath=Path.Combine(root,"local-cover.webp");
            File.WriteAllBytes(webpPath,Convert.FromBase64String("UklGRuoAAABXRUJQVlA4IN4AAACQFgCdASr6AF4BP83m8XO/uDOsoCgD8DmJaW7hd2EbQAnsA99snIe+2TkPfbJyHvtm7k5D32ych77ZOQ9+AIB77ZOQ+A/S7Xi5OQ+hfS7Xi5OREDych77ZOR/zych77ZOcRFych77ZQMvFych77ZjLT2ych77cy/T2ych78AQD32ych8B+l2vFych9C+l2vFyciIHk5D32ycj/nk5D32yc4iLk5D32ygZeLk5D32zGWntk5D325l+ntk5D1gAA/v9Pn/MKxfz01A4lFsDeKbhJMJAgAAAAAAAAAAAAAAA="));
            string webpRelative=ArtworkService.SaveLocalChoice(webpPath);
            var webpGame=new Game {Id="webp-cover",Name="WebP cover"};
            featureSettings.ArtworkOverrides=new Dictionary<string,string>{{webpGame.Id,webpRelative}};
            ArtworkService.ApplyCached(webpGame,featureSettings);
            Check(File.Exists(webpGame.Art) && webpGame.ArtworkProvider=="chosen" && ArtworkService.Portrait(webpGame.Art),"Local artwork picker accepts WebP covers and keeps them as chosen artwork");
            featureSettings.ArtworkOverrides.Clear();
            Console.WriteLine("11 launcher feature checks passed");
            Check(ArtworkService.OriginalGrid(new Game {Id="10"},null,CancellationToken.None)==ArtworkService.OriginalSteamUrl(10),"Native Steam original artwork works without an API key");
            Check(ArtworkService.OriginalGrid(new Game {Id="epic:test",Source="epic",ArtworkUrl="https://cdn1.epicgames.com/original.jpg"},null,CancellationToken.None).Contains("epicgames.com"),"Epic original cover uses catalog source");
            ArtworkService.Fetch=(url,bearer,token) => Encoding.UTF8.GetBytes(url.Contains("autocomplete") ? "{\"success\":true,\"data\":[{\"id\":42,\"name\":\"Standalone\"}]}" : "{\"success\":true,\"data\":{\"external_platform_data\":{\"steam\":[{\"id\":10}]}}}");
            Check(ArtworkService.OriginalGrid(new Game {Id="custom:test",Source="custom",Name="Standalone"},"test",CancellationToken.None)==ArtworkService.OriginalSteamUrl(10),"Standalone original artwork requires verified external Steam link");
            Console.WriteLine("3 original artwork checks passed");
            Check(ArtworkService.Normalize("Crash™ Team Racing Nitro-Fueled")==ArtworkService.Normalize("CTR: Crash Team Racing - Nitro-Fueled"),"Crash trademark and repeated acronym normalize to the same title");
            Check(ArtworkService.Normalize("Pokémon®: Café")==ArtworkService.Normalize("Pokemon Cafe"),"Accents and trademark symbols do not prevent matching");
            Check(ArtworkService.Normalize("DOOM Eternal")!=ArtworkService.Normalize("DOOM") && ArtworkService.Normalize("Game II")!=ArtworkService.Normalize("Game III"),"Sequels and subtitle distinctions preserved");
            Check(ArtworkService.ExactMatch("Crash Team Racing Nitro Fueled",new[]{new ArtworkGameMatch {Id=5246172,Name="CTR: Crash Team Racing - Nitro-Fueled"},new ArtworkGameMatch {Id=36474,Name="CTR (Crash Team Racing)"}})==5246172,"Original Crash Team Racing cannot be confused with Nitro-Fueled");
            Check(ArtworkService.ExactMatch("Game",new[]{new ArtworkGameMatch {Id=1,Name="Game"},new ArtworkGameMatch {Id=2,Name="Game"}})==0,"Ambiguous matches require manual choice");
            string observedQuery=null;
            ArtworkService.Fetch=(url,bearer,token) => {observedQuery=url; return Encoding.UTF8.GetBytes("{\"success\":true,\"data\":[{\"id\":5246172,\"name\":\"CTR: Crash Team Racing - Nitro-Fueled\"}]}");};
            Check(ArtworkService.SearchGames("Crash™ Team Racing Nitro-Fueled","test",CancellationToken.None).Count==1 && !observedQuery.Contains("%E2%84%A2"),"Search request strips trademark symbols before reaching SGDB");
            Console.WriteLine("6 artwork matching checks passed");
            ArtworkService.Fetch=(url,bearer,token) => Encoding.UTF8.GetBytes(Uri.UnescapeDataString(url).EndsWith("/warhammer",StringComparison.OrdinalIgnoreCase) ? "{\"success\":true,\"data\":[{\"id\":1,\"name\":\"Warhammer: Vermintide\"}]}" : "{\"success\":true,\"data\":[{\"id\":5331738,\"name\":\"Warhammer 40,000: Boltgun\"}]}");
            var broad=ArtworkService.SearchForPicker(new Game {Id="shortcut",Shortcut=true,Name="Warhammer 40,000 Boltgun"},"warhammer","test",CancellationToken.None);
            Check(broad.Count==2 && broad[0].Id==5331738,"Broad artwork search retains current exact match even if autocomplete omitted it");
            Check(broad.Select(g => g.Id).Distinct().Count()==broad.Count,"Merged artwork suggestions contain no duplicates");
            ArtworkService.Fetch=(url,bearer,token) => Encoding.UTF8.GetBytes(Uri.UnescapeDataString(url).Contains("40,000") ? "{\"success\":true,\"data\":[{\"id\":5331738,\"name\":\"Warhammer 40,000: Boltgun\"}]}" : "{\"success\":true,\"data\":[]}");
            Check(ArtworkService.ExactMatch("Warhammer 40,000 Boltgun",ArtworkService.SearchGames("Warhammer 40,000 Boltgun","test",CancellationToken.None))==5331738,"Punctuation-preserving search fallback handles numeric title separators");
            Console.WriteLine("3 broad artwork search checks passed");
            string firstPortable=Path.Combine(root,"first-portable"),secondPortable=Path.Combine(root,"second-portable");
            Storage.Root=firstPortable; Storage.InitializePortable();
            Storage.Write("settings.json",new Settings {ButtonPrompts="Xbox",CustomGames=customRestored.CustomGames});
            Storage.Root=secondPortable; Storage.InitializePortable();
            Check(Directory.Exists(secondPortable) && Directory.GetFileSystemEntries(secondPortable).Length==0,"Fresh portable data folder starts empty");
            Check(Storage.Read<Settings>("settings.json")==null,"Fresh copy cannot inherit settings from another installation");
            Storage.Write("settings.json",new Settings {ButtonPrompts="Nintendo"});
            Storage.InitializePortable();
            Check(Storage.Read<Settings>("settings.json").ButtonPrompts=="Nintendo","Portable initialization preserves its own settings");
            Storage.Root=firstPortable;
            Check(Storage.Read<Settings>("settings.json").ButtonPrompts=="Xbox","Portable installations keep independent settings");
            Console.WriteLine("4 portable isolation checks passed");
            Console.WriteLine("4 Epic path checks included above");
            ArtworkService.Fetch=(url,bearer,token) => Encoding.UTF8.GetBytes(url.Contains("autocomplete") ? "{\"success\":true,\"data\":[{\"id\":35404,\"name\":\"Crash Bandicoot 3: Warped\"}]}" : "{\"success\":true,\"data\":[{\"url\":\"https://cdn2.steamgriddb.com/grid/crash3.png\",\"width\":600,\"height\":900}]}");
            Check(ArtworkService.FindGrid(new Game {Id="crash3",Source="emulator",Name="Crash Bandicoot 3"},"test",CancellationToken.None).EndsWith("crash3.png"),"Crash Bandicoot 3 matches SteamGridDB's numbered Warped title");
        } finally {Directory.Delete(root,true);}
    }
}
