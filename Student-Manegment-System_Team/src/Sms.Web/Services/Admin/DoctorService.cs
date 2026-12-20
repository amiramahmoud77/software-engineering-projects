using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sms.Web.Common;
using Sms.Web.Common.Extensions;
using Sms.Web.Data;
using Sms.Web.Models;
using Sms.Web.Services.Common;
using Sms.Web.ViewModels.Admin.Doctors;

namespace Sms.Web.Services.Admin;

public sealed class DoctorService(
    AppDbContext dbContext,
    UserManager<ApplicationUser> userManager)
    : IDoctorService
{
    public async Task<Result<PagedList<DoctorListItemVm>>> GetAllAsync(
        string? search,
        int page,
        int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var normalizedSearch = search?.Trim();
        var query = dbContext.Doctors.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            query = query.Where(doctor =>
                doctor.User.FullName.Contains(normalizedSearch) ||
                doctor.User.Email!.Contains(normalizedSearch) ||
                doctor.Department.Contains(normalizedSearch));
        }

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        page = totalPages == 0 ? 1 : Math.Min(page, totalPages);
        var items = await query
            .OrderBy(doctor => doctor.User.FullName)
            .ThenBy(doctor => doctor.DoctorId)
            .Paginate(page, pageSize)
            .Select(doctor => new DoctorListItemVm
            {
                DoctorId = doctor.DoctorId,
                FullName = doctor.User.FullName,
                Email = doctor.User.Email!,
                Department = doctor.Department
            })
            .ToListAsync();

        return Result<PagedList<DoctorListItemVm>>.Success(new PagedList<DoctorListItemVm>
        {
            Items = items,
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    public async Task<Result<DoctorDetailsVm>> GetByIdAsync(int id)
    {
        var doctor = await dbContext.Doctors
            .AsNoTracking()
            .Where(item => item.DoctorId == id)
            .Select(item => new DoctorDetailsVm
            {
                DoctorId = item.DoctorId,
                FullName = item.User.FullName,
                Email = item.User.Email!,
                Department = item.Department,
                CreatedAtUtc = item.CreatedAtUtc
            })
            .FirstOrDefaultAsync();

        return doctor is null
            ? Result<DoctorDetailsVm>.Failure(ValidationMessages.NotFound)
            : Result<DoctorDetailsVm>.Success(doctor);
    }

    public async Task<Result<DoctorDetailsVm>> CreateAsync(DoctorCreateVm model)
    {
        ArgumentNullException.ThrowIfNull(model);
        model.FullName = model.FullName?.Trim() ?? string.Empty;
        model.Email = model.Email?.Trim() ?? string.Empty;
        model.Department = model.Department?.Trim() ?? string.Empty;
        var validationError = Validate(model.FullName, model.Email, model.Department);
        if (validationError is not null)
        {
            return Result<DoctorDetailsVm>.Failure(validationError);
        }

        if (string.IsNullOrWhiteSpace(model.Password))
        {
            return Result<DoctorDetailsVm>.Failure(ValidationMessages.Required);
        }

        if (await userManager.FindByEmailAsync(model.Email) is not null)
        {
            return Result<DoctorDetailsVm>.Failure(ValidationMessages.DuplicateEmail);
        }

        await using var transaction = await DatabaseTransaction.BeginIfRelationalAsync(dbContext);
        try
        {
            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FullName = model.FullName,
                CreatedAtUtc = DateTime.UtcNow
            };
            var createResult = await userManager.CreateAsync(user, model.Password);
            if (!createResult.Succeeded)
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync();
                }

                return Result<DoctorDetailsVm>.Failure(IdentityErrorMessage(createResult));
            }

            var roleResult = await userManager.AddToRoleAsync(user, "Doctor");
            if (!roleResult.Succeeded)
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync();
                }

                return Result<DoctorDetailsVm>.Failure(IdentityErrorMessage(roleResult));
            }

            var doctor = new Doctor
            {
                UserId = user.Id,
                Department = model.Department,
                CreatedAtUtc = DateTime.UtcNow
            };
            dbContext.Doctors.Add(doctor);
            await dbContext.SaveChangesAsync();
            if (transaction is not null)
            {
                await transaction.CommitAsync();
            }

            return Result<DoctorDetailsVm>.Success(new DoctorDetailsVm
            {
                DoctorId = doctor.DoctorId,
                FullName = user.FullName,
                Email = user.Email!,
                Department = doctor.Department,
                CreatedAtUtc = doctor.CreatedAtUtc
            });
        }
        catch (DbUpdateException exception)
            when (SqlServerErrorHelper.IsUniqueConstraintViolation(exception))
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync();
            }

            return Result<DoctorDetailsVm>.Failure(ValidationMessages.DuplicateEmail);
        }
    }

    public async Task<Result> UpdateAsync(int id, DoctorEditVm model)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (model.DoctorId != id)
        {
            return Result.Failure(ValidationMessages.InvalidRequest);
        }

        model.FullName = model.FullName?.Trim() ?? string.Empty;
        model.Email = model.Email?.Trim() ?? string.Empty;
        model.Department = model.Department?.Trim() ?? string.Empty;
        var validationError = Validate(model.FullName, model.Email, model.Department);
        if (validationError is not null)
        {
            return Result.Failure(validationError);
        }

        var doctor = await dbContext.Doctors
            .Include(item => item.User)
            .FirstOrDefaultAsync(item => item.DoctorId == id);
        if (doctor is null)
        {
            return Result.Failure(ValidationMessages.NotFound);
        }

        var existingUser = await userManager.FindByEmailAsync(model.Email);
        if (existingUser is not null && existingUser.Id != doctor.UserId)
        {
            return Result.Failure(ValidationMessages.DuplicateEmail);
        }

        await using var transaction = await DatabaseTransaction.BeginIfRelationalAsync(dbContext);
        try
        {
            doctor.User.FullName = model.FullName;
            doctor.User.Email = model.Email;
            doctor.User.UserName = model.Email;
            doctor.Department = model.Department;
            var updateResult = await userManager.UpdateAsync(doctor.User);
            if (!updateResult.Succeeded)
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync();
                }

                return Result.Failure(IdentityErrorMessage(updateResult));
            }

            await dbContext.SaveChangesAsync();
            if (transaction is not null)
            {
                await transaction.CommitAsync();
            }

            return Result.Success();
        }
        catch (DbUpdateException exception)
            when (SqlServerErrorHelper.IsUniqueConstraintViolation(exception))
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync();
            }

            return Result.Failure(ValidationMessages.DuplicateEmail);
        }
    }

    public async Task<Result> SoftDeleteAsync(int id)
    {
        var doctor = await dbContext.Doctors
            .Include(item => item.User)
            .FirstOrDefaultAsync(item => item.DoctorId == id);
        if (doctor is null)
        {
            return Result.Failure(ValidationMessages.NotFound);
        }

        await using var transaction = await DatabaseTransaction.BeginIfRelationalAsync(dbContext);
        doctor.IsDeleted = true;
        doctor.User.IsDeleted = true;
        var updateResult = await userManager.UpdateAsync(doctor.User);
        if (!updateResult.Succeeded)
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync();
            }

            return Result.Failure(IdentityErrorMessage(updateResult));
        }

        await dbContext.SaveChangesAsync();
        if (transaction is not null)
        {
            await transaction.CommitAsync();
        }

        return Result.Success();
    }

    public async Task<Result<IReadOnlyList<DoctorDropdownItemVm>>> GetAllForDropdownAsync()
    {
        var doctors = await dbContext.Doctors
            .AsNoTracking()
            .OrderBy(doctor => doctor.User.FullName)
            .Select(doctor => new DoctorDropdownItemVm
            {
                DoctorId = doctor.DoctorId,
                FullName = doctor.User.FullName
            })
            .ToListAsync();

        return Result<IReadOnlyList<DoctorDropdownItemVm>>.Success(doctors);
    }

    private static string? Validate(string fullName, string email, string department)
    {
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Length > 100)
        {
            return ValidationMessages.InvalidFullName;
        }

        if (string.IsNullOrWhiteSpace(email) || !new EmailAddressAttribute().IsValid(email))
        {
            return ValidationMessages.InvalidEmail;
        }

        if (string.IsNullOrWhiteSpace(department))
        {
            return ValidationMessages.Required;
        }

        return department.Length > 100 ? ValidationMessages.InvalidDepartment : null;
    }

    private static string IdentityErrorMessage(IdentityResult result)
    {
        return string.Join(" ", result.Errors.Select(error => error.Description));
    }
}
