using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;
using SchoolManagementSystem.Core.Enums;
using SchoolManagementSystem.Infrastructure.Data;

namespace SchoolManagementSystem.Tests.TestInfrastructure;

/// <summary>
/// Тестова ключалка без реална MySQL зависимост (SQLite не поддържа GET_LOCK).
/// </summary>
public sealed class NoOpScheduleLock : IScheduleLock
{
    public Task<IAsyncDisposable> AcquireAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IAsyncDisposable>(new NoOpHandle());

    private sealed class NoOpHandle : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

/// <summary>
/// Изолирана SQLite база в паметта с реалната EF Core конфигурация на AppDbContext.
/// Връзката се държи отворена, докато тестът работи.
/// </summary>
public sealed class SqliteTestDatabase : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    public AppDbContext Db { get; }

    private SqliteTestDatabase(SqliteConnection connection, AppDbContext db)
    {
        _connection = connection;
        Db = db;
    }

    public static async Task<SqliteTestDatabase> CreateAsync()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();

        return new SqliteTestDatabase(connection, db);
    }

    public async ValueTask DisposeAsync()
    {
        await Db.DisposeAsync();
        await _connection.DisposeAsync();
    }
}

public sealed class ServiceTestContext<TService> : IAsyncDisposable where TService : class
{
    public required SqliteTestDatabase Db { get; init; }
    public required SeedIds Ids { get; init; }
    public required TService Service { get; init; }

    public ValueTask DisposeAsync() => Db.DisposeAsync();
}

public sealed class SeedIds
{
    public int YearId { get; init; }
    public int Term1Id { get; init; }
    public int Term2Id { get; init; }
    public int MathId { get; init; }
    public int PhysicsId { get; init; }
    public int Class8AId { get; init; }
    public int Class8BId { get; init; }
    public int Teacher1Id { get; init; }
    public int Teacher2Id { get; init; }
    public int Student1Id { get; init; }
    public int Student2Id { get; init; }
    public int Student3Id { get; init; }
    public string Teacher1UserId => "teacher-user-1";
    public string Teacher2UserId => "teacher-user-2";
    public string Student1UserId => "student-user-1";
    public string Student2UserId => "student-user-2";
    public string Student3UserId => "student-user-3";
}

/// <summary>
/// Общи начални данни за тестовете:
/// 8А (Математика и Физика), 8Б (Математика и Физика),
/// двама преподаватели и трима ученици.
/// </summary>
public static class TestData
{
    public static async Task<SeedIds> SeedBasicsAsync(AppDbContext db)
    {
        db.Users.AddRange(
            new ApplicationUser { Id = "teacher-user-1", UserName = "t1@test.bg", Email = "t1@test.bg" },
            new ApplicationUser { Id = "teacher-user-2", UserName = "t2@test.bg", Email = "t2@test.bg" },
            new ApplicationUser { Id = "student-user-1", UserName = "s1@test.bg", Email = "s1@test.bg" },
            new ApplicationUser { Id = "student-user-2", UserName = "s2@test.bg", Email = "s2@test.bg" },
            new ApplicationUser { Id = "student-user-3", UserName = "s3@test.bg", Email = "s3@test.bg" });

        var year = new AcademicYear
        {
            Name = "2026/2027",
            StartDate = new DateOnly(2026, 9, 15),
            EndDate = new DateOnly(2027, 6, 30),
            IsActive = true
        };
        db.AcademicYears.Add(year);
        await db.SaveChangesAsync();

        var term1 = new Term
        {
            Name = "Първи срок",
            StartDate = new DateOnly(2026, 9, 15),
            EndDate = new DateOnly(2027, 1, 31),
            AcademicYearId = year.Id
        };
        var term2 = new Term
        {
            Name = "Втори срок",
            StartDate = new DateOnly(2027, 2, 1),
            EndDate = new DateOnly(2027, 6, 30),
            AcademicYearId = year.Id
        };
        db.Terms.AddRange(term1, term2);

        var math = new Subject { Name = "Математика", IsActive = true };
        var physics = new Subject { Name = "Физика", IsActive = true };
        db.Subjects.AddRange(math, physics);

        var teacher1 = new Teacher
        {
            FirstName = "Анна",
            LastName = "Иванова",
            Email = "t1@test.bg",
            IdentityUserId = "teacher-user-1",
            IsActive = true
        };
        var teacher2 = new Teacher
        {
            FirstName = "Борис",
            LastName = "Петров",
            Email = "t2@test.bg",
            IdentityUserId = "teacher-user-2",
            IsActive = true
        };
        db.Teachers.AddRange(teacher1, teacher2);
        await db.SaveChangesAsync();

        var class8A = new SchoolClass
        {
            Name = "8А",
            Grade = 8,
            AcademicYearId = year.Id,
            ClassTeacherId = teacher1.Id,
            IsActive = true
        };
        var class8B = new SchoolClass
        {
            Name = "8Б",
            Grade = 8,
            AcademicYearId = year.Id,
            ClassTeacherId = teacher2.Id,
            IsActive = true
        };
        db.Classes.AddRange(class8A, class8B);
        await db.SaveChangesAsync();

        var student1 = new Student
        {
            FirstName = "Мария",
            LastName = "Стоянова",
            Email = "s1@test.bg",
            ClassId = class8A.Id,
            IdentityUserId = "student-user-1",
            IsActive = true
        };
        var student2 = new Student
        {
            FirstName = "Георги",
            LastName = "Димитров",
            Email = "s2@test.bg",
            ClassId = class8A.Id,
            IdentityUserId = "student-user-2",
            IsActive = true
        };
        var student3 = new Student
        {
            FirstName = "Елена",
            LastName = "Колева",
            Email = "s3@test.bg",
            ClassId = class8B.Id,
            IdentityUserId = "student-user-3",
            IsActive = true
        };
        db.Students.AddRange(student1, student2, student3);

        // Назначения: T1 преподава Математика в 8А и 8Б, Физика в 8А;
        // T2 преподава Физика в 8А и 8Б, Математика в 8Б.
        db.TeacherClassSubjects.AddRange(
            new TeacherClassSubject { TeacherId = teacher1.Id, SubjectId = math.Id, ClassId = class8A.Id },
            new TeacherClassSubject { TeacherId = teacher1.Id, SubjectId = physics.Id, ClassId = class8A.Id },
            new TeacherClassSubject { TeacherId = teacher1.Id, SubjectId = math.Id, ClassId = class8B.Id },
            new TeacherClassSubject { TeacherId = teacher2.Id, SubjectId = physics.Id, ClassId = class8A.Id },
            new TeacherClassSubject { TeacherId = teacher2.Id, SubjectId = physics.Id, ClassId = class8B.Id },
            new TeacherClassSubject { TeacherId = teacher2.Id, SubjectId = math.Id, ClassId = class8B.Id });

        await db.SaveChangesAsync();

        return new SeedIds
        {
            YearId = year.Id,
            Term1Id = term1.Id,
            Term2Id = term2.Id,
            MathId = math.Id,
            PhysicsId = physics.Id,
            Class8AId = class8A.Id,
            Class8BId = class8B.Id,
            Teacher1Id = teacher1.Id,
            Teacher2Id = teacher2.Id,
            Student1Id = student1.Id,
            Student2Id = student2.Id,
            Student3Id = student3.Id
        };
    }

    public static ScheduleEntryInput Entry(
        SeedIds ids,
        int classId,
        int subjectId,
        int teacherId,
        SchoolDayOfWeek day,
        int lesson,
        int startHour,
        int startMinute = 0,
        int durationMinutes = 40) =>
        new()
        {
            AcademicYearId = ids.YearId,
            ClassId = classId,
            SubjectId = subjectId,
            TeacherId = teacherId,
            DayOfWeek = day,
            LessonNumber = lesson,
            StartTime = new TimeSpan(startHour, startMinute, 0),
            EndTime = new TimeSpan(startHour, startMinute, 0).Add(TimeSpan.FromMinutes(durationMinutes))
        };

    public static ScheduleEntry Entity(SeedIds ids, ScheduleEntryInput input) => new()
    {
        AcademicYearId = input.AcademicYearId,
        ClassId = input.ClassId,
        SubjectId = input.SubjectId,
        TeacherId = input.TeacherId,
        DayOfWeek = input.DayOfWeek,
        LessonNumber = input.LessonNumber,
        StartTime = input.StartTime,
        EndTime = input.EndTime
    };

    public static GradeInput Grade(
        SeedIds ids,
        int studentId,
        int subjectId,
        int termId,
        int value,
        int classId = 0,
        GradeType type = GradeType.Oral,
        string? description = null) =>
        new()
        {
            AcademicYearId = ids.YearId,
            ClassId = classId == 0 ? ids.Class8AId : classId,
            SubjectId = subjectId,
            StudentId = studentId,
            TermId = termId,
            Value = value,
            GradeType = type,
            Description = description
        };
}
