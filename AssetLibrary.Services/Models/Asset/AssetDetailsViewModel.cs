using AssetLibrary.Data.Models.Enum;

namespace AssetLibrary.Services.Models.Asset
{
    public class AssetDetailsViewModel
    {
        public int AssetId { get; set; }
        public string AssetName { get; set; } = string.Empty;
        public string? PartNumber { get; set; }
        public string? Description { get; set; }

        public Status Status { get; set; }
        public DateTime CreatedOn { get; set; }

        public int? CurrentRevisionId { get; set; }
        public int? ProjectId { get; set; }

        public string? ProjectName { get; set; }
        public string? MaterialName { get; set; }
        public string? OwnerName { get; set; }

        public int? CurrentRevisionNumber { get; set; }

        public List<AssetRevisionViewModel> Revisions { get; set; } = [];
    }
}
