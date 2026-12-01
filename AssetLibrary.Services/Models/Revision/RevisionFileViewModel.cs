namespace AssetLibrary.Services.Models.Revision
{
    public class RevisionFileViewModel
    {
        public int RevisionId { get; set; }
        public int AssetId { get; set; }
        public string FilePath { get; set; } = string.Empty;
        public string ThumbnailPath { get; set; } = string.Empty;
        public string OriginalFileName { get; set; } = string.Empty;
        public string FileExtension { get; set; } = string.Empty;
    }
}
