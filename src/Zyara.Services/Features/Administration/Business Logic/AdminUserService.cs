using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Zyara.Domain.Enums;
using Zyara.Services.Common;
using Zyara.Repositories.Data;
using Zyara.Repositories.Data.Repositories;
using Zyara.Services.Features.Administration.Dtos;
using Zyara.Services.Features.Administration.Interfaces;
using Zyara.Services.Features.Identity.Interfaces;

namespace Zyara.Services.Features.Administration
{
    public class AdminUserService : IAdminUserService
    {
        private readonly IRepository<Zyara.Domain.Entities.User> _users;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ISessionService _sessions;

        public AdminUserService(
            IRepository<Zyara.Domain.Entities.User> users,
            IUnitOfWork unitOfWork,
            ISessionService sessions)
        {
            _users = users;
            _unitOfWork = unitOfWork;
            _sessions = sessions;
        }

        public Task<PagedResult<UserListDto>> GetUsersAsync(
            UserRole? role,
            string? search = null,
            int page = 1,
            int pageSize = 10,
            CancellationToken cancellationToken = default)
        {
            var query = _users.Query().AsNoTracking().Where(u => u.Role == UserRole.Patient);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(u =>
                    u.FullName.Contains(term) ||
                    (u.Email != null && u.Email.Contains(term)) ||
                    (u.PhoneNumber != null && u.PhoneNumber.Contains(term)));
            }

            return query
                .OrderByDescending(u => u.CreatedAt)
                .ThenByDescending(u => u.Id)
                .ToPagedAsync(
                    u => new UserListDto
                    {
                        Id = u.Id,
                        FullName = u.FullName,
                        Email = u.Email ?? string.Empty,
                        PhoneNumber = u.PhoneNumber ?? string.Empty,
                        Role = u.Role,
                        IsActive = u.IsActive,
                        CreatedAt = u.CreatedAt
                    },
                    page,
                    pageSize,
                    maxPageSize: 50,
                    cancellationToken: cancellationToken);
        }

        public async Task<AdminPatientDetailsDto?> GetUserDetailsAsync(int id, CancellationToken cancellationToken = default)
        {
            var patient = await _users.Query()
                .AsNoTracking()
                .OfType<Zyara.Domain.Entities.Patient>()
                .Include(p => p.Addresses)
                .Include(p => p.CareRecipients)
                .FirstOrDefaultAsync(p => p.Id == id && p.Role == UserRole.Patient, cancellationToken);

            if (patient is null)
                return null;

            return new AdminPatientDetailsDto
            {
                Id = patient.Id,
                FullName = patient.FullName,
                Email = patient.Email ?? string.Empty,
                PhoneNumber = patient.PhoneNumber ?? string.Empty,
                Gender = patient.Gender,
                DateOfBirth = patient.DateOfBirth,
                IsActive = patient.IsActive,
                CreatedAt = patient.CreatedAt,
                PhotoUrl = patient.PhotoUrl,
                Addresses = patient.Addresses.Select(a => new AdminAddressDto
                {
                    Id = a.Id,
                    Label = a.Label,
                    City = a.City,
                    District = a.District,
                    StreetAndBuilding = a.StreetAndBuilding,
                    Latitude = a.Latitude,
                    Longitude = a.Longitude
                }).ToList(),
                CareRecipients = patient.CareRecipients.Select(r => new AdminCareRecipientDto
                {
                    Id = r.Id,
                    FullName = r.FullName,
                    PhoneNumber = r.PhoneNumber,
                    DateOfBirth = r.DateOfBirth,
                    Gender = r.Gender,
                    Relationship = r.Relationship,
                    BloodType = r.BloodType,
                    ChronicConditions = r.ChronicConditions,
                    Allergies = r.Allergies,
                    CurrentMedications = r.CurrentMedications,
                    Notes = r.Notes,
                    IsArchived = r.IsArchived
                }).ToList()
            };
        }

        public async Task<ServiceResult> ToggleUserActiveAsync(int id, int currentAdminId, CancellationToken cancellationToken = default)
        {
            var user = await _users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
            if (user is null)
            {
                return ServiceResult.Fail("User not found.");
            }

            if (user.Role == UserRole.Admin || id == currentAdminId)
            {
                return ServiceResult.Fail("Admin accounts cannot be modified or deactivated.");
            }

            if (user.Role != UserRole.Patient)
            {
                return ServiceResult.Fail("Only patient accounts can be managed from this page.");
            }
            user.IsActive = !user.IsActive;
            await _unitOfWork.ExecuteInTransactionAsync(
                ct => _unitOfWork.SaveChangesAsync(ct), cancellationToken);

            // A deactivated user must not stay signed in: kill their cookies (T9).
            if (!user.IsActive)
            {
                await _sessions.InvalidateAsync(user.Id);
            }

            return ServiceResult.Ok();
        }
    }
}
