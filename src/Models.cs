using System;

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

        public SyncPlanItem()
        {
            IsSelected = false;
            EnrollNumber = "";
            Name = "";
            Status = SyncItemStatus.Pending;
            ResultDetails = "";
            ActionDescription = "";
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
    }
}
