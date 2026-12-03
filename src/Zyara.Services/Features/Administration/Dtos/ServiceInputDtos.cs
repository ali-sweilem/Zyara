using System.ComponentModel.DataAnnotations;
using Zyara.Domain.Enums;

namespace Zyara.Services.Features.Administration.Dtos;

public sealed class ServiceInputDto
{
    [Required(ErrorMessage = "Service name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Service name must be between 2 and 100 characters.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
    public string? Description { get; set; }

    [EnumDataType(typeof(ServiceType), ErrorMessage = "Choose a valid service type.")]
    public ServiceType Type { get; set; }
}
