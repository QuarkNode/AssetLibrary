using AssetLibrary.Data.Models.Enum;

namespace AssetLibrary.Web.Configurations
{
    public class SeedingOptions
    {
        public const string SectionName = "Seeding";
        public bool SeedDemoData { get; set; }
        public bool CreateAdministrator { get; set; }

        public AdministratorOptions Administrator { get; set; } = new();
    }

    public class AdministratorOptions
    {
        public string Email { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public DateTime DateOfBirth { get; set; }
        public Gender Gender { get; set; }
        public string City { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
    }
}
