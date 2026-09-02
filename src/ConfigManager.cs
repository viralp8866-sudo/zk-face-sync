using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace ZKFaceSync
{
    public class DeviceConfig
    {
        public string Name { get; set; }
        public string Ip { get; set; }
        public int Port { get; set; }
        public int Password { get; set; }

        public DeviceConfig()
        {
            Name = "Master Time Pro";
            Ip = "10.205.37.19";
            Port = 4370;
            Password = 0;
        }
    }

    public class SyncOptions
    {
        public bool FaceOnly { get; set; }
        public bool Fingerprints { get; set; }
        public bool Attendance { get; set; }
        public bool DeleteTargetUsers { get; set; }

        public SyncOptions()
        {
            FaceOnly = true;
            Fingerprints = false;
            Attendance = false;
            DeleteTargetUsers = false;
        }
    }

    public class AppConfig
    {
        public DeviceConfig Source { get; set; }
        public DeviceConfig Target { get; set; }
        public List<TargetDeviceConfig> Targets { get; set; }
        public SyncOptions Sync { get; set; }

        public AppConfig()
        {
            Source = new DeviceConfig { Name = "Master Time Pro", Ip = "10.205.37.19", Port = 4370, Password = 0 };
            Target = new DeviceConfig { Name = "Cafeteria Counter 1", Ip = "10.205.37.20", Port = 4370, Password = 0 };
            Targets = new List<TargetDeviceConfig>
            {
                new TargetDeviceConfig { Id = "target_1", Name = "Cafeteria Counter 1", Ip = "10.205.37.20", Port = 4370, Password = 0, Enabled = true },
                new TargetDeviceConfig { Id = "target_2", Name = "Cafeteria Counter 2", Ip = "10.205.37.21", Port = 4370, Password = 0, Enabled = false }
            };
            Sync = new SyncOptions();
        }
    }

    public static class ConfigManager
    {
        public static AppConfig Load(string filePath)
        {
            var config = new AppConfig();
            if (!File.Exists(filePath))
            {
                Save(config, filePath);
                return config;
            }

            try
            {
                string text = File.ReadAllText(filePath);

                // Source
                config.Source.Name = ExtractString(text, "source", "name", config.Source.Name);
                config.Source.Ip = ExtractString(text, "source", "ip", config.Source.Ip);
                config.Source.Port = ExtractInt(text, "source", "port", config.Source.Port);
                config.Source.Password = ExtractInt(text, "source", "password", config.Source.Password);

                // Target
                config.Target.Name = ExtractString(text, "target", "name", config.Target.Name);
                config.Target.Ip = ExtractString(text, "target", "ip", config.Target.Ip);
                config.Target.Port = ExtractInt(text, "target", "port", config.Target.Port);
                config.Target.Password = ExtractInt(text, "target", "password", config.Target.Password);

                // Parse Targets array
                var targetsList = ParseTargetsArray(text);
                if (targetsList.Count > 0)
                {
                    config.Targets = targetsList;
                }
                else
                {
                    config.Targets = new List<TargetDeviceConfig>
                    {
                        new TargetDeviceConfig { Id = "target_1", Name = config.Target.Name, Ip = config.Target.Ip, Port = config.Target.Port, Password = config.Target.Password, Enabled = true }
                    };
                }

                // Sync options
                config.Sync.FaceOnly = ExtractBool(text, "sync", "face_only", true);
                config.Sync.Fingerprints = ExtractBool(text, "sync", "fingerprints", false);
                config.Sync.Attendance = ExtractBool(text, "sync", "attendance", false);
                config.Sync.DeleteTargetUsers = ExtractBool(text, "sync", "delete_target_users", false);
            }
            catch (Exception ex)
            {
                Logger.Log("CONFIG", "LOAD", "ERR", 0, "Failed to parse config: " + ex.Message);
            }

            return config;
        }

        public static void Save(AppConfig config, string filePath)
        {
            try
            {
                string dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                var sb = new StringBuilder();
                sb.AppendLine("{");
                sb.AppendLine("  \"source\": {");
                sb.AppendFormat("    \"name\": \"{0}\",\n", config.Source.Name ?? "Master Time Pro");
                sb.AppendFormat("    \"ip\": \"{0}\",\n", config.Source.Ip);
                sb.AppendFormat("    \"port\": {0},\n", config.Source.Port);
                sb.AppendFormat("    \"password\": {0}\n", config.Source.Password);
                sb.AppendLine("  },");

                sb.AppendLine("  \"target\": {");
                sb.AppendFormat("    \"name\": \"{0}\",\n", config.Target.Name ?? "Cafeteria Counter 1");
                sb.AppendFormat("    \"ip\": \"{0}\",\n", config.Target.Ip);
                sb.AppendFormat("    \"port\": {0},\n", config.Target.Port);
                sb.AppendFormat("    \"password\": {0}\n", config.Target.Password);
                sb.AppendLine("  },");

                sb.AppendLine("  \"targets\": [");
                for (int i = 0; i < config.Targets.Count; i++)
                {
                    var t = config.Targets[i];
                    sb.AppendLine("    {");
                    sb.AppendFormat("      \"id\": \"{0}\",\n", t.Id);
                    sb.AppendFormat("      \"name\": \"{0}\",\n", t.Name);
                    sb.AppendFormat("      \"ip\": \"{0}\",\n", t.Ip);
                    sb.AppendFormat("      \"port\": {0},\n", t.Port);
                    sb.AppendFormat("      \"password\": {0},\n", t.Password);
                    sb.AppendFormat("      \"enabled\": {0}\n", t.Enabled ? "true" : "false");
                    sb.Append("    }");
                    if (i < config.Targets.Count - 1) sb.Append(",");
                    sb.AppendLine();
                }
                sb.AppendLine("  ],");

                sb.AppendLine("  \"sync\": {");
                sb.AppendFormat("    \"face_only\": {0},\n", config.Sync.FaceOnly ? "true" : "false");
                sb.AppendFormat("    \"fingerprints\": {0},\n", config.Sync.Fingerprints ? "true" : "false");
                sb.AppendFormat("    \"attendance\": {0},\n", config.Sync.Attendance ? "true" : "false");
                sb.AppendFormat("    \"delete_target_users\": {0}\n", config.Sync.DeleteTargetUsers ? "true" : "false");
                sb.AppendLine("  }");
                sb.AppendLine("}");

                File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Logger.Log("CONFIG", "SAVE", "ERR", 0, "Failed to write config: " + ex.Message);
            }
        }

        private static List<TargetDeviceConfig> ParseTargetsArray(string json)
        {
            var list = new List<TargetDeviceConfig>();
            try
            {
                int start = json.IndexOf("\"targets\"");
                if (start < 0) return list;
                int arrStart = json.IndexOf('[', start);
                int arrEnd = json.IndexOf(']', arrStart);
                if (arrStart < 0 || arrEnd < 0) return list;

                string arrText = json.Substring(arrStart, arrEnd - arrStart + 1);
                var matches = Regex.Matches(arrText, @"\{[^{}]+\}");
                int idx = 1;
                foreach (Match m in matches)
                {
                    string obj = m.Value;
                    var t = new TargetDeviceConfig();
                    t.Id = ExtractSimpleString(obj, "id", "target_" + idx);
                    t.Name = ExtractSimpleString(obj, "name", "Cafeteria " + idx);
                    t.Ip = ExtractSimpleString(obj, "ip", "10.205.37.20");
                    t.Port = ExtractSimpleInt(obj, "port", 4370);
                    t.Password = ExtractSimpleInt(obj, "password", 0);
                    t.Enabled = ExtractSimpleBool(obj, "enabled", true);
                    list.Add(t);
                    idx++;
                }
            }
            catch { }
            return list;
        }

        private static string ExtractSimpleString(string text, string key, string def)
        {
            var m = Regex.Match(text, "\"" + key + "\"\\s*:\\s*\"([^\"]*)\"", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value : def;
        }

        private static int ExtractSimpleInt(string text, string key, int def)
        {
            var m = Regex.Match(text, "\"" + key + "\"\\s*:\\s*(\\d+)", RegexOptions.IgnoreCase);
            if (m.Success) { int val; if (int.TryParse(m.Groups[1].Value, out val)) return val; }
            return def;
        }

        private static bool ExtractSimpleBool(string text, string key, bool def)
        {
            var m = Regex.Match(text, "\"" + key + "\"\\s*:\\s*(true|false)", RegexOptions.IgnoreCase);
            if (m.Success) return m.Groups[1].Value.Equals("true", StringComparison.OrdinalIgnoreCase);
            return def;
        }

        private static string ExtractString(string text, string section, string key, string def)
        {
            string sec = GetSection(text, section);
            if (string.IsNullOrEmpty(sec)) return def;
            return ExtractSimpleString(sec, key, def);
        }

        private static int ExtractInt(string text, string section, string key, int def)
        {
            string sec = GetSection(text, section);
            if (string.IsNullOrEmpty(sec)) return def;
            return ExtractSimpleInt(sec, key, def);
        }

        private static bool ExtractBool(string text, string section, string key, bool def)
        {
            string sec = GetSection(text, section);
            if (string.IsNullOrEmpty(sec)) return def;
            return ExtractSimpleBool(sec, key, def);
        }

        private static string GetSection(string text, string sectionName)
        {
            var m = Regex.Match(text, "\"" + sectionName + "\"\\s*:\\s*\\{([^\\}]*)\\}", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value : "";
        }
    }
}
