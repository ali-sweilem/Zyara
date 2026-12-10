using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Microsoft.AspNetCore.Http;

namespace Zyara.Services.Features.Providers.Dtos
{
    public class UploadCredentialDto : IValidatableObject
    {
        [Required(ErrorMessage = "Document type is required")]
        [StringLength(100, ErrorMessage = "Document type cannot exceed 100 characters")]
        [Display(Name = "Document Type")]
        public string DocumentType { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please choose a file")]
        public IFormFile? File { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (File is null)
                yield break;

            if (File.Length == 0)
            {
                yield return new ValidationResult("Please choose a file", [nameof(File)]);
            }

            var allowedExtensions = new[] { ".pdf", ".jpg", ".jpeg", ".png" };
            var extension = Path.GetExtension(File.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
            {
                yield return new ValidationResult("Only PDF, JPG, or PNG files are allowed.", [nameof(File)]);
            }

            if (File.Length > 5 * 1024 * 1024)
            {
                yield return new ValidationResult("File must be 5 MB or less.", [nameof(File)]);
            }
        }
    }
}
