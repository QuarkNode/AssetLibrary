namespace AssetLibrary.Services.Models.Admin
{
    public class AdminUserViewModel
    {
        public int Id { get; set; }

        public string Username { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string Role { get; set; } = string.Empty;

        public bool IsDeleted { get; set; }

        public DateTime CreatedOn { get; set; }
    }
}
