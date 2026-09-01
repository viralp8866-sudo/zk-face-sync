using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace ZKFaceSync
{
    public class UserSyncState
    {
        public string UserId { get; set; }
        public string SourceDevice { get; set; }
        public string LastSync { get; set; }
        public string SyncStatus { get; set; }
        public string FaceHash { get; set; }
        public string LastError { get; set; }

        public UserSyncState()
        {
            UserId = "";
            SourceDevice = "";
            LastSync = "";
            SyncStatus = "None";
            FaceHash = "";
            LastError = "";
        }
    }

    public class StateStore
    {
        private readonly string _filePath;
        private readonly Dictionary<string, UserSyncState> _states = new Dictionary<string, UserSyncState>();
        private readonly object _lock = new object();

        public StateStore(string filePath = "sync_state.json")
        {
            _filePath = filePath;
            Load();
        }

        public UserSyncState GetState(string userId)
        {
            lock (_lock)
            {
                UserSyncState state;
                if (_states.TryGetValue(userId, out state))
                    return state;
                return null;
            }
        }

        public void SetState(string userId, string sourceDevice, string status, string faceHash, string lastError = "")
        {
            lock (_lock)
            {
                UserSyncState state;
                if (!_states.TryGetValue(userId, out state))
                {
                    state = new UserSyncState { UserId = userId };
                    _states[userId] = state;
                }

                state.SourceDevice = sourceDevice;
                state.LastSync = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                state.SyncStatus = status;
                state.FaceHash = faceHash ?? "";
                state.LastError = lastError ?? "";
            }
        }

        public void Save()
        {
            lock (_lock)
            {
                try
                {
                    var sb = new StringBuilder();
                    sb.AppendLine("{");
                    sb.AppendLine("  \"users\": {");
                    int i = 0;
                    foreach (var kvp in _states)
                    {
                        var u = kvp.Value;
                        sb.AppendFormat("    \"{0}\": {{\n", kvp.Key);
                        sb.AppendFormat("      \"user_id\": \"{0}\",\n", Escape(u.UserId));
                        sb.AppendFormat("      \"source_device\": \"{0}\",\n", Escape(u.SourceDevice));
                        sb.AppendFormat("      \"last_sync\": \"{0}\",\n", Escape(u.LastSync));
                        sb.AppendFormat("      \"sync_status\": \"{0}\",\n", Escape(u.SyncStatus));
                        sb.AppendFormat("      \"face_hash\": \"{0}\",\n", Escape(u.FaceHash));
                        sb.AppendFormat("      \"last_error\": \"{0}\"\n", Escape(u.LastError));
                        sb.Append("    }");
                        if (++i < _states.Count) sb.Append(",");
                        sb.AppendLine();
                    }
                    sb.AppendLine("  }");
                    sb.AppendLine("}");

                    string dir = Path.GetDirectoryName(_filePath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                        Directory.CreateDirectory(dir);

                    File.WriteAllText(_filePath, sb.ToString());
                }
                catch (Exception ex)
                {
                    Logger.Log("STATE", "SAVE", "ERR", 0, "Failed to save state store: " + ex.Message);
                }
            }
        }

        private void Load()
        {
            lock (_lock)
            {
                if (!File.Exists(_filePath)) return;

                try
                {
                    string text = File.ReadAllText(_filePath);
                    var matches = Regex.Matches(text, "\"([^\"]+)\"\\s*:\\s*\\{([^\\}]+)\\}");
                    foreach (Match m in matches)
                    {
                        string id = m.Groups[1].Value;
                        if (id == "users") continue;
                        string block = m.Groups[2].Value;

                        var state = new UserSyncState
                        {
                            UserId = id,
                            SourceDevice = ExtractVal(block, "source_device"),
                            LastSync = ExtractVal(block, "last_sync"),
                            SyncStatus = ExtractVal(block, "sync_status"),
                            FaceHash = ExtractVal(block, "face_hash"),
                            LastError = ExtractVal(block, "last_error")
                        };
                        _states[id] = state;
                    }
                }
                catch (Exception ex)
                {
                    Logger.Log("STATE", "LOAD", "ERR", 0, "Failed to load state store: " + ex.Message);
                }
            }
        }

        private static string ExtractVal(string block, string key)
        {
            var m = Regex.Match(block, "\"" + key + "\"\\s*:\\s*\"([^\"]*)\"");
            return m.Success ? m.Groups[1].Value : "";
        }

        private static string Escape(string val)
        {
            if (val == null) return "";
            return val.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        public static string ComputeSha256(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            using (var sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
                var sb = new StringBuilder();
                foreach (byte b in bytes) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
