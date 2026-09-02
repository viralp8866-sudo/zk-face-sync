using System;
using System.Collections.Generic;

namespace ZKFaceSync
{
    public class UserRecord
    {
        public string EnrollNumber { get; set; }
        public string Name { get; set; }
        public string Password { get; set; }
        public int Privilege { get; set; }
        public bool Enabled { get; set; }
        public bool HasFace { get; set; }
        public string FaceTemplate { get; set; }
        public int FaceLength { get; set; }
        public string FaceHash { get; set; }

        public UserRecord()
        {
            EnrollNumber = "";
            Name = "";
            Password = "";
            Privilege = 0;
            Enabled = true;
            HasFace = false;
            FaceTemplate = "";
            FaceLength = 0;
            FaceHash = "";
        }
    }

    public enum ActionType
    {
        CreateAndFace,
        UpdateFace,
        UpdateProfile,
        SkipUnchanged,
        SkipNoFaceSource,
        Error
    }

    public enum SyncItemStatus
    {
        Pending,
        InProgress,
        Success,
        Verified,
        Skipped,
        Failed
    }

    public class SyncPlanItem
    {
        public bool IsSelected { get; set; }
        public string EnrollNumber { get; set; }
        public string Name { get; set; }
        public bool SourceHasFace { get; set; }
        public int SourceFaceLength { get; set; }
        public bool TargetExists { get; set; }
        public bool TargetHasFace { get; set; }
        public int TargetFaceLength { get; set; }
        public bool FaceChanged { get; set; }
        public bool ProfileChanged { get; set; }
        public ActionType Action { get; set; }
        public string ActionDescription { get; set; }
        public SyncItemStatus Status { get; set; }
        public string ResultDetails { get; set; }
        public bool IsVerified { get; set; }

        public SyncPlanItem()
        {
            IsSelected = false;
            EnrollNumber = "";
            Name = "";
            Status = SyncItemStatus.Pending;
            ResultDetails = "";
            ActionDescription = "";
            IsVerified = false;
        }
    }

    public class SyncSummary
    {
        public int SourceUserCount { get; set; }
        public int SourceFaceCount { get; set; }
        public int TargetUserCount { get; set; }
        public int TargetFaceCount { get; set; }
        public int NewUsers { get; set; }
        public int UpdatedFaces { get; set; }
        public int UpdatedProfiles { get; set; }
        public int Skipped { get; set; }
        public int SelectedCount { get; set; }
        public int Errors { get; set; }
        public int Transferred { get; set; }
        public int VerifiedCount { get; set; }
    }

    public class DeviceCapacityInfo
    {
        public int UserCount { get; set; }
        public int MaxUserCount { get; set; }
        public int FaceCount { get; set; }
        public int MaxFaceCount { get; set; }
        public int LogCount { get; set; }
        public int MaxLogCount { get; set; }

        public int UserPercentage
        {
            get { return MaxUserCount > 0 ? (int)Math.Round((double)UserCount * 100 / MaxUserCount) : 0; }
        }

        public int FacePercentage
        {
            get { return MaxFaceCount > 0 ? (int)Math.Round((double)FaceCount * 100 / MaxFaceCount) : 0; }
        }
    }

    public class TargetDeviceConfig
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Ip { get; set; }
        public int Port { get; set; }
        public int Password { get; set; }
        public bool Enabled { get; set; }

        public TargetDeviceConfig()
        {
            Id = "target_1";
            Name = "Cafeteria Counter 1";
            Ip = "10.205.37.20";
            Port = 4370;
            Password = 0;
            Enabled = true;
        }

        public override string ToString()
        {
            return string.Format("{0} ({1}:{2})", Name, Ip, Port);
        }
    }
}
