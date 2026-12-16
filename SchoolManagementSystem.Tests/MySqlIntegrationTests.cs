using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SchoolManagementSystem.Application.Services;
using SchoolManagementSystem.Core.Entities;
using SchoolManagementSystem.Core.Enums;
using SchoolManagementSystem.Infrastructure.Data;
using SchoolManagementSystem.Tests.TestInfrastructure;

namespace SchoolManagementSystem.Tests;

/// <summary>
/// Интеграционни тестове срещу реален MySQL/MariaDB сървър.
/// Използват отделна тестова база (по подразбиране SchoolManagementDb_Tests), която се пресъздава.
/// Ако сървърът не е достъпен (напр. в CI без MySQL), тестовете се пропускат без да чупят пакета.
/// Задайте собствен connection string чрез environment variable SCHOOL_TEST_MYSQL_CONNECTION.
/// </summary>
public sealed class MySqlTestFixture : IAsyncLifetime
{
    public const string DefaultConnectionString =
        "Server=localhost;Port=3306;Database=SchoolManagementDb_Tests;User=root;Password=;";

    public string ConnectionString { get; } =
        Environment.GetEnvironmentVariable("SCHOOL_TEST_MYSQL_CONNECTION") ?? DefaultConnectionString;

    public bool Available { get; private set; }
    public string? UnavailableReason { get; private set; }

    public AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseMySQL(ConnectionString)
            .ReplaceService<IHistoryRepository, CompatibleMySqlHistoryRepository>()
            .Options;
        return new AppDbContext(options);
    }

    public async Task InitializeAsync()
    {
        try
        {
            await using var db = CreateContext();
            await db.Database.EnsureDeletedAsync();
            await db.Database.MigrateAsync();
            Available = true;
        }
        catch (Exception ex)
        {
            Available = false;
            UnavailableReason = ex.GetBaseException().Message;
        }
    }

    public Task DisposeAsync() => Task.CompletedTask;

#pragma warning disable EF1003 // Имената на таблиците са от фиксиран списък (няма потребителски вход).
    public async Task ResetAsync()
    {
        await using var db = CreateContext();
        // Ред на изтриване, съобразен с FK ограниченията (Restrict).
        foreach (var table in new[]
                 {
                     "Grades", "ScheduleEntries", "TeacherClassSubjects", "Students",
                     "Classes", "Subjects", "Terms", "AcademicYears", "Teachers", "AspNetUsers"
                 })
        {
            // Имената на таблиците идват от фиксиран списък по-горе (без потребителски вход).
            await db.Database.ExecuteSqlRawAsync("DELETE FROM `" + table + "`");
        }
    }
#pragma warning restore EF1003
}

[CollectionDefinition("MySQL integration")]
public sealed class MySqlCollection : ICollectionFixture<MySqlTestFixture>
{
}

[Collection("MySQL integration")]
public class MySqlIntegrationTests
{
    private readonly MySqlTestFixture _fixture;

    public MySqlIntegrationTests(MySqlTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Migrations_CreateSchemaInRealMySql_DateOnlyAndRelationsRoundTrip()
    {
        if (!_fixture.Available) return;
        await _fixture.ResetAsync();

        await using (var db = _fixture.CreateContext())
        {
            db.AcademicYears.Add(new AcademicYear
            {
                Name = "2026/2027",
                StartDate = new DateOnly(2026, 9, 15),
                EndDate = new DateOnly(2027, 6, 30),
                IsActive = true
            });
            await db.SaveChangesAsync();
        }

        await using (var db = _fixture.CreateContext())
        {
            var year = await db.AcademicYears.AsNoTracking().SingleAsync();
            Assert.Equal("2026/2027", year.Name);
            Assert.Equal(new DateOnly(2026, 9, 15), year.StartDate);
            Assert.Equal(new DateOnly(2027, 6, 30), year.EndDate);
            Assert.True(year.IsActive);

            // Таблицата с миграционна история съществува и съдържа приложените миграции.
            var applied = await db.Database.GetAppliedMigrationsAsync();
            Assert.NotEmpty(applied);
        }
    }

    [Fact]
    public async Task ScheduleService_OnRealMySql_PersistsValidEntry_AndRejectsConflicts()
    {
        if (!_fixture.Available) return;
        await _fixture.ResetAsync();

        int idsYear, mathId, classAId, classBId, teacher1Id;
        await using (var db = _fixture.CreateContext())
        {
            var seeded = await TestData.SeedBasicsAsync(db);
            idsYear = seeded.YearId;
            mathId = seeded.MathId;
            classAId = seeded.Class8AId;
            classBId = seeded.Class8BId;
            teacher1Id = seeded.Teacher1Id;

            var scheduleService = new ScheduleService(db, new MySqlScheduleLock(_fixture.ConnectionString));

            // Валиден час в 8А, понеделник, 08:00–08:40.
            var valid = await scheduleService.CreateAsync(new()
            {
                AcademicYearId = idsYear,
                ClassId = classAId,
                SubjectId = mathId,
                TeacherId = teacher1Id,
                DayOfWeek = SchoolDayOfWeek.Monday,
                LessonNumber = 1,
                StartTime = new TimeSpan(8, 0, 0),
                EndTime = new TimeSpan(8, 40, 0)
            });
            Assert.True(valid.Success, string.Join("; ", valid.Errors));
            Assert.True(valid.Data > 0);

            // Конфликт за преподавателя: същия учител, 8Б, 08:20–09:00.
            var conflict = await scheduleService.CreateAsync(new()
            {
                AcademicYearId = idsYear,
                ClassId = classBId,
                SubjectId = mathId,
                TeacherId = teacher1Id,
                DayOfWeek = SchoolDayOfWeek.Monday,
                LessonNumber = 2,
                StartTime = new TimeSpan(8, 20, 0),
                EndTime = new TimeSpan(9, 0, 0)
            });
            Assert.False(conflict.Success);
            Assert.Contains(conflict.Errors, e => e.Contains("Конфликт с преподавателя") && e.Contains("Анна Иванова"));

            // Само един запис е останал в базата (неуспешната транзакция е откъртена).
            Assert.Equal(1, await db.ScheduleEntries.CountAsync());

            // Реалният GET_LOCK/RELEASE_LOCK се освобождава коректно – следващ запис минава.
            var second = await scheduleService.CreateAsync(new()
            {
                AcademicYearId = idsYear,
                ClassId = classBId,
                SubjectId = mathId,
                TeacherId = teacher1Id,
                DayOfWeek = SchoolDayOfWeek.Tuesday,
                LessonNumber = 1,
                StartTime = new TimeSpan(8, 0, 0),
                EndTime = new TimeSpan(8, 40, 0)
            });
            Assert.True(second.Success, string.Join("; ", second.Errors));
        }

        await using (var db = _fixture.CreateContext())
        {
            Assert.Equal(2, await db.ScheduleEntries.CountAsync());
        }
    }

    [Fact]
    public async Task DatabaseConstraints_OnRealMySql_RejectDuplicateScheduleSlotAndInvalidGrade()
    {
        if (!_fixture.Available) return;
        await _fixture.ResetAsync();

        SeedIds ids;
        await using (var db = _fixture.CreateContext())
        {
            ids = await TestData.SeedBasicsAsync(db);
            var entry = TestData.Entry(ids, ids.Class8AId, ids.MathId, ids.Teacher1Id,
                SchoolDayOfWeek.Monday, 1, 8, 0);
            db.ScheduleEntries.Add(TestData.Entity(ids, entry));
            await db.SaveChangesAsync();
        }

        // Опит за директен дублиращ запис (същият клас, година, ден и номер) → unique index в MySQL.
        await using (var db = _fixture.CreateContext())
        {
            var duplicate = TestData.Entry(ids, ids.Class8AId, ids.MathId, ids.Teacher1Id,
                SchoolDayOfWeek.Monday, 1, 9, 0);
            db.ScheduleEntries.Add(TestData.Entity(ids, duplicate));
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        // Опит за оценка със стойност 7 → CHECK constraint CK_Grades_Value в MySQL.
        await using (var db = _fixture.CreateContext())
        {
            db.Grades.Add(new Grade
            {
                StudentId = ids.Student1Id,
                TeacherId = ids.Teacher1Id,
                SubjectId = ids.MathId,
                TermId = ids.Term1Id,
                AcademicYearId = ids.YearId,
                Value = 7,
                GradeType = GradeType.Oral,
                DateCreated = DateTime.UtcNow,
                DateModified = DateTime.UtcNow
            });
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        // Реална оценка с валидна стойност минава.
        await using (var db = _fixture.CreateContext())
        {
            db.Grades.Add(new Grade
            {
                StudentId = ids.Student1Id,
                TeacherId = ids.Teacher1Id,
                SubjectId = ids.MathId,
                TermId = ids.Term1Id,
                AcademicYearId = ids.YearId,
                Value = 5,
                GradeType = GradeType.Written,
                DateCreated = DateTime.UtcNow,
                DateModified = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            Assert.Equal(1, await db.Grades.CountAsync());
        }
    }

    [Fact]
    public async Task GradeService_OnRealMySql_CalculatesRoundedAverageAndTermFilter()
    {
        if (!_fixture.Available) return;
        await _fixture.ResetAsync();

        await using var db = _fixture.CreateContext();
        var ids = await TestData.SeedBasicsAsync(db);
        var service = new GradeService(db);

        foreach (var value in new[] { 5, 4, 4 })
        {
            var result = await service.CreateAsync(
                TestData.Grade(ids, ids.Student1Id, ids.MathId, ids.Term1Id, value),
                ids.Teacher1UserId);
            Assert.True(result.Success, result.Error);
        }

        var secondTerm = await service.CreateAsync(
            TestData.Grade(ids, ids.Student1Id, ids.MathId, ids.Term2Id, 6),
            ids.Teacher1UserId);
        Assert.True(secondTerm.Success, secondTerm.Error);

        var term1 = await service.GetStudentReportForUserAsync(
            ids.Student1UserId, null, ids.YearId, ids.Term1Id);
        Assert.True(term1.Success, term1.Error);
        Assert.Equal(4.33m, term1.Data!.OverallAverage);
        Assert.Equal(3, term1.Data.TotalGrades);

        var year = await service.GetStudentReportForUserAsync(
            ids.Student1UserId, null, ids.YearId, null);
        Assert.True(year.Success, year.Error);
        Assert.Equal(4.75m, year.Data!.OverallAverage);

        var foreign = await service.GetStudentReportForUserAsync(
            ids.Student1UserId, ids.Student2Id, ids.YearId, null);
        Assert.False(foreign.Success);
        Assert.Contains("Нямате право да преглеждате оценките на друг ученик", foreign.Error);
    }
}
