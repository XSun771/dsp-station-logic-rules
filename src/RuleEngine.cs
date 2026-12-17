using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace StationLogicRules
{
    public enum RulePhase
    {
        Disabled,
        Paused,
        Invalid,
        Inactive,
        Active,
        Unavailable
    }

    public class RuleIfRuntimeState
    {
        public Rule Rule;
        public RuleIf RuleIf;
        public int RuleIndex;
        public int IfIndex;
        public string Key = "";
        public RulePhase Phase = RulePhase.Unavailable;
        public bool ConditionTrue;
        public string Message = "";
        public DateTime LastEvaluated = DateTime.MinValue;
        public readonly List<string> SkippedActions = new List<string>();
        public int LastAppliedCount;
    }

    public class RuleEngine
    {
        private readonly List<Rule> rules = new List<Rule>();
        private readonly List<RuleIfRuntimeState> states = new List<RuleIfRuntimeState>();
        private readonly Dictionary<string, float> logTimes = new Dictionary<string, float>();
        private float timer = 0f;
        private float lastRefresh = -999f;

        public IReadOnlyList<Rule> Rules { get { return rules; } }
        public IReadOnlyList<RuleIfRuntimeState> States { get { return states; } }
        public bool IsGameReady
        {
            get
            {
                return GameMain.instance != null && GameMain.data != null && GameMain.data.galaxy != null;
            }
        }
        public bool IsEvaluationAllowed
        {
            get
            {
                if (!IsGameReady) return false;
                try
                {
                    return GameMain.isRunning && !GameMain.isPaused && !GameMain.isLoading;
                }
                catch { return false; }
            }
        }

        public void SetRules(List<Rule> source)
        {
            rules.Clear();
            states.Clear();
            if (source != null)
            {
                foreach (Rule r in source)
                {
                    if (r == null) continue;
                    Rule copy = r.Clone();
                    rules.Add(copy);
                }
            }
            RulesStorage.Normalize(rules);
            for (int ri = 0; ri < rules.Count; ri++)
            {
                Rule r = rules[ri];
                if (r.Ifs == null) continue;
                for (int ii = 0; ii < r.Ifs.Count; ii++)
                {
                    RuleIf ruleIf = r.Ifs[ii];
                    if (ruleIf == null) continue;
                    states.Add(new RuleIfRuntimeState
                    {
                        Rule = r,
                        RuleIf = ruleIf,
                        RuleIndex = ri,
                        IfIndex = ii,
                        Key = r.Id + ":" + ruleIf.Sequence,
                        Phase = (!r.Enabled || !ruleIf.Enabled) ? RulePhase.Disabled : RulePhase.Unavailable
                    });
                }
            }
            timer = 0f;
        }

        public void Update(float unscaledDeltaTime)
        {
            if (!IsGameReady)
            {
                for (int i = 0; i < states.Count; i++)
                {
                    RuleIfRuntimeState state = states[i];
                    state.Phase = (state.Rule.Enabled && state.RuleIf.Enabled) ? RulePhase.Unavailable : RulePhase.Disabled;
                    state.Message = Loc.T("尚未进入存档", "No save loaded");
                    state.ConditionTrue = false;
                }
                return;
            }

            if (Time.unscaledTime - lastRefresh >= 1f)
            {
                lastRefresh = Time.unscaledTime;
                StationRegistry.Refresh(false);
            }
            if (!IsEvaluationAllowed) return;

            timer += unscaledDeltaTime;
            if (timer < ModConfig.CheckInterval.Value) return;
            timer = 0f;
            EvaluateAll();
        }

        public void ForceEvaluate()
        {
            if (!IsGameReady) return;
            timer = 0f;
            EvaluateAll();
        }

        private void EvaluateAll()
        {
            for (int i = 0; i < states.Count; i++)
            {
                EvaluateIf(states[i]);
            }
        }

        private void EvaluateIf(RuleIfRuntimeState state)
        {
            Rule rule = state.Rule;
            RuleIf ruleIf = state.RuleIf;
            state.SkippedActions.Clear();
            state.LastAppliedCount = 0;
            state.Message = "";
            state.ConditionTrue = false;
            state.LastEvaluated = DateTime.Now;

            if (!rule.Enabled)
            {
                state.Phase = RulePhase.Disabled;
                state.Message = Loc.T("规则已禁用", "Rule disabled");
                return;
            }
            if (!ruleIf.Enabled)
            {
                state.Phase = RulePhase.Disabled;
                state.Message = Loc.T("IF 已禁用", "IF disabled");
                return;
            }

            string validationError;
            if (!RuleValidator.ValidateIf(ruleIf, out validationError))
            {
                SetPhase(state, RulePhase.Invalid, Loc.T("IF 配置不完整：", "Incomplete IF: ") + validationError);
                return;
            }

            Dictionary<string, LoadedTarget> targets = new Dictionary<string, LoadedTarget>();
            bool anyInvalid = false, anyPaused = false;
            string error = "";
            List<StationRef> targetRefs = CollectTargets(ruleIf);

            foreach (StationRef target in targetRefs)
            {
                if (target == null) { anyInvalid = true; error = Loc.T("目标物流塔为空", "A target station is null"); continue; }
                LoadedTarget existing;
                if (targets.TryGetValue(target.Key, out existing))
                {
                    if (target.EntityId > 0 && existing.Ref.EntityId > 0 && target.EntityId != existing.Ref.EntityId)
                    {
                        anyInvalid = true;
                        error = Loc.T("同一 IF 引用了不一致的物流塔身份", "The IF references inconsistent station identities");
                    }
                    continue;
                }
                StationComponent st;
                PlanetFactory factory;
                bool paused;
                string resolveError;
                if (!StationRegistry.Resolve(target, out st, out factory, out paused, out resolveError))
                {
                    if (paused) { anyPaused = true; error = resolveError; }
                    else { anyInvalid = true; error = resolveError; }
                    continue;
                }
                targets[target.Key] = new LoadedTarget(target, st, factory);
            }

            if (anyInvalid)
            {
                SetPhase(state, RulePhase.Invalid, error);
                return;
            }
            if (anyPaused)
            {
                SetPhase(state, RulePhase.Paused, error);
                return;
            }

            bool conditionResult;
            string conditionError;
            if (!EvaluateNode(ruleIf.Conditions, targets, out conditionResult, out conditionError))
            {
                SetPhase(state, RulePhase.Invalid, conditionError);
                return;
            }
            state.ConditionTrue = conditionResult;
            if (!conditionResult)
            {
                SetPhase(state, RulePhase.Inactive, Loc.T("条件未满足", "Conditions not met"));
                return;
            }

            int applied = 0;
            string actionError = "";
            if (ruleIf.Actions != null)
            {
                for (int ai = 0; ai < ruleIf.Actions.Count; ai++)
                {
                    RuleAction action = ruleIf.Actions[ai];
                    if (action == null || action.Station == null) continue;
                    LoadedTarget target;
                    if (!targets.TryGetValue(action.Station.Key, out target))
                    {
                        anyInvalid = true;
                        actionError = Loc.T("找不到动作目标物流塔", "Action target station not found");
                        continue;
                    }
                    if (ApplyAction(state, ai, action, target, out actionError))
                    {
                        applied++;
                    }
                    else if (!string.IsNullOrEmpty(actionError))
                    {
                        state.SkippedActions.Add(actionError);
                    }
                }
            }
            state.LastAppliedCount = applied;
            if (applied > 0 || state.SkippedActions.Count == 0)
            {
                SetPhase(state, RulePhase.Active, anyInvalid ? actionError : Loc.T("条件满足，动作已执行", "Conditions met; actions applied"));
            }
            else
            {
                SetPhase(state, RulePhase.Active, Loc.T("条件满足，但部分动作被跳过", "Conditions met; some actions skipped"));
            }
        }

        private void SetPhase(RuleIfRuntimeState state, RulePhase phase, string message)
        {
            RulePhase previous = state.Phase;
            state.Phase = phase;
            state.Message = message ?? "";
            if (previous != phase)
            {
                string ruleName = state.Rule != null && !string.IsNullOrEmpty(state.Rule.Name) ? state.Rule.Name : (state.Rule != null ? state.Rule.Id : "");
                string ifName = state.RuleIf == null ? "" : " / IF #" + state.RuleIf.Sequence;
                string label = PhaseLabel(phase);
                if (phase == RulePhase.Active) LogBuffer.Add("Info", "[Station Logic Rules] " + ruleName + ifName + ": " + label + " - " + state.Message, true);
                else if (phase == RulePhase.Invalid || phase == RulePhase.Paused) LogBuffer.Add("Warning", "[Station Logic Rules] " + ruleName + ifName + ": " + label + " - " + state.Message, true);
            }
        }

        private string PhaseLabel(RulePhase phase)
        {
            switch (phase)
            {
                case RulePhase.Disabled: return Loc.T("已禁用", "Disabled");
                case RulePhase.Paused: return Loc.T("暂停", "Paused");
                case RulePhase.Invalid: return Loc.T("无效", "Invalid");
                case RulePhase.Inactive: return Loc.T("未命中", "Not active");
                case RulePhase.Active: return Loc.T("生效中", "Active");
                default: return Loc.T("未进入存档", "No save loaded");
            }
        }

        private List<StationRef> CollectTargets(RuleIf ruleIf)
        {
            List<StationRef> result = new List<StationRef>();
            CollectNodeTargets(ruleIf.Conditions, result);
            if (ruleIf.Actions != null)
            {
                foreach (RuleAction a in ruleIf.Actions)
                {
                    if (a != null && a.Station != null) result.Add(a.Station);
                }
            }
            return result;
        }

        private void CollectNodeTargets(ConditionNode node, List<StationRef> result)
        {
            if (node == null) return;
            if (node.IsGroup)
            {
                if (node.Children != null)
                {
                    foreach (ConditionNode child in node.Children) CollectNodeTargets(child, result);
                }
            }
            else if (node.Station != null)
            {
                result.Add(node.Station);
            }
        }

        private bool EvaluateNode(ConditionNode node, Dictionary<string, LoadedTarget> targets, out bool result, out string error)
        {
            result = false;
            error = "";
            if (node == null) { error = Loc.T("条件节点为空", "Condition node is null"); return false; }
            if (node.IsGroup)
            {
                if (node.GroupOp == "OR")
                {
                    bool any = false;
                    if (node.Children != null)
                    {
                        foreach (ConditionNode child in node.Children)
                        {
                            bool value;
                            string childError;
                            if (!EvaluateNode(child, targets, out value, out childError)) { error = childError; return false; }
                            any |= value;
                        }
                    }
                    result = any;
                    return true;
                }
                else
                {
                    bool all = true;
                    if (node.Children != null)
                    {
                        foreach (ConditionNode child in node.Children)
                        {
                            bool value;
                            string childError;
                            if (!EvaluateNode(child, targets, out value, out childError)) { error = childError; return false; }
                            all &= value;
                        }
                    }
                    result = all;
                    return true;
                }
            }

            if (node.Station == null) { error = Loc.T("条件缺少物流塔", "Condition has no station"); return false; }
            LoadedTarget target;
            if (!targets.TryGetValue(node.Station.Key, out target))
            {
                error = Loc.T("找不到条件目标物流塔", "Condition target station not found");
                return false;
            }
            StationStore store;
            int index;
            if (!TryFindStore(target.Station, node.ItemId, out store, out index))
            {
                // A missing material slot makes this leaf false, not a paused rule.
                result = false;
                return true;
            }
            result = ComparatorNames.Compare(store.count, node.Comparator, node.Threshold);
            return true;
        }

        private bool ApplyAction(RuleIfRuntimeState state, int actionIndex, RuleAction action, LoadedTarget target, out string error)
        {
            error = "";
            StationComponent station = target.Station;
            StationStore store;
            int index;
            if (!TryFindStore(station, action.ItemId, out store, out index))
            {
                string skipped = Loc.T("动作 #", "Action #") + (actionIndex + 1) + Loc.T(" 跳过：物料不在物流塔中（ID ", " skipped: item not present in station (ID ") + action.ItemId + "）";
                error = skipped;
                LogThrottled(state, actionIndex, skipped);
                return false;
            }

            ELogisticStorage local = store.localLogic;
            ELogisticStorage remote = store.remoteLogic;
            ELogisticStorage requestedLocal, requestedRemote;
            if (action.LocalMode != ModeNames.NoChange)
            {
                if (!ModeNames.TryToGameMode(action.LocalMode, out requestedLocal))
                {
                    error = Loc.T("动作 #", "Action #") + (actionIndex + 1) + Loc.T(" 本地模式无效", " has an invalid local mode");
                    LogThrottled(state, actionIndex, error);
                    return false;
                }
                local = requestedLocal;
            }
            if (station.isStellar && action.RemoteMode != ModeNames.NoChange)
            {
                if (!ModeNames.TryToGameMode(action.RemoteMode, out requestedRemote))
                {
                    error = Loc.T("动作 #", "Action #") + (actionIndex + 1) + Loc.T(" 星际模式无效", " has an invalid remote mode");
                    LogThrottled(state, actionIndex, error);
                    return false;
                }
                remote = requestedRemote;
            }

            if (local == store.localLogic && remote == store.remoteLogic)
            {
                return true;
            }

            if (GameMain.mainPlayer == null)
            {
                error = Loc.T("没有玩家对象，跳过动作 #", "No player object; skipped action #") + (actionIndex + 1);
                LogThrottled(state, actionIndex, error);
                return false;
            }
            PlanetTransport transport = target.Factory == null ? null : target.Factory.transport;
            if (transport == null)
            {
                error = Loc.T("目标物流塔没有行星运输系统", "Target station has no planet transport system");
                LogThrottled(state, actionIndex, error);
                return false;
            }
            try
            {
                ELogisticStorage oldLocal = store.localLogic;
                ELogisticStorage oldRemote = store.remoteLogic;
                transport.SetStationStorage(station.id, index, action.ItemId, store.max, local, remote, GameMain.mainPlayer);
                if (oldLocal != local || oldRemote != remote)
                {
                    string itemName = "";
                    try { ItemProto item = LDB.items.Select(action.ItemId); if (item != null) itemName = item.name; } catch { }
                    string stationLabel = StationRegistry.GetShortLabel(target.Ref);
                    string change = Loc.T("已修改 ", "Changed ") + stationLabel + " / " + itemName +
                                    " [" + Loc.T("本地", "local") + " " + oldLocal + "->" + local +
                                    ", " + Loc.T("星际", "remote") + " " + oldRemote + "->" + remote + "]";
                    LogThrottled(state, actionIndex, change, "Info");
                }
                return true;
            }
            catch (Exception e)
            {
                error = Loc.T("动作 #", "Action #") + (actionIndex + 1) + Loc.T(" 执行异常：", " failed: ") + e.Message;
                LogThrottled(state, actionIndex, error);
                return false;
            }
        }

        private bool TryFindStore(StationComponent station, int itemId, out StationStore store, out int index)
        {
            store = default(StationStore);
            index = -1;
            if (station == null || station.storage == null || itemId <= 0) return false;
            for (int i = 0; i < station.storage.Length; i++)
            {
                if (station.storage[i].itemId == itemId)
                {
                    store = station.storage[i];
                    index = i;
                    return true;
                }
            }
            return false;
        }

        private void LogThrottled(RuleIfRuntimeState state, int actionIndex, string message, string level = "Warning")
        {
            string key = (state == null ? "" : state.Key) + "|" + actionIndex + "|" + message;
            float last;
            float now = Time.unscaledTime;
            if (logTimes.TryGetValue(key, out last) && now - last < 60f) return;
            logTimes[key] = now;
            string name = state == null || state.Rule == null ? "" : state.Rule.Name;
            if (state != null && state.RuleIf != null) name += " / IF #" + state.RuleIf.Sequence;
            LogBuffer.Add(level, "[Station Logic Rules] " + name + ": " + message, true);
        }

        private class LoadedTarget
        {
            public StationRef Ref;
            public StationComponent Station;
            public PlanetFactory Factory;
            public LoadedTarget(StationRef r, StationComponent s, PlanetFactory f) { Ref = r; Station = s; Factory = f; }
        }
    }
}
