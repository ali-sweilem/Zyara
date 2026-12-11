using System;
using System.Collections.Generic;
using Zyara.Domain.Enums;
using Zyara.Services.Features.Providers.Dtos;

namespace Zyara.Services.Features.Administration.Dtos;

public sealed class AdminProviderDetailsDto
{
    public int Id { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string PhoneNumber { get; init; } = string.Empty;
    public Gender Gender { get; init; }
    public UserRole Role { get; init; }
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public string? PhotoUrl { get; init; }
    public string Specialty { get; init; } = string.Empty;
    public bool IsCustomSpecialty { get; init; }
    public int ExperienceYears { get; init; }
    public string? Bio { get; init; }
    public VerificationStatus VerificationStatus { get; init; }
    public string? RejectionReason { get; init; }
    public DateTime? VerifiedAt { get; init; }
    public int? VerifiedByAdminId { get; init; }
    public double AverageRating { get; init; }
    public int RatingCount { get; init; }
    public decimal WalletBalance { get; init; }
    public bool IsBanned { get; init; }
    public DateTime? BannedUntil { get; init; }
    public string BaseCity { get; init; } = string.Empty;
    public double? BaseLatitude { get; init; }
    public double? BaseLongitude { get; init; }
    public IReadOnlyList<ProviderCredentialDto> Credentials { get; init; } = Array.Empty<ProviderCredentialDto>();
}
