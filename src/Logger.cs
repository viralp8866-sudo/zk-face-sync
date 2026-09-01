using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ZKFaceSync
{
    public static class Logger
    {
        private static readonly object _lock = new object();
        private static string _logFilePath = "logs\\sync.log";

        public static event Action<string> OnLogMessage;

        public static void SetLogPath(string path)
        {
            _logFilePath = path;
        }

        public static void Log(string sourceIp, string targetIp, string operation, string userId, string result, int errorCode, string details)
        {
            string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            string line = string.Format("{0} | {1,-15} | {2,-15} | {3,-15} | {4,-10} | {5,-7} | CODE:{6,-3} | {7}",
                timestamp, sourceIp, targetIp, operation, userId, result, errorCode, details);

            lock (_lock)
            {
                try
                {
                    string dir = Path.GetDirectoryName(_logFilePath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                        Directory.CreateDirectory(dir);

                    File.AppendAllText(_logFilePath, line + Environment.NewLine);
                }
                catch { }
            }

            if (OnLogMessage != null)
            {
                try
                {
                    OnLogMessage(line);
                }
                catch { }
            }
        }

        public static void Log(string operation, string userId, string result, int errorCode, string details)
        {
            Log("-", "-", operation, userId, result, errorCode, details);
        }

        public static void Info(string message)
        {
            Log("-", "-", "INFO", "-", "OK", 0, message);
        }

        public static void Error(string message, int errorCode = 0)
        {
            Log("-", "-", "ERROR", "-", "FAILED", errorCode, message);
        }

        public static string SaveDryRunReport(string sourceIp, string targetIp, List<SyncPlanItem> plan, SyncSummary summary)
        {
            try
            {
                string dir = "logs";
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                string ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string fileTimestamped = Path.Combine(dir, string.Format("dry_run_{0}.log", ts));
                string fileLatest = Path.Combine(dir, "dry_run_latest.log");

                var sb = new StringBuilder();
                sb.AppendLine("=========================================================================================");
                sb.AppendLine(" ZK FACE DATA SYNC BRIDGE v0.2 - DRY RUN AUDIT REPORT");
                sb.AppendLine("=========================================================================================");
                sb.AppendFormat("Generated At:       {0}\n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                sb.AppendFormat("Source Device:      {0}\n", sourceIp);
                sb.AppendFormat("Target Device:      {0}\n", targetIp);
                sb.AppendLine("-----------------------------------------------------------------------------------------");
                sb.AppendLine("SUMMARY STATS:");
                sb.AppendFormat("  • Source Users Total:         {0}\n", summary.SourceUserCount);
                sb.AppendFormat("  • Source Face Templates:      {0}\n", summary.SourceFaceCount);
                sb.AppendFormat("  • Target Machine Users:       {0}\n", summary.TargetUserCount);
                sb.AppendFormat("  • Target Face Templates:      {0}\n", summary.TargetFaceCount);
                sb.AppendFormat("  • NEW USERS (Not in Target):  {0}\n", summary.NewUsers);
                sb.AppendFormat("  • FACE UPDATES (Delta):       {0}\n", summary.UpdatedFaces);
                sb.AppendFormat("  • PROFILE UPDATES (Name):     {0}\n", summary.UpdatedProfiles);
                sb.AppendFormat("  • ALREADY MATCHED (Skipped):  {0}\n", summary.Skipped);
                sb.AppendFormat("  • TOTAL SELECTED FOR UPLOAD:  {0}\n", summary.SelectedCount);
                sb.AppendLine("-----------------------------------------------------------------------------------------");
                sb.AppendLine("ITEMIZED DETAILS:");
                sb.AppendLine(string.Format("{0,-6} | {1,-10} | {2,-20} | {3,-12} | {4,-18} | {5}",
                    "UPLOAD", "USER ID", "NAME", "SRC FACE", "TARGET STATUS", "RECOMMENDED ACTION"));
                sb.AppendLine(new string('-', 95));

                int errCount = 0;
                foreach (var item in plan)
                {
                    string srcFace = item.SourceHasFace ? string.Format("YES ({0}b)", item.SourceFaceLength) : "NO";
                    string tgtStatus = !item.TargetExists ? "NOT IN TARGET" : (item.TargetHasFace ? string.Format("PRESENT ({0}b)", item.TargetFaceLength) : "MISSING FACE");
                    string uploadFlag = item.IsSelected ? "[YES]" : "[ - ]";

                    sb.AppendLine(string.Format("{0,-6} | {1,-10} | {2,-20} | {3,-12} | {4,-18} | {5}",
                        uploadFlag, item.EnrollNumber, item.Name, srcFace, tgtStatus, item.ActionDescription));

                    if (item.Status == SyncItemStatus.Failed || !string.IsNullOrEmpty(item.ResultDetails))
                    {
                        errCount++;
                    }
                }

                sb.AppendLine("=========================================================================================");
                sb.AppendFormat("End of Dry Run Audit. Total Items: {0}.\n", plan.Count);
                sb.AppendLine("=========================================================================================");

                string content = sb.ToString();
                File.WriteAllText(fileTimestamped, content, Encoding.UTF8);
                File.WriteAllText(fileLatest, content, Encoding.UTF8);

                Info(string.Format("Dry Run log saved to: {0} and {1}", fileTimestamped, fileLatest));
                return fileTimestamped;
            }
            catch (Exception ex)
            {
                Error("Failed to write dry run report: " + ex.Message);
                return "";
            }
        }
    }
}
