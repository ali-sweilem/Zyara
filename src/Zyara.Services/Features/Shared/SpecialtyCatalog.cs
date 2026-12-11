using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Zyara.Domain.Enums;

namespace Zyara.Services.Features.Shared;

public static class SpecialtyCatalog
{
    public const string Other = "Other";
    public const int MaxLength = 100;

    private static readonly IReadOnlyList<string> DoctorSpecialties = new[]
    {
        "Cardiology",
        "Dentistry",
        "Dermatology",
        "Endocrinology",
        "ENT (Ear, Nose & Throat)",
        "Family Medicine",
        "Gastroenterology",
        "General Practice",
        "General Surgery",
        "Gynecology & Obstetrics",
        "Internal Medicine",
        "Neurology",
        "Ophthalmology",
        "Orthopedics",
        "Pediatrics",
        "Psychiatry",
        "Pulmonology",
        "Urology",
        Other
    };

    private static readonly IReadOnlyList<string> NurseSpecialties = new[]
    {
        "Home Care",
        "General Nursing",
        "Elderly Care",
        "Pediatric Nursing",
        "Wound Care",
        "Post-Surgery Care",
        "Injections & IV",
        Other
    };

    private static readonly IReadOnlyList<string> AllCatalogSpecialties = DoctorSpecialties
        .Concat(NurseSpecialties)
        .Where(s => !string.Equals(s, Other, StringComparison.OrdinalIgnoreCase))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray();

    public static IReadOnlyList<string> ForRole(UserRole role) => role switch
    {
        UserRole.Doctor => DoctorSpecialties,
        UserRole.Nurse => NurseSpecialties,
        _ => Array.Empty<string>()
    };

    public static bool IsValid(UserRole role, string? specialty)
    {
        if (string.IsNullOrWhiteSpace(specialty))
            return false;

        var trimmed = specialty.Trim();
        return ForRole(role).Any(s => string.Equals(s, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Returns true when the value matches a predefined specialty in any role's list (excluding "Other").
    /// </summary>
    public static bool IsCatalogSpecialty(string? specialty)
    {
        if (string.IsNullOrWhiteSpace(specialty))
            return false;

        var trimmed = specialty.Trim();
        return AllCatalogSpecialties.Any(s => string.Equals(s, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Returns the canonical catalog casing if the specialty matches a predefined specialty (excluding "Other").
    /// </summary>
    public static bool TryGetCanonicalCatalogSpecialty(string? specialty, out string canonical)
    {
        canonical = string.Empty;
        if (string.IsNullOrWhiteSpace(specialty))
            return false;

        var trimmed = specialty.Trim();
        var match = AllCatalogSpecialties.FirstOrDefault(s => string.Equals(s, trimmed, StringComparison.OrdinalIgnoreCase));
        if (match is null)
            return false;

        canonical = match;
        return true;
    }

    /// <summary>
    /// Trims, collapses internal whitespace, and converts custom specialty text to Title Case.
    /// </summary>
    public static string NormalizeCustomSpecialty(string value)
    {
        var collapsed = Regex.Replace(value.Trim(), @"\s+", " ");
        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(collapsed.ToLowerInvariant());
    }

    /// <summary>
    /// Validates and resolves the final Specialty string to store on Provider.Specialty.
    /// </summary>
    public static bool TryResolve(
        UserRole role,
        string? specialty,
        string? otherSpecialty,
        out string resolvedSpecialty,
        out string errorField,
        out string errorMessage)
    {
        resolvedSpecialty = string.Empty;
        errorField = "Specialty";
        errorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(specialty))
        {
            errorMessage = "Specialty is required.";
            return false;
        }

        var trimmed = specialty.Trim();
        var roleList = ForRole(role);
        var match = roleList.FirstOrDefault(s => string.Equals(s, trimmed, StringComparison.OrdinalIgnoreCase));
        if (match is null)
        {
            errorMessage = "Please select a valid specialty from the list.";
            return false;
        }

        if (string.Equals(match, Other, StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(otherSpecialty))
            {
                errorField = "OtherSpecialty";
                errorMessage = "Please enter your specialty.";
                return false;
            }

            var normalized = NormalizeCustomSpecialty(otherSpecialty);
            if (normalized.Length > MaxLength)
            {
                errorField = "OtherSpecialty";
                errorMessage = $"Custom specialty cannot exceed {MaxLength} characters.";
                return false;
            }

            resolvedSpecialty = normalized;
            return true;
        }

        resolvedSpecialty = match;
        return true;
    }
}

