using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;

namespace SchoolManagementSystem.Application.Services;

public class TermService : ITermService
{
    private readonly IAppDbContext _db;

    public TermService(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Term>> GetAllAsync() =>
        await _db.Terms.AsNoTracking()
            .Include(t => t.AcademicYear)
            .OrderByDescending(t => t.AcademicYear.StartDate)
            .ThenBy(t => t.StartDate)
            .ToListAsync();

    public async Task<List<Term>> GetByYearAsync(int academicYearId) =>
        await _db.Terms.AsNoTracking()
            .Where(t => t.AcademicYearId == academicYearId)
            .OrderBy(t => t.StartDate)
            .ToListAsync();

    public async Task<Term?> GetByIdAsync(int id) =>
        await _db.Terms.AsNoTracking()
            .Include(t => t.AcademicYear)
            .FirstOrDefaultAsync(t => t.Id == id);

    public async Task<ServiceResult<int>> CreateAsync(TermInput input)
    {
        var errors = await ValidateAsync(input, null);
        if (errors.Count > 0)
        {
            return ServiceResult<int>.Fail(errors);
        }

        var term = new Term
        {
            Name = input.Name.Trim(),
            StartDate = input.StartDate,
            EndDate = input.EndDate,
            AcademicYearId = input.AcademicYearId
        };
        _db.Terms.Add(term);
        await _db.SaveChangesAsync();
        return ServiceResult<int>.Ok(term.Id);
    }

    public async Task<ServiceResult> UpdateAsync(int id, TermInput input)
    {
        var term = await _db.Terms.FirstOrDefaultAsync(t => t.Id == id);
        if (term is null)
        {
            return ServiceResult.Fail("Срокът не е намерен.");
        }

        var errors = await ValidateAsync(input, id);
        if (errors.Count > 0)
        {
            return ServiceResult.Fail(errors);
        }

        term.Name = input.Name.Trim();
        term.StartDate = input.StartDate;
        term.EndDate = input.EndDate;
        term.AcademicYearId = input.AcademicYearId;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private async Task<List<string>> ValidateAsync(TermInput input, int? excludeId)
    {
        var errors = new List<string>();
        var year = await _db.AcademicYears.FirstOrDefaultAsync(y => y.Id == input.AcademicYearId);
        if (year is null)
        {
            errors.Add("Избраната учебна година не съществува.");
            return errors;
        }

        if (input.EndDate <= input.StartDate)
        {
            errors.Add("Крайната дата на срока трябва да бъде след началната дата.");
        }

        if (input.StartDate < year.StartDate || input.EndDate > year.EndDate)
        {
            errors.Add($"Датите на срока трябва да бъдат в рамките на учебната година ({year.StartDate:dd.MM.yyyy} – {year.EndDate:dd.MM.yyyy}).");
        }

        var otherTerms = await _db.Terms.AsNoTracking()
            .Where(t => t.AcademicYearId == input.AcademicYearId && (!excludeId.HasValue || t.Id != excludeId.Value))
            .ToListAsync();

        if (excludeId is null && otherTerms.Count >= 2)
        {
            errors.Add("Учебната година може да има най-много два срока.");
        }

        if (otherTerms.Any(t => t.Name == input.Name.Trim()))
        {
            errors.Add("Вече съществува срок с това име в избраната учебна година.");
        }

        if (otherTerms.Any(t => t.StartDate <= input.EndDate && t.EndDate >= input.StartDate))
        {
            errors.Add("Срокът се припокрива с друг срок от същата учебна година.");
        }

        return errors;
    }
}
