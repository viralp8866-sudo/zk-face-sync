using System;
using System.IO;
using System.Text.RegularExpressions;

namespace ZKFaceSync
{
    public class DeviceConfig
    {
        public string Ip { get; set; }
        public int Port { get; set; }
        public int Password { get; set; }

        public DeviceConfig()
        {
            Ip = "127.0.0.1";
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
        public SyncOptions Sync { get; set; }

        public AppConfig()
        {
            Source = new DeviceConfig { Ip = "10.205.37.19", Port = 4370, Password = 0 };
            Target = new DeviceConfig { Ip = "10.205.37.20", Port = 4370, Password = 0 };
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
                
                // Parse Source
                config.Source.Ip = ExtractString(text, "source", "ip", config.Source.Ip);
                config.Source.Port = ExtractInt(text, "source", "port", config.Source.Port);
                config.Source.Password = ExtractInt(text, "source", "password", config.Source.Password);

                // Parse Target
                config.Target.Ip = ExtractString(text, "target", "ip", config.Target.Ip);
                config.Target.Port = ExtractInt(text, "target", "port", config.Target.Port);
                config.Target.Password = ExtractInt(text, "target", "password", config.Target.Password);

                // Parse Sync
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

                string json = string.Format(
@"{{
  ""source"": {{
    ""ip"": ""{0}"",
    ""port"": {1},
    ""password"": {2}
  }},
  ""target"": {{
    ""ip"": ""{3}"",
    ""port"": {4},
    ""password"": {5}
  }},
  ""sync"": {{
    ""face_only"": {6},
    ""fingerprints"": {7},
    ""attendance"": {8},
    ""delete_target_users"": {9}
  }}
}}",
                    config.Source.Ip, config.Source.Port, config.Source.Password,
                    config.Target.Ip, config.Target.Port, config.Target.Password,
                    config.Sync.FaceOnly.ToString().ToLower(),
                    config.Sync.Fingerprints.ToString().ToLower(),
                    config.Sync.Attendance.ToString().ToLower(),
                    config.Sync.DeleteTargetUsers.ToString().ToLower()
                );

                File.WriteAllText(filePath, json);
            }
            catch (Exception ex)
            {
                Logger.Log("CONFIG", "SAVE", "ERR", 0, "Failed to save config: " + ex.Message);
            }
        }

        private static string ExtractSection(string json, string sectionName)
        {
            var match = Regex.Match(json, "\"" + sectionName + "\"\\s*:\\s*\\{([^\\}]+)\\}", RegexOptions.IgnoreCase);
            return match.Success ? match.Groups[1].Value : "";
        }

        private static string ExtractString(string json, string section, string key, string defaultVal)
        {
            string sec = ExtractSection(json, section);
            if (string.IsNullOrEmpty(sec)) sec = json;
            var match = Regex.Match(sec, "\"" + key + "\"\\s*:\\s*\"([^\"]*)\"", RegexOptions.IgnoreCase);
            return match.Success ? match.Groups[1].Value : defaultVal;
        }

        private static int ExtractInt(string json, string section, string key, int defaultVal)
        {
            string sec = ExtractSection(json, section);
            if (string.IsNullOrEmpty(sec)) sec = json;
            var match = Regex.Match(sec, "\"" + key + "\"\\s*:\\s*([0-9]+)", RegexOptions.IgnoreCase);
            if (match.Success)
            {
                int val;
                if (int.TryParse(match.Groups[1].Value, out val)) return val;
            }
            return defaultVal;
        }

        private static bool ExtractBool(string json, string section, string key, bool defaultVal)
        {
            string sec = ExtractSection(json, section);
            if (string.IsNullOrEmpty(sec)) sec = json;
            var match = Regex.Match(sec, "\"" + key + "\"\\s*:\\s*(true|false)", RegexOptions.IgnoreCase);
            if (match.Success)
            {
                return match.Groups[1].Value.ToLower() == "true";
            }
            return defaultVal;
        }
    }
}
