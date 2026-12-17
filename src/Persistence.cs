using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using Newtonsoft.Json;

namespace StationLogicRules
{
    public static class ModInfo
    {
        public const string GUID = "top.valiantxaiver.stationlogicrules";
        public const string NAME = "Station Logic Rules";
        public const string NAME_ZH = "物流塔条件规则";
        public const string VERSION = "1.0.3";
    }

    public static class ModPaths
    {
        public static string Root { get { return Path.Combine(Paths.ConfigPath, ModInfo.GUID); } }
        public static string SavesDir { get { return Path.Combine(Root, "saves"); } }

        public static void EnsureDirectories()
        {
            Directory.CreateDirectory(Root);
            Directory.CreateDirectory(SavesDir);
        }

        public static string SanitizeSaveName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "unnamed";
            char[] invalid = Path.GetInvalidFileNameChars();
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (char c in name.Trim())
            {
                sb.Append(invalid.Contains(c) ? '_' : c);
            }
            string s = sb.ToString().Trim().TrimEnd('.');
            if (s.Length == 0) s = "unnamed";
            if (s.Length > 80) s = s.Substring(0, 80);
            return s;
        }

        public static string RulesPath(string saveName)
        {
            return Path.Combine(SavesDir, SanitizeSaveName(saveName) + ".rules.json");
        }

        public static string StationsPath(string saveName)
        {
            return Path.Combine(SavesDir, SanitizeSaveName(saveName) + ".stations.json");
        }

        public static string RulesNameFromFile(string path)
        {
            string file = Path.GetFileName(path);
            const string suffix = ".rules.json";
            if (file.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) return file.Substring(0, file.Length - suffix.Length);
            return file;
        }
    }

    public static class JsonStore
    {
        public static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore,
            ObjectCreationHandling = ObjectCreationHandling.Replace,
            MissingMemberHandling = MissingMemberHandling.Ignore
        };

        public static T Load<T>(string path) where T : class, new()
        {
            try
            {
                if (!File.Exists(path)) return new T();
                string text = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(text)) return new T();
                T value = JsonConvert.DeserializeObject<T>(text, Settings);
                return value ?? new T();
            }
            catch (Exception e)
            {
                Plugin.LogError("Failed to load JSON " + path + ": " + e.Message);
                return new T();
            }
        }

        public static bool Save<T>(string path, T value)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                string text = JsonConvert.SerializeObject(value, Settings);
                File.WriteAllText(path, text);
                return true;
            }
            catch (Exception e)
            {
                Plugin.LogError("Failed to save JSON " + path + ": " + e.Message);
                return false;
            }
        }
    }

    public static class RulesStorage
    {
        public static RulesFile Load(string saveName)
        {
            RulesFile file = JsonStore.Load<RulesFile>(ModPaths.RulesPath(saveName));
            if (file.SchemaVersion < 2)
            {
                Plugin.LogWarning("Ignoring legacy rules file (schemaVersion " + file.SchemaVersion + "); rewrite rules in v1.0.3 or newer.");
                file.Rules = new List<Rule>();
            }
            if (file.Rules == null) file.Rules = new List<Rule>();
            file.SchemaVersion = 2;
            Normalize(file.Rules);
            return file;
        }

        public static bool Save(string saveName, List<Rule> rules)
        {
            ModPaths.EnsureDirectories();
            RulesFile file = new RulesFile { SchemaVersion = 2, Rules = rules ?? new List<Rule>() };
            return JsonStore.Save(ModPaths.RulesPath(saveName), file);
        }

        public static void Normalize(List<Rule> rules)
        {
            if (rules == null) return;
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Rule r in rules)
            {
                if (r == null) continue;
                if (string.IsNullOrEmpty(r.Id))
                {
                    r.Id = Guid.NewGuid().ToString("N");
                }
                while (!seen.Add(r.Id))
                {
                    r.Id = Guid.NewGuid().ToString("N");
                }
                if (r.Ifs == null) r.Ifs = new List<RuleIf>();
                if (r.NextIfSequence < 1) r.NextIfSequence = 1;

                int maxSequence = 0;
                foreach (RuleIf ruleIf in r.Ifs)
                {
                    if (ruleIf == null) continue;
                    if (ruleIf.Sequence > maxSequence) maxSequence = ruleIf.Sequence;
                }
                int next = Math.Max(r.NextIfSequence, maxSequence + 1);
                HashSet<int> used = new HashSet<int>();
                foreach (RuleIf ruleIf in r.Ifs)
                {
                    if (ruleIf == null) continue;
                    if (ruleIf.Conditions == null) ruleIf.Conditions = ConditionNode.CreateGroup("AND");
                    if (ruleIf.Actions == null) ruleIf.Actions = new List<RuleAction>();
                    NormalizeNode(ruleIf.Conditions);
                    if (ruleIf.Sequence <= 0 || used.Contains(ruleIf.Sequence))
                    {
                        while (used.Contains(next)) next++;
                        ruleIf.Sequence = next;
                        next++;
                    }
                    used.Add(ruleIf.Sequence);
                }
                r.NextIfSequence = next;
            }
            for (int i = rules.Count - 1; i >= 0; i--)
            {
                if (rules[i] == null) rules.RemoveAt(i);
            }
        }

        private static void NormalizeNode(ConditionNode node)
        {
            if (node == null) return;
            if (node.Children == null) node.Children = new List<ConditionNode>();
            if (node.IsGroup)
            {
                if (node.GroupOp != "AND" && node.GroupOp != "OR") node.GroupOp = "AND";
                foreach (ConditionNode child in node.Children)
                {
                    NormalizeNode(child);
                }
            }
            else
            {
                if (string.IsNullOrEmpty(node.Kind)) node.Kind = "condition";
                if (!ComparatorNames.IsKnown(node.Comparator)) node.Comparator = ">=";
            }
        }

        public static List<string> ListOtherRuleFiles(string currentSaveName)
        {
            List<string> result = new List<string>();
            try
            {
                if (!Directory.Exists(ModPaths.SavesDir)) return result;
                string current = ModPaths.SanitizeSaveName(currentSaveName);
                foreach (string path in Directory.GetFiles(ModPaths.SavesDir, "*.rules.json"))
                {
                    string name = ModPaths.RulesNameFromFile(path);
                    if (string.Equals(name, current, StringComparison.OrdinalIgnoreCase)) continue;
                    result.Add(path);
                }
            }
            catch (Exception e)
            {
                Plugin.LogError("Failed to list save rule files: " + e.Message);
            }
            result.Sort(StringComparer.OrdinalIgnoreCase);
            return result;
        }

        public static bool CopyRules(string sourcePath, string targetSaveName)
        {
            try
            {
                if (!File.Exists(sourcePath)) return false;
                ModPaths.EnsureDirectories();
                File.Copy(sourcePath, ModPaths.RulesPath(targetSaveName), true);
                return true;
            }
            catch (Exception e)
            {
                Plugin.LogError("Failed to copy rules: " + e.Message);
                return false;
            }
        }
    }

    public static class StationsStorage
    {
        public static StationsFile Load(string saveName)
        {
            StationsFile file = JsonStore.Load<StationsFile>(ModPaths.StationsPath(saveName));
            if (file.Stations == null) file.Stations = new List<StationRef>();
            return file;
        }

        public static bool Save(string saveName, List<StationRef> stations)
        {
            ModPaths.EnsureDirectories();
            StationsFile file = new StationsFile { SaveName = saveName ?? "", Stations = stations ?? new List<StationRef>() };
            return JsonStore.Save(ModPaths.StationsPath(saveName), file);
        }
    }

    public class LogEntry
    {
        public DateTime Time;
        public string Level;
        public string Message;
    }

    public static class LogBuffer
    {
        private static readonly List<LogEntry> entries = new List<LogEntry>();
        public const int MaxEntries = 500;
        private static readonly object sync = new object();

        public static void Add(string level, string message, bool writeToBepInEx = true)
        {
            if (message == null) message = "";
            lock (sync)
            {
                entries.Add(new LogEntry { Time = DateTime.Now, Level = level ?? "Info", Message = message });
                if (entries.Count > MaxEntries) entries.RemoveRange(0, entries.Count - MaxEntries);
            }
            if (writeToBepInEx)
            {
                switch ((level ?? "Info").ToLowerInvariant())
                {
                    case "error": Plugin.LogError(message); break;
                    case "warning": Plugin.LogWarning(message); break;
                    default: Plugin.LogInfo(message); break;
                }
            }
        }

        public static List<LogEntry> Snapshot()
        {
            lock (sync) return new List<LogEntry>(entries);
        }

        public static void Clear()
        {
            lock (sync) entries.Clear();
        }
    }
}
