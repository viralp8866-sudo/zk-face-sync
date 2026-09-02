using System;
using System.Collections.Generic;

namespace ZKFaceSync
{
    public class SyncEngine
    {
        private readonly AppConfig _config;
        private readonly StateStore _stateStore;

        public event Action<int, int, string> OnProgress;
        public event Action<SyncPlanItem, SyncSummary, int, int> OnItemEvaluated;

        public SyncEngine(AppConfig config, StateStore stateStore)
        {
            _config = config;
            _stateStore = stateStore;
        }

        public bool GeneratePreview(
            ZKDevice sourceDevice,
            ZKDevice targetDevice,
            out List<SyncPlanItem> planItems,
            out Dictionary<string, UserRecord> sourceUserCache,
            out SyncSummary summary,
            out string errorMessage)
        {
            planItems = new List<SyncPlanItem>();
            sourceUserCache = new Dictionary<string, UserRecord>();
            summary = new SyncSummary();
            errorMessage = "";

            Logger.Info("Starting Preview Analysis and Target Machine Comparison...");

            // 1. Fetch Source Users
            Dictionary<string, UserRecord> sourceUsers;
            string srcErr;
            if (!sourceDevice.ReadAllUsers(out sourceUsers, out srcErr))
            {
                errorMessage = "Failed to read source users: " + srcErr;
                Logger.Error(errorMessage);
                return false;
            }

            sourceUserCache = sourceUsers;
            summary.SourceUserCount = sourceUsers.Count;
            Logger.Info(string.Format("Source Device: {0} users loaded into memory.", sourceUsers.Count));

            // 2. Fetch Target Users
            Dictionary<string, UserRecord> targetUsers;
            string tgtErr;
            if (!targetDevice.ReadAllUsers(out targetUsers, out tgtErr))
            {
                errorMessage = "Failed to read target users: " + tgtErr;
                Logger.Error(errorMessage);
                return false;
            }

            summary.TargetUserCount = targetUsers.Count;
            Logger.Info(string.Format("Target Device: {0} users loaded into memory.", targetUsers.Count));

            // 3. Fast Bulk Ingestion Check (Safe single-packet read if firmware supported)
            Dictionary<string, string> srcBulkFaces;
            string srcBulkInfo;
            bool srcHasBulk = sourceDevice.ReadFaceTemplatesBulk(out srcBulkFaces, out srcBulkInfo);
            if (srcHasBulk) Logger.Info("[Source Device] " + srcBulkInfo);

            Dictionary<string, string> tgtBulkFaces;
            string tgtBulkInfo;
            bool tgtHasBulk = targetDevice.ReadFaceTemplatesBulk(out tgtBulkFaces, out tgtBulkInfo);
            if (tgtHasBulk) Logger.Info("[Target Device] " + tgtBulkInfo);

            // 4. Compare Both Devices & Inspect Face Templates with Protection
            int current = 0;
            int total = sourceUsers.Count;

            foreach (var kvp in sourceUsers)
            {
                current++;
                var srcUser = kvp.Value;

                // Step A: Inspect Source Face Template (Fast Cache or Safe Paced Read)
                string faceTmp = "";
                int faceLen = 0;
                bool srcHasFace = false;

                if (srcHasBulk && srcBulkFaces.TryGetValue(srcUser.EnrollNumber, out faceTmp))
                {
                    srcHasFace = !string.IsNullOrEmpty(faceTmp);
                    faceLen = srcHasFace ? faceTmp.Length : 0;
                }
                else
                {
                    int errCode;
                    srcHasFace = sourceDevice.ReadFaceTemplate(srcUser.EnrollNumber, 50, out faceTmp, out faceLen, out errCode);
                    // Safe 1ms yield to prevent socket buffer exhaustion on embedded ARM/MIPS CPU
                    System.Threading.Thread.Sleep(1);
                }

                if (srcHasFace && faceLen > 0 && !string.IsNullOrEmpty(faceTmp))
                {
                    srcUser.HasFace = true;
                    srcUser.FaceTemplate = faceTmp;
                    srcUser.FaceLength = faceLen;
                    srcUser.FaceHash = StateStore.ComputeSha256(faceTmp);
                    summary.SourceFaceCount++;
                }

                // Step B: Compare with Target Machine
                var plan = new SyncPlanItem
                {
                    EnrollNumber = srcUser.EnrollNumber,
                    Name = srcUser.Name,
                    SourceHasFace = srcUser.HasFace,
                    SourceFaceLength = srcUser.FaceLength
                };

                UserRecord tgtUser;
                bool existsOnTarget = targetUsers.TryGetValue(srcUser.EnrollNumber, out tgtUser);
                plan.TargetExists = existsOnTarget;

                if (!existsOnTarget)
                {
                    // USER IS NEW (Not present in target machine)
                    plan.IsSelected = true;
                    plan.TargetHasFace = false;
                    plan.TargetFaceLength = 0;

                    if (srcUser.HasFace)
                    {
                        plan.Action = ActionType.CreateAndFace;
                        plan.ActionDescription = "NEW USER -> CREATE + WRITE FACE";
                        summary.NewUsers++;
                    }
                    else
                    {
                        plan.Action = ActionType.CreateAndFace;
                        plan.ActionDescription = "NEW USER -> CREATE (No Face Data)";
                        summary.NewUsers++;
                    }
                }
                else
                {
                    // USER ALREADY EXISTS IN TARGET MACHINE -> Compare Face & Profile
                    string tgtFaceTmp = "";
                    int tgtFaceLen = 0;
                    bool tgtHasFace = false;

                    if (tgtHasBulk && tgtBulkFaces.TryGetValue(tgtUser.EnrollNumber, out tgtFaceTmp))
                    {
                        tgtHasFace = !string.IsNullOrEmpty(tgtFaceTmp);
                        tgtFaceLen = tgtHasFace ? tgtFaceTmp.Length : 0;
                    }
                    else
                    {
                        int tgtErrCode;
                        tgtHasFace = targetDevice.ReadFaceTemplate(tgtUser.EnrollNumber, 50, out tgtFaceTmp, out tgtFaceLen, out tgtErrCode);
                        System.Threading.Thread.Sleep(1);
                    }

                    plan.TargetHasFace = tgtHasFace;
                    plan.TargetFaceLength = tgtFaceLen;
                    string tgtFaceHash = tgtHasFace ? StateStore.ComputeSha256(tgtFaceTmp) : "";

                    if (tgtHasFace) summary.TargetFaceCount++;

                    if (srcUser.HasFace)
                    {
                        if (!tgtHasFace)
                        {
                            // Target exists, but target has NO face data
                            plan.IsSelected = true;
                            plan.FaceChanged = true;
                            plan.Action = ActionType.UpdateFace;
                            plan.ActionDescription = "TARGET MISSING FACE -> WRITE FACE";
                            summary.UpdatedFaces++;
                        }
                        else if (tgtFaceHash != srcUser.FaceHash)
                        {
                            // Target has face, but different template
                            plan.IsSelected = true;
                            plan.FaceChanged = true;
                            plan.Action = ActionType.UpdateFace;
                            plan.ActionDescription = "FACE CHANGED -> UPDATE FACE TEMPLATE";
                            summary.UpdatedFaces++;
                        }
                        else if (tgtUser.Name != srcUser.Name || tgtUser.Enabled != srcUser.Enabled)
                        {
                            // Profile differs
                            plan.IsSelected = true;
                            plan.ProfileChanged = true;
                            plan.Action = ActionType.UpdateProfile;
                            plan.ActionDescription = "UPDATE PROFILE (Name/Status delta)";
                            summary.UpdatedProfiles++;
                        }
                        else
                        {
                            // Already fully matched on target
                            plan.IsSelected = false;
                            plan.Action = ActionType.SkipUnchanged;
                            plan.ActionDescription = "ALREADY MATCHED (Face & Profile identical)";
                            summary.Skipped++;
                        }
                    }
                    else
                    {
                        // Source has no face template
                        if (tgtUser.Name != srcUser.Name || tgtUser.Enabled != srcUser.Enabled)
                        {
                            plan.IsSelected = true;
                            plan.ProfileChanged = true;
                            plan.Action = ActionType.UpdateProfile;
                            plan.ActionDescription = "UPDATE PROFILE ONLY";
                            summary.UpdatedProfiles++;
                        }
                        else
                        {
                            plan.IsSelected = false;
                            plan.Action = ActionType.SkipUnchanged;
                            plan.ActionDescription = "ALREADY MATCHED (No face on source)";
                            summary.Skipped++;
                        }
                    }
                }

                if (plan.IsSelected) summary.SelectedCount++;
                planItems.Add(plan);

                // Step C: Real-time UI progress and streaming callback
                string statusMsg = string.Format("Comparing [{0}/{1}] ID: {2} | Name: {3} | Src Face: {4} | Target: {5}",
                    current, total, srcUser.EnrollNumber, srcUser.Name,
                    srcUser.HasFace ? "YES" : "NO",
                    !existsOnTarget ? "NEW (NOT IN TARGET)" : (plan.TargetHasFace ? "HAS FACE" : "NO FACE"));

                if (OnProgress != null)
                {
                    OnProgress(current, total, statusMsg);
                }

                if (OnItemEvaluated != null)
                {
                    OnItemEvaluated(plan, summary, current, total);
                }

                Logger.Log("SCAN", srcUser.EnrollNumber, srcUser.HasFace ? "SRC_FACE_YES" : "SRC_FACE_NO", 0,
                    string.Format("Name: '{0}' | Target Exists: {1} | Action: {2}",
                        srcUser.Name,
                        existsOnTarget ? (plan.TargetHasFace ? "EXISTS_WITH_FACE" : "EXISTS_NO_FACE") : "NOT_PRESENT",
                        plan.ActionDescription));
            }

            Logger.Info(string.Format("Preview Complete! Source: {0} (Faces: {1}) | Target: {2} | New Users: {3} | Face Updates: {4} | Skipped: {5}",
                summary.SourceUserCount, summary.SourceFaceCount, summary.TargetUserCount, summary.NewUsers, summary.UpdatedFaces, summary.Skipped));

            // Save Dry Run Audit Report to disk for post-run review
            Logger.SaveDryRunReport(sourceDevice.Ip, targetDevice.Ip, planItems, summary);

            return true;
        }

        public bool ExecuteSync(
            List<SyncPlanItem> planItems,
            ZKDevice sourceDevice,
            ZKDevice targetDevice,
            Dictionary<string, UserRecord> sourceUserCache,
            out SyncSummary finalSummary)
        {
            finalSummary = new SyncSummary();
            Logger.Info("Starting Synchronization Execution for Selected Users...");

            targetDevice.EnableDevice(false);
            Logger.Info("Locked Target Device UI for batch synchronization.");

            int total = planItems.Count;
            int current = 0;

            try
            {
                foreach (var item in planItems)
                {
                    current++;
                    if (OnProgress != null)
                    {
                        OnProgress(current, total, string.Format("Uploading [{0}/{1}] User ID: {2} ({3})...", current, total, item.EnrollNumber, item.Name));
                    }

                    // Check if user has selected this item
                    if (!item.IsSelected || item.Action == ActionType.SkipUnchanged || item.Action == ActionType.SkipNoFaceSource)
                    {
                        item.Status = SyncItemStatus.Skipped;
                        item.ResultDetails = item.IsSelected ? "No changes required." : "Unselected by user.";
                        finalSummary.Skipped++;
                        continue;
                    }

                    UserRecord srcUser;
                    if (!sourceUserCache.TryGetValue(item.EnrollNumber, out srcUser))
                    {
                        item.Status = SyncItemStatus.Failed;
                        item.ResultDetails = "Source user record not in cache.";
                        finalSummary.Errors++;
                        Logger.Log(sourceDevice.Ip, targetDevice.Ip, "SYNC_USER", item.EnrollNumber, "FAILED", 0, "Source user not in cache");
                        continue;
                    }

                    bool success = true;
                    string detail = "";

                    // Step A: Set User Profile on Target Machine if New or Profile Changed
                    if (item.Action == ActionType.CreateAndFace || item.Action == ActionType.UpdateProfile)
                    {
                        int userErr;
                        string userErrMsg;
                        if (!targetDevice.WriteUser(srcUser.EnrollNumber, srcUser.Name, srcUser.Password, srcUser.Privilege, srcUser.Enabled, out userErr, out userErrMsg))
                        {
                            success = false;
                            detail = "WriteUser failed: " + userErrMsg;
                            Logger.Log(sourceDevice.Ip, targetDevice.Ip, "WRITE_USER", srcUser.EnrollNumber, "FAILED", userErr, userErrMsg);
                        }
                        else
                        {
                            Logger.Log(sourceDevice.Ip, targetDevice.Ip, "WRITE_USER", srcUser.EnrollNumber, "OK", 0, string.Format("Profile: {0}", srcUser.Name));
                        }
                    }

                    // Step B: Set Face Template on Target Machine if CreateAndFace or UpdateFace
                    if (success && (item.Action == ActionType.CreateAndFace || item.Action == ActionType.UpdateFace) && srcUser.HasFace)
                    {
                        int faceErr;
                        string faceErrMsg;
                        if (!targetDevice.WriteFaceTemplate(srcUser.EnrollNumber, 50, srcUser.FaceTemplate, srcUser.FaceLength, out faceErr, out faceErrMsg))
                        {
                            success = false;
                            detail = (detail + " " + "WriteFace failed: " + faceErrMsg).Trim();
                            Logger.Log(sourceDevice.Ip, targetDevice.Ip, "WRITE_FACE", srcUser.EnrollNumber, "FAILED", faceErr, faceErrMsg);
                        }
                        else
                        {
                            Logger.Log(sourceDevice.Ip, targetDevice.Ip, "WRITE_FACE", srcUser.EnrollNumber, "OK", 0, string.Format("Face Template ({0} chars)", srcUser.FaceLength));
                        }
                    }

                    if (success)
                    {
                        item.Status = SyncItemStatus.Success;
                        item.ResultDetails = "Uploaded successfully to target machine.";
                        finalSummary.Transferred++;

                        if (item.Action == ActionType.CreateAndFace) finalSummary.NewUsers++;
                        if (item.Action == ActionType.UpdateFace) finalSummary.UpdatedFaces++;
                        if (item.Action == ActionType.UpdateProfile) finalSummary.UpdatedProfiles++;

                        _stateStore.SetState(srcUser.EnrollNumber, sourceDevice.Ip, "Success", srcUser.FaceHash, "");
                    }
                    else
                    {
                        item.Status = SyncItemStatus.Failed;
                        item.ResultDetails = detail;
                        finalSummary.Errors++;
                        _stateStore.SetState(srcUser.EnrollNumber, sourceDevice.Ip, "Failed", srcUser.FaceHash, detail);
                    }
                }

                targetDevice.RefreshData();
                Logger.Info("Target Device RefreshData() executed successfully.");

                _stateStore.Save();
                Logger.Info("Local sync state database updated.");

                return true;
            }
            finally
            {
                targetDevice.EnableDevice(true);
                Logger.Info("Unlocked Target Device UI.");
            }
        }
    }
}
