using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace StationLogicRules
{
    public static class StationRegistry
    {
        private static readonly Dictionary<string, StationRef> cache = new Dictionary<string, StationRef>(StringComparer.Ordinal);
        private static string currentSaveName = "";
        private static float lastRefreshTime = -999f;
        private static float lastCacheSaveTime = -999f;
        private static bool cacheDirty = false;
        private static bool loaded = false;

        public static string CurrentSaveName { get { return currentSaveName; } }
        public static int CachedCount { get { return cache.Count; } }

        public static void Load(string saveName)
        {
            cache.Clear();
            currentSaveName = saveName ?? "";
            loaded = true;
            cacheDirty = false;
            StationsFile file = StationsStorage.Load(currentSaveName);
            if (file.Stations != null)
            {
                foreach (StationRef s in file.Stations)
                {
                    if (s == null || !s.HasIdentity) continue;
                    cache[s.Key] = s.Clone();
                }
            }
            lastRefreshTime = -999f;
            lastCacheSaveTime = -999f;
        }

        public static void ClearCache()
        {
            cache.Clear();
            cacheDirty = true;
            SaveCache(true);
        }

        public static List<StationRef> GetKnownStations()
        {
            List<StationRef> list = new List<StationRef>();
            foreach (StationRef s in cache.Values)
            {
                if (s != null && s.HasIdentity) list.Add(s.Clone());
            }
            list.Sort((a, b) =>
            {
                int c = string.Compare(a.StarName, b.StarName, StringComparison.CurrentCulture);
                if (c != 0) return c;
                c = a.StarId.CompareTo(b.StarId);
                if (c != 0) return c;
                c = string.Compare(a.PlanetName, b.PlanetName, StringComparison.CurrentCulture);
                if (c != 0) return c;
                c = a.PlanetId.CompareTo(b.PlanetId);
                if (c != 0) return c;
                c = string.Compare(a.Name, b.Name, StringComparison.CurrentCulture);
                if (c != 0) return c;
                return string.Compare(a.Key, b.Key, StringComparison.Ordinal);
            });
            return list;
        }

        public static void Refresh(bool force = false)
        {
            if (!loaded) return;
            if (GameMain.data == null || GameMain.data.galaxy == null) return;
            if (!force && Time.unscaledTime - lastRefreshTime < 1f) return;
            lastRefreshTime = Time.unscaledTime;
            try
            {
                GameData data = GameMain.data;
                GalaxyData galaxy = data.galaxy;
                if (galaxy.stars != null)
                {
                    foreach (StarData star in galaxy.stars)
                    {
                        if (star == null || star.planets == null) continue;
                        foreach (PlanetData planet in star.planets)
                        {
                            if (planet == null) continue;
                            if (!planet.factoryLoaded || planet.factory == null) continue;
                            ScanLoadedPlanet(planet);
                        }
                    }
                }
                if (data.galacticTransport != null && data.galacticTransport.stationPool != null)
                {
                    foreach (StationComponent st in data.galacticTransport.stationPool)
                    {
                        if (st == null || !st.isStellar) continue;
                        if (st.isCollector || st.isVeinCollector) continue;
                        PlanetData planet = galaxy.PlanetById(st.planetId);
                        if (planet == null) continue;
                        string stationName = null;
                        if (planet.factoryLoaded && planet.factory != null)
                        {
                            try { stationName = planet.factory.ReadExtraInfoOnEntity(st.entityId); } catch { }
                        }
                        UpsertStation(st, planet, stationName);
                    }
                }
                if (cacheDirty && Time.unscaledTime - lastCacheSaveTime >= 2f)
                {
                    SaveCache(false);
                }
            }
            catch (Exception e)
            {
                Plugin.LogWarning("Station cache refresh failed: " + e.Message);
            }
        }

        private static void ScanLoadedPlanet(PlanetData planet)
        {
            PlanetFactory factory = planet.factory;
            PlanetTransport transport = factory == null ? null : factory.transport;
            if (transport == null || transport.stationPool == null) return;
            foreach (StationComponent st in transport.stationPool)
            {
                if (st == null) continue;
                if (st.isCollector || st.isVeinCollector) continue;
                string stationName = null;
                try { stationName = factory.ReadExtraInfoOnEntity(st.entityId); } catch { }
                UpsertStation(st, planet, stationName);
            }
        }

        public static StationRef MakeRef(StationComponent st, PlanetData planet, string stationName = null)
        {
            if (st == null || planet == null) return null;
            StarData star = planet.star;
            string starName = GetStarName(star);
            string planetName = GetPlanetName(planet);
            if (stationName == null)
            {
                if (planet.factoryLoaded && planet.factory != null)
                {
                    try { stationName = planet.factory.ReadExtraInfoOnEntity(st.entityId); } catch { }
                }
            }
            if (string.IsNullOrEmpty(stationName))
            {
                if (!string.IsNullOrEmpty(GetCachedName(st)))
                {
                    stationName = GetCachedName(st);
                }
                else
                {
                    stationName = (st.isStellar ? Loc.T("星际物流塔", "ILS") : Loc.T("行星物流塔", "PLS")) + " #" + st.id;
                }
            }
            return new StationRef
            {
                StarId = star != null ? star.id : 0,
                StarName = starName,
                PlanetId = planet != null ? planet.id : -1,
                PlanetName = planetName,
                IsStellar = st.isStellar,
                LocalId = st.id,
                GlobalId = st.gid,
                EntityId = st.entityId,
                Name = stationName ?? ""
            };
        }

        public static StationRef GetRefForStation(StationComponent st)
        {
            if (st == null || GameMain.data == null || GameMain.data.galaxy == null) return null;
            PlanetData planet = GameMain.data.galaxy.PlanetById(st.planetId);
            if (planet == null) return null;
            return MakeRef(st, planet);
        }

        public static string GetDisplayName(StationRef target)
        {
            if (target == null) return "";
            StationRef known;
            if (cache.TryGetValue(target.Key, out known) && known != null)
            {
                // Prefer the current cache entry, which is refreshed whenever the
                // station planet is loaded. The rule itself stores IDs, so a rename
                // is reflected here without rewriting the rule.
                if (!string.IsNullOrEmpty(known.StarName) || !string.IsNullOrEmpty(known.PlanetName) || !string.IsNullOrEmpty(known.Name))
                {
                    return known.DisplayName;
                }
            }
            return target.DisplayName;
        }

        public static string GetShortLabel(StationRef target)
        {
            if (target == null) return "";
            StationRef known;
            StationRef s = target;
            if (cache.TryGetValue(target.Key, out known) && known != null) s = known;
            return s.Name + " / " + s.PlanetName + (s.IsStellar ? " [ILS]" : " [PLS]");
        }

        private static string GetCachedName(StationComponent st)
        {
            if (st == null) return null;
            string key = st.isStellar ? "I:" + st.planetId + ":" + st.gid : "P:" + st.planetId + ":" + st.id;
            StationRef r;
            if (cache.TryGetValue(key, out r) && r != null) return r.Name;
            return null;
        }

        private static void UpsertStation(StationComponent st, PlanetData planet, string stationName)
        {
            StationRef fresh = MakeRef(st, planet, stationName);
            if (fresh == null || !fresh.HasIdentity) return;
            StationRef old;
            if (cache.TryGetValue(fresh.Key, out old))
            {
                bool changed = old.EntityId != fresh.EntityId ||
                               old.StarId != fresh.StarId ||
                               !string.Equals(old.StarName, fresh.StarName, StringComparison.Ordinal) ||
                               !string.Equals(old.PlanetName, fresh.PlanetName, StringComparison.Ordinal) ||
                               !string.Equals(old.Name, fresh.Name, StringComparison.Ordinal) ||
                               old.LocalId != fresh.LocalId ||
                               old.GlobalId != fresh.GlobalId;
                if (changed)
                {
                    cache[fresh.Key] = fresh;
                    cacheDirty = true;
                }
            }
            else
            {
                cache[fresh.Key] = fresh;
                cacheDirty = true;
            }
        }

        public static string GetStarName(StarData star)
        {
            if (star == null) return "";
            if (!string.IsNullOrEmpty(star.overrideName)) return star.overrideName;
            return star.name ?? "";
        }

        public static string GetPlanetName(PlanetData planet)
        {
            if (planet == null) return "";
            if (!string.IsNullOrEmpty(planet.overrideName)) return planet.overrideName;
            return planet.name ?? "";
        }

        public static bool Resolve(StationRef target, out StationComponent station, out PlanetFactory factory, out bool paused, out string error)
        {
            station = null;
            factory = null;
            paused = false;
            error = "";
            if (target == null || !target.HasIdentity)
            {
                error = Loc.T("物流塔未选择或身份不完整", "Station is not selected or has an incomplete identity");
                return false;
            }
            GameData data = GameMain.data;
            if (data == null || data.galaxy == null)
            {
                paused = true;
                error = Loc.T("尚未进入存档", "No save loaded");
                return false;
            }
            PlanetData planet = data.galaxy.PlanetById(target.PlanetId);
            if (planet == null)
            {
                error = Loc.T("找不到目标行星", "Target planet not found");
                return false;
            }
            if (!planet.factoryLoaded || planet.factory == null)
            {
                paused = true;
                error = Loc.T("目标星球未加载", "Target planet is not loaded");
                return false;
            }
            factory = planet.factory;
            PlanetTransport transport = factory.transport;
            if (transport != null && transport.stationPool != null)
            {
                foreach (StationComponent st in transport.stationPool)
                {
                    if (st == null) continue;
                    if (st.isCollector || st.isVeinCollector) continue;
                    if (st.isStellar != target.IsStellar) continue;
                    if (target.IsStellar)
                    {
                        if (target.GlobalId > 0 && st.gid != target.GlobalId) continue;
                        if (target.GlobalId <= 0 && st.id != target.LocalId) continue;
                    }
                    else
                    {
                        if (st.id != target.LocalId) continue;
                    }
                    if (target.EntityId > 0 && st.entityId != target.EntityId)
                    {
                        error = Loc.T("物流塔已被拆毁或重建", "Station was dismantled or rebuilt");
                        return false;
                    }
                    station = st;
                    return true;
                }
            }
            error = Loc.T("目标物流塔不存在", "Target station does not exist");
            return false;
        }

        public static bool IsTargetLoaded(StationRef target, out bool paused, out string error)
        {
            StationComponent st;
            PlanetFactory f;
            return Resolve(target, out st, out f, out paused, out error);
        }

        public static void SaveCache(bool force = false)
        {
            if (!loaded || string.IsNullOrEmpty(currentSaveName)) return;
            if (!cacheDirty && !force) return;
            StationsStorage.Save(currentSaveName, cache.Values.ToList());
            cacheDirty = false;
            lastCacheSaveTime = Time.unscaledTime;
        }
    }
}
