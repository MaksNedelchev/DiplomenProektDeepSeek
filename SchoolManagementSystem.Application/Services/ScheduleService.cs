using System.Data;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;
using SchoolManagementSystem.Core.Enums;

namespace SchoolManagementSystem.Application.Services;

public class ScheduleService : IScheduleService
{
    private readonly IAppDbContext _db;
    private readonly IScheduleLock _scheduleLock;

    public ScheduleService(IAppDbContext db, IScheduleLock scheduleLock)
    {
        _db = db;
        _scheduleLock = scheduleLock;
    }

    public async Task<List<ScheduleEntry>> GetWeeklyScheduleAsync(int classId, int academicYearId) =>
        await _db.ScheduleEntries.AsNoTracking()
            .Where(e => e.ClassId == classId && e.AcademicYearId == academicYearId)
            .Include(e => e.Subject)
            .Include(e => e.Teacher)
            .Include(e => e.SchoolClass)
            .OrderBy(e => e.DayOfWeek).ThenBy(e => e.LessonNumber)
            .ToListAsync();

    public async Task<List<ScheduleEntry>> GetTeacherScheduleAsync(int teacherId, int academicYearId) =>
        await _db.ScheduleEntries.AsNoTracking()
            .Where(e => e.TeacherId == teacherId && e.AcademicYearId == academicYearId)
            .Include(e => e.Subject)
            .Include(e => e.SchoolClass)
            .Include(e => e.Teacher)
            .OrderBy(e => e.DayOfWeek).ThenBy(e => e.LessonNumber)
            .ToListAsync();

    public async Task<ScheduleEntry?> GetByIdAsync(int id) =>
        await _db.ScheduleEntries.AsNoTracking()
            .Include(e => e.Subject)
            .Include(e => e.Teacher)
            .Include(e => e.SchoolClass)
            .Include(e => e.AcademicYear)
            .FirstOrDefaultAsync(e => e.Id == id);

    public async Task<ServiceResult<int>> CreateAsync(ScheduleEntryInput input)
    {
        await using var scheduleLock = await _scheduleLock.AcquireAsync();
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var errors = await ValidateAndFindConflictsAsync(input, null);
        if (errors.Count > 0)
        {
            await transaction.RollbackAsync();
            return ServiceResult<int>.Fail(errors);
        }

        var entity = new ScheduleEntry
        {
            ClassId = input.ClassId,
            SubjectId = input.SubjectId,
            TeacherId = input.TeacherId,
            DayOfWeek = input.DayOfWeek,
            LessonNumber = input.LessonNumber,
            StartTime = input.StartTime,
            EndTime = input.EndTime,
            AcademicYearId = input.AcademicYearId
        };

        try
        {
            _db.ScheduleEntries.Add(entity);
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
            return ServiceResult<int>.Ok(entity.Id);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            return ServiceResult<int>.Fail("Възникна конфликт при запис на учебния час. Разписанието не е променено.");
        }
    }

    public async Task<ServiceResult> UpdateAsync(int id, ScheduleEntryInput input)
    {
        await using var scheduleLock = await _scheduleLock.AcquireAsync();
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var entity = await _db.ScheduleEntries.FirstOrDefaultAsync(e => e.Id == id);
        if (entity is null)
        {
            await transaction.RollbackAsync();
            return ServiceResult.Fail("Учебният час не е намерен.");
        }

        var errors = await ValidateAndFindConflictsAsync(input, id);
        if (errors.Count > 0)
        {
            await transaction.RollbackAsync();
            return ServiceResult.Fail(errors);
        }

        entity.ClassId = input.ClassId;
        entity.SubjectId = input.SubjectId;
        entity.TeacherId = input.TeacherId;
        entity.DayOfWeek = input.DayOfWeek;
        entity.LessonNumber = input.LessonNumber;
        entity.StartTime = input.StartTime;
        entity.EndTime = input.EndTime;
        entity.AcademicYearId = input.AcademicYearId;

        try
        {
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
            return ServiceResult.Ok();
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            return ServiceResult.Fail("Възникна конфликт при запис на учебния час. Разписанието не е променено.");
        }
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        await using var scheduleLock = await _scheduleLock.AcquireAsync();
        var entity = await _db.ScheduleEntries.FirstOrDefaultAsync(e => e.Id == id);
        if (entity is null)
        {
            return ServiceResult.Fail("Учебният час не е намерен.");
        }

        _db.ScheduleEntries.Remove(entity);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<List<TeacherClassSubject>> GetEligibleAssignmentsAsync(int academicYearId) =>
        await _db.TeacherClassSubjects.AsNoTracking()
            .Where(a => a.SchoolClass.AcademicYearId == academicYearId)
            .Include(a => a.Teacher)
            .Include(a => a.Subject)
            .Include(a => a.SchoolClass)
            .OrderBy(a => a.SchoolClass.Name).ThenBy(a => a.Subject.Name)
            .ToListAsync();

    /// <summary>
    /// Централизирана валидация и проверка за конфликти.
    /// Извиква се в сериализируема транзакция под междупроцесова ключалка.
    /// </summary>
    private async Task<List<string>> ValidateAndFindConflictsAsync(ScheduleEntryInput input, int? excludeId)
    {
        var errors = new List<string>();

        if (!Enum.IsDefined(typeof(SchoolDayOfWeek), input.DayOfWeek))
        {
            errors.Add("Денят трябва да бъде между понеделник и петък.");
        }

        if (input.LessonNumber < 1 || input.LessonNumber > 7)
        {
            errors.Add("Поредният номер на часа трябва да бъде между 1 и 7.");
        }

        if (input.StartTime < TimeSpan.Zero || input.EndTime > TimeSpan.FromDays(1) || input.EndTime <= input.StartTime)
        {
            errors.Add("Началният час трябва да бъде преди крайния час.");
        }

        var schoolClass = await _db.Classes.FirstOrDefaultAsync(c => c.Id == input.ClassId);
        if (schoolClass is null)
        {
            errors.Add("Избраният клас не съществува.");
        }
        else if (!schoolClass.IsActive)
        {
            errors.Add("Избраният клас е архивиран.");
        }
        else if (schoolClass.AcademicYearId != input.AcademicYearId)
        {
            errors.Add("Класът не принадлежи на избраната учебна година.");
        }

        var subject = await _db.Subjects.FirstOrDefaultAsync(s => s.Id == input.SubjectId);
        if (subject is null || !subject.IsActive)
        {
            errors.Add("Избраният предмет не съществува или е архивиран.");
        }

        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.Id == input.TeacherId);
        if (teacher is null || !teacher.IsActive)
        {
            errors.Add("Избраният преподавател не съществува или е архивиран.");
        }

        var yearExists = await _db.AcademicYears.AnyAsync(y => y.Id == input.AcademicYearId);
        if (!yearExists)
        {
            errors.Add("Избраната учебна година не съществува.");
        }

        if (errors.Count > 0)
        {
            return errors;
        }

        var isQualified = await _db.TeacherClassSubjects.AnyAsync(a =>
            a.TeacherId == input.TeacherId &&
            a.SubjectId == input.SubjectId &&
            a.ClassId == input.ClassId);
        if (!isQualified)
        {
            errors.Add("Преподавателят не преподава избрания предмет в избрания клас.");
            return errors;
        }

        var hasIdFilter = excludeId.HasValue;
        var excludedId = excludeId ?? 0;

        // Правила 1, 2, 3 и 5: припокриване на времеви интервали.
        // Existing.StartTime < New.EndTime AND Existing.EndTime > New.StartTime.
        // Кандидатите се филтрират по година/ден/участник в базата, а сравнението на
        // интервалите се прави в паметта – така логиката е еднаква за MySQL и SQLite
        // (SQLite няма вградена транслация за TimeSpan сравнения).
        var scheduleCandidates = await _db.ScheduleEntries.AsNoTracking()
            .Where(e => e.AcademicYearId == input.AcademicYearId &&
                        e.DayOfWeek == input.DayOfWeek &&
                        (!hasIdFilter || e.Id != excludedId) &&
                        (e.ClassId == input.ClassId || e.TeacherId == input.TeacherId))
            .Include(e => e.Subject)
            .Include(e => e.Teacher)
            .Include(e => e.SchoolClass)
            .OrderBy(e => e.LessonNumber)
            .ToListAsync();

        var overlapping = scheduleCandidates
            .Where(e => e.StartTime < input.EndTime && e.EndTime > input.StartTime)
            .ToList();

        foreach (var existing in overlapping.Where(e => e.ClassId == input.ClassId))
        {
            errors.Add($"Конфликт с класа: клас {existing.SchoolClass.Name} вече има учебен час по „{existing.Subject.Name}“ в този интервал ({FormatTime(existing.StartTime)}–{FormatTime(existing.EndTime)}).");
        }

        foreach (var existing in overlapping.Where(e => e.TeacherId == input.TeacherId))
        {
            errors.Add($"Конфликт с преподавателя: {existing.Teacher.FullName} вече преподава по „{existing.Subject.Name}“ в клас {existing.SchoolClass.Name} в този интервал ({FormatTime(existing.StartTime)}–{FormatTime(existing.EndTime)}).");
        }

        // Правило 4: няма дублиране на учебен час за същия клас, ден и пореден номер.
        var duplicateClassSlot = await _db.ScheduleEntries.AsNoTracking()
            .AnyAsync(e => e.AcademicYearId == input.AcademicYearId &&
                           e.ClassId == input.ClassId &&
                           e.DayOfWeek == input.DayOfWeek &&
                           e.LessonNumber == input.LessonNumber &&
                           (!hasIdFilter || e.Id != excludedId));
        if (duplicateClassSlot)
        {
            errors.Add($"Конфликт с класа: класът вече има учебен час с номер {input.LessonNumber} в {DayName(input.DayOfWeek)}.");
        }

        // Правило 5: преподавателят не може да има втори час в същия ден и пореден номер.
        var duplicateTeacherSlot = await _db.ScheduleEntries.AsNoTracking()
            .Include(e => e.SchoolClass)
            .Include(e => e.Subject)
            .Where(e => e.AcademicYearId == input.AcademicYearId &&
                        e.TeacherId == input.TeacherId &&
                        e.DayOfWeek == input.DayOfWeek &&
                        e.LessonNumber == input.LessonNumber &&
                        (!hasIdFilter || e.Id != excludedId))
            .ToListAsync();
        foreach (var existing in duplicateTeacherSlot)
        {
            errors.Add($"Конфликт с преподавателя: {teacher!.FullName} вече има час номер {input.LessonNumber} в {DayName(input.DayOfWeek)} с клас {existing.SchoolClass.Name} по „{existing.Subject.Name}“.");
        }

        return errors.Distinct().ToList();
    }

    private static string FormatTime(TimeSpan time) => time.ToString(@"hh\:mm");

    private static string DayName(SchoolDayOfWeek day) => day switch
    {
        SchoolDayOfWeek.Monday => "понеделник",
        SchoolDayOfWeek.Tuesday => "вторник",
        SchoolDayOfWeek.Wednesday => "сряда",
        SchoolDayOfWeek.Thursday => "четвъртък",
        SchoolDayOfWeek.Friday => "петък",
        _ => day.ToString()
    };
}


