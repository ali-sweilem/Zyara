using System;
using Zyara.Services.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Zyara.Domain.Entities;
using Zyara.Domain.Enums;
using Zyara.Repositories.Data.Repositories;
using Zyara.Services.Features.Providers.Dtos;
using Zyara.Services.Features.Providers.Interfaces;
using Zyara.Services.Features.Shared;

namespace Zyara.Services.Features.Providers;

public sealed class ProviderDetailsService : IProviderDetailsService
{
    private readonly IRepository<Provider> _providerRepo;
    private readonly IRepository<Review> _reviewRepo;
    private readonly IRepository<User> _userRepo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public ProviderDetailsService(
        IRepository<Provider> providerRepo,
        IRepository<Review> reviewRepo,
        IRepository<User> userRepo,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _providerRepo = providerRepo;
        _reviewRepo = reviewRepo;
        _userRepo = userRepo;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<ProviderDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        var egyptNow = EgyptTime.Now(_timeProvider);
        var today = egyptNow.Date;
        var nowTime = egyptNow.TimeOfDay;

        var provider = await _providerRepo.Query()
            .AsNoTracking()
            .PubliclyVisible()
            .Where(p => p.Id == id)
            .AsSplitQuery()
            .Select(p => new ProviderDetailsDto
            {
                Id = p.Id,
                FullName = p.FullName,
                Role = p.Role,
                Specialty = p.Specialty,
                Bio = p.Bio,
                ExperienceYears = p.ExperienceYears,
                BaseCity = p.BaseCity,
                Gender = p.Gender,
                AverageRating = p.AverageRating,
                RatingCount = p.RatingCount,
                PhotoUrl = p.PhotoUrl,
                MinFee = p.ProviderServices
                    .Where(ps => ps.Service != null && ps.Service.IsActive)
                    .Select(ps => (decimal?)ps.Fee)
                    .Min(),
                Services = p.ProviderServices
                    .Where(ps => ps.Service != null && ps.Service.IsActive)
                    .OrderBy(ps => ps.Fee)
                    .Select(ps => new ProviderServiceItemDto
                    {
                        Id = ps.Id,
                        Name = ps.Service!.Name,
                        Description = ps.Service.Description,
                        Fee = ps.Fee
                    })
                    .ToList(),
                UpcomingSlots = p.TimeSlots
                    .Where(ts => ts.Status == TimeSlotStatus.Available &&
                        (ts.Date > today || (ts.Date == today && ts.StartTime > nowTime)))
                    .OrderBy(ts => ts.Date)
                    .ThenBy(ts => ts.StartTime)
                    .Take(30)
                    .Select(ts => new UpcomingSlotDto
                    {
                        Id = ts.Id,
                        Date = ts.Date,
                        StartTime = ts.StartTime,
                        EndTime = ts.EndTime
                    })
                    .ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (provider is not null)
        {
            provider.IsAvailable = provider.UpcomingSlots.Count > 0;
        }

        return provider;
    }

    public async Task<PagedResult<ProviderReviewDto>> GetReviewsAsync(
        int providerId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _reviewRepo.Query()
            .AsNoTracking()
            .Where(r => r.Booking.ProviderId == providerId)
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id);

        var paged = await query.ToPagedAsync(
            r => new
            {
                ReviewerName = r.Booking.Patient!.FullName,
                Rating = r.Stars,
                r.Comment,
                r.CreatedAt
            },
            pageNumber,
            pageSize > 0 ? pageSize : 5,
            maxPageSize: 20,
            cancellationToken: cancellationToken);

        return new PagedResult<ProviderReviewDto>
        {
            Items = paged.Items.Select(r => new ProviderReviewDto
            {
                ReviewerName = MaskReviewerName(r.ReviewerName),
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt
            }).ToList(),
            TotalCount = paged.TotalCount,
            PageNumber = paged.PageNumber,
            PageSize = paged.PageSize
        };
    }

    private static string MaskReviewerName(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            return "?";
        }

        var parts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1)
        {
            return parts[0];
        }

        return $"{parts[0]} {parts[1][..1]}.";
    }
    //================================================================Provider Profile================================================================
    public Task<ProviderProfileDto?> showprofile(int providerId)
    {
        return _providerRepo.Query()
                .Where(p => p.Id == providerId)
                .Select(p => new ProviderProfileDto
                {
                    Id = p.Id,
                    Role = p.Role,
                    FullName = p.FullName,
                    Email = p.Email ?? string.Empty,
                    Phone = p.PhoneNumber ?? string.Empty,
                    Gender = p.Gender,
                    CreatedAt = p.CreatedAt,
                    Specialty = p.Specialty,
                    ExperienceYears = p.ExperienceYears,
                    BaseCity = p.BaseCity,
                    VerificationStatus = p.VerificationStatus,
                    RejectionReason = p.RejectionReason,
                    AverageRating = p.AverageRating,
                    RatingCount = p.RatingCount,
                    WalletBalance = p.WalletBalance,
                    PhotoUrl = p.PhotoUrl,
                    Bio = p.Bio

                }).FirstOrDefaultAsync();
    }


    public async Task<EditProfileProviderDto?> GetForEditAsync(int id)
    {
        var dto = await _providerRepo.Query()
            .Where(p => p.Id == id)
            .Select(p => new EditProfileProviderDto
            {
                Id = p.Id,
                Role = p.Role,
                FullName = p.FullName,
                Phone = p.PhoneNumber ?? string.Empty,
                Gender = p.Gender,
                Specialty = p.Specialty,
                ExperienceYears = p.ExperienceYears,
                BaseCity = p.BaseCity,
                Email = p.Email ?? string.Empty,
                PhotoUrl = p.PhotoUrl,
                Bio = p.Bio,
                BaseLatitude = p.BaseLatitude,
                BaseLongitude = p.BaseLongitude,

            }).FirstOrDefaultAsync();

        if (dto is null)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(dto.Specialty))
        {
            var trimmed = dto.Specialty.Trim();
            var catalogMatch = SpecialtyCatalog.ForRole(dto.Role)
                .FirstOrDefault(s => !string.Equals(s, SpecialtyCatalog.Other, StringComparison.OrdinalIgnoreCase)
                                  && string.Equals(s, trimmed, StringComparison.OrdinalIgnoreCase));

            if (catalogMatch is not null)
            {
                dto.Specialty = catalogMatch;
                dto.OtherSpecialty = null;
            }
            else
            {
                dto.OtherSpecialty = string.Equals(trimmed, SpecialtyCatalog.Other, StringComparison.OrdinalIgnoreCase)
                    ? null
                    : trimmed;
                dto.Specialty = SpecialtyCatalog.Other;
            }
        }

        return dto;
    }

    public async Task<bool> UpdateProfileAsync(EditProfileProviderDto model)
    {
        var provider = await _providerRepo.FindAsync(new object[] { model.Id });
        if (provider is null)
        {
            return false;
        }

        if (!SpecialtyCatalog.TryResolve(
                provider.Role,
                model.Specialty,
                model.OtherSpecialty,
                out var resolvedSpecialty,
                out _,
                out _))
        {
            return false;
        }

        provider.FullName = model.FullName;
        provider.PhoneNumber = model.Phone;
        provider.Gender = model.Gender;
        provider.Specialty = resolvedSpecialty;
        provider.ExperienceYears = model.ExperienceYears;
        provider.BaseCity = model.BaseCity;

        // Email is also the login (UserName). Keep Identity's normalized columns in sync,
        // otherwise the provider can no longer log in with the new address.
        var newEmail = (model.Email ?? string.Empty).Trim();
        if (!string.Equals(provider.Email, newEmail, StringComparison.OrdinalIgnoreCase))
        {
            var normalized = newEmail.ToUpperInvariant();
            var taken = await _userRepo.Query().AnyAsync(u => u.Id != provider.Id && u.NormalizedEmail == normalized);
            if (taken)
            {
                return false;
            }

            provider.Email = newEmail;
            provider.NormalizedEmail = normalized;
            provider.UserName = newEmail;
            provider.NormalizedUserName = normalized;
        }

        // T13: GPS (optional)
        provider.BaseLatitude = model.BaseLatitude;
        provider.BaseLongitude = model.BaseLongitude;
        provider.PhotoUrl = model.PhotoUrl;
        provider.Bio = model.Bio;

        await _unitOfWork.SaveChangesAsync();
        return true;




    }
}

