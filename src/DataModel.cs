using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace StationLogicRules
{
    public static class ModeNames
    {
        public const string NoChange = "NoChange";
        public const string Supply = "Supply";
        public const string Demand = "Demand";
        public const string Storage = "Storage";

        public static readonly string[] All = { NoChange, Supply, Demand, Storage };

        public static bool IsKnown(string mode)
        {
            return All.Contains(mode);
        }

        public static bool TryToGameMode(string mode, out ELogisticStorage result)
        {
            switch (mode)
            {
                case Supply:
                    result = ELogisticStorage.Supply;
                    return true;
                case Demand:
                    result = ELogisticStorage.Demand;
                    return true;
                case Storage:
                    // In DSP, "Storage" / "仓储" is represented by ELogisticStorage.None.
                    result = ELogisticStorage.None;
                    return true;
                default:
                    result = ELogisticStorage.None;
                    return false;
            }
        }
    }

    public static class ComparatorNames
    {
        public static readonly string[] All = { ">", ">=", "<", "<=", "==", "!=" };

        public static bool Compare(long left, string comparator, long right)
        {
            switch (comparator)
            {
                case ">": return left > right;
                case ">=": return left >= right;
                case "<": return left < right;
                case "<=": return left <= right;
                case "==": return left == right;
                case "!=": return left != right;
                default: return false;
            }
        }

        public static bool IsKnown(string comparator)
        {
            return All.Contains(comparator);
        }
    }

    public class StationRef
    {
        [JsonProperty("starId")] public int StarId { get; set; }
        [JsonProperty("starName")] public string StarName { get; set; } = "";
        [JsonProperty("planetId")] public int PlanetId { get; set; }
        [JsonProperty("planetName")] public string PlanetName { get; set; } = "";
        [JsonProperty("isStellar")] public bool IsStellar { get; set; }
        [JsonProperty("localId")] public int LocalId { get; set; }
        [JsonProperty("globalId")] public int GlobalId { get; set; }
        [JsonProperty("entityId")] public int EntityId { get; set; }
        [JsonProperty("name")] public string Name { get; set; } = "";

        [JsonIgnore]
        public string Key
        {
            get
            {
                return IsStellar
                    ? "I:" + PlanetId + ":" + GlobalId
                    : "P:" + PlanetId + ":" + LocalId;
            }
        }

        [JsonIgnore]
        public bool HasIdentity
        {
            get
            {
                if (PlanetId < 0) return false;
                if (IsStellar ? GlobalId <= 0 : LocalId < 0) return false;
                // Local station id / entity id can be 0 in some saves, so null/empty
                // station references are detected by the absence of both a valid
                // entity id and a display name.
                return EntityId > 0 || !string.IsNullOrEmpty(Name);
            }
        }

        public StationRef Clone()
        {
            return new StationRef
            {
                StarId = StarId,
                StarName = StarName ?? "",
                PlanetId = PlanetId,
                PlanetName = PlanetName ?? "",
                IsStellar = IsStellar,
                LocalId = LocalId,
                GlobalId = GlobalId,
                EntityId = EntityId,
                Name = Name ?? ""
            };
        }

        [JsonIgnore]
        public string DisplayName
        {
            get
            {
                string star = string.IsNullOrEmpty(StarName) ? ("Star " + StarId) : StarName;
                string planet = string.IsNullOrEmpty(PlanetName) ? ("Planet " + PlanetId) : PlanetName;
                string station = string.IsNullOrEmpty(Name) ? ("# " + LocalId) : Name;
                return star + " / " + planet + " / " + station + (IsStellar ? " [ILS]" : " [PLS]");
            }
        }

        public override string ToString()
        {
            return DisplayName;
        }
    }

    public class ConditionNode
    {
        [JsonProperty("kind")] public string Kind { get; set; } = "group";
        [JsonProperty("groupOp")] public string GroupOp { get; set; } = "AND";
        [JsonProperty("children")] public List<ConditionNode> Children { get; set; } = new List<ConditionNode>();
        [JsonProperty("station")] public StationRef Station { get; set; }
        [JsonProperty("itemId")] public int ItemId { get; set; }
        [JsonProperty("comparator")] public string Comparator { get; set; } = ">=";
        [JsonProperty("threshold")] public long Threshold { get; set; }

        [JsonIgnore]
        public bool IsGroup { get { return Kind == "group"; } }

        public static ConditionNode CreateGroup(string op)
        {
            return new ConditionNode { Kind = "group", GroupOp = op == "OR" ? "OR" : "AND", Children = new List<ConditionNode>() };
        }

        public static ConditionNode CreateCondition()
        {
            return new ConditionNode
            {
                Kind = "condition",
                Comparator = ">=",
                Threshold = 0,
                Station = null,
                ItemId = 0
            };
        }

        public ConditionNode Clone()
        {
            ConditionNode n = new ConditionNode
            {
                Kind = Kind,
                GroupOp = GroupOp,
                Children = new List<ConditionNode>(),
                Station = Station == null ? null : Station.Clone(),
                ItemId = ItemId,
                Comparator = Comparator,
                Threshold = Threshold
            };
            if (Children != null)
            {
                foreach (ConditionNode child in Children)
                {
                    if (child != null) n.Children.Add(child.Clone());
                }
            }
            return n;
        }
    }

    public class RuleAction
    {
        [JsonProperty("station")] public StationRef Station { get; set; }
        [JsonProperty("itemId")] public int ItemId { get; set; }
        [JsonProperty("localMode")] public string LocalMode { get; set; } = ModeNames.NoChange;
        [JsonProperty("remoteMode")] public string RemoteMode { get; set; } = ModeNames.NoChange;

        public RuleAction Clone()
        {
            return new RuleAction
            {
                Station = Station == null ? null : Station.Clone(),
                ItemId = ItemId,
                LocalMode = LocalMode ?? ModeNames.NoChange,
                RemoteMode = RemoteMode ?? ModeNames.NoChange
            };
        }
    }

    public class RuleIf
    {
        [JsonProperty("sequence")] public int Sequence { get; set; }
        [JsonProperty("enabled")] public bool Enabled { get; set; } = true;
        [JsonProperty("conditions")] public ConditionNode Conditions { get; set; } = ConditionNode.CreateGroup("AND");
        [JsonProperty("actions")] public List<RuleAction> Actions { get; set; } = new List<RuleAction>();

        public RuleIf Clone()
        {
            RuleIf r = new RuleIf
            {
                Sequence = Sequence,
                Enabled = Enabled,
                Conditions = Conditions == null ? ConditionNode.CreateGroup("AND") : Conditions.Clone(),
                Actions = new List<RuleAction>()
            };
            if (Actions != null)
            {
                foreach (RuleAction a in Actions)
                {
                    if (a != null) r.Actions.Add(a.Clone());
                }
            }
            return r;
        }
    }

    public class Rule
    {
        [JsonProperty("id")] public string Id { get; set; } = "";
        [JsonProperty("name")] public string Name { get; set; } = "";
        [JsonProperty("enabled")] public bool Enabled { get; set; } = true;
        [JsonProperty("ifs")] public List<RuleIf> Ifs { get; set; } = new List<RuleIf>();
        [JsonProperty("nextIfSequence")] public int NextIfSequence { get; set; } = 2;

        // Transitional aliases for the current single-IF editor. The full multi-IF
        // editor replaces these in the UI phase. They are never serialized.
        [JsonIgnore]
        public ConditionNode Conditions { get { return PrimaryIf().Conditions; } }
        [JsonIgnore]
        public List<RuleAction> Actions { get { return PrimaryIf().Actions; } }

        private RuleIf PrimaryIf()
        {
            if (Ifs == null) Ifs = new List<RuleIf>();
            if (Ifs.Count == 0)
            {
                int seq = NextIfSequence > 0 ? NextIfSequence : 1;
                Ifs.Add(new RuleIf { Sequence = seq });
                NextIfSequence = seq + 1;
            }
            if (Ifs[0].Conditions == null) Ifs[0].Conditions = ConditionNode.CreateGroup("AND");
            if (Ifs[0].Actions == null) Ifs[0].Actions = new List<RuleAction>();
            return Ifs[0];
        }

        public Rule Clone()
        {
            Rule r = new Rule
            {
                Id = Id,
                Name = Name ?? "",
                Enabled = Enabled,
                Ifs = new List<RuleIf>(),
                NextIfSequence = NextIfSequence
            };
            if (Ifs != null)
            {
                foreach (RuleIf ruleIf in Ifs)
                {
                    if (ruleIf != null) r.Ifs.Add(ruleIf.Clone());
                }
            }
            return r;
        }
    }

    public class RulesFile
    {
        [JsonProperty("schemaVersion")] public int SchemaVersion { get; set; } = 2;
        [JsonProperty("rules")] public List<Rule> Rules { get; set; } = new List<Rule>();
    }

    public class StationsFile
    {
        [JsonProperty("schemaVersion")] public int SchemaVersion { get; set; } = 1;
        [JsonProperty("saveName")] public string SaveName { get; set; } = "";
        [JsonProperty("stations")] public List<StationRef> Stations { get; set; } = new List<StationRef>();
    }

    public static class RuleValidator
    {
        public static bool Validate(Rule rule, out string error)
        {
            error = "";
            if (rule == null) { error = "Rule is null"; return false; }
            if (rule.Ifs == null || rule.Ifs.Count == 0) { error = "At least one IF is required"; return false; }
            for (int i = 0; i < rule.Ifs.Count; i++)
            {
                RuleIf ruleIf = rule.Ifs[i];
                if (ruleIf == null) { error = "IF entry " + (i + 1) + " is null"; return false; }
                if (!ruleIf.Enabled) continue;
                string ifError;
                if (!ValidateIf(ruleIf, out ifError))
                {
                    error = "IF #" + ruleIf.Sequence + ": " + ifError;
                    return false;
                }
            }
            return true;
        }

        public static bool ValidateIf(RuleIf ruleIf, out string error)
        {
            error = "";
            if (ruleIf == null) { error = "IF entry is null"; return false; }
            if (ruleIf.Conditions == null) { error = "Missing conditions"; return false; }
            if (ruleIf.Actions == null || ruleIf.Actions.Count == 0) { error = "At least one action is required"; return false; }

            int leafCount = 0;
            if (!ValidateNode(ruleIf.Conditions, out leafCount, out error)) return false;
            if (leafCount == 0) { error = "At least one condition is required"; return false; }

            for (int i = 0; i < ruleIf.Actions.Count; i++)
            {
                RuleAction a = ruleIf.Actions[i];
                if (a == null) { error = "Action " + (i + 1) + " is null"; return false; }
                if (a.Station == null || !a.Station.HasIdentity) { error = "Action " + (i + 1) + " has no station"; return false; }
                if (a.ItemId <= 0) { error = "Action " + (i + 1) + " has no item"; return false; }
                if (!ModeNames.IsKnown(a.LocalMode)) { error = "Action " + (i + 1) + " has invalid local mode"; return false; }
                if (!ModeNames.IsKnown(a.RemoteMode)) { error = "Action " + (i + 1) + " has invalid remote mode"; return false; }
            }
            return true;
        }

        private static bool ValidateNode(ConditionNode node, out int leafCount, out string error)
        {
            leafCount = 0;
            error = "";
            if (node == null) { error = "Condition node is null"; return false; }
            if (node.IsGroup)
            {
                if (node.GroupOp != "AND" && node.GroupOp != "OR") { error = "Invalid group operation"; return false; }
                if (node.Children == null || node.Children.Count == 0) { error = "Empty condition group"; return false; }
                foreach (ConditionNode child in node.Children)
                {
                    int sub;
                    if (!ValidateNode(child, out sub, out error)) return false;
                    leafCount += sub;
                }
                return true;
            }
            if (node.Kind != "condition") { error = "Unknown condition node kind"; return false; }
            if (node.Station == null || !node.Station.HasIdentity) { error = "Condition has no station"; return false; }
            if (node.ItemId <= 0) { error = "Condition has no item"; return false; }
            if (!ComparatorNames.IsKnown(node.Comparator)) { error = "Condition has invalid comparator"; return false; }
            leafCount = 1;
            return true;
        }
    }
}
