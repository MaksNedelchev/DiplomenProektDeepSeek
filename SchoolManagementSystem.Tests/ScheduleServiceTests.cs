using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Application.Services;
using SchoolManagementSystem.Core.Enums;
using SchoolManagementSystem.Tests.TestInfrastructure;

namespace SchoolManagementSystem.Tests;

/// <summary>
/// 7+ сценария за конфликти в разписанието (ScheduleService).
/// Правило за припокриване: Existing.StartTime &lt; New.EndTime AND Existing.EndTime &gt; New.StartTime.
/// </summary>
public class ScheduleServiceTests
{
    private static async Task<ServiceTestContext<ScheduleService>> SetupAsync()
    {
        var database = await SqliteTestDatabase.CreateAsync();
        var ids = await TestData.SeedBasicsAsync(database.Db);
        var service = new ScheduleService(database.Db, new NoOpScheduleLock());
        return new ServiceTestContext<ScheduleService> { Db = database, Ids = ids, Service = service };
    }

    private static async Task AddExistingAsync(SqliteTestDatabase db, SeedIds ids, ScheduleEntryInput input)
    {
        db.Db.ScheduleEntries.Add(TestData.Entity(ids, input));
        await db.Db.SaveChangesAsync();
    }

    [Fact]
    public async Task Create_WhenClassIntervalOverlaps_ReturnsConflictNamingClass()
    {
        // Съществуващ час: 8А, понеделник, 1 час, 08:00–08:40.
        // Нов час: същият клас, 08:20–09:00 (частично припокриване), различен преподавател.
        await using var ctx = await SetupAsync();
        await AddExistingAsync(ctx.Db, ctx.Ids, TestData.Entry(
            ctx.Ids, ctx.Ids.Class8AId, ctx.Ids.MathId, ctx.Ids.Teacher1Id,
            SchoolDayOfWeek.Monday, 1, 8, 0));

        var result = await ctx.Service.CreateAsync(TestData.Entry(
            ctx.Ids, ctx.Ids.Class8AId, ctx.Ids.PhysicsId, ctx.Ids.Teacher2Id,
            SchoolDayOfWeek.Monday, 2, 8, 20));

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("Конфликт с класа") && e.Contains("8А"));
        Assert.DoesNotContain(result.Errors, e => e.Contains("Конфликт с преподавателя"));
        Assert.Equal(1, await ctx.Db.Db.ScheduleEntries.CountAsync());
    }

    [Fact]
    public async Task Create_WhenTeacherIntervalOverlaps_ReturnsConflictNamingTeacher()
    {
        // Анна Иванова има час в 8А, 08:00–08:40. Нов час в 8Б, 08:20–09:00, същия преподавател.
        await using var ctx = await SetupAsync();
        await AddExistingAsync(ctx.Db, ctx.Ids, TestData.Entry(
            ctx.Ids, ctx.Ids.Class8AId, ctx.Ids.MathId, ctx.Ids.Teacher1Id,
            SchoolDayOfWeek.Monday, 1, 8, 0));

        var result = await ctx.Service.CreateAsync(TestData.Entry(
            ctx.Ids, ctx.Ids.Class8BId, ctx.Ids.MathId, ctx.Ids.Teacher1Id,
            SchoolDayOfWeek.Monday, 2, 8, 20));

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("Конфликт с преподавателя") && e.Contains("Анна Иванова"));
        Assert.DoesNotContain(result.Errors, e => e.Contains("Конфликт с класа"));
        Assert.Equal(1, await ctx.Db.Db.ScheduleEntries.CountAsync());
    }

    [Fact]
    public async Task Create_WhenTeacherHasSecondLessonInSameDayAndLessonNumber_ReturnsDoubleBookingConflict()
    {
        // Двойно ангажиране: различен времеви интервал (без припокриване), но същият ден и номер час
        // за един и същ преподавател в друг клас.
        await using var ctx = await SetupAsync();
        await AddExistingAsync(ctx.Db, ctx.Ids, TestData.Entry(
            ctx.Ids, ctx.Ids.Class8AId, ctx.Ids.MathId, ctx.Ids.Teacher1Id,
            SchoolDayOfWeek.Monday, 1, 8, 0));

        var result = await ctx.Service.CreateAsync(TestData.Entry(
            ctx.Ids, ctx.Ids.Class8BId, ctx.Ids.MathId, ctx.Ids.Teacher1Id,
            SchoolDayOfWeek.Monday, 1, 9, 0));

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("Конфликт с преподавателя")
                                            && e.Contains("Анна Иванова")
                                            && e.Contains("час номер 1")
                                            && e.Contains("понеделник"));
        Assert.Equal(1, await ctx.Db.Db.ScheduleEntries.CountAsync());
    }

    [Fact]
    public async Task Create_WhenClassAlreadyHasSameDayAndLessonNumber_ReturnsDuplicateClassSlotConflict()
    {
        // Същият клас, ден и номер на часа, но в различен времеви интервал (без припокриване).
        await using var ctx = await SetupAsync();
        await AddExistingAsync(ctx.Db, ctx.Ids, TestData.Entry(
            ctx.Ids, ctx.Ids.Class8AId, ctx.Ids.MathId, ctx.Ids.Teacher1Id,
            SchoolDayOfWeek.Monday, 3, 8, 0));

        var result = await ctx.Service.CreateAsync(TestData.Entry(
            ctx.Ids, ctx.Ids.Class8AId, ctx.Ids.PhysicsId, ctx.Ids.Teacher2Id,
            SchoolDayOfWeek.Monday, 3, 10, 0));

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("Конфликт с класа")
                                            && e.Contains("номер 3")
                                            && e.Contains("понеделник"));
        Assert.Equal(1, await ctx.Db.Db.ScheduleEntries.CountAsync());
    }

    [Fact]
    public async Task Create_WhenIntervalsOnlyTouch_DoesNotConflictAndSucceeds()
    {
        // 08:00–08:40 и 08:40–09:20 не се припокриват (EndTime == StartTime).
        await using var ctx = await SetupAsync();
        await AddExistingAsync(ctx.Db, ctx.Ids, TestData.Entry(
            ctx.Ids, ctx.Ids.Class8AId, ctx.Ids.MathId, ctx.Ids.Teacher1Id,
            SchoolDayOfWeek.Monday, 1, 8, 0));

        var result = await ctx.Service.CreateAsync(TestData.Entry(
            ctx.Ids, ctx.Ids.Class8AId, ctx.Ids.PhysicsId, ctx.Ids.Teacher2Id,
            SchoolDayOfWeek.Monday, 2, 8, 40));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.True(result.Data > 0);
        Assert.Equal(2, await ctx.Db.Db.ScheduleEntries.CountAsync());
    }

    [Fact]
    public async Task Create_WhenNoConflictInDifferentDayAndTime_Succeeds()
    {
        await using var ctx = await SetupAsync();
        await AddExistingAsync(ctx.Db, ctx.Ids, TestData.Entry(
            ctx.Ids, ctx.Ids.Class8AId, ctx.Ids.MathId, ctx.Ids.Teacher1Id,
            SchoolDayOfWeek.Monday, 1, 8, 0));

        var result = await ctx.Service.CreateAsync(TestData.Entry(
            ctx.Ids, ctx.Ids.Class8BId, ctx.Ids.MathId, ctx.Ids.Teacher1Id,
            SchoolDayOfWeek.Tuesday, 1, 8, 0));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        var saved = await ctx.Db.Db.ScheduleEntries.AsNoTracking().SingleAsync(e => e.Id == result.Data);
        Assert.Equal(SchoolDayOfWeek.Tuesday, saved.DayOfWeek);
        Assert.Equal(ctx.Ids.Class8BId, saved.ClassId);
        Assert.Equal(ctx.Ids.Teacher1Id, saved.TeacherId);
    }

    [Fact]
    public async Task Create_AllowsSameTeacherInDifferentNonOverlappingIntervals()
    {
        // Един преподавател може да има няколко часа в един ден, ако интервалите не се припокриват.
        await using var ctx = await SetupAsync();
        var first = await ctx.Service.CreateAsync(TestData.Entry(
            ctx.Ids, ctx.Ids.Class8AId, ctx.Ids.MathId, ctx.Ids.Teacher1Id,
            SchoolDayOfWeek.Monday, 1, 8, 0));
        Assert.True(first.Success, string.Join("; ", first.Errors));

        var second = await ctx.Service.CreateAsync(TestData.Entry(
            ctx.Ids, ctx.Ids.Class8BId, ctx.Ids.MathId, ctx.Ids.Teacher1Id,
            SchoolDayOfWeek.Monday, 2, 8, 50));

        Assert.True(second.Success, string.Join("; ", second.Errors));
        Assert.Equal(2, await ctx.Db.Db.ScheduleEntries.CountAsync());
    }

    [Fact]
    public async Task Create_AllowsSimultaneousLessonsInDifferentClassesWithDifferentTeachers()
    {
        // Различни класове + различни преподаватели в един и същи интервал → без конфликт.
        await using var ctx = await SetupAsync();
        var first = await ctx.Service.CreateAsync(TestData.Entry(
            ctx.Ids, ctx.Ids.Class8AId, ctx.Ids.MathId, ctx.Ids.Teacher1Id,
            SchoolDayOfWeek.Wednesday, 1, 8, 0));
        Assert.True(first.Success, string.Join("; ", first.Errors));

        var second = await ctx.Service.CreateAsync(TestData.Entry(
            ctx.Ids, ctx.Ids.Class8BId, ctx.Ids.PhysicsId, ctx.Ids.Teacher2Id,
            SchoolDayOfWeek.Wednesday, 1, 8, 0));

        Assert.True(second.Success, string.Join("; ", second.Errors));
        Assert.Equal(2, await ctx.Db.Db.ScheduleEntries.CountAsync());
    }

    [Fact]
    public async Task Create_WhenTeacherNotAssignedToClassSubject_ReturnsAssignmentError()
    {
        await using var ctx = await SetupAsync();

        // Създаваме нов предмет без назначения към преподаватели и класове.
        var subject = new SchoolManagementSystem.Core.Entities.Subject { Name = "Химия", IsActive = true };
        ctx.Db.Db.Subjects.Add(subject);
        await ctx.Db.Db.SaveChangesAsync();

        var result = await ctx.Service.CreateAsync(TestData.Entry(
            ctx.Ids, ctx.Ids.Class8AId, subject.Id, ctx.Ids.Teacher1Id,
            SchoolDayOfWeek.Wednesday, 1, 8, 0));

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("не преподава избрания предмет в избрания клас"));
        Assert.Equal(0, await ctx.Db.Db.ScheduleEntries.CountAsync());
    }

    [Fact]
    public async Task Update_WhenEditingOwnEntry_ExcludesItselfAndSucceeds()
    {
        await using var ctx = await SetupAsync();
        var created = await ctx.Service.CreateAsync(TestData.Entry(
            ctx.Ids, ctx.Ids.Class8AId, ctx.Ids.MathId, ctx.Ids.Teacher1Id,
            SchoolDayOfWeek.Monday, 1, 8, 0));
        Assert.True(created.Success);

        // Редакция на същия час (същият интервал и клас/учител) — не бива да конфликтува сам със себе си.
        var updateInput = TestData.Entry(
            ctx.Ids, ctx.Ids.Class8AId, ctx.Ids.PhysicsId, ctx.Ids.Teacher2Id,
            SchoolDayOfWeek.Monday, 1, 8, 0);
        updateInput.StartTime = new TimeSpan(8, 5, 0);
        updateInput.EndTime = new TimeSpan(8, 45, 0);

        var result = await ctx.Service.UpdateAsync(created.Data, updateInput);

        Assert.True(result.Success, string.Join("; ", result.Errors));
        var saved = await ctx.Db.Db.ScheduleEntries.AsNoTracking().SingleAsync(e => e.Id == created.Data);
        Assert.Equal(updateInput.SubjectId, saved.SubjectId);
        Assert.Equal(ctx.Ids.Teacher2Id, saved.TeacherId);
        Assert.Equal(new TimeSpan(8, 5, 0), saved.StartTime);
    }

    [Fact]
    public async Task Update_WhenMovedOntoAnotherEntry_ReturnsConflictAndKeepsOriginalData()
    {
        await using var ctx = await SetupAsync();
        var existing = await ctx.Service.CreateAsync(TestData.Entry(
            ctx.Ids, ctx.Ids.Class8AId, ctx.Ids.MathId, ctx.Ids.Teacher1Id,
            SchoolDayOfWeek.Monday, 1, 8, 0));
        var second = await ctx.Service.CreateAsync(TestData.Entry(
            ctx.Ids, ctx.Ids.Class8BId, ctx.Ids.MathId, ctx.Ids.Teacher1Id,
            SchoolDayOfWeek.Monday, 2, 9, 0));
        Assert.True(existing.Success && second.Success);

        // Опит вторият час да бъде преместен върху първия (същият преподавател, същия интервал).
        var conflicting = TestData.Entry(
            ctx.Ids, ctx.Ids.Class8BId, ctx.Ids.MathId, ctx.Ids.Teacher1Id,
            SchoolDayOfWeek.Monday, 1, 8, 20);

        var result = await ctx.Service.UpdateAsync(second.Data, conflicting);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("Конфликт с преподавателя") && e.Contains("Анна Иванова"));

        var unchanged = await ctx.Db.Db.ScheduleEntries.AsNoTracking().SingleAsync(e => e.Id == second.Data);
        Assert.Equal(2, unchanged.LessonNumber);
        Assert.Equal(new TimeSpan(9, 0, 0), unchanged.StartTime);
    }

    [Fact]
    public async Task Update_WhenClassIntervalOverlapsOnOtherDay_ReturnsClassConflict()
    {
        await using var ctx = await SetupAsync();
        var first = await ctx.Service.CreateAsync(TestData.Entry(
            ctx.Ids, ctx.Ids.Class8AId, ctx.Ids.MathId, ctx.Ids.Teacher1Id,
            SchoolDayOfWeek.Wednesday, 1, 8, 0));
        var second = await ctx.Service.CreateAsync(TestData.Entry(
            ctx.Ids, ctx.Ids.Class8AId, ctx.Ids.PhysicsId, ctx.Ids.Teacher2Id,
            SchoolDayOfWeek.Wednesday, 2, 9, 0));
        Assert.True(first.Success && second.Success);

        var conflicting = TestData.Entry(
            ctx.Ids, ctx.Ids.Class8AId, ctx.Ids.PhysicsId, ctx.Ids.Teacher2Id,
            SchoolDayOfWeek.Wednesday, 2, 8, 30);

        var result = await ctx.Service.UpdateAsync(second.Data, conflicting);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("Конфликт с класа") && e.Contains("8А"));
    }

    [Fact]
    public async Task Create_WhenEndTimeNotAfterStartTime_ReturnsValidationError()
    {
        await using var ctx = await SetupAsync();
        var input = TestData.Entry(
            ctx.Ids, ctx.Ids.Class8AId, ctx.Ids.MathId, ctx.Ids.Teacher1Id,
            SchoolDayOfWeek.Monday, 1, 8, 0);
        input.EndTime = input.StartTime;

        var result = await ctx.Service.CreateAsync(input);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("Началният час трябва да бъде преди крайния час"));
    }

    [Fact]
    public async Task Delete_WhenEntryExists_RemovesEntry()
    {
        await using var ctx = await SetupAsync();
        var created = await ctx.Service.CreateAsync(TestData.Entry(
            ctx.Ids, ctx.Ids.Class8AId, ctx.Ids.MathId, ctx.Ids.Teacher1Id,
            SchoolDayOfWeek.Friday, 5, 11, 0));
        Assert.True(created.Success);

        var result = await ctx.Service.DeleteAsync(created.Data);

        Assert.True(result.Success);
        Assert.Equal(0, await ctx.Db.Db.ScheduleEntries.CountAsync());
    }
}
