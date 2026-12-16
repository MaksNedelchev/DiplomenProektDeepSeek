using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;

namespace SchoolManagementSystem.Application.Services;

public class ClassService : IClassService
{
    private readonly IAppDbContext _db;

    public ClassService(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<List<SchoolClass>> GetAllAsync(int? academicYearId = null, bool? active = null)
    {
        var query = _db.Classes.AsNoTracking()
            .Include(c => c.AcademicYear)
            .Include(c => c.ClassTeacher)
            .Include(c => c.Students)
            .AsQueryable();

        if (academicYearId.HasValue)
        {
            query = query.Where(c => c.AcademicYearId == academicYearId.Value);
        }

        if (active.HasValue)
        {
            query = query.Where(c => c.IsActive == active.Value);
        }

        return await query.OrderByDescending(c => c.AcademicYear.StartDate).ThenBy(c => c.Grade).ThenBy(c => c.Name).ToListAsync();
    }

    public async Task<SchoolClass?> GetByIdAsync(int id) =>
        await _db.Classes.AsNoTracking()
            .Include(c => c.AcademicYear)
            .Include(c => c.ClassTeacher)
            .Include(c => c.Students)
            .FirstOrDefaultAsync(c => c.Id == id);

    public async Task<ServiceResult<int>> CreateAsync(ClassInput input)
    {
        var errors = await ValidateAsync(input, null);
        if (errors.Count > 0)
        {
            return ServiceResult<int>.Fail(errors);
        }

        var entity = new SchoolClass
        {
            Name = input.Name.Trim(),
            Grade = input.Grade,
            ClassTeacherId = input.ClassTeacherId,
            AcademicYearId = input.AcademicYearId,
            IsActive = input.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _db.Classes.Add(entity);
        await _db.SaveChangesAsync();
        return ServiceResult<int>.Ok(entity.Id);
    }

    public async Task<ServiceResult> UpdateAsync(int id, ClassInput input)
    {
        var entity = await _db.Classes.FirstOrDefaultAsync(c => c.Id == id);
        if (entity is null)
        {
            return ServiceResult.Fail("Класът не е намерен.");
        }

        var errors = await ValidateAsync(input, id);
        if (errors.Count > 0)
        {
            return ServiceResult.Fail(errors);
        }

        entity.Name = input.Name.Trim();
        entity.Grade = input.Grade;
        entity.ClassTeacherId = input.ClassTeacherId;
        entity.AcademicYearId = input.AcademicYearId;
        entity.IsActive = input.IsActive;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> SetActiveAsync(int id, bool active)
    {
        var entity = await _db.Classes.FirstOrDefaultAsync(c => c.Id == id);
        if (entity is null)
        {
            return ServiceResult.Fail("Класът не е намерен.");
        }

        if (active)
        {
            var yearActive = await _db.AcademicYears.AnyAsync(y => y.Id == entity.AcademicYearId);
            if (!yearActive)
            {
                return ServiceResult.Fail("Класът не може да бъде активиран, защото учебната година не съществува.");
            }
        }

        entity.IsActive = active;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> MoveStudentAsync(int studentId, int toClassId)
    {
        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == studentId);
        if (student is null)
        {
            return ServiceResult.Fail("Ученикът не е намерен.");
        }

        var target = await _db.Classes.FirstOrDefaultAsync(c => c.Id == toClassId);
        if (target is null || !target.IsActive)
        {
            return ServiceResult.Fail("Целевият клас не съществува или е архивиран.");
        }

        if (student.ClassId == toClassId)
        {
            return ServiceResult.Fail("Ученикът вече е в този клас.");
        }

        student.ClassId = toClassId;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<List<Student>> GetStudentsAsync(int classId, bool onlyActive = true)
    {
        var query = _db.Students.AsNoTracking().Where(s => s.ClassId == classId);
        if (onlyActive)
        {
            query = query.Where(s => s.IsActive);
        }

        return await query.OrderBy(s => s.FirstName).ThenBy(s => s.LastName).ToListAsync();
    }

    public async Task<List<Student>> GetMovableStudentsAsync(int classId) =>
        await _db.Students.AsNoTracking()
            .Include(s => s.SchoolClass)
            .Where(s => s.IsActive && s.ClassId != classId)
            .OrderBy(s => s.SchoolClass.Name).ThenBy(s => s.FirstName).ThenBy(s => s.LastName)
            .ToListAsync();

    private async Task<List<string>> ValidateAsync(ClassInput input, int? excludeId)
    {
        var errors = new List<string>();
        var yearExists = await _db.AcademicYears.AnyAsync(y => y.Id == input.AcademicYearId);
        if (!yearExists)
        {
            errors.Add("Избраната учебна година не съществува.");
        }

        if (input.ClassTeacherId.HasValue)
        {
            var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.Id == input.ClassTeacherId.Value);
            if (teacher is null || !teacher.IsActive)
            {
                errors.Add("Избраният класен ръководител не съществува или е архивиран.");
            }
        }

        var name = input.Name.Trim();
        var duplicate = await _db.Classes.AnyAsync(c =>
            c.AcademicYearId == input.AcademicYearId &&
            c.Name == name &&
            (!excludeId.HasValue || c.Id != excludeId.Value));
        if (duplicate)
        {
            errors.Add("Вече съществува клас с това име в избраната учебна година.");
        }

        return errors;
    }
}
