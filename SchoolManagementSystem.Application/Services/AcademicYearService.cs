using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;

namespace SchoolManagementSystem.Application.Services;

public class AcademicYearService : IAcademicYearService
{
    private readonly IAppDbContext _db;

    public AcademicYearService(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<List<AcademicYear>> GetAllAsync() =>
        await _db.AcademicYears.AsNoTracking()
            .Include(y => y.Terms)
            .OrderByDescending(y => y.StartDate)
            .ToListAsync();

    public async Task<AcademicYear?> GetByIdAsync(int id) =>
        await _db.AcademicYears.AsNoTracking()
            .Include(y => y.Terms)
            .FirstOrDefaultAsync(y => y.Id == id);

    public async Task<AcademicYear?> GetActiveAsync() =>
        await _db.AcademicYears.AsNoTracking()
            .Include(y => y.Terms)
            .FirstOrDefaultAsync(y => y.IsActive);

    public async Task<ServiceResult<int>> CreateAsync(AcademicYearInput input)
    {
        var errors = ValidateDatesAndName(input);
        var name = input.Name.Trim();
        if (await _db.AcademicYears.AnyAsync(y => y.Name == name))
        {
            errors.Add("Вече съществува учебна година с това име.");
        }

        if (errors.Count > 0)
        {
            return ServiceResult<int>.Fail(errors);
        }

        if (input.IsActive)
        {
            await DeactivateAllAsync();
        }

        var year = new AcademicYear
        {
            Name = name,
            StartDate = input.StartDate,
            EndDate = input.EndDate,
            IsActive = input.IsActive
        };

        // Всяка учебна година автоматично получава два срока; администраторът може да редактира датите им.
        var middle = input.StartDate.AddDays((input.EndDate.DayNumber - input.StartDate.DayNumber) / 2);
        year.Terms.Add(new Term
        {
            Name = "Първи срок",
            StartDate = input.StartDate,
            EndDate = middle
        });
        year.Terms.Add(new Term
        {
            Name = "Втори срок",
            StartDate = middle.AddDays(1),
            EndDate = input.EndDate
        });

        _db.AcademicYears.Add(year);
        await _db.SaveChangesAsync();
        return ServiceResult<int>.Ok(year.Id);
    }

    public async Task<ServiceResult> UpdateAsync(int id, AcademicYearInput input)
    {
        var year = await _db.AcademicYears.Include(y => y.Terms).FirstOrDefaultAsync(y => y.Id == id);
        if (year is null)
        {
            return ServiceResult.Fail("Учебната година не е намерена.");
        }

        var errors = ValidateDatesAndName(input);
        var name = input.Name.Trim();
        if (await _db.AcademicYears.AnyAsync(y => y.Id != id && y.Name == name))
        {
            errors.Add("Вече съществува друга учебна година с това име.");
        }

        foreach (var term in year.Terms)
        {
            if (term.StartDate < input.StartDate || term.EndDate > input.EndDate)
            {
                errors.Add($"Срокът „{term.Name}“ е извън новите дати на учебната година. Първо коригирайте датите на срока.");
                break;
            }
        }

        if (errors.Count > 0)
        {
            return ServiceResult.Fail(errors);
        }

        if (input.IsActive)
        {
            await DeactivateAllAsync();
        }

        year.Name = name;
        year.StartDate = input.StartDate;
        year.EndDate = input.EndDate;
        year.IsActive = input.IsActive;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> SetActiveAsync(int id)
    {
        var year = await _db.AcademicYears.FirstOrDefaultAsync(y => y.Id == id);
        if (year is null)
        {
            return ServiceResult.Fail("Учебната година не е намерена.");
        }

        await DeactivateAllAsync();
        year.IsActive = true;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private async Task DeactivateAllAsync()
    {
        var activeYears = await _db.AcademicYears.Where(y => y.IsActive).ToListAsync();
        foreach (var year in activeYears)
        {
            year.IsActive = false;
        }
    }

    private static List<string> ValidateDatesAndName(AcademicYearInput input)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(input.Name))
        {
            errors.Add("Името на учебната година е задължително.");
        }

        if (input.EndDate <= input.StartDate)
        {
            errors.Add("Крайната дата трябва да бъде след началната дата.");
        }
        else if (input.EndDate.DayNumber - input.StartDate.DayNumber < 2)
        {
            errors.Add("Учебната година трябва да обхваща поне три дни, за да има два срока.");
        }

        return errors;
    }
}
