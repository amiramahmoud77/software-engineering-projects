using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sms.Web.Common;
using Sms.Web.Common.Extensions;
using Sms.Web.Data;
using Sms.Web.Models;
using Sms.Web.Services.Common;
using Sms.Web.ViewModels.Admin.Students;

namespace Sms.Web.Services.Admin;

public sealed class StudentService(
    AppDbContext dbContext,
    UserManager<ApplicationUser> userManager)
    : IStudentService
{
    private static readonly Regex PhonePattern = new(@"^[\d+\-\s]{7,20}$", RegexOptions.Compiled);

    public async Task<Result<PagedList<StudentListItemVm>>> GetAllAsync(
        string? search,
        int page,
        int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var normalizedSearch = search?.Trim();
        var query = dbContext.Students.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            query = query.Where(student =>
                student.User.FullName.Contains(normalizedSearch) ||
                student.User.Email!.Contains(normalizedSearch) ||
                student.Phone.Contains(normalizedSearch));
        }

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        page = totalPages == 0 ? 1 : Math.Min(page, totalPages);
        // Roster order: students are listed in the order they joined, so the seeded roster
        // reads the same way on every run.
        var items = await query
            .OrderBy(student => student.StudentId)
            .Paginate(page, pageSize)
            .Select(student => new StudentListItemVm
            {
                StudentId = student.StudentId,
                FullName = student.User.FullName,
                Email = student.User.Email!,
                Phone = student.Phone
            })
            .ToListAsync();

        return Result<PagedList<StudentListItemVm>>.Success(new PagedList<StudentListItemVm>
        {
            Items = items,
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    public async Task<Result<StudentDetailsVm>> GetByIdAsync(int id)
    {
        var student = await dbContext.Students
            .AsNoTracking()
            .Where(item => item.StudentId == id)
            .Select(item => new StudentDetailsVm
            {
                StudentId = item.StudentId,
                FullName = item.User.FullName,
                Email = item.User.Email!,
                Phone = item.Phone,
                CreatedAtUtc = item.CreatedAtUtc
            })
            .FirstOrDefaultAsync();

        return student is null
            ? Result<StudentDetailsVm>.Failure(ValidationMessages.NotFound)
            : Result<StudentDetailsVm>.Success(student);
    }

    public async Task<Result<StudentDetailsVm>> CreateAsync(StudentCreateVm model)
    {
        ArgumentNullException.ThrowIfNull(model);
        model.FullName = model.FullName?.Trim() ?? string.Empty;
        model.Email = model.Email?.Trim() ?? string.Empty;
        model.Phone = model.Phone?.Trim() ?? string.Empty;

        var validationError = Validate(model.FullName, model.Email, model.Phone);
        if (validationError is not null)
        {
            return Result<StudentDetailsVm>.Failure(validationError);
        }

        if (string.IsNullOrWhiteSpace(model.Password))
        {
            return Result<StudentDetailsVm>.Failure(ValidationMessages.Required);
        }

        if (await userManager.FindByEmailAsync(model.Email) is not null)
        {
            return Result<StudentDetailsVm>.Failure(ValidationMessages.DuplicateEmail);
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

                return Result<StudentDetailsVm>.Failure(IdentityErrorMessage(createResult));
            }

            var roleResult = await userManager.AddToRoleAsync(user, "Student");
            if (!roleResult.Succeeded)
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync();
                }

                return Result<StudentDetailsVm>.Failure(IdentityErrorMessage(roleResult));
            }

            var student = new Student
            {
                UserId = user.Id,
                Phone = model.Phone,
                CreatedAtUtc = DateTime.UtcNow
            };
            dbContext.Students.Add(student);
            await dbContext.SaveChangesAsync();
            if (transaction is not null)
            {
                await transaction.CommitAsync();
            }

            return Result<StudentDetailsVm>.Success(new StudentDetailsVm
            {
                StudentId = student.StudentId,
                FullName = user.FullName,
                Email = user.Email!,
                Phone = student.Phone,
                CreatedAtUtc = student.CreatedAtUtc
            });
        }
        catch (DbUpdateException exception)
            when (SqlServerErrorHelper.IsUniqueConstraintViolation(exception))
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync();
            }

            return Result<StudentDetailsVm>.Failure(ValidationMessages.DuplicateEmail);
        }
    }

    public async Task<Result> UpdateAsync(int id, StudentEditVm model)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (model.StudentId != id)
        {
            return Result.Failure(ValidationMessages.InvalidRequest);
        }

        model.FullName = model.FullName?.Trim() ?? string.Empty;
        model.Email = model.Email?.Trim() ?? string.Empty;
        model.Phone = model.Phone?.Trim() ?? string.Empty;
        var validationError = Validate(model.FullName, model.Email, model.Phone);
        if (validationError is not null)
        {
            return Result.Failure(validationError);
        }

        var student = await dbContext.Students
            .Include(item => item.User)
            .FirstOrDefaultAsync(item => item.StudentId == id);
        if (student is null)
        {
            return Result.Failure(ValidationMessages.NotFound);
        }

        var existingUser = await userManager.FindByEmailAsync(model.Email);
        if (existingUser is not null && existingUser.Id != student.UserId)
        {
            return Result.Failure(ValidationMessages.DuplicateEmail);
        }

        await using var transaction = await DatabaseTransaction.BeginIfRelationalAsync(dbContext);
        try
        {
            student.User.FullName = model.FullName;
            student.User.Email = model.Email;
            student.User.UserName = model.Email;
            student.Phone = model.Phone;

            var updateResult = await userManager.UpdateAsync(student.User);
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
        var student = await dbContext.Students
            .Include(item => item.User)
            .FirstOrDefaultAsync(item => item.StudentId == id);
        if (student is null)
        {
            return Result.Failure(ValidationMessages.NotFound);
        }

        await using var transaction = await DatabaseTransaction.BeginIfRelationalAsync(dbContext);
        student.IsDeleted = true;
        student.User.IsDeleted = true;

        var updateResult = await userManager.UpdateAsync(student.User);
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

    public async Task<Result<IReadOnlyList<StudentDropdownItemVm>>> GetAllForDropdownAsync()
    {
        var students = await dbContext.Students
            .AsNoTracking()
            .OrderBy(student => student.User.FullName)
            .Select(student => new StudentDropdownItemVm
            {
                StudentId = student.StudentId,
                FullName = student.User.FullName
            })
            .ToListAsync();

        return Result<IReadOnlyList<StudentDropdownItemVm>>.Success(students);
    }

    private static string? Validate(string fullName, string email, string phone)
    {
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Length > 100)
        {
            return ValidationMessages.InvalidFullName;
        }

        if (string.IsNullOrWhiteSpace(email) || !new EmailAddressAttribute().IsValid(email))
        {
            return ValidationMessages.InvalidEmail;
        }

        return PhonePattern.IsMatch(phone) ? null : ValidationMessages.InvalidPhone;
    }

    private static string IdentityErrorMessage(IdentityResult result)
    {
        return string.Join(" ", result.Errors.Select(error => error.Description));
    }
}
