using System;
using Zyara.Domain.Enums;

namespace Zyara.Services.Features.Shared;

public static class DisplayNameExtensions
{
    /// <summary>
    /// Formats a provider's name for UI display, prepending "Dr. " for doctors
    /// unless the stored name already begins with "Dr." or "Dr ".
    /// </summary>
    public static string ToDisplayName(this string? fullName, UserRole role)
    {
        var trimmed = (fullName ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return string.Empty;
        }

        if (role == UserRole.Doctor)
        {
            if (trimmed.StartsWith("Dr.", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("Dr ", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed;
            }

            return $"Dr. {trimmed}";
        }

        return trimmed;
    }
}

