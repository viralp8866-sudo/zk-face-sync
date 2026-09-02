using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ZKFaceSync
{
    static class Program
    {
        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int dwProcessId);
        private const int ATTACH_PARENT_PROCESS = -1;

        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length == 0 || (args.Length == 1 && args[0].ToLower() == "--gui"))
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
                return;
            }

            // CLI Headless Mode (Attach to calling terminal output)
            try { AttachConsole(ATTACH_PARENT_PROCESS); } catch { }
            RunCli(args);
        }

        static void RunCli(string[] args)
        {
            Console.WriteLine("===============================================================");
            Console.WriteLine(" ZK FACE DATA SYNC BRIDGE v0.3 (CLI Mode) ");
            Console.WriteLine("===============================================================");

            string configFile = "config.json";
            bool isPreview = false;
            bool isSync = false;
            string exportCsvPath = null;
            string overrideSrcIp = null;
            string overrideTgtIp = null;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].ToLower();
                if (a == "--help" || a == "-h")
                {
                    PrintUsage();
                    return;
                }
                else if (a == "--preview" || a == "-p")
                {
                    isPreview = true;
                }
                else if (a == "--sync" || a == "-s")
                {
                    isSync = true;
                }
                else if (a == "--export-csv" && i + 1 < args.Length)
                {
                    exportCsvPath = args[++i];
                }
                else if (a == "--config" && i + 1 < args.Length)
                {
                    configFile = args[++i];
                }
                else if (a == "--source" && i + 1 < args.Length)
                {
                    overrideSrcIp = args[++i];
                }
                else if (a == "--target" && i + 1 < args.Length)
                {
                    overrideTgtIp = args[++i];
                }
            }

            var config = ConfigManager.Load(configFile);
            if (!string.IsNullOrEmpty(overrideSrcIp)) config.Source.Ip = overrideSrcIp;
            if (!string.IsNullOrEmpty(overrideTgtIp)) config.Target.Ip = overrideTgtIp;

            var stateStore = new StateStore("sync_state.json");
            var engine = new SyncEngine(config, stateStore);

            engine.OnProgress += (cur, tot, msg) =>
            {
                Console.Write(string.Format("\r[*] [{0}/{1}] {2}", cur, tot, msg.PadRight(40)));
            };

            Console.WriteLine(string.Format("Source Device: {0}:{1}", config.Source.Ip, config.Source.Port));
            Console.WriteLine(string.Format("Target Device: {0}:{1}", config.Target.Ip, config.Target.Port));
            Console.WriteLine("---------------------------------------------------------------");

            using (var srcDev = new ZKDevice())
            using (var tgtDev = new ZKDevice())
            {
                int err;
                string errMsg;

                Console.WriteLine("[*] Connecting to Source Device...");
                if (!srcDev.Connect(config.Source.Ip, config.Source.Port, config.Source.Password, out err, out errMsg))
                {
                    Console.WriteLine(string.Format("\n[!] SOURCE CONNECTION FAILED: {0}", errMsg));
                    return;
                }
                Console.WriteLine("[+] Source Device CONNECTED.");

                Console.WriteLine("[*] Connecting to Target Device...");
                if (!tgtDev.Connect(config.Target.Ip, config.Target.Port, config.Target.Password, out err, out errMsg))
                {
                    Console.WriteLine(string.Format("\n[!] TARGET CONNECTION FAILED: {0}", errMsg));
                    return;
                }
                Console.WriteLine("[+] Target Device CONNECTED.");

                DeviceCapacityInfo cap;
                if (tgtDev.GetDeviceCapacity(out cap, out errMsg))
                {
                    Console.WriteLine(string.Format("[i] Target Storage: {0}/{1} Users | {2}/{3} Faces ({4}% Used)",
                        cap.UserCount, cap.MaxUserCount, cap.FaceCount, cap.MaxFaceCount, cap.FacePercentage));
                }

                List<SyncPlanItem> plan;
                Dictionary<string, UserRecord> userCache;
                SyncSummary summary;
                string previewErr;

                Console.WriteLine("\n[*] Generating Sync Preview & Delta Analysis...");
                bool ok = engine.GeneratePreview(srcDev, tgtDev, out plan, out userCache, out summary, out previewErr);
                Console.WriteLine();

                if (!ok)
                {
                    Console.WriteLine(string.Format("[!] Preview generation failed: {0}", previewErr));
                    return;
                }

                Console.WriteLine("---------------------------------------------------------------");
                Console.WriteLine(string.Format("PREVIEW SUMMARY:\n  Source Users: {0} (Faces: {1})\n  Target Users: {2} (Faces: {3})\n  New Users to Create: {4}\n  Face Updates: {5}\n  Profile Updates: {6}\n  Skipped: {7}",
                    summary.SourceUserCount, summary.SourceFaceCount, summary.TargetUserCount, summary.TargetFaceCount,
                    summary.NewUsers, summary.UpdatedFaces, summary.UpdatedProfiles, summary.Skipped));
                Console.WriteLine("---------------------------------------------------------------");

                // Print plan details
                foreach (var item in plan)
                {
                    if (item.Action != ActionType.SkipUnchanged)
                    {
                        Console.WriteLine(string.Format("  User {0,-8} | {1,-18} | Source Face: {2,-5} | Action: {3}",
                            item.EnrollNumber, item.Name, item.SourceHasFace ? "YES" : "NO", item.ActionDescription));
                    }
                }

                if (!string.IsNullOrEmpty(exportCsvPath))
                {
                    SyncEngine.ExportToCsv(plan, exportCsvPath);
                    Console.WriteLine(string.Format("[+] Exported CSV to: {0}", exportCsvPath));
                }

                if (isSync)
                {
                    Console.WriteLine("\n[*] Executing Synchronization & Post-Upload Verification...");
                    SyncSummary finalSum;
                    engine.ExecuteSync(plan, srcDev, tgtDev, userCache, out finalSum);
                    Console.WriteLine();

                    Console.WriteLine("---------------------------------------------------------------");
                    Console.WriteLine(string.Format("SYNC EXECUTION FINISHED:\n  Transferred: {0}\n  Verified on Target: {1}\n  New Users Created: {2}\n  Face Updates: {3}\n  Skipped: {4}\n  Errors: {5}",
                        finalSum.Transferred, finalSum.VerifiedCount, finalSum.NewUsers, finalSum.UpdatedFaces, finalSum.Skipped, finalSum.Errors));
                    Console.WriteLine("===============================================================");
                }
                else if (!isPreview && string.IsNullOrEmpty(exportCsvPath))
                {
                    Console.WriteLine("\n[i] Run with --sync to apply these changes, or launch GUI without arguments.");
                }
            }
        }

        static void PrintUsage()
        {
            Console.WriteLine("Usage:");
            Console.WriteLine("  ZKFaceSync.exe                            (Launch GUI Mode)");
            Console.WriteLine("  ZKFaceSync.exe --preview                  (Dry-Run CLI Preview)");
            Console.WriteLine("  ZKFaceSync.exe --sync                     (Execute CLI Sync)");
            Console.WriteLine("  ZKFaceSync.exe --export-csv <file.csv>    (Export to CSV Spreadsheet)");
            Console.WriteLine("  ZKFaceSync.exe --source <IP> --target <IP> --sync");
        }
    }
}
