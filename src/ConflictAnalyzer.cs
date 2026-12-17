using System;
using System.Collections.Generic;
using System.Linq;

namespace StationLogicRules
{
    public class ConflictWriter
    {
        public int RuleIndex;
        public string RuleName;
        public string RuleId;
        public bool RuleEnabled;
        public string IfKey;
        public int IfSequence;
        public int IfIndex;
        public bool IfEnabled;
        public bool ConditionTrue;
        public int ActionIndex;
        public string Mode;
        public string TargetField; // Local or Remote
        public StationRef Station;
        public int ItemId;
    }

    public class ConflictReport
    {
        public string Key;
        public StationRef Station;
        public string StationLabel;
        public int ItemId;
        public string Field;
        public bool IsConflict;
        public bool HasActiveOverlap;
        public List<ConflictWriter> Writers = new List<ConflictWriter>();
    }

    public static class ConflictAnalyzer
    {
        public static List<ConflictReport> Analyze(RuleEngine engine)
        {
            List<ConflictReport> result = new List<ConflictReport>();
            if (engine == null) return result;
            IReadOnlyList<RuleIfRuntimeState> states = engine.States;
            List<ConflictWriter> allWriters = new List<ConflictWriter>();

            foreach (RuleIfRuntimeState state in states)
            {
                if (state == null || state.Rule == null || state.RuleIf == null || state.RuleIf.Actions == null) continue;
                for (int ai = 0; ai < state.RuleIf.Actions.Count; ai++)
                {
                    RuleAction action = state.RuleIf.Actions[ai];
                    if (action == null || action.Station == null || action.ItemId <= 0) continue;
                    if (!ModeNames.IsKnown(action.LocalMode) || !ModeNames.IsKnown(action.RemoteMode)) continue;

                    if (action.LocalMode != ModeNames.NoChange)
                    {
                        allWriters.Add(MakeWriter(state, ai, action, "Local", action.LocalMode));
                    }
                    if (action.Station.IsStellar && action.RemoteMode != ModeNames.NoChange)
                    {
                        allWriters.Add(MakeWriter(state, ai, action, "Remote", action.RemoteMode));
                    }
                }
            }

            foreach (IGrouping<string, ConflictWriter> group in allWriters.GroupBy(w => w.Station.Key + "|" + w.ItemId + "|" + w.TargetField))
            {
                List<ConflictWriter> writers = group.ToList();
                if (writers.Count < 2) continue;
                ConflictReport report = new ConflictReport
                {
                    Key = group.Key,
                    Station = writers[0].Station,
                    StationLabel = StationRegistry.GetDisplayName(writers[0].Station),
                    ItemId = writers[0].ItemId,
                    Field = writers[0].TargetField,
                    Writers = writers
                };
                HashSet<string> modes = new HashSet<string>();
                foreach (ConflictWriter w in writers)
                {
                    modes.Add(w.Mode);
                }
                report.IsConflict = modes.Count > 1;
                // "Active overlap" means at least two currently-satisfied enabled
                // IF blocks write this field, not just one.
                report.HasActiveOverlap = writers.Count(w => w.RuleEnabled && w.IfEnabled && w.ConditionTrue) >= 2;
                result.Add(report);
            }

            result.Sort((a, b) =>
            {
                int c = string.Compare(a.StationLabel, b.StationLabel, StringComparison.CurrentCulture);
                if (c != 0) return c;
                c = a.ItemId.CompareTo(b.ItemId);
                if (c != 0) return c;
                return string.Compare(a.Field, b.Field, StringComparison.Ordinal);
            });
            return result;
        }

        private static ConflictWriter MakeWriter(RuleIfRuntimeState state, int actionIndex, RuleAction action, string field, string mode)
        {
            Rule rule = state.Rule;
            RuleIf ruleIf = state.RuleIf;
            return new ConflictWriter
            {
                RuleIndex = state.RuleIndex,
                RuleName = rule.Name,
                RuleId = rule.Id,
                RuleEnabled = rule.Enabled,
                IfKey = state.Key,
                IfSequence = ruleIf.Sequence,
                IfIndex = state.IfIndex,
                IfEnabled = ruleIf.Enabled,
                ConditionTrue = rule.Enabled && ruleIf.Enabled && state.ConditionTrue,
                ActionIndex = actionIndex,
                Mode = mode,
                TargetField = field,
                Station = action.Station,
                ItemId = action.ItemId
            };
        }
    }
}
