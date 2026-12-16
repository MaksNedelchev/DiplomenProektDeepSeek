using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;

namespace SchoolManagementSystem.Application.Services;

public class SubjectService : ISubjectService
{
    private readonly IAppDbContext _db;

    public SubjectService(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Subject>> GetAllAsync(bool includeInactive = true)
    {
        var query = _db.Subjects.AsNoTracking().AsQueryable();
        if (!includeInactive)
        {
            query = query.Where(s => s.IsActive);
        }

        return await query.OrderBy(s => s.Name).ToListAsync();
    }

    public async Task<Subject?> GetByIdAsync(int id) =>
        await _db.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);

    public async Task<ServiceResult<int>> CreateAsync(SubjectInput input)
    {
        var name = input.Name.Trim();
        if (await _db.Subjects.AnyAsync(s => s.Name == name))
        {
            return ServiceResult<int>.Fail("Вече съществува предмет с това име.");
        }

        var entity = new Subject
        {
            Name = name,
            Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim(),
            IsActive = input.IsActive
        };
        _db.Subjects.Add(entity);
        await _db.SaveChangesAsync();
        return ServiceResult<int>.Ok(entity.Id);
    }

    public async Task<ServiceResult> UpdateAsync(int id, SubjectInput input)
    {
        var entity = await _db.Subjects.FirstOrDefaultAsync(s => s.Id == id);
        if (entity is null)
        {
            return ServiceResult.Fail("Предметът не е намерен.");
        }

        var name = input.Name.Trim();
        if (await _db.Subjects.AnyAsync(s => s.Id != id && s.Name == name))
        {
            return ServiceResult.Fail("Вече съществува друг предмет с това име.");
        }

        entity.Name = name;
        entity.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        entity.IsActive = input.IsActive;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> SetActiveAsync(int id, bool active)
    {
        var entity = await _db.Subjects.FirstOrDefaultAsync(s => s.Id == id);
        if (entity is null)
        {
            return ServiceResult.Fail("Предметът не е намерен.");
        }

        entity.IsActive = active;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
