using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Zyara.Domain.Enums;
using Zyara.Services.Features.Shared;

namespace Zyara.Services.Features.Identity.Dtos;

public class RegisterProviderDto : RegisterBaseDto, IValidatableObject
{
    /// <summary>Only Doctor or Nurse are accepted (re-checked on the server; Admin is never allowed).</summary>
    [Required(ErrorMessage = "Choose Doctor or Nurse.")]
    [Display(Name = "I am a")]
    public UserRole? ProviderType { get; set; }

    [Required(ErrorMessage = "Specialty is required.")]
    [StringLength(100)]
    public string Specialty { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "Custom specialty cannot exceed 100 characters.")]
    [Display(Name = "Custom specialty")]
    public string? OtherSpecialty { get; set; }

    [Range(0, 60, ErrorMessage = "Years of experience must be between 0 and 60.")]
    [Display(Name = "Years of experience")]
    public int ExperienceYears { get; set; }

    [Required(ErrorMessage = "City is required.")]
    [StringLength(100)]
    [Display(Name = "City")]
    public string BaseCity { get; set; } = string.Empty;

    /// <summary>Required for doctors (stored in Doctor.licenser). Nurses have no license field.</summary>
    [StringLength(100)]
    [Display(Name = "License number")]
    public string? LicenseNumber { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ProviderType == UserRole.Doctor && string.IsNullOrWhiteSpace(LicenseNumber))
        {
            yield return new ValidationResult(
                "License number is required for doctors.",
                new[] { nameof(LicenseNumber) });
        }

        if (ProviderType is UserRole.Doctor or UserRole.Nurse && !string.IsNullOrWhiteSpace(Specialty))
        {
            if (!SpecialtyCatalog.TryResolve(
                    ProviderType.Value,
                    Specialty,
                    OtherSpecialty,
                    out _,
                    out var errorField,
                    out var errorMessage))
            {
                yield return new ValidationResult(errorMessage, new[] { errorField });
            }
        }
    }
}
