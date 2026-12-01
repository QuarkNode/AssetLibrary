namespace AssetLibrary.Services.Models.Admin
{
    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int ActiveUsers { get; set; }
        public int Administrators { get; set; }
        public int DeletedUsers { get; set; }
    }
}
