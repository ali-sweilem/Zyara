using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;
using Zyara.Domain.Enums;

namespace Zyara.Services.Features.Providers.Dtos
{
    public class EditProfileProviderDto
    {
        public int Id { get; set; }
        public UserRole Role { get; set; }
        [Required(ErrorMessage = "Full Name is required")]
        [RegularExpression(@"^[a-zA-Z\s]+$",ErrorMessage ="Full Name must contain letters and spaces only")]
        [StringLength(30, ErrorMessage = "Full Name cannot exceed 30 characters")]
        [Display(Name = "Full Name")]
        public String FullName { get; set; } = string.Empty;
        [Required(ErrorMessage = "Phone is required")]
        [RegularExpression(@"^01[0125]\d{8}$", ErrorMessage = "Enter a valid Egyptian mobile number.")]
        [StringLength(11, MinimumLength = 11, ErrorMessage = "Phone must contain 11 digits.")]
        [Display(Name = "Phone Number")]
        public String Phone { get; set; } = string.Empty;
        [Required(ErrorMessage = "Geder Not Selected")]
        public Gender Gender { get; set; }
        [Required(ErrorMessage = "Specialty is required")]
        [StringLength(100, ErrorMessage = "Specialty cannot exceed 100 characters")]
        [Display(Name = "Specialty")]
        public String Specialty { get; set; } = string.Empty;

        [StringLength(100, ErrorMessage = "Custom specialty cannot exceed 100 characters")]
        [Display(Name = "Custom specialty")]
        public string? OtherSpecialty { get; set; }
        [Range(0, 60, ErrorMessage = "Experience must be between 0 and 60 years.")]
        public int ExperienceYears { get; set; }
        [Required(ErrorMessage = "Base City is required")]
        [StringLength(100, ErrorMessage = "Base city cannot exceed 100 characters")]
        public String BaseCity { get; set; } = string.Empty;
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid Email Address")]
        [DataType(DataType.EmailAddress,ErrorMessage ="Email must contain number , letter , @and ended with .com")]
        public string Email { get; set; } = string.Empty;
        [StringLength(2000, ErrorMessage = "Bio cannot exceed 2000 characters")]
        public string? Bio  { get; set; }

        // T13: optional GPS location of the provider's base ("Detect my location")
        [Range(-90, 90, ErrorMessage = "Latitude must be between -90 and 90")]
        public double? BaseLatitude { get; set; }

        [Range(-180, 180, ErrorMessage = "Longitude must be between -180 and 180")]
        public double? BaseLongitude { get; set; }

        public String? PhotoUrl { get; set; }
        public IFormFile? PhotoFile { get; set; }

    }
}
