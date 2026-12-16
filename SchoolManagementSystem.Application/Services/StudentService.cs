using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;
using SchoolManagementSystem.Core.Enums;

namespace SchoolManagementSystem.Application.Services;

public class StudentService : IStudentService
{
    private readonly IAppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public StudentService(IAppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<List<Student>> SearchAsync(string? search, int? classId, bool? active)
    {
        var query = _db.Students.AsNoTracking()
            .Include(s => s.SchoolClass)
            .Include(s => s.IdentityUser)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(s =>
                s.FirstName.Contains(term) ||
                (s.MiddleName != null && s.MiddleName.Contains(term)) ||
                s.LastName.Contains(term) ||
                s.Email.Contains(term));
        }

        if (classId.HasValue)
        {
            query = query.Where(s => s.ClassId == classId.Value);
        }

        if (active.HasValue)
        {
            query = query.Where(s => s.IsActive == active.Value);
        }

        return await query.OrderBy(s => s.FirstName).ThenBy(s => s.LastName).ToListAsync();
    }

    public async Task<Student?> GetByIdAsync(int id) =>
        await _db.Students.AsNoTracking()
            .Include(s => s.SchoolClass).ThenInclude(c => c.AcademicYear)
            .Include(s => s.SchoolClass).ThenInclude(c => c.ClassTeacher)
            .Include(s => s.IdentityUser)
            .FirstOrDefaultAsync(s => s.Id == id);

    public async Task<Student?> GetByIdentityUserIdAsync(string identityUserId) =>
        await _db.Students.AsNoTracking()
            .Include(s => s.SchoolClass).ThenInclude(c => c.AcademicYear)
            .Include(s => s.SchoolClass).ThenInclude(c => c.ClassTeacher)
            .Include(s => s.IdentityUser)
            .FirstOrDefaultAsync(s => s.IdentityUserId == identityUserId);

    public async Task<ServiceResult<int>> CreateAsync(StudentInput input)
    {
        var errors = new List<string>();
        var schoolClass = await _db.Classes.FirstOrDefaultAsync(c => c.Id == input.ClassId);
        if (schoolClass is null || !schoolClass.IsActive)
        {
            errors.Add("Избраният клас не съществува или е архивиран.");
        }

        var email = input.Email.Trim();
        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            errors.Add("Вече съществува потребител с този имейл.");
        }

        if (string.IsNullOrWhiteSpace(input.Password))
        {
            errors.Add("Началната парола е задължителна.");
        }

        if (errors.Count > 0)
        {
            return ServiceResult<int>.Fail(errors);
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            PhoneNumber = input.PhoneNumber,
            LockoutEnabled = true
        };

        var createResult = await _userManager.CreateAsync(user, input.Password!);
        if (!createResult.Succeeded)
        {
            return ServiceResult<int>.Fail(IdentityErrorHelper.ToMessages(createResult));
        }

        var roleResult = await _userManager.AddToRoleAsync(user, AppRoles.Student);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return ServiceResult<int>.Fail(IdentityErrorHelper.ToMessages(roleResult));
        }

        var student = new Student
        {
            FirstName = input.FirstName.Trim(),
            MiddleName = NullIfWhiteSpace(input.MiddleName),
            LastName = input.LastName.Trim(),
            Email = email,
            PhoneNumber = NullIfWhiteSpace(input.PhoneNumber),
            ClassId = input.ClassId,
            IdentityUserId = user.Id,
            IsActive = input.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        if (!input.IsActive)
        {
            await LockUserAsync(user, true);
        }

        try
        {
            _db.Students.Add(student);
            await _db.SaveChangesAsync();
            return ServiceResult<int>.Ok(student.Id);
        }
        catch (DbUpdateException)
        {
            await _userManager.DeleteAsync(user);
            return ServiceResult<int>.Fail("Възникна грешка при запис на ученика. Проверете данните и опитайте отново.");
        }
    }

    public async Task<ServiceResult> UpdateAsync(int id, StudentInput input)
    {
        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == id);
        if (student is null)
        {
            return ServiceResult.Fail("Ученикът не е намерен.");
        }

        var errors = new List<string>();
        var schoolClass = await _db.Classes.FirstOrDefaultAsync(c => c.Id == input.ClassId);
        if (schoolClass is null)
        {
            errors.Add("Избраният клас не съществува.");
        }

        var user = await _userManager.FindByIdAsync(student.IdentityUserId);
        if (user is null)
        {
            return ServiceResult.Fail("Свързаният потребителски профил не е намерен.");
        }

        var email = input.Email.Trim();
        var existing = await _userManager.FindByEmailAsync(email);
        if (existing is not null && existing.Id != user.Id)
        {
            errors.Add("Вече съществува друг потребител с този имейл.");
        }

        if (errors.Count > 0)
        {
            return ServiceResult.Fail(errors);
        }

        student.FirstName = input.FirstName.Trim();
        student.MiddleName = NullIfWhiteSpace(input.MiddleName);
        student.LastName = input.LastName.Trim();
        student.Email = email;
        student.PhoneNumber = NullIfWhiteSpace(input.PhoneNumber);
        student.ClassId = input.ClassId;
        student.IsActive = input.IsActive;

        user.Email = email;
        user.UserName = email;
        user.PhoneNumber = student.PhoneNumber;
        user.LockoutEnd = input.IsActive ? null : DateTimeOffset.MaxValue;
        user.LockoutEnabled = true;

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return ServiceResult.Fail(IdentityErrorHelper.ToMessages(updateResult));
        }

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> SetActiveAsync(int id, bool active)
    {
        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == id);
        if (student is null)
        {
            return ServiceResult.Fail("Ученикът не е намерен.");
        }

        var user = await _userManager.FindByIdAsync(student.IdentityUserId);
        if (user is null)
        {
            return ServiceResult.Fail("Свързаният потребителски профил не е намерен.");
        }

        student.IsActive = active;
        user.LockoutEnd = active ? null : DateTimeOffset.MaxValue;
        user.LockoutEnabled = true;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return ServiceResult.Fail(IdentityErrorHelper.ToMessages(result));
        }

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<List<Student>> GetRecentAsync(int count) =>
        await _db.Students.AsNoTracking()
            .Include(s => s.SchoolClass)
            .OrderByDescending(s => s.CreatedAt)
            .ThenByDescending(s => s.Id)
            .Take(count)
            .ToListAsync();

    public async Task<List<Student>> GetActiveByClassAsync(int classId) =>
        await _db.Students.AsNoTracking()
            .Where(s => s.ClassId == classId && s.IsActive)
            .OrderBy(s => s.FirstName).ThenBy(s => s.LastName)
            .ToListAsync();

    private async Task LockUserAsync(ApplicationUser user, bool locked)
    {
        user.LockoutEnabled = true;
        user.LockoutEnd = locked ? DateTimeOffset.MaxValue : null;
        await _userManager.UpdateAsync(user);
    }

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
