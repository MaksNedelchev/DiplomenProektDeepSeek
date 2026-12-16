using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;
using SchoolManagementSystem.Core.Enums;

namespace SchoolManagementSystem.Application.Services;

public class TeacherService : ITeacherService
{
    private readonly IAppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public TeacherService(IAppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<List<Teacher>> SearchAsync(string? search, bool? active)
    {
        var query = _db.Teachers.AsNoTracking().Include(t => t.IdentityUser).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(t =>
                t.FirstName.Contains(term) ||
                (t.MiddleName != null && t.MiddleName.Contains(term)) ||
                t.LastName.Contains(term) ||
                t.Email.Contains(term));
        }

        if (active.HasValue)
        {
            query = query.Where(t => t.IsActive == active.Value);
        }

        return await query.OrderBy(t => t.FirstName).ThenBy(t => t.LastName).ToListAsync();
    }

    public async Task<Teacher?> GetByIdAsync(int id) =>
        await _db.Teachers.AsNoTracking()
            .Include(t => t.IdentityUser)
            .Include(t => t.TeacherClassSubjects).ThenInclude(a => a.Subject)
            .Include(t => t.TeacherClassSubjects).ThenInclude(a => a.SchoolClass)
            .FirstOrDefaultAsync(t => t.Id == id);

    public async Task<Teacher?> GetByIdentityUserIdAsync(string identityUserId) =>
        await _db.Teachers.AsNoTracking()
            .Include(t => t.IdentityUser)
            .Include(t => t.TeacherClassSubjects).ThenInclude(a => a.Subject)
            .Include(t => t.TeacherClassSubjects).ThenInclude(a => a.SchoolClass)
            .FirstOrDefaultAsync(t => t.IdentityUserId == identityUserId);

    public async Task<List<Teacher>> GetAllActiveAsync() =>
        await _db.Teachers.AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.FirstName).ThenBy(t => t.LastName)
            .ToListAsync();

    public async Task<ServiceResult<int>> CreateAsync(TeacherInput input)
    {
        var errors = new List<string>();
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

        var roleResult = await _userManager.AddToRoleAsync(user, AppRoles.Teacher);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return ServiceResult<int>.Fail(IdentityErrorHelper.ToMessages(roleResult));
        }

        var teacher = new Teacher
        {
            FirstName = input.FirstName.Trim(),
            MiddleName = NullIfWhiteSpace(input.MiddleName),
            LastName = input.LastName.Trim(),
            Email = email,
            PhoneNumber = NullIfWhiteSpace(input.PhoneNumber),
            IdentityUserId = user.Id,
            IsActive = input.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        if (!input.IsActive)
        {
            user.LockoutEnd = DateTimeOffset.MaxValue;
            await _userManager.UpdateAsync(user);
        }

        try
        {
            _db.Teachers.Add(teacher);
            await _db.SaveChangesAsync();
            return ServiceResult<int>.Ok(teacher.Id);
        }
        catch (DbUpdateException)
        {
            await _userManager.DeleteAsync(user);
            return ServiceResult<int>.Fail("Възникна грешка при запис на преподавателя. Опитайте отново.");
        }
    }

    public async Task<ServiceResult> UpdateAsync(int id, TeacherInput input)
    {
        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.Id == id);
        if (teacher is null)
        {
            return ServiceResult.Fail("Преподавателят не е намерен.");
        }

        var user = await _userManager.FindByIdAsync(teacher.IdentityUserId);
        if (user is null)
        {
            return ServiceResult.Fail("Свързаният потребителски профил не е намерен.");
        }

        var email = input.Email.Trim();
        var existing = await _userManager.FindByEmailAsync(email);
        if (existing is not null && existing.Id != user.Id)
        {
            return ServiceResult.Fail("Вече съществува друг потребител с този имейл.");
        }

        teacher.FirstName = input.FirstName.Trim();
        teacher.MiddleName = NullIfWhiteSpace(input.MiddleName);
        teacher.LastName = input.LastName.Trim();
        teacher.Email = email;
        teacher.PhoneNumber = NullIfWhiteSpace(input.PhoneNumber);
        teacher.IsActive = input.IsActive;

        user.Email = email;
        user.UserName = email;
        user.PhoneNumber = teacher.PhoneNumber;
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
        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.Id == id);
        if (teacher is null)
        {
            return ServiceResult.Fail("Преподавателят не е намерен.");
        }

        var user = await _userManager.FindByIdAsync(teacher.IdentityUserId);
        if (user is null)
        {
            return ServiceResult.Fail("Свързаният потребителски профил не е намерен.");
        }

        teacher.IsActive = active;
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

    public async Task<List<TeacherClassSubject>> GetAssignmentsAsync(int teacherId) =>
        await _db.TeacherClassSubjects.AsNoTracking()
            .Where(a => a.TeacherId == teacherId)
            .Include(a => a.Subject)
            .Include(a => a.SchoolClass).ThenInclude(c => c.AcademicYear)
            .OrderBy(a => a.SchoolClass.Name).ThenBy(a => a.Subject.Name)
            .ToListAsync();

    public async Task<ServiceResult> SetAssignmentsAsync(int teacherId, IEnumerable<SubjectSelectionOption> selections)
    {
        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.Id == teacherId);
        if (teacher is null)
        {
            return ServiceResult.Fail("Преподавателят не е намерен.");
        }

        var distinct = selections
            .Select(s => (s.ClassId, s.SubjectId))
            .Distinct()
            .ToList();

        foreach (var (classId, subjectId) in distinct)
        {
            var classExists = await _db.Classes.AnyAsync(c => c.Id == classId);
            var subjectExists = await _db.Subjects.AnyAsync(s => s.Id == subjectId);
            if (!classExists || !subjectExists)
            {
                return ServiceResult.Fail("Избрана е невалидна комбинация клас – предмет.");
            }
        }

        var existing = await _db.TeacherClassSubjects.Where(a => a.TeacherId == teacherId).ToListAsync();
        _db.TeacherClassSubjects.RemoveRange(existing);

        foreach (var (classId, subjectId) in distinct)
        {
            _db.TeacherClassSubjects.Add(new TeacherClassSubject
            {
                TeacherId = teacherId,
                ClassId = classId,
                SubjectId = subjectId
            });
        }

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<List<TeacherAssignmentItem>> GetAssignmentItemsAsync(int teacherId) =>
        await _db.TeacherClassSubjects.AsNoTracking()
            .Where(a => a.TeacherId == teacherId)
            .Include(a => a.SchoolClass).ThenInclude(c => c.AcademicYear)
            .Include(a => a.Subject)
            .OrderBy(a => a.SchoolClass.Name).ThenBy(a => a.Subject.Name)
            .Select(a => new TeacherAssignmentItem
            {
                ClassId = a.ClassId,
                ClassName = a.SchoolClass.Name,
                SubjectId = a.SubjectId,
                SubjectName = a.Subject.Name,
                AcademicYearId = a.SchoolClass.AcademicYearId,
                AcademicYearName = a.SchoolClass.AcademicYear.Name
            })
            .ToListAsync();

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
