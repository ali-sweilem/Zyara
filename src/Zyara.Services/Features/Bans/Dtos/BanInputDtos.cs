using System.ComponentModel.DataAnnotations;

namespace Zyara.Services.Features.Bans.Dtos;

public sealed class BanAppealInputDto
{
    [Required(ErrorMessage = "Explain why you had to cancel.")]
    [StringLength(1000, MinimumLength = 10, ErrorMessage = "The excuse must be between 10 and 1000 characters.")]
    public string Message { get; set; } = string.Empty;
}

public sealed class ReviewBanAppealDto
{
    [Range(1, int.MaxValue, ErrorMessage = "A valid appeal is required.")]
    public int Id { get; set; }

    public bool Approve { get; set; }

    [StringLength(500, ErrorMessage = "The note cannot exceed 500 characters.")]
    public string? Note { get; set; }
}
