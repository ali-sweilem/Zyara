using System.ComponentModel.DataAnnotations;

namespace Zyara.Services.Features.Administration.Dtos;

public sealed class ProviderReviewInputDto
{
    [Range(1, int.MaxValue, ErrorMessage = "A valid provider is required.")]
    public int Id { get; set; }

    public bool Approve { get; set; }

    [StringLength(500, ErrorMessage = "The reason cannot exceed 500 characters.")]
    public string? Reason { get; set; }
}
