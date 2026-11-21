namespace AssetLibrary.Services.Models.Asset
{
    public class AssetRevisionViewModel
    {
        public int RevisionId { get; set; }
        public int RevisionNumber { get; set; }

        public DateTime UploadedOn { get; set; }
        public long FileSizeBytes { get; set; }

        public string? ChangeNotes { get; set; }
        public string? UploadedByOwnerName { get; set; }
    }
}
