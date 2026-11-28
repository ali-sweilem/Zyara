using System.ComponentModel.DataAnnotations;

namespace Zyara.Services.Features.Administration.Dtos
{
    public class PlatformSettingsDto
    {
        [Display(Name = "Commission (%)")]
        [Range(0, 100, ErrorMessage = "Commission must be between 0 and 100.")]
        public decimal CommissionPercentage { get; set; }
    }
}

