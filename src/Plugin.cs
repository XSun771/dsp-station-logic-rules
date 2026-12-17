using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.EventSystems;

namespace StationLogicRules
{
    [BepInPlugin(ModInfo.GUID, ModInfo.NAME, ModInfo.VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        public static Plugin Instance;
        public static ManualLogSource StaticLog;

        public static RuleEngine Engine { get; private set; }
        public UIManager UI { get; private set; }
        public static string CurrentSaveName { get; private set; } = "";
        public static GameData CurrentData { get; private set; }

        private float saveCacheTimer = 0f;

        private void Awake()
        {
            Instance = this;
            StaticLog = Logger;
            ModConfig.Init(Config);
            Engine = new RuleEngine();
            Engine.SetRules(new List<Rule>());
            UI = new UIManager(this);
            CameraZoomGuard.Apply();
            LogInfo("Station Logic Rules v" + ModInfo.VERSION + " loaded.");
        }

        private void Update()
        {
            try
            {
                if (UI != null)
                {
                    UI.EnsureInitialized();
                    UI.HandleHotkey();
                }

                GameData data = GameMain.data;
                if (data == null || data.galaxy == null)
                {
                    if (CurrentData != null)
                    {
                        StationRegistry.SaveCache(true);
                        CurrentData = null;
                        CurrentSaveName = "";
                        Engine.SetRules(new List<Rule>());
                        if (UI != null) UI.OnSaveUnloaded();
                    }
                }
                else
                {
                    string name = data.gameName;
                    if (string.IsNullOrEmpty(name)) name = "unnamed";
                    if (!ReferenceEquals(CurrentData, data) || !string.Equals(name, CurrentSaveName, StringComparison.Ordinal))
                    {
                        LoadSave(name, data);
                    }
                }

                if (Engine != null)
                {
                    Engine.Update(Time.unscaledDeltaTime);
                }

                if (UI != null)
                {
                    UI.Update();
                }

                if (CurrentData != null)
                {
                    saveCacheTimer += Time.unscaledDeltaTime;
                    if (saveCacheTimer >= 2f)
                    {
                        saveCacheTimer = 0f;
                        StationRegistry.SaveCache(false);
                    }
                }
            }
            catch (Exception e)
            {
                LogError("Update failed: " + e);
            }
        }

        private void LoadSave(string name, GameData data)
        {
            CurrentData = data;
            CurrentSaveName = name;
            ModPaths.EnsureDirectories();
            StationRegistry.Load(name);
            RulesFile file = RulesStorage.Load(name);
            Engine.SetRules(file.Rules);
            StationRegistry.Refresh(true);
            if (UI != null) UI.OnSaveLoaded();
            LogInfo("Loaded save rules for '" + name + "': " + Engine.Rules.Count + " rule(s).");
        }

        public bool ApplyRules(List<Rule> rules)
        {
            if (CurrentData == null) return false;
            bool ok = RulesStorage.Save(CurrentSaveName, rules);
            Engine.SetRules(rules);
            StationRegistry.Refresh(true);
            if (Engine.IsEvaluationAllowed) Engine.ForceEvaluate();
            return ok;
        }

        public void ReloadRulesFromDisk()
        {
            if (CurrentData == null) return;
            RulesFile file = RulesStorage.Load(CurrentSaveName);
            Engine.SetRules(file.Rules);
            if (UI != null) UI.OnRulesReloaded();
        }

        public static StationRef GetCurrentStationRef()
        {
            try
            {
                if (UIRoot.instance == null || UIRoot.instance.uiGame == null) return null;
                UIStationWindow win = UIRoot.instance.uiGame.stationWindow;
                if (win == null || win.gameObject == null || !win.gameObject.activeInHierarchy) return null;
                int sid = win.stationId;
                PlanetFactory factory = win.factory;
                if (factory == null || factory.transport == null) return null;
                StationComponent[] pool = factory.transport.stationPool;
                if (pool != null)
                {
                    // UIStationWindow.stationId is the index into the planet transport's
                    // stationPool (not necessarily StationComponent.id). PLS components
                    // do not have a reliable global planetId, so the window's factory is
                    // the authoritative planet context.
                    StationComponent st = null;
                    if (sid >= 0 && sid < pool.Length) st = pool[sid];
                    if (st == null)
                    {
                        for (int i = 0; i < pool.Length; i++)
                        {
                            if (pool[i] != null && pool[i].id == sid) { st = pool[i]; break; }
                        }
                    }
                    if (st == null) return null;
                    if (st.isCollector || st.isVeinCollector) return null;
                    PlanetData planet = factory.planet;
                    if (planet == null) return null;
                    StationRef r = StationRegistry.MakeRef(st, planet);
                    if (r != null) return r;
                }
            }
            catch (Exception e)
            {
                LogWarning("GetCurrentStationRef failed: " + e.Message);
            }
            return null;
        }

        private void OnApplicationQuit()
        {
            try { StationRegistry.SaveCache(true); } catch { }
        }

        private void OnDestroy()
        {
            try { StationRegistry.SaveCache(true); } catch { }
            if (UI != null)
            {
                try { UI.Destroy(); } catch { }
            }
        }

        public static void LogInfo(string message)
        {
            if (StaticLog != null) StaticLog.LogInfo(message);
        }

        public static void LogWarning(string message)
        {
            if (StaticLog != null) StaticLog.LogWarning(message);
        }

        public static void LogError(string message)
        {
            if (StaticLog != null) StaticLog.LogError(message);
        }
    }
}
