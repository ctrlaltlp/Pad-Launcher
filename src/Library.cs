using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace PadLauncher {
    public static class TestEnvironment {
        public static bool EmulatorDetection {
            get {
#if EMULATOR_DETECTION_TEST
                return true;
#else
                return false;
#endif
            }
        }
        public static bool FirstStartup {
            get {
#if FIRST_START_TEST
                return true;
#else
                return false;
#endif
            }
        }
    }
    public class Game {
        internal Game ArtworkCopy() {return (Game)MemberwiseClone();}
        internal string PreferredArtworkSource;
        public string Id { get; set; }
        public string Name { get; set; }
        public string LaunchId { get; set; }
        public string Source { get; set; }
        public string EmulatorId {get;set;}
        public string ArtworkUrl { get; set; }
        public string ArtworkProvider { get; set; }
        public string ArtworkSystem {get;set;}
        public string ArtworkTitle {get;set;}
        public string Arguments {get;set;}
        public string WorkingDirectory {get;set;}
        public string SteamInstallDirectory {get;set;}
        public string ImportedActionInfo {get;set;}
        public bool Shortcut { get; set; }
        public bool ShortcutInstalled { get; set; }
#if ARTWORK_TEST
        public bool ArtworkTestUninstalled { get; set; }
#endif
        public string ShortcutTarget { get; set; }
        public bool DirectLaunchShortcut {get;set;}
        public bool ShortcutDirectSupported {get;set;}
        public string ShortcutDirectWarning {get;set;}
        public string SteamLaunchId {get;set;}
        public string Art { get; set; }
        public string Hero { get; set; }
        public List<string> Tags { get; set; }
        public List<string> StoreTags { get; set; }
        public List<string> Categories { get; set; }
        public bool HasMetadata { get; set; }
        public long LastPlayed { get; set; }
        public long ImportedPlayTimeSeconds { get; set; }
        public bool HasPlayHistory { get; set; }
        public Game() { Tags = new List<string>(); StoreTags = new List<string>(); Categories = new List<string>(); }
    }
    public class Collection {
        public string Source {get;set;}
        public string Id { get; set; }
        public string Name { get; set; }
        public bool Dynamic { get; set; }
        public bool UnsupportedDynamic { get; set; }
        public string UnsupportedReason { get; set; }
        public List<string> Games { get; set; }
        public Collection() { Games = new List<string>(); }
        public override string ToString() { return Name + (UnsupportedDynamic ? " · dynamic (unsupported)" : ""); }
    }
    public class Library {
        public string SteamPath { get; set; }
        public string UserId { get; set; }
        public List<Game> Games { get; set; }
        public List<Collection> Collections { get; set; }
        public List<string> Warnings { get; set; }
        public Library() { Games = new List<Game>(); Collections = new List<Collection>(); Warnings = new List<string>(); }
    }
    public class CombinedCollection {
        public string Id {get;set;}
        public string Name {get;set;}
        public List<string> Sources {get;set;}
        public List<string> AddedGames {get;set;}
        public List<string> ExcludedGames {get;set;}
    }
    public class CustomList {
        public string Id {get;set;}
        public string Name {get;set;}
        public List<string> Games {get;set;}
    }
    public static class CustomLists {
        public static string MembershipReason(Settings settings,IEnumerable<Collection> options,string listId,string gameId) {
            var combined=(settings.CombinedCollections ?? new List<CombinedCollection>()).FirstOrDefault(list => list.Id==listId);
            var reasons=new List<string>();
            if(combined!=null) {
                var sources=options.Where(list => (combined.Sources ?? new List<string>()).Contains(list.Id) && (list.Games ?? new List<string>()).Contains(gameId)).Select(list => list.Name).ToList();
                if(sources.Count>0) reasons.Add("From "+String.Join(", ",sources));
                if((combined.AddedGames ?? new List<string>()).Contains(gameId)) reasons.Add("Added individually");
            }
            List<string> additions;
            if(settings.ListGameAdditions!=null && settings.ListGameAdditions.TryGetValue(listId ?? "",out additions) && additions.Contains(gameId) && !reasons.Contains("Added individually")) reasons.Add("Added individually");
            if(reasons.Count==0) reasons.Add(listId=="source:custom" ? "Included in Custom games" : "Added individually");
            return String.Join(" · ",reasons);
        }
        public static void SetMembership(Settings settings,Library library,string gameId,string listId,bool included) {
            if(EmulatorLibrary.IsAutomaticList(settings,listId)) throw new ArgumentException("Manage automatic emulator list games under Emulators.");
            if(!library.Games.Any(game => game.Id==gameId)) throw new ArgumentException("This game is no longer available.");
            List<string> savedAdditions;
            if(!included && settings.ListGameAdditions!=null && settings.ListGameAdditions.TryGetValue(listId,out savedAdditions)) savedAdditions.RemoveAll(id => id==gameId);
            var custom=(settings.CustomLists ?? new List<CustomList>()).FirstOrDefault(list => list.Id==listId);
            if(custom!=null) {
                custom.Games=(custom.Games ?? new List<string>()).Where(id => id!=gameId).ToList();
                if(included) custom.Games.Add(gameId);
                return;
            }
            var combined=(settings.CombinedCollections ?? new List<CombinedCollection>()).FirstOrDefault(list => list.Id==listId);
            if(combined!=null) {
                combined.AddedGames=(combined.AddedGames ?? new List<string>()).Where(id => id!=gameId).ToList();
                combined.ExcludedGames=(combined.ExcludedGames ?? new List<string>()).Where(id => id!=gameId).ToList();
                if(included) combined.AddedGames.Add(gameId); else combined.ExcludedGames.Add(gameId);
                return;
            }
            if(listId=="source:custom") {
                var entry=(settings.CustomGames ?? new List<CustomGame>()).FirstOrDefault(game => game.Id==gameId);
                if(entry!=null) entry.IncludeInCustomGamesList=included;
                if(settings.ListGameAdditions==null) settings.ListGameAdditions=new Dictionary<string,List<string>>();
                List<string> additions;
                if(!settings.ListGameAdditions.TryGetValue(listId,out additions)) additions=new List<string>();
                settings.ListGameAdditions[listId]=additions.Where(id => id!=gameId).ToList();
                if(entry==null && included) settings.ListGameAdditions[listId].Add(gameId);
                return;
            }
            if(listId=="favourites") {
                settings.FavouriteGameIds=(settings.FavouriteGameIds ?? new List<string>()).Where(id => id!=gameId).ToList();
                if(included) settings.FavouriteGameIds.Add(gameId);
                return;
            }
            throw new ArgumentException("This list follows its launcher or source and cannot be edited here.");
        }
        public static bool IsEmulatorOnlyList(Settings settings,Library library,string listId) {
            var options=CombinedCollections.Options(library,settings);
            var known=new HashSet<string>(library.Games.Where(game => game.Source=="emulator").Select(game => game.Id).Concat((settings.Emulators ?? new List<EmulatorConfig>()).SelectMany(config => config.Games ?? new List<EmulatorGame>()).Select(game => game.Id)));
            return IsEmulatorOnlyList(settings,options,known,listId,new HashSet<string>());
        }
        static bool IsEmulatorOnlyList(Settings settings,List<Collection> options,HashSet<string> known,string id,HashSet<string> visiting) {
            if(String.IsNullOrEmpty(id) || !visiting.Add(id)) return false;
            if(id.StartsWith("source:emulator:",StringComparison.Ordinal)) return true;
            var list=options.FirstOrDefault(item => item.Id==id); if(list==null) return false;
            var games=list.Games ?? new List<string>();
            if(games.Count>0) return games.All(game => known.Contains(game) || (game ?? "").StartsWith("emulator:",StringComparison.Ordinal));
            if((settings.EmulatorImports ?? new List<EmulatorImportDefinition>()).Any(import => import.ListId==id && !String.IsNullOrEmpty(import.EmulatorId))) return true;
            var combined=(settings.CombinedCollections ?? new List<CombinedCollection>()).FirstOrDefault(item => item.Id==id);
            return combined!=null && combined.Sources!=null && combined.Sources.Count>0 && combined.Sources.All(source => IsEmulatorOnlyList(settings,options,known,source,new HashSet<string>(visiting)));
        }
        public static string Merge(Settings settings,Library library,string name,IEnumerable<string> listIds,bool keepLists=true) {
            var ids=new HashSet<string>(listIds ?? Enumerable.Empty<string>());
            if(ids.Count<2) throw new ArgumentException("Select at least two lists to merge.");
            var sources=CombinedCollections.Options(library,settings).Where(list => ids.Contains(list.Id)).ToList();
            if(sources.Count!=ids.Count) throw new ArgumentException("One of the selected lists is no longer available.");
            var registered=new HashSet<string>(library.Games.Select(game => game.Id));
            var deletable=new HashSet<string>((settings.CustomLists ?? new List<CustomList>()).Select(list => list.Id).Concat((settings.CombinedCollections ?? new List<CombinedCollection>()).Select(list => list.Id)));
            string result=Save(settings,library,null,name,sources.SelectMany(list => list.Games ?? new List<string>()).Where(registered.Contains).Distinct());
            if(!keepLists) foreach(string id in ids.Where(deletable.Contains)) Delete(settings,id);
            return result;
        }
        public static string Merge(Settings settings,Library library,string name,IEnumerable<string> listIds,IEnumerable<string> deleteListIds) {
            var sources=new HashSet<string>(listIds ?? Enumerable.Empty<string>());
            var deleting=new HashSet<string>(deleteListIds ?? Enumerable.Empty<string>());
            var deletable=new HashSet<string>((settings.CustomLists ?? new List<CustomList>()).Select(list => list.Id).Concat((settings.CombinedCollections ?? new List<CombinedCollection>()).Select(list => list.Id)));
            if(deleting.Any(id => !sources.Contains(id) || !deletable.Contains(id))) throw new ArgumentException("Only selected user-created source lists can be deleted.");
            string result=Merge(settings,library,name,sources,true);
            foreach(string id in deleting) Delete(settings,id);
            return result;
        }
        public static string Save(Settings settings,Library library,string id,string name,IEnumerable<string> games) {
            name=(name ?? "").Trim();
            if(name.Length==0 || name.Length>80) throw new ArgumentException("Enter a list name of 1–80 characters.");
            if(CombinedCollections.Options(library,settings).Any(c => c.Id!=id && String.Equals(c.Name,name,StringComparison.CurrentCultureIgnoreCase))) throw new ArgumentException("A list with that name already exists.");
            var chosen=(games ?? Enumerable.Empty<string>()).Where(g => !String.IsNullOrWhiteSpace(g)).Distinct().ToList();
            if(id=="source:custom") {
                var current=CombinedCollections.Options(library,settings).First(list => list.Id==id);
                var allowedCustomGames=new HashSet<string>(library.Games.Select(game => game.Id).Concat(current.Games ?? new List<string>()));
                if(chosen.Any(game => !allowedCustomGames.Contains(game))) throw new ArgumentException("One of the selected games is no longer available.");
                var selected=new HashSet<string>(chosen);
                foreach(var game in settings.CustomGames ?? new List<CustomGame>()) game.IncludeInCustomGamesList=selected.Contains(game.Id);
                var customIds=new HashSet<string>((settings.CustomGames ?? new List<CustomGame>()).Select(game => game.Id));
                if(settings.ListGameAdditions==null) settings.ListGameAdditions=new Dictionary<string,List<string>>();
                settings.ListGameAdditions[id]=chosen.Where(game => !customIds.Contains(game)).ToList();
                return id;
            }
            if(chosen.Count==0 && id==null) throw new ArgumentException("Select at least one game.");
            var combined=(settings.CombinedCollections ?? new List<CombinedCollection>()).FirstOrDefault(list => list.Id==id);
            if(combined!=null) {
                var options=CombinedCollections.Options(library,settings);
                var current=options.First(list => list.Id==id);
                var allowedIds=new HashSet<string>(library.Games.Select(game => game.Id).Concat(current.Games));
                if(chosen.Any(game => !allowedIds.Contains(game))) throw new ArgumentException("One of the selected games is no longer available.");
                var sources=new HashSet<string>(combined.Sources ?? new List<string>());
                var inherited=options.Where(list => sources.Contains(list.Id)).SelectMany(list => list.Games ?? new List<string>()).Distinct().ToList();
                combined.AddedGames=chosen.Except(inherited).ToList();
                combined.ExcludedGames=inherited.Except(chosen).Concat((combined.ExcludedGames ?? new List<string>()).Except(chosen)).Distinct().ToList();
                List<string> savedAdditions;
                if(settings.ListGameAdditions!=null && settings.ListGameAdditions.TryGetValue(id,out savedAdditions))
                    settings.ListGameAdditions[id]=(savedAdditions ?? new List<string>()).Intersect(chosen).ToList();
                combined.Name=name;
                return combined.Id;
            }
            if(settings.CustomLists==null) settings.CustomLists=new List<CustomList>();
            var existing=settings.CustomLists.FirstOrDefault(c => c.Id==id);
            if(id!=null && existing==null) throw new ArgumentException("This custom list no longer exists.");
            var allowed=new HashSet<string>(library.Games.Select(g => g.Id).Concat(existing==null ? Enumerable.Empty<string>() : existing.Games ?? new List<string>()));
            if(chosen.Any(g => !allowed.Contains(g))) throw new ArgumentException("One of the selected games is no longer available.");
            bool created=existing==null;
            if(created) {existing=new CustomList {Id="list:"+Guid.NewGuid().ToString("N")}; settings.CustomLists.Add(existing);}
            existing.Name=name; existing.Games=chosen;
            if(created && settings.EnabledCollectionIds!=null && !settings.EnabledCollectionIds.Contains(existing.Id)) settings.EnabledCollectionIds.Add(existing.Id);
            return existing.Id;
        }
        public static void SetGameList(Settings settings,Library library,string gameId,string listId) {
            if(!String.IsNullOrEmpty(listId) && listId!="source:custom" &&
                !(settings.CustomLists ?? new List<CustomList>()).Any(list => list.Id==listId) &&
                !(settings.CombinedCollections ?? new List<CombinedCollection>()).Any(list => list.Id==listId))
                throw new ArgumentException("The selected list no longer exists.");
            var customGame=(settings.CustomGames ?? new List<CustomGame>()).FirstOrDefault(game => game.Id==gameId);
            if(customGame!=null) {
                customGame.IncludeInCustomGamesList=listId=="source:custom";
                List<string> additions;
                if(settings.ListGameAdditions!=null && settings.ListGameAdditions.TryGetValue("source:custom",out additions)) additions.RemoveAll(id => id==gameId);
            }
            foreach(var list in settings.CustomLists ?? new List<CustomList>()) {
                if(list.Games==null) list.Games=new List<string>();
                list.Games.RemoveAll(id => id==gameId);
                if(list.Id==listId) list.Games.Add(gameId);
            }
            foreach(var list in settings.CombinedCollections ?? new List<CombinedCollection>()) {
                if(list.AddedGames==null) list.AddedGames=new List<string>();
                if(list.ExcludedGames==null) list.ExcludedGames=new List<string>();
                list.AddedGames.RemoveAll(id => id==gameId);
                if(list.Id==listId) {list.AddedGames.Add(gameId); list.ExcludedGames.RemoveAll(id => id==gameId);}
            }
        }
        public static List<string> DeleteAndUnregisterGames(Settings settings,Library library,string id) {
            if(!(settings.CustomLists ?? new List<CustomList>()).Any(list => list.Id==id) && !(settings.CombinedCollections ?? new List<CombinedCollection>()).Any(list => list.Id==id)) throw new ArgumentException("Choose a custom or combined list to delete.");
            var listToDelete=CombinedCollections.Options(library,settings).First(list => list.Id==id);
            var ids=new HashSet<string>(listToDelete.Games ?? new List<string>());
            if(settings.CustomGames!=null) settings.CustomGames.RemoveAll(game => ids.Contains(game.Id));
            foreach(var config in settings.Emulators ?? new List<EmulatorConfig>()) {
                if(config.Games!=null) config.Games.RemoveAll(game => ids.Contains(game.Id));
            }
            foreach(var list in settings.CustomLists ?? new List<CustomList>()) if(list.Games!=null) list.Games.RemoveAll(ids.Contains);
            foreach(var list in settings.RetroArchPlaylistLists ?? new List<CustomList>()) if(list.Games!=null) list.Games.RemoveAll(ids.Contains);
            foreach(var list in settings.CombinedCollections ?? new List<CombinedCollection>()) {
                if(list.AddedGames!=null) list.AddedGames.RemoveAll(ids.Contains);
                if(list.ExcludedGames!=null) list.ExcludedGames.RemoveAll(ids.Contains);
            }
            foreach(var import in settings.EmulatorImports ?? new List<EmulatorImportDefinition>()) if(import.ImportedGames!=null) import.ImportedGames.RemoveAll(ids.Contains);
            foreach(var additions in (settings.ListGameAdditions ?? new Dictionary<string,List<string>>()).Values) if(additions!=null) additions.RemoveAll(ids.Contains);
            if(settings.FavouriteGameIds!=null) settings.FavouriteGameIds.RemoveAll(ids.Contains);
            if(settings.HiddenGameIds!=null) settings.HiddenGameIds.RemoveAll(ids.Contains);
            foreach(string gameId in ids) {
                if(settings.ArtworkOverrides!=null) settings.ArtworkOverrides.Remove(gameId);
                if(settings.LaunchHistory!=null) settings.LaunchHistory.Remove(gameId);
                if(settings.LaunchCounts!=null) settings.LaunchCounts.Remove(gameId);
            }
            if(settings.SelectedGamesByList!=null) foreach(string key in settings.SelectedGamesByList.Where(pair => ids.Contains(pair.Value)).Select(pair => pair.Key).ToArray()) settings.SelectedGamesByList.Remove(key);
            if(ids.Contains(settings.SelectedId)) settings.SelectedId=null;
            // Keep automatically discovered launcher entries removed on subsequent refreshes.
            settings.ReplacedGameIds=(settings.ReplacedGameIds ?? new List<string>()).Concat(ids).Distinct().ToList();
            Delete(settings,id);
            return ids.ToList();
        }
        public static void Delete(Settings settings,string id) {
            if(EmulatorLibrary.IsAutomaticList(settings,id)) throw new ArgumentException("Automatic emulator lists can be hidden, not deleted.");
            if(settings.ListLayouts!=null) settings.ListLayouts.Remove(id);
            if(settings.ListGameAdditions!=null) settings.ListGameAdditions.Remove(id);
            if(settings.ListArtworkSources!=null) settings.ListArtworkSources.Remove(id);
            if(settings.CustomLists!=null) settings.CustomLists.RemoveAll(c => c.Id==id);
            if(settings.CombinedCollections!=null) {
                settings.CombinedCollections.RemoveAll(list => list.Id==id);
                foreach(var list in settings.CombinedCollections) if(list.Sources!=null) list.Sources.Remove(id);
            }
            if(settings.EmulatorImports!=null) settings.EmulatorImports.RemoveAll(d => d.ListId==id);
            if(settings.EnabledCollectionIds!=null) {settings.EnabledCollectionIds.Remove(id); if(settings.EnabledCollectionIds.Count==0) settings.EnabledCollectionIds.Add("all");}
            if(settings.CollectionId==id) settings.CollectionId="all";
            if(settings.DefaultCollectionId==id) settings.DefaultCollectionId="remember";
        }
    }
    public static class CombinedCollections {
        public static bool TrackAddedGames(Library library,Settings settings,long now) {
            bool baseline=settings.GameAddedAt==null,changed=baseline;
            if(baseline) settings.GameAddedAt=new Dictionary<string,long>();
            foreach(var game in library.Games) if(!String.IsNullOrEmpty(game.Id) && !settings.GameAddedAt.ContainsKey(game.Id)) {
                settings.GameAddedAt[game.Id]=baseline ? 0 : now; changed=true;
            }
            return changed;
        }
        public static long AddedAt(Settings settings,Game game) {
            long added=0; if(settings.GameAddedAt!=null) settings.GameAddedAt.TryGetValue(game.Id,out added); return added;
        }
        public static string Label(Collection list,Library library) {
            return Label(list,library,null);
        }
        public static string Label(Collection list,Library library,IEnumerable<string> hiddenIds,bool countOnly=false) {
            if(list.Id=="unavailable-collections") return list.Name;
            var hidden=new HashSet<string>(hiddenIds ?? Enumerable.Empty<string>());
            var available=new HashSet<string>(library.Games.Where(g => !hidden.Contains(g.Id)).Select(g => g.Id));
            int count=list.UnsupportedDynamic ? 0 : list.Id=="all" ? available.Count : (list.Games ?? new List<string>()).Distinct().Count(available.Contains);
            return list.Name+" ("+count+(countOnly ? ")" : count==1 ? " game)" : " games)");
        }
        public static long RecentPlayed(Settings settings,Game game) {
            long launched=0;
            if(settings.LaunchHistory!=null) settings.LaunchHistory.TryGetValue(game.Id,out launched);
            return launched;
        }
        public static long LaunchCount(Settings settings,Game game) {
            long count;
            return settings.LaunchCounts!=null && settings.LaunchCounts.TryGetValue(game.Id,out count) ? count : 0;
        }
        const double PlayedLatelyWindowDays=7.0;
        const double PlayedLatelyHalfLifeDays=7.0;
        const double PlayedLatelyMeaningfulSeconds=5*60.0;
        // Past the freshness window, damp the score instead of forcing every
        // idle game below every fresh one. A big play-time history can still
        // beat a tiny fresh session, but not a substantial fresh game.
        const double PlayedLatelyStaleFactor=0.15;
        // Ramp the stale penalty in over a few days so a game does not fall
        // several places the instant it crosses the seven-day boundary.
        const double PlayedLatelyStaleRampDays=3.0;
        const double LaunchActivityPerLaunchSeconds=10*60.0;
        const double LaunchActivityMaxSeconds=2*60*60.0;
        const double LaunchActivityHalfLifeDays=7.0;
        static long LastPlayedLatelyFreshAt(Settings settings,Game game,long now) {
            // A running session becomes fresh as soon as it passes the meaningful
            // threshold, without waiting for the completed session to be written.
            if(PlayTimeTracker.LiveSeconds(game)>=PlayedLatelyMeaningfulSeconds) return now;
            if(settings.PlayedLatelyFreshAt!=null) {
                long freshAt=0;
                return settings.PlayedLatelyFreshAt.TryGetValue(game.Id,out freshAt) && freshAt>0 ? freshAt : 0;
            }
            // Older saves have no meaningful-session timestamp. Treat them as fresh
            // only when they have at least one real session's worth of play time.
            long total=0;
            if(settings.PlayTimeSeconds!=null) settings.PlayTimeSeconds.TryGetValue(game.Id,out total);
            long last=RecentPlayed(settings,game);
            return total>=PlayedLatelyMeaningfulSeconds && last>0 ? last : 0;
        }
        public static bool PlayedLatelyFresh(Settings settings,Game game,long now) {
            long freshAt=LastPlayedLatelyFreshAt(settings,game,now);
            return freshAt>0 && now-freshAt<=PlayedLatelyWindowDays*86400.0;
        }
        static double PlayedLatelyFreshnessFactor(Settings settings,Game game,long now) {
            long freshAt=LastPlayedLatelyFreshAt(settings,game,now);
            if(freshAt<=0) return PlayedLatelyStaleFactor;
            double days=Math.Max(0,(now-freshAt)/86400.0);
            if(days<=PlayedLatelyWindowDays) return 1;
            double t=Math.Min(1,(days-PlayedLatelyWindowDays)/PlayedLatelyStaleRampDays);
            double smooth=t*t*(3-2*t);
            return 1-(1-PlayedLatelyStaleFactor)*smooth;
        }
        static double DecaySeconds(double seconds,long updated,long now) {
            if(seconds<=0 || updated<=0 || now<=updated) return Math.Max(0,seconds);
            return seconds*Math.Pow(0.5,(now-updated)/86400.0/PlayedLatelyHalfLifeDays);
        }
        public static double CurrentPlayedLately(Settings settings,Game game,long now) {
            long count=LaunchCount(settings,game);
            if(count<=0) return -1;
            long last=RecentPlayed(settings,game);
            if(last<=0) return 0;
            double seconds=0;
            long updated=0;
            bool stored=settings.PlayedLatelySeconds!=null && settings.PlayedLatelySeconds.TryGetValue(game.Id,out seconds);
            if(settings.PlayedLatelyUpdatedAt!=null) settings.PlayedLatelyUpdatedAt.TryGetValue(game.Id,out updated);
            if(!stored || updated<=0) {
                long local=0;
                if(settings.PlayTimeSeconds!=null) settings.PlayTimeSeconds.TryGetValue(game.Id,out local);
                seconds=local;
                updated=last;
            }
            double playScore=DecaySeconds(seconds,updated,now);
            playScore+=Math.Max(0,PlayTimeTracker.LiveSeconds(game));
            double score=playScore;
            if(count>=2) {
                // Launch activity is independent of play time so testing or crashy
                // games can still rise while they are being launched often.
                double days=Math.Max(0,(now-last)/86400.0);
                double launchScore=Math.Min(LaunchActivityMaxSeconds,LaunchActivityPerLaunchSeconds*(count-1));
                launchScore*=Math.Pow(0.5,days/LaunchActivityHalfLifeDays);
                score=Math.Max(playScore,launchScore);
            }
            score*=PlayedLatelyFreshnessFactor(settings,game,now);
            return score;
        }
        public static double PlayedLatelyScore(Settings settings,Game game,long now) {
            return CurrentPlayedLately(settings,game,now);
        }
        public static void AddPlayedLately(Settings settings,string gameId,long seconds,long now) {
            if(settings==null || String.IsNullOrWhiteSpace(gameId) || seconds<=0) return;
            if(settings.PlayedLatelySeconds==null) settings.PlayedLatelySeconds=new Dictionary<string,double>();
            if(settings.PlayedLatelyUpdatedAt==null) settings.PlayedLatelyUpdatedAt=new Dictionary<string,long>();
            if(settings.PlayedLatelyFreshAt==null) {
                settings.PlayedLatelyFreshAt=new Dictionary<string,long>();
                // Preserve legacy freshness for games with a real play-time history
                // when the meaningful-session timestamps are introduced.
                if(settings.PlayTimeSeconds!=null && settings.LaunchHistory!=null) {
                    foreach(var pair in settings.PlayTimeSeconds) {
                        long last=0;
                        if(pair.Value>=PlayedLatelyMeaningfulSeconds
                            && settings.LaunchHistory.TryGetValue(pair.Key,out last)
                            && last>0)
                            settings.PlayedLatelyFreshAt[pair.Key]=last;
                    }
                }
            }
            double current=0;
            long updated=0;
            bool stored=settings.PlayedLatelySeconds.TryGetValue(gameId,out current);
            settings.PlayedLatelyUpdatedAt.TryGetValue(gameId,out updated);
            if(!stored || updated<=0) {
                long local=0;
                if(settings.PlayTimeSeconds!=null) settings.PlayTimeSeconds.TryGetValue(gameId,out local);
                current=local;
                updated=RecentPlayed(settings,new Game {Id=gameId});
                if(updated<=0) updated=now;
            }
            settings.PlayedLatelySeconds[gameId]=DecaySeconds(current,updated,now)+seconds;
            settings.PlayedLatelyUpdatedAt[gameId]=now;
            // A minute or two of testing should not reset the freshness clock.
            if(seconds>=PlayedLatelyMeaningfulSeconds) settings.PlayedLatelyFreshAt[gameId]=now;
        }
        public static List<Game> OrderPlayedLately(IEnumerable<Game> games,Settings settings,long now) {
            return games.Where(game => LaunchCount(settings,game)>0)
                .OrderByDescending(game => PlayedLatelyScore(settings,game,now))
                .ThenByDescending(game => RecentPlayed(settings,game))
                .ThenByDescending(game => LaunchCount(settings,game))
                .ThenBy(game => game.Name,StringComparer.CurrentCultureIgnoreCase).ToList();
        }
        public static List<Collection> Options(Library library,Settings settings) {
            var options=new List<Collection> {new Collection {Id="all",Name="All games",Games=library.Games.Select(g => g.Id).ToList()}};
            options.AddRange((library.Collections ?? new List<Collection>()).Select(c => new Collection {
                Id=c.Id,Name=SteamListName(c),Source=c.Source,Games=c.Games,Dynamic=c.Dynamic,UnsupportedDynamic=c.UnsupportedDynamic,UnsupportedReason=c.UnsupportedReason
            }));
            string[][] sources={new[]{"steam","Steam"},new[]{"epic","Epic Games Store"},new[]{"gog","GOG Galaxy"},new[]{"ea","EA App"},new[]{"ubisoft","Ubisoft Connect"},new[]{"rockstar","Rockstar Games Launcher"},new[]{"xbox","Xbox app"},new[]{"custom","Custom games"}};
            foreach(var source in sources) {
                string id="source:"+source[0]; if(options.Any(c => c.Id==id)) continue;
                string provider=source[0];
                options.Add(new Collection {Id=id,Name=source[1],Source=provider,Games=library.Games.Where(g => provider=="steam" ? String.IsNullOrEmpty(g.Source) || g.Source=="steam" : g.Source==provider).Select(g => g.Id).ToList()});
            }
            var registeredRetro=new HashSet<string>((EmulatorLibrary.Config(settings,"retroarch")==null ? new List<EmulatorGame>() : EmulatorLibrary.Config(settings,"retroarch").Games ?? new List<EmulatorGame>()).Select(game => game.Id));
            foreach(var playlist in settings.RetroArchPlaylistLists ?? new List<CustomList>()) {
                options.RemoveAll(list => list.Id==playlist.Id);
                options.Add(new Collection {Id=playlist.Id,Name=playlist.Name,Source="emulator",Games=(playlist.Games ?? new List<string>()).Where(registeredRetro.Contains).Distinct().ToList()});
            }
            var customSource=options.FirstOrDefault(list => list.Id=="source:custom");
            if(customSource!=null) customSource.Games=CustomGameLibrary.CustomListGameIds(library,settings);
            options.Add(new Collection {Id="recent",Name="Recently played",Games=library.Games.Where(g => RecentPlayed(settings,g)>0).OrderByDescending(g => RecentPlayed(settings,g)).Select(g => g.Id).ToList()});
            bool mostPlayedNameUsed=(settings.CustomLists ?? new List<CustomList>()).Any(list => String.Equals(list.Name,"Most played",StringComparison.OrdinalIgnoreCase)) ||
                (settings.CombinedCollections ?? new List<CombinedCollection>()).Any(list => String.Equals(list.Name,"Most played",StringComparison.OrdinalIgnoreCase));
            options.Add(new Collection {
                Id="most-played",Name=mostPlayedNameUsed ? "Most played (automatic)" : "Most played",
                Games=library.Games.Where(game => LaunchCount(settings,game)>0).OrderByDescending(game => LaunchCount(settings,game))
                    .ThenBy(game => game.Name,StringComparer.CurrentCultureIgnoreCase).Select(game => game.Id).ToList()
            });
            bool playedLatelyNameUsed=(settings.CustomLists ?? new List<CustomList>()).Any(list => String.Equals(list.Name,"Most played lately",StringComparison.OrdinalIgnoreCase)) ||
                (settings.CombinedCollections ?? new List<CombinedCollection>()).Any(list => String.Equals(list.Name,"Most played lately",StringComparison.OrdinalIgnoreCase));
            options.Add(new Collection {
                Id="most-played-lately",Name=playedLatelyNameUsed ? "Most played lately (automatic)" : "Most played lately",
                Games=OrderPlayedLately(library.Games,settings,DateTimeOffset.UtcNow.ToUnixTimeSeconds()).Select(game => game.Id).ToList()
            });
            bool addedNameUsed=(settings.CustomLists ?? new List<CustomList>()).Any(list => String.Equals(list.Name,"Recently added",StringComparison.OrdinalIgnoreCase)) || (settings.CombinedCollections ?? new List<CombinedCollection>()).Any(list => String.Equals(list.Name,"Recently added",StringComparison.OrdinalIgnoreCase));
            options.Add(new Collection {Id="recently-added",Name=addedNameUsed ? "Recently added (automatic)" : "Recently added",Games=library.Games.Where(g => AddedAt(settings,g)>0).OrderByDescending(g => AddedAt(settings,g)).ThenBy(g => g.Name,StringComparer.CurrentCultureIgnoreCase).Select(g => g.Id).ToList()});
            bool favouriteNameUsed=(settings.CustomLists ?? new List<CustomList>()).Any(list => String.Equals(list.Name,"Favourites",StringComparison.OrdinalIgnoreCase)) ||
                (settings.CombinedCollections ?? new List<CombinedCollection>()).Any(list => String.Equals(list.Name,"Favourites",StringComparison.OrdinalIgnoreCase));
            options.Add(new Collection {Id="favourites",Name=favouriteNameUsed ? "Favourites (R3)" : "Favourites",Games=(settings.FavouriteGameIds ?? new List<string>()).Distinct().ToList()});
            foreach(var list in settings.CustomLists ?? new List<CustomList>()) {
                if(list==null || String.IsNullOrEmpty(list.Id) || options.Any(c => c.Id==list.Id)) continue;
                options.Add(new Collection {Id=list.Id,Name=list.Name,Games=(list.Games ?? new List<string>()).Distinct().ToList()});
            }
            foreach(var list in options) {
                List<string> additions;
                if(settings.ListGameAdditions!=null && settings.ListGameAdditions.TryGetValue(list.Id,out additions)) list.Games=(list.Games ?? new List<string>()).Concat(additions ?? new List<string>()).Distinct().ToList();
            }
            var originals=options.ToDictionary(c => c.Id);
            foreach(var combined in settings.CombinedCollections ?? new List<CombinedCollection>()) {
                if(combined==null || String.IsNullOrEmpty(combined.Id) || options.Any(c => c.Id==combined.Id)) continue;
                var games=(combined.Sources ?? new List<string>()).Where(originals.ContainsKey).SelectMany(id => originals[id].Games).Concat(combined.AddedGames ?? new List<string>()).ToList();
                List<string> additions;
                if(settings.ListGameAdditions!=null && settings.ListGameAdditions.TryGetValue(combined.Id,out additions)) games.AddRange(additions ?? new List<string>());
                games=games.Except(combined.ExcludedGames ?? new List<string>()).ToList();
                options.Add(new Collection {Id=combined.Id,Name=combined.Name,Games=games});
            }
            return options;
        }
        public static string SteamListName(Collection collection) {
            bool steam=collection.Source=="steam" || (collection.Id ?? "").StartsWith("user-collections.",StringComparison.Ordinal) || (collection.Id ?? "").StartsWith("tag:",StringComparison.Ordinal);
            string name=collection.Name ?? "";
            if(!steam || name.Equals("Steam",StringComparison.OrdinalIgnoreCase)) return name;
            if(name.EndsWith(" (Steam)",StringComparison.OrdinalIgnoreCase)) name=name.Substring(0,name.Length-8);
            return name.EndsWith(" (Steam collection)",StringComparison.OrdinalIgnoreCase) ? name : name+" (Steam collection)";
        }
        public static string Save(Settings settings,Library library,string id,string name,IEnumerable<string> sources) {
            name=(name ?? "").Trim();
            if(name.Length==0 || name.Length>80) throw new ArgumentException("Enter a list name of 1–80 characters.");
            var options=Options(library,settings);
            if(options.Any(c => c.Id!=id && String.Equals(c.Name,name,StringComparison.CurrentCultureIgnoreCase))) throw new ArgumentException("A list with that name already exists.");
            var chosen=(sources ?? Enumerable.Empty<string>()).Distinct().ToList();
            var originals=options.Where(c => !(settings.CombinedCollections ?? new List<CombinedCollection>()).Any(x => x.Id==c.Id)).ToList();
            if(chosen.Count<2 || chosen.Any(source => !originals.Any(c => c.Id==source))) throw new ArgumentException("Select at least two source lists.");
            if(settings.CombinedCollections==null) settings.CombinedCollections=new List<CombinedCollection>();
            var existing=settings.CombinedCollections.FirstOrDefault(c => c.Id==id);
            if(id!=null && existing==null) throw new ArgumentException("This combined list no longer exists.");
            bool created=existing==null;
            if(created) {existing=new CombinedCollection {Id="combined:"+Guid.NewGuid().ToString("N")}; settings.CombinedCollections.Add(existing);}
            existing.Name=name; existing.Sources=chosen;
            if(created && settings.EnabledCollectionIds!=null && !settings.EnabledCollectionIds.Contains(existing.Id)) settings.EnabledCollectionIds.Add(existing.Id);
            return existing.Id;
        }
    }
    public class ListLayout {
        public bool? ShowPanelOutlines {get;set;}
        public double? RetroPanelScale {get;set;}
        public bool? PanelSizesLocked {get;set;}
        public string Layout {get;set;}
        public double PanelScale {get;set;}
        public int Columns {get;set;}
        public int Rows {get;set;}
        string angledSizing;
        public string AngledSizing {get {return angledSizing;} set {angledSizing=value=="mixed" ? "fit" : value;}}
    }
    public class ArcSlot {
        public string Kind {get;set;}
        public string Target {get;set;}
    }
    public class Settings {
        // Keep these JSON property names so existing Arc preferences and slot assignments still load.
        public bool OpenArcFromTrayWithTrigger {get;set;}
        public string QuickSelectSide {get;set;}
        public bool QuickSelectActivateOnRelease {get;set;}
        public bool ArcActivateOnButtonRelease {get;set;}
        public bool DesktopArcActivateOnNavigationRelease {get;set;}
        public bool OverlayArcActivateOnButtonRelease {get;set;}
        public string QuickSelectMode {get;set;}
        public List<ArcSlot> RadialSlots {get;set;}
        public string DesktopArcMode {get;set;}
        public string DesktopArcSide {get;set;}
        public bool ShareArcMenuSettings {get;set;}
        public bool OverlayArcBlurEnabled {get;set;}
        public bool DesktopArcBlurEnabled {get;set;}
        public List<ArcSlot> DesktopArcSlots {get;set;}
        public List<string> OverlayArcExcludedListIds {get;set;}
        public List<string> DesktopArcExcludedListIds {get;set;}
        public List<string> OverlayArcListOrder {get;set;}
        public List<string> DesktopArcListOrder {get;set;}
        public bool SteamEnabled {get;set;}
        public bool IncludeSteamShortcuts {get;set;}
        public string SteamShortcutLaunchMode {get;set;}
        public bool SetupWizardShown {get;set;}
        public bool SetupWizardCompleted {get;set;}
        public bool SetupWizardDeclined {get;set;}
        public int SetupWizardPage {get;set;}
        public List<string> HiddenGameIds {get;set;}
        public bool AutoUpdate {get;set;}
        public bool RememberControlLayoutChanges {get;set;}
        public Dictionary<string,string> PreviousCarouselLayouts {get;set;}
        public Dictionary<string,ListLayout> ListLayouts {get;set;}
        public int ArtworkPreferenceVersion {get;set;}
        public Dictionary<string,string> EmulatorArtworkSources {get;set;}
        public Dictionary<string,string> ListTags {get;set;}
        public Dictionary<string,string> ListArtworkSources {get;set;}
        public bool? RetroArchPreferLibretro {get;set;}
        public ListLayout RetroArchListLayout {get;set;}
        public string RetroArchListArtworkSource {get;set;}
        public Dictionary<string,string> SelectedGamesByList {get;set;}
        public Dictionary<string,long> GameAddedAt {get;set;}
        public Dictionary<string,string> ControlButtons {get;set;}
        public Dictionary<string,List<string>> ControlButtonAlternates {get;set;}
        public int ControlBindingVersion {get;set;}
        public Dictionary<string,string> ControlKeys {get;set;}
        public List<string> FavouriteGameIds {get;set;}
        public List<string> ReplacedGameIds {get;set;}
        public double RightStickSpeed {get;set;}
        public double LeftStickSpeed {get;set;}
        public bool StickSpeedsLocked {get;set;}
        public Dictionary<string,long> LaunchHistory {get;set;}
        public Dictionary<string,long> LaunchCounts {get;set;}
        public Dictionary<string,string> ArtworkOverrides {get;set;}
        public Dictionary<string,List<string>> ListGameAdditions {get;set;}
        public List<CustomGame> CustomGames {get;set;}
        public List<CombinedCollection> CombinedCollections {get;set;}
        public List<CustomList> CustomLists {get;set;}
        public List<CustomList> RetroArchPlaylistLists {get;set;}
        public List<EmulatorConfig> Emulators {get;set;}
        public List<EmulatorImportDefinition> EmulatorImports {get;set;}
        public string ButtonPrompts { get; set; }
        public bool ShowGameTitle { get; set; }
        public bool ShowPanelOutlines {get;set;}
        public bool ShowCollectionName { get; set; }
        public bool ShowListGameCount {get;set;}
        public bool OpenOverlayWithHome { get; set; }
        public string OpenMonitor { get; set; }
        public string SteamPath { get; set; }
        public string UserId { get; set; }
        public string CollectionId { get; set; }
        public string SelectedId { get; set; }
        public string DefaultCollectionId { get; set; }
        public List<string> EnabledCollectionIds { get; set; }
        public double CarouselScale { get; set; }
        public double RetroPanelScale {get;set;}
        public bool PanelSizesLocked {get;set;}
        public double ArtworkGap {get;set;}
        public string CarouselLayout { get; set; }
        public string PreferredCarouselLayout { get; set; }
        string angledPanelSizing;
        public string AngledPanelSizing { get {return angledPanelSizing;} set {angledPanelSizing=value=="mixed" ? "fit" : value;}}
        public int GridColumns { get; set; }
        public int GridRows { get; set; }
        public bool EpicEnabled { get; set; }
        public string EpicLauncherPath {get;set;}
        public bool GogEnabled {get;set;}
        public string GogLauncherPath {get;set;}
        public string BattleNetLauncherPath {get;set;}
        public bool EaEnabled {get;set;}
        public bool RockstarEnabled {get;set;}
        public bool SkipEmptyLists {get;set;}
        public string DefaultCustomGameListId {get;set;}
        public List<string> OverlayListOrder {get;set;}
        public Dictionary<string,long> PlayTimeSeconds {get;set;}
        public Dictionary<string,double> PlayedLatelySeconds {get;set;}
        public Dictionary<string,long> PlayedLatelyUpdatedAt {get;set;}
        public Dictionary<string,long> PlayedLatelyFreshAt {get;set;}
        public string LastAppliedPlayTimeBatch {get;set;}
        public Dictionary<string,string> SteamPlayTimeAtLaunch {get;set;}
        public bool IncludeImportedPlayTime {get;set;}
        public string JumpListButton {get;set;}
        public string JumpListId {get;set;}
        public bool JumpListStartAtBeginning {get;set;}
        public bool RemoveMissingEmulatorGames {get;set;}
        public bool BattleNetEnabled {get;set;}
        public bool XboxEnabled {get;set;}
        public string RockstarLauncherPath {get;set;}
        public bool UbisoftEnabled {get;set;}
        public string UbisoftLauncherPath {get;set;}
        public string EaLauncherPath {get;set;}
        public bool SteamGridDbEnabled { get; set; }
        public bool LibretroArtworkEnabled {get;set;}
        public Settings() { OpenArcFromTrayWithTrigger=true; ShareArcMenuSettings=true; OverlayArcBlurEnabled=true; DesktopArcBlurEnabled=true; QuickSelectMode="lists"; QuickSelectSide="right"; RetroPanelScale=1; PanelSizesLocked=true; ArtworkGap=16; ShowPanelOutlines=false; SteamEnabled=true; IncludeSteamShortcuts=true; SteamShortcutLaunchMode="direct"; ShowListGameCount=false; RemoveMissingEmulatorGames=false; SkipEmptyLists=true; LeftStickSpeed=5; RightStickSpeed=5; StickSpeedsLocked=true; ButtonPrompts = "PlayStation"; ShowGameTitle = true; ShowCollectionName = true; OpenMonitor = "cursor"; DefaultCollectionId="remember"; CarouselScale=1; CarouselLayout="angled"; AngledPanelSizing="fixed"; GridColumns=5; GridRows=3; EpicEnabled=true; GogEnabled=true; EaEnabled=true; UbisoftEnabled=true; RockstarEnabled=true; SteamGridDbEnabled=true; }
    }
    public static class Prompts {
        public static string Style(Settings settings) {
            if(String.Equals(settings.ButtonPrompts,"Xbox",StringComparison.OrdinalIgnoreCase)) return "Xbox";
            if(String.Equals(settings.ButtonPrompts,"Nintendo",StringComparison.OrdinalIgnoreCase)) return "Nintendo";
            return "PlayStation";
        }
        public static string[] Buttons(Settings settings) {
            switch(Style(settings)) {
                case "Xbox": return new[]{"A","B","LB / RB","Y","Start","X"};
                case "Nintendo": return new[]{"B","A","L / R","X","+","Y"};
                default: return new[]{"✕","○","L1 / R1","△","Options","◻"};
            }
        }
        public static string Help(Settings settings) {
            var names=Buttons(settings);
            return ControlBindings.Label(settings,"overlay.play")+"  Play     Tap "+ControlBindings.Label(settings,"overlay.dismiss")+"  Dismiss     Hold "+ControlBindings.Label(settings,"overlay.exit")+"  Exit app     "+ControlBindings.Label(settings,"overlay.previous")+" / "+ControlBindings.Label(settings,"overlay.next")+"  Lists     "+ControlBindings.Label(settings,"overlay.layout")+"  Toggle Grid     "+ControlBindings.Label(settings,"overlay.search")+"  Search     "+ControlBindings.Label(settings,"overlay.refresh")+"  Refresh     "+ControlBindings.Label(settings,"overlay.monitor")+"  Next monitor     Left Stick  Cycle games & lists     Right stick  Cycle games "+settings.RightStickSpeed.ToString("0.#")+"× speed     "+ControlBindings.Label(settings,"overlay.favourite")+"  Toggle favourite"+(ControlBindings.HasJump(settings) ? "     "+ControlBindings.Label(settings,"overlay.jump")+"  Jump to chosen list" : "");
        }
        public static string RightTrigger(Settings settings) {return Style(settings)=="Xbox" ? "RT" : Style(settings)=="Nintendo" ? "ZR" : "R2";}
        public static string SelectButton(Settings settings) {return Style(settings)=="Xbox" ? "Back / View" : Style(settings)=="Nintendo" ? "−" : "Select / Create";}
    }
    public enum ButtonGesture { None, Tap, Hold }
    public class HoldButton {
        bool pressed, fired;
        long started;
        public void Reset() { pressed=false; fired=false; }
        public ButtonGesture Update(bool down,long milliseconds) {
            if (down) {
                if (!pressed) { pressed=true; fired=false; started=milliseconds; }
                if (!fired && milliseconds-started>=1000) { fired=true; return ButtonGesture.Hold; }
            } else if (pressed) {
                bool held=fired || milliseconds-started>=1000;
                Reset(); return held ? ButtonGesture.None : ButtonGesture.Tap;
            }
            return ButtonGesture.None;
        }
    }
    public static class Storage {
        public static string Root = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PadLauncher.Data");
        public static void InitializePortable() { Directory.CreateDirectory(Root); }
        public static JavaScriptSerializer Json() { return new JavaScriptSerializer { MaxJsonLength = 32 * 1024 * 1024 }; }
        public static string ReadableJson(object data) {
            string json=Json().Serialize(data);
            var output=new StringBuilder(json.Length);
            bool quoted=false,escaped=false; int depth=0;
            for(int i=0;i<json.Length;i++) {
                char c=json[i];
                if(quoted) {
                    output.Append(c);
                    if(escaped) escaped=false;
                    else if(c=='\\') escaped=true;
                    else if(c=='"') quoted=false;
                    continue;
                }
                if(c=='"') {quoted=true; output.Append(c);}
                else if(c=='{' || c=='[') {
                    output.Append(c); depth++;
                    if(i+1<json.Length && json[i+1]!='}' && json[i+1]!=']') output.AppendLine().Append(' ',depth*2);
                } else if(c=='}' || c==']') {
                    depth--;
                    if(i>0 && json[i-1]!='{' && json[i-1]!='[') output.AppendLine().Append(' ',depth*2);
                    output.Append(c);
                } else if(c==',') output.Append(c).AppendLine().Append(' ',depth*2);
                else if(c==':') output.Append(": ");
                else output.Append(c);
            }
            return output.AppendLine().ToString();
        }
        public static T Read<T>(string name) where T : class {
            try { return Json().Deserialize<T>(File.ReadAllText(Path.Combine(Root, name))); } catch { return null; }
        }
        public static void Write(string name, object data) {
            Write(Root,name,data);
        }
        internal static void Write(string root,string name,object data) {
            Directory.CreateDirectory(root);
            string path = Path.Combine(root, name), temp = path + ".tmp";
            File.WriteAllText(temp, ReadableJson(data));
            if (File.Exists(path)) File.Replace(temp, path, null); else File.Move(temp, path);
        }
    }
    // Valve KeyValues supports quoted/bare tokens, escapes and line comments.
    public static class Vdf {
        public static Dictionary<string,object> Map(object value) { return value as Dictionary<string,object> ?? new Dictionary<string,object>(StringComparer.OrdinalIgnoreCase); }
        public static object Get(object value, string key) { object result; return Map(value).TryGetValue(key, out result) ? result : null; }
        public static string Str(object value, string key) { return Convert.ToString(Get(value, key)); }
        public static Dictionary<string,object> Read(string path) { return Parse(File.ReadAllText(path)); }
        public static Dictionary<string,object> Parse(string text) { int pos = 0; return Block(text, ref pos); }
        static string Token(string text, ref int pos) {
            while (pos < text.Length) {
                if (Char.IsWhiteSpace(text[pos]) || text[pos] == '\uFEFF') { pos++; continue; }
                if (text[pos] == '/' && pos + 1 < text.Length && text[pos+1] == '/') { while (pos < text.Length && text[pos] != '\n') pos++; continue; }
                break;
            }
            if (pos >= text.Length) return null;
            char c = text[pos++];
            if (c == '{' || c == '}') return c.ToString();
            var b = new StringBuilder();
            if (c == '"') {
                while (pos < text.Length) {
                    c = text[pos++]; if (c == '"') return b.ToString();
                    if (c == '\\' && pos < text.Length && (text[pos] == '\\' || text[pos] == '"')) c = text[pos++];
                    b.Append(c);
                }
                throw new InvalidDataException("Unterminated VDF string.");
            }
            b.Append(c);
            while (pos < text.Length && !Char.IsWhiteSpace(text[pos]) && text[pos] != '{' && text[pos] != '}') b.Append(text[pos++]);
            return b.ToString();
        }
        static Dictionary<string,object> Block(string text, ref int pos) {
            var map = new Dictionary<string,object>(StringComparer.OrdinalIgnoreCase);
            string key;
            while ((key = Token(text, ref pos)) != null && key != "}") {
                string val = Token(text, ref pos);
                if (val == null || val == "}") throw new InvalidDataException("Incomplete VDF entry.");
                map[key] = val == "{" ? (object)Block(text, ref pos) : val;
            }
            return map;
        }
        public static Dictionary<string,object> Binary(string path) {
            using (var r = new BinaryReader(File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))) return BinaryBlock(r, 0);
        }
        static string CString(BinaryReader r) {
            var bytes = new List<byte>(); byte b;
            while ((b = r.ReadByte()) != 0) { bytes.Add(b); if (bytes.Count > 1024*1024) throw new InvalidDataException("Oversized VDF string."); }
            return Encoding.UTF8.GetString(bytes.ToArray());
        }
        public static Dictionary<string,object> BinaryRecord(BinaryReader r, string[] keys) { return BinaryBlock(r,0,keys); }
        static Dictionary<string,object> BinaryBlock(BinaryReader r, int depth, string[] keys = null) {
            if (depth > 32) throw new InvalidDataException("VDF nesting too deep.");
            var map = new Dictionary<string,object>(StringComparer.OrdinalIgnoreCase);
            while (r.BaseStream.Position < r.BaseStream.Length) {
                byte type = r.ReadByte(); if (type == 8 || type == 11) return map;
                string key;
                if (keys == null) key = CString(r);
                else { uint index = r.ReadUInt32(); if (index >= keys.Length) throw new InvalidDataException("Invalid appinfo string index."); key = keys[index]; }
                object value;
                switch (type) {
                    case 0: value = BinaryBlock(r, depth+1,keys); break;
                    case 1: value = CString(r); break;
                    case 2: value = r.ReadUInt32(); break;
                    case 3: value = r.ReadSingle(); break;
                    case 7: value = r.ReadUInt64(); break;
                    default: throw new InvalidDataException("Unsupported binary VDF type: " + type);
                }
                map[key] = value;
            }
            return map;
        }
    }
    public static class SteamLibrary {
        public static string ShortcutTargetPath(string executable,string startDirectory) {
            string target=(executable ?? "").Trim();
            if(target.StartsWith("\"")) {
                int end=target.IndexOf('"',1); if(end<0) return null;
                target=target.Substring(1,end-1);
            } else if(!File.Exists(target)) {
                int end=target.IndexOf(".exe",StringComparison.OrdinalIgnoreCase);
                if(end>=0) target=target.Substring(0,end+4);
            }
            if(String.IsNullOrWhiteSpace(target)) return null;
            target=Environment.ExpandEnvironmentVariables(target);
            try {
                if(!Path.IsPathRooted(target)) {
                    string start=Environment.ExpandEnvironmentVariables((startDirectory ?? "").Trim().Trim('"'));
                    if(String.IsNullOrEmpty(start)) return null;
                    target=Path.Combine(start,target);
                }
                return Path.GetFullPath(target);
            } catch(ArgumentException) { return null; } catch(NotSupportedException) { return null; }
        }
        public static string DetectSteam() {
            if(TestEnvironment.FirstStartup) return null;
            foreach (RegistryView view in new [] { RegistryView.Registry32, RegistryView.Registry64 }) {
                foreach (RegistryHive hive in new [] { RegistryHive.CurrentUser, RegistryHive.LocalMachine }) {
                    using (var root = RegistryKey.OpenBaseKey(hive, view))
                    using (var key = root.OpenSubKey(@"Software\Valve\Steam")) {
                        if (key == null) continue;
                        string path = Convert.ToString(key.GetValue("SteamPath") ?? key.GetValue("InstallPath"));
                        if (Directory.Exists(Path.Combine(path, "steamapps"))) return path;
                    }
                }
            }
            string fallback = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam");
            return Directory.Exists(Path.Combine(fallback, "steamapps")) ? fallback : null;
        }
        public static List<string> Users(string path) {
            string dir = Path.Combine(path, "userdata");
            return Directory.Exists(dir) ? Directory.GetDirectories(dir).Where(p => { uint id; return UInt32.TryParse(Path.GetFileName(p), out id) && id != 0; }).OrderByDescending(Directory.GetLastWriteTimeUtc).Select(Path.GetFileName).ToList() : new List<string>();
        }
        static string ActiveUser(string path, List<string> users) {
            string login = Path.Combine(path, "config", "loginusers.vdf");
            try {
                foreach (var pair in Vdf.Map(Vdf.Get(Vdf.Read(login), "users"))) {
                    ulong id;
                    if (Vdf.Str(pair.Value, "MostRecent") == "1" && UInt64.TryParse(pair.Key, out id)) {
                        string account = (id & 0xffffffff).ToString(); if (users.Contains(account)) return account;
                    }
                }
            } catch { }
            return users.FirstOrDefault();
        }
        public static string ShortcutLaunchId(uint id) { return (((ulong)id << 32) | 0x02000000UL).ToString(); }
        internal static uint ShortcutId(string exe, string name) {
            uint crc = 0xffffffff;
            foreach (byte b in Encoding.UTF8.GetBytes(exe + name)) { crc ^= b; for (int bit=0; bit<8; bit++) crc = (crc >> 1) ^ ((crc & 1) != 0 ? 0xedb88320U : 0); }
            return (crc ^ 0xffffffff) | 0x80000000;
        }
        public static Library Scan(string path, string user) {
            if (String.IsNullOrEmpty(path) || !Directory.Exists(Path.Combine(path, "steamapps"))) throw new DirectoryNotFoundException("Choose the Steam folder containing steam.exe and steamapps.");
            var result = new Library { SteamPath = path };
            var users = Users(path);
            user = users.Contains(user) ? user : ActiveUser(path, users);
            result.UserId = user;
            var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { path };
            string libraries = Path.Combine(path, "steamapps", "libraryfolders.vdf");
            if (File.Exists(libraries)) {
                try {
                    foreach (var pair in Vdf.Map(Vdf.Get(Vdf.Read(libraries), "libraryfolders"))) {
                        string p = pair.Value as string ?? Vdf.Str(pair.Value, "path");
                        if (Directory.Exists(Path.Combine(p, "steamapps"))) folders.Add(p);
                    }
                } catch (Exception e) { result.Warnings.Add("Library folders: " + e.Message); }
            }
            foreach (string folder in folders) {
                string[] manifests;
                try { manifests = Directory.GetFiles(Path.Combine(folder, "steamapps"), "appmanifest_*.acf"); }
                catch (Exception e) { result.Warnings.Add("Cannot read library " + folder + ": " + e.Message); continue; }
                foreach (string manifest in manifests) {
                    try {
                        var app = Vdf.Get(Vdf.Read(manifest), "AppState");
                        string id = Vdf.Str(app, "appid"), name = Vdf.Str(app, "name");
                        uint parsed; uint flags;
                        if (!UInt32.TryParse(id, out parsed) || String.IsNullOrWhiteSpace(name)) continue;
                        if (!UInt32.TryParse(Vdf.Str(app, "StateFlags"), out flags) || (flags & 4) == 0) continue;
                        if (IsRuntime(name)) continue;
                        string installName=Vdf.Str(app,"installdir");
                        string installDirectory=String.IsNullOrWhiteSpace(installName) ? null : Path.Combine(folder,"steamapps","common",installName);
                        if (!result.Games.Any(g => g.Id == id)) result.Games.Add(new Game { Id = id, LaunchId = id, Name = name, SteamInstallDirectory=installDirectory });
                    } catch (Exception e) { result.Warnings.Add(Path.GetFileName(manifest) + ": " + e.Message); }
                }
            }
#if ARTWORK_TEST
            AddCachedArtworkGames(path,result);
#endif
            if (user != null) {
                string config = Path.Combine(path, "userdata", user, "config");
                string shortcuts = Path.Combine(config, "shortcuts.vdf");
                if (File.Exists(shortcuts)) {
                    try {
                        foreach (object shortcut in Vdf.Map(Vdf.Get(Vdf.Binary(shortcuts), "shortcuts")).Values) {
                            string name = Vdf.Str(shortcut, "AppName"); if (String.IsNullOrWhiteSpace(name)) continue;
                            uint id; if (!UInt32.TryParse(Vdf.Str(shortcut, "appid"), out id)) id = ShortcutId(Vdf.Str(shortcut, "exe"), name);
                            long lastPlayed; Int64.TryParse(Vdf.Str(shortcut,"LastPlayTime"),out lastPlayed);
                            var game = new Game { Id = id.ToString(), LaunchId = ShortcutLaunchId(id), Name = name, Shortcut = true, LastPlayed = lastPlayed, HasPlayHistory = Vdf.Get(shortcut,"LastPlayTime") != null };
                            game.ShortcutTarget=ShortcutTargetPath(Vdf.Str(shortcut,"exe"),Vdf.Str(shortcut,"StartDir"));
                            game.ShortcutInstalled=!String.IsNullOrEmpty(game.ShortcutTarget) && File.Exists(game.ShortcutTarget);
                            var direct=SteamShortcutImport.Parse(shortcut,user);
                            if(direct!=null) {game.Arguments=direct.Arguments; game.WorkingDirectory=direct.WorkingDirectory; game.ShortcutDirectSupported=direct.CanLaunchDirect; game.ShortcutDirectWarning=direct.DirectWarning;}
                            game.Tags = Vdf.Map(Vdf.Get(shortcut, "tags")).Values.Select(Convert.ToString).Where(s => !String.IsNullOrWhiteSpace(s)).ToList();
                            result.Games.Add(game);
                        }
                    } catch (Exception e) { result.Warnings.Add("Non-Steam shortcuts: " + e.Message); }
                }
                DynamicRules.LoadMetadata(path,config,result);
                ReadCollections(config, result);
                foreach (var game in result.Games) {
                    game.Hero = Artwork(path, config, game, true);
                    game.Art = Artwork(path, config, game, false) ?? game.Hero;
                }
            } else {
                result.Warnings.Add("No Steam profile found. Sign in to Steam, then refresh to load shortcuts and lists.");
                foreach (var game in result.Games) { game.Hero = Artwork(path, null, game, true); game.Art = Artwork(path, null, game, false) ?? game.Hero; }
            }
            result.Games = result.Games.OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            return result;
        }
#if ARTWORK_TEST
        static void AddCachedArtworkGames(string steam,Library result) {
            string cache=Path.Combine(steam,"appcache","librarycache");
            if(!Directory.Exists(cache)) return;
            var ids=new HashSet<string>();
            foreach(string entry in Directory.GetFileSystemEntries(cache)) {
                string name=Path.GetFileNameWithoutExtension(entry),prefix=name.Split('_')[0]; uint id;
                if(UInt32.TryParse(prefix,out id) && id>0) ids.Add(id.ToString());
            }
            var existing=new HashSet<string>(result.Games.Select(g => g.Id));
            foreach(string id in ids) {
                if(existing.Contains(id)) continue;
                var game=new Game {Id=id,LaunchId=id,Name="Steam app "+id,ArtworkTestUninstalled=true};
                if(Artwork(steam,null,game,false)!=null) { result.Games.Add(game); existing.Add(id); }
            }
        }
#endif
        public static void ReadCollections(string config, Library result) {
            string cloud = Path.Combine(config, "cloudstorage");
            var collections = new Dictionary<string,Collection>();
            var removals = new Dictionary<string,HashSet<string>>();
            if (Directory.Exists(cloud)) foreach (string file in Directory.GetFiles(cloud, "cloud-storage-namespace-*.json")) {
                try {
                    var entries = Storage.Json().DeserializeObject(File.ReadAllText(file)) as object[];
                    if (entries == null) continue;
                    foreach (object entry in entries) {
                        var pair = entry as object[]; if (pair == null || pair.Length < 2) continue;
                        string key = Convert.ToString(pair[0]); if (!key.StartsWith("user-collections.")) continue;
                        if (Convert.ToString(Vdf.Get(pair[1], "is_deleted")).Equals("True", StringComparison.OrdinalIgnoreCase) || Convert.ToString(Vdf.Get(pair[1], "is_deleted")) == "1") continue;
                        string raw = Vdf.Str(pair[1], "value"); if (String.IsNullOrWhiteSpace(raw)) continue;
                        var data = Storage.Json().DeserializeObject(raw);
                        object spec = Vdf.Get(data, "filterSpec");
                        var c = new Collection { Id = key, Name = Vdf.Str(data, "name"), Dynamic = spec != null };
                        string reason;
                        List<string> matches = DynamicRules.Evaluate(spec,result.Games,out reason);
                        c.UnsupportedDynamic = reason != null; c.UnsupportedReason = reason;
                        var removed = new HashSet<string>(Items(Vdf.Get(data, "removed")));
                        removals[key] = removed;
                        c.Games = matches.Concat(Items(Vdf.Get(data, "added"))).Where(id => !removed.Contains(id)).Distinct().ToList();
                        if (!String.IsNullOrWhiteSpace(c.Name)) collections[key] = c;
                    }
                } catch (Exception e) { result.Warnings.Add("Lists " + Path.GetFileName(file) + ": " + e.Message); }
            }
            // Steam stores non-Steam membership separately in this profile's WebStorage.
            string local = Path.Combine(config,"localconfig.vdf");
            if (File.Exists(local)) try {
                var root = Vdf.Get(Vdf.Read(local),"UserLocalConfigStore");
                string raw = Vdf.Str(Vdf.Get(root,"WebStorage"),"user-collections");
                if (!String.IsNullOrEmpty(raw)) foreach (var pair in Vdf.Map(Storage.Json().DeserializeObject(raw))) {
                    Collection c;
                    if (!collections.TryGetValue("user-collections."+pair.Key,out c)) continue;
                    var removed = new HashSet<string>(Items(Vdf.Get(pair.Value,"removed")));
                    HashSet<string> cloudRemoved;
                    if (removals.TryGetValue(c.Id,out cloudRemoved)) removed.UnionWith(cloudRemoved);
                    c.Games = c.Games.Concat(Items(Vdf.Get(pair.Value,"added"))).Where(id => !removed.Contains(id)).Distinct().ToList();
                }
            } catch (Exception e) { result.Warnings.Add("Local list membership: "+e.Message); }
            // Shortcut tags remain useful when no cloud collection has been cached yet.
            foreach (var game in result.Games.Where(g => g.Shortcut)) foreach (string tag in game.Tags) {
                var collection = collections.Values.FirstOrDefault(c => c.Name.Equals(tag, StringComparison.OrdinalIgnoreCase));
                if (collection != null && !collection.Id.StartsWith("tag:")) continue; // Cloud membership/removals take precedence.
                string key = "tag:" + tag;
                if (!collections.ContainsKey(key)) collections[key] = new Collection { Id = key, Name = tag };
                collections[key].Games.Add(game.Id);
            }
            result.Collections = collections.Values.OrderBy(c => c.Name).ToList();
            foreach(var collection in result.Collections) collection.Source="steam";
        }
        static bool IsRuntime(string name) {
            return name.StartsWith("Proton ",StringComparison.OrdinalIgnoreCase) || name.StartsWith("Steam Linux Runtime",StringComparison.OrdinalIgnoreCase) || name.StartsWith("Source SDK",StringComparison.OrdinalIgnoreCase) || name.Equals("Steamworks Common Redistributables",StringComparison.OrdinalIgnoreCase);
        }
        static IEnumerable<string> Items(object value) { var values = value as IEnumerable; if (values == null || value is string) yield break; foreach (object v in values) { long id; string s=Convert.ToString(v); yield return Int64.TryParse(s,out id) && id<0 ? unchecked((uint)id).ToString() : s; } }
        static string Artwork(string root, string config, Game game, bool hero) {
            string[] extensions = { ".png", ".jpg", ".jpeg", ".webp" };
            if (config != null) {
                string grid = Path.Combine(config, "grid");
                foreach (string id in new [] { game.Id, game.LaunchId }) foreach (string suffix in hero ? new [] { "_hero", "", "p" } : new [] { "p", "", "_hero" }) foreach (string ext in extensions) {
                    string file = Path.Combine(grid, id + suffix + ext); if (ext != ".webp" && File.Exists(file)) return file;
                }
            }
            if (!game.Shortcut) {
                string cache = Path.Combine(root, "appcache", "librarycache");
                string sub = Path.Combine(cache, game.Id);
                string[] nested = Directory.Exists(sub) ? Directory.GetFiles(sub,"*",SearchOption.AllDirectories) : new string[0];
                foreach (string kind in hero ? new [] { "library_hero", "library_600x900", "library_header", "header" } : new [] { "library_600x900", "library_hero", "library_header", "header" }) foreach (string ext in extensions) {
                    foreach (string file in new [] { Path.Combine(cache, game.Id + "_" + kind + ext), Path.Combine(cache, game.Id, kind + ext) }) if (ext != ".webp" && File.Exists(file)) return file;
                    if (ext != ".webp") {
                        string file = nested.Where(p => Path.GetExtension(p).Equals(ext,StringComparison.OrdinalIgnoreCase) && Path.GetFileNameWithoutExtension(p).IndexOf(kind,StringComparison.OrdinalIgnoreCase)>=0)
                            .OrderBy(p => Path.GetFileNameWithoutExtension(p).Equals(kind,StringComparison.OrdinalIgnoreCase) ? 0 : Path.GetFileNameWithoutExtension(p).IndexOf("blur",StringComparison.OrdinalIgnoreCase)>=0 ? 2 : 1)
                            .ThenBy(p => p,StringComparer.OrdinalIgnoreCase).FirstOrDefault();
                        if (file != null) return file;
                    }
                }
            }
            return null;
        }
    }
}
