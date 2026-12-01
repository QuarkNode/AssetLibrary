namespace AssetLibrary.Services.Models.Admin

{
    using AssetLibrary.Data.Models.Enum;
    using System.ComponentModel.DataAnnotations;

    using static AssetLibrary.Data.Common.ViewModelValidation;
    public class EditAdminUserViewModel
    {
        public int Id { get; set; }

        [Required]
        [StringLength(UserUsernameMaxLength)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(UserFirstNameMaxLength)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(UserLastNameMaxLength)]
        public string LastName { get; set; } = string.Empty;

        public DateTime? DateOfBirth { get; set; }

        public Gender? Gender { get; set; }

        [StringLength(UserCityMaxLength)]
        public string? City { get; set; }

        [StringLength(UserCountryMaxLength)]
        public string? Country { get; set; }

        [Required]
        public string Role { get; set; } = string.Empty;
    }
}
