using System;
using System.Collections.Generic;
using Zyara.Domain.Enums;

namespace Zyara.Services.Features.Administration.Dtos;

public sealed class AdminPatientDetailsDto
{
    public int Id { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string PhoneNumber { get; init; } = string.Empty;
    public Gender Gender { get; init; }
    public DateOnly? DateOfBirth { get; init; }
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public string? PhotoUrl { get; init; }
    public IReadOnlyList<AdminAddressDto> Addresses { get; init; } = Array.Empty<AdminAddressDto>();
    public IReadOnlyList<AdminCareRecipientDto> CareRecipients { get; init; } = Array.Empty<AdminCareRecipientDto>();
}

public sealed class AdminAddressDto
{
    public int Id { get; init; }
    public string Label { get; init; } = string.Empty;
    public string City { get; init; } = string.Empty;
    public string District { get; init; } = string.Empty;
    public string StreetAndBuilding { get; init; } = string.Empty;
    public double? Latitude { get; init; }
    public double? Longitude { get; init; }
}

public sealed class AdminCareRecipientDto
{
    public int Id { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string PhoneNumber { get; init; } = string.Empty;
    public DateOnly? DateOfBirth { get; init; }
    public Gender Gender { get; init; }
    public Relationship Relationship { get; init; }
    public BloodType? BloodType { get; init; }
    public string? ChronicConditions { get; init; }
    public string? Allergies { get; init; }
    public string? CurrentMedications { get; init; }
    public string? Notes { get; init; }
    public bool IsArchived { get; init; }
}
