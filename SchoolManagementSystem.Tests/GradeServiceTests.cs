using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Application.Services;
using SchoolManagementSystem.Core.Entities;
using SchoolManagementSystem.Core.Enums;
using SchoolManagementSystem.Tests.TestInfrastructure;

namespace SchoolManagementSystem.Tests;

/// <summary>
/// 8+ сценария за оценките (GradeService): валидация, права на преподавател,
/// изолация на ученически данни, изчисляване на среден успех.
/// </summary>
public class GradeServiceTests
{
    private static async Task<ServiceTestContext<GradeService>> SetupAsync()
    {
        var database = await SqliteTestDatabase.CreateAsync();
        var ids = await TestData.SeedBasicsAsync(database.Db);
        var service = new GradeService(database.Db);
        return new ServiceTestContext<GradeService> { Db = database, Ids = ids, Service = service };
    }

    // 1. Валидни входни данни: оценката се записва коректно.
    [Fact]
    public async Task Create_WithValidInput_PersistsGradeAndReturnsId()
    {
        await using var ctx = await SetupAsync();
        var input = TestData.Grade(
            ctx.Ids, ctx.Ids.Student1Id, ctx.Ids.MathId, ctx.Ids.Term1Id, 5,
            type: GradeType.Written, description: "Контролно №1");

        var result = await ctx.Service.CreateAsync(input, ctx.Ids.Teacher1UserId);

        Assert.True(result.Success, result.Error);
        Assert.True(result.Data > 0);

        var saved = await ctx.Db.Db.Grades.AsNoTracking().SingleAsync(g => g.Id == result.Data);
        Assert.Equal(5, saved.Value);
        Assert.Equal(GradeType.Written, saved.GradeType);
        Assert.Equal("Контролно №1", saved.Description);
        Assert.Equal(ctx.Ids.Teacher1Id, saved.TeacherId);
        Assert.Equal(ctx.Ids.Student1Id, saved.StudentId);
        Assert.Equal(ctx.Ids.Term1Id, saved.TermId);
    }

    // 2. Оценка извън допустимия диапазон 2–6 се отхвърля.
    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(10)]
    public async Task Create_WithValueOutsideRange2To6_Fails(int value)
    {
        await using var ctx = await SetupAsync();
        var input = TestData.Grade(ctx.Ids, ctx.Ids.Student1Id, ctx.Ids.MathId, ctx.Ids.Term1Id, value);

        var result = await ctx.Service.CreateAsync(input, ctx.Ids.Teacher1UserId);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("Оценката трябва да бъде между 2 и 6"));
        Assert.Equal(0, await ctx.Db.Db.Grades.CountAsync());
    }

    // 3. Преподавател без назначение за клас+предмет не може да въвежда оценка.
    [Fact]
    public async Task Create_WhenTeacherIsNotAssignedToClassSubject_Fails()
    {
        await using var ctx = await SetupAsync();

        // Анна Иванова преподава Математика в 8А, но НЕ преподава Физика в 8Б.
        var input = TestData.Grade(
            ctx.Ids, ctx.Ids.Student3Id, ctx.Ids.PhysicsId, ctx.Ids.Term1Id, 5,
            classId: ctx.Ids.Class8BId);

        var result = await ctx.Service.CreateAsync(input, ctx.Ids.Teacher1UserId);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("Нямате право да въвеждате оценки по избрания предмет в избрания клас"));
        Assert.Equal(0, await ctx.Db.Db.Grades.CountAsync());
    }

    // 4. Ученик от друг клас не може да получи оценка по предмета на избрания клас.
    [Fact]
    public async Task Create_WhenStudentBelongsToAnotherClass_Fails()
    {
        await using var ctx = await SetupAsync();

        // Елена Колева е в 8Б, но се опитваме да ѝ въведем оценка като за 8А.
        var input = TestData.Grade(
            ctx.Ids, ctx.Ids.Student3Id, ctx.Ids.MathId, ctx.Ids.Term1Id, 5,
            classId: ctx.Ids.Class8AId);

        var result = await ctx.Service.CreateAsync(input, ctx.Ids.Teacher1UserId);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("Ученикът не принадлежи към избрания клас"));
        Assert.Equal(0, await ctx.Db.Db.Grades.CountAsync());
    }

    // 5. Преподавателят редактира собствена оценка успешно.
    [Fact]
    public async Task Update_OwnGrade_UpdatesValueTypeAndDescription()
    {
        await using var ctx = await SetupAsync();
        var created = await ctx.Service.CreateAsync(
            TestData.Grade(ctx.Ids, ctx.Ids.Student1Id, ctx.Ids.MathId, ctx.Ids.Term1Id, 3),
            ctx.Ids.Teacher1UserId);
        Assert.True(created.Success, created.Error);

        var update = TestData.Grade(
            ctx.Ids, ctx.Ids.Student1Id, ctx.Ids.MathId, ctx.Ids.Term1Id, 6,
            type: GradeType.Test, description: "Поправка");
        var result = await ctx.Service.UpdateAsync(created.Data, update, ctx.Ids.Teacher1UserId);

        Assert.True(result.Success, result.Error);
        var saved = await ctx.Db.Db.Grades.AsNoTracking().SingleAsync(g => g.Id == created.Data);
        Assert.Equal(6, saved.Value);
        Assert.Equal(GradeType.Test, saved.GradeType);
        Assert.Equal("Поправка", saved.Description);
        Assert.True(saved.DateModified >= saved.DateCreated);
    }

    // 6. Преподавателят НЕ може да редактира оценка, въведена от друг преподавател.
    [Fact]
    public async Task Update_OtherTeachersGrade_IsDeniedAndOriginalGradeRemains()
    {
        await using var ctx = await SetupAsync();
        var created = await ctx.Service.CreateAsync(
            TestData.Grade(ctx.Ids, ctx.Ids.Student1Id, ctx.Ids.MathId, ctx.Ids.Term1Id, 4),
            ctx.Ids.Teacher1UserId);
        Assert.True(created.Success, created.Error);

        // Опит за редакция от друг преподавател (Борис Петров) → отказ по собственост.
        var update = TestData.Grade(ctx.Ids, ctx.Ids.Student1Id, ctx.Ids.MathId, ctx.Ids.Term1Id, 6);
        var result = await ctx.Service.UpdateAsync(created.Data, update, ctx.Ids.Teacher2UserId);

        Assert.False(result.Success);
        Assert.Contains("Нямате право да редактирате тази оценка", result.Error);

        var unchanged = await ctx.Db.Db.Grades.AsNoTracking().SingleAsync(g => g.Id == created.Data);
        Assert.Equal(4, unchanged.Value);
    }

    // 6б. GetGradeForEditAsync също пази правата на собственост.
    [Fact]
    public async Task GetGradeForEdit_OtherTeachersGrade_IsDenied()
    {
        await using var ctx = await SetupAsync();
        var created = await ctx.Service.CreateAsync(
            TestData.Grade(ctx.Ids, ctx.Ids.Student1Id, ctx.Ids.MathId, ctx.Ids.Term1Id, 4),
            ctx.Ids.Teacher1UserId);
        Assert.True(created.Success, created.Error);

        var own = await ctx.Service.GetGradeForEditAsync(created.Data, ctx.Ids.Teacher1UserId);
        Assert.True(own.Success);
        Assert.Equal(4, own.Data!.Value);

        var foreign = await ctx.Service.GetGradeForEditAsync(created.Data, ctx.Ids.Teacher2UserId);
        Assert.False(foreign.Success);
        Assert.Contains("Нямате право да редактирате тази оценка", foreign.Error);
    }

    // 7. Изолация на ученикови данни: ученик не може да поиска чужд studentId.
    [Fact]
    public async Task GetStudentReportForUser_WithForeignStudentId_IsDenied_AndOwnIdentityWorks()
    {
        await using var ctx = await SetupAsync();
        var ownGrade = await ctx.Service.CreateAsync(
            TestData.Grade(ctx.Ids, ctx.Ids.Student1Id, ctx.Ids.MathId, ctx.Ids.Term1Id, 5),
            ctx.Ids.Teacher1UserId);
        var foreignGrade = await ctx.Service.CreateAsync(
            TestData.Grade(ctx.Ids, ctx.Ids.Student2Id, ctx.Ids.MathId, ctx.Ids.Term1Id, 2),
            ctx.Ids.Teacher1UserId);
        Assert.True(ownGrade.Success && foreignGrade.Success);

        // Мария (student-user-1) иска чуждото studentId (Георги, student2).
        var denied = await ctx.Service.GetStudentReportForUserAsync(
            ctx.Ids.Student1UserId, ctx.Ids.Student2Id, ctx.Ids.YearId, ctx.Ids.Term1Id);

        Assert.False(denied.Success);
        Assert.Contains("Нямате право да преглеждате оценките на друг ученик", denied.Error);

        // Без чужд ID (или със своя) получава само собствените си оценки.
        var own = await ctx.Service.GetStudentReportForUserAsync(
            ctx.Ids.Student1UserId, null, ctx.Ids.YearId, ctx.Ids.Term1Id);
        Assert.True(own.Success, own.Error);
        Assert.Equal(ctx.Ids.Student1Id, own.Data!.StudentId);
        Assert.Equal("Мария Стоянова", own.Data.StudentName);
        Assert.DoesNotContain(own.Data.Rows, r => r.Values.Contains(2));

        var ownExplicit = await ctx.Service.GetStudentReportForUserAsync(
            ctx.Ids.Student1UserId, ctx.Ids.Student1Id, ctx.Ids.YearId, ctx.Ids.Term1Id);
        Assert.True(ownExplicit.Success);

        // Несъществуващ identity user → грешка, а не чужди данни.
        var unknown = await ctx.Service.GetStudentReportForUserAsync(
            "no-such-user", ctx.Ids.Student1Id, ctx.Ids.YearId, ctx.Ids.Term1Id);
        Assert.False(unknown.Success);
    }

    // 8. Среден успех: decimal, закръгляне до 2 знака (AwayFromZero), null при липса на оценки,
    //    отделни средни по срокове и обща средна за годината.
    [Fact]
    public async Task StudentReport_CalculatesPerTermAndOverallAverages_AndHandlesMissingGrades()
    {
        await using var ctx = await SetupAsync();

        // Първи срок, Математика: 5, 4, 4 → 13 / 3 = 4.333... → 4.33
        foreach (var value in new[] { 5, 4, 4 })
        {
            var r = await ctx.Service.CreateAsync(
                TestData.Grade(ctx.Ids, ctx.Ids.Student1Id, ctx.Ids.MathId, ctx.Ids.Term1Id, value),
                ctx.Ids.Teacher1UserId);
            Assert.True(r.Success, r.Error);
        }

        // Втори срок, Математика: 6 → 6.00
        var secondTerm = await ctx.Service.CreateAsync(
            TestData.Grade(ctx.Ids, ctx.Ids.Student1Id, ctx.Ids.MathId, ctx.Ids.Term2Id, 6),
            ctx.Ids.Teacher1UserId);
        Assert.True(secondTerm.Success, secondTerm.Error);

        // Цялата година: (5 + 4 + 4 + 6) / 4 = 4.75
        var yearReport = await ctx.Service.GetStudentReportForUserAsync(
            ctx.Ids.Student1UserId, null, ctx.Ids.YearId, null);
        Assert.True(yearReport.Success, yearReport.Error);
        var report = yearReport.Data!;

        var mathTerm1 = Assert.Single(report.Rows,
            r => r.SubjectId == ctx.Ids.MathId && r.TermId == ctx.Ids.Term1Id);
        Assert.Equal([5, 4, 4], mathTerm1.Values);
        Assert.Equal(4.33m, mathTerm1.Average);

        var mathTerm2 = Assert.Single(report.Rows,
            r => r.SubjectId == ctx.Ids.MathId && r.TermId == ctx.Ids.Term2Id);
        Assert.Equal([6], mathTerm2.Values);
        Assert.Equal(6.00m, mathTerm2.Average);

        // Физика няма нито една оценка → ред съществува, но Average е null и HasGrades е false.
        var physicsTerm1 = Assert.Single(report.Rows,
            r => r.SubjectId == ctx.Ids.PhysicsId && r.TermId == ctx.Ids.Term1Id);
        Assert.False(physicsTerm1.HasGrades);
        Assert.Null(physicsTerm1.Average);
        Assert.Empty(physicsTerm1.Values);

        Assert.Equal(4.75m, report.OverallAverage);
        Assert.Equal(4, report.TotalGrades);

        // Филтриране само по първи срок → средна 4.33, без оценките от втория срок.
        var term1Report = (await ctx.Service.GetStudentReportForUserAsync(
            ctx.Ids.Student1UserId, null, ctx.Ids.YearId, ctx.Ids.Term1Id)).Data!;
        Assert.Equal(3, term1Report.TotalGrades);
        Assert.Equal(4.33m, term1Report.OverallAverage);
        Assert.Equal("Първи срок", term1Report.TermName);
        Assert.All(term1Report.Rows, r => Assert.Equal(ctx.Ids.Term1Id, r.TermId));
    }

    // 8б. Задължителни примери от спецификацията: 4, 5, 6 → 5,00 и 5, 6 → 5,50.
    [Fact]
    public async Task StudentReport_WithGrades456_ReturnsAverage500()
    {
        await using var ctx = await SetupAsync();
        foreach (var value in new[] { 4, 5, 6 })
        {
            var r = await ctx.Service.CreateAsync(
                TestData.Grade(ctx.Ids, ctx.Ids.Student1Id, ctx.Ids.MathId, ctx.Ids.Term1Id, value),
                ctx.Ids.Teacher1UserId);
            Assert.True(r.Success, r.Error);
        }

        var report = (await ctx.Service.GetStudentReportForUserAsync(
            ctx.Ids.Student1UserId, null, ctx.Ids.YearId, ctx.Ids.Term1Id)).Data!;

        var math = Assert.Single(report.Rows, r => r.SubjectId == ctx.Ids.MathId);
        Assert.Equal([4, 5, 6], math.Values);
        Assert.Equal(5.00m, math.Average);
        Assert.Equal(5.00m, report.OverallAverage);
    }

    [Fact]
    public async Task StudentReport_WithGrades56_ReturnsAverage550()
    {
        await using var ctx = await SetupAsync();
        foreach (var value in new[] { 5, 6 })
        {
            var r = await ctx.Service.CreateAsync(
                TestData.Grade(ctx.Ids, ctx.Ids.Student1Id, ctx.Ids.MathId, ctx.Ids.Term1Id, value),
                ctx.Ids.Teacher1UserId);
            Assert.True(r.Success, r.Error);
        }

        var report = (await ctx.Service.GetStudentReportForUserAsync(
            ctx.Ids.Student1UserId, null, ctx.Ids.YearId, ctx.Ids.Term1Id)).Data!;

        var math = Assert.Single(report.Rows, r => r.SubjectId == ctx.Ids.MathId);
        Assert.Equal(5.50m, math.Average);
        Assert.Equal(5.50m, report.OverallAverage);
    }

    // 9. Ученик без въведени оценки: Average = null за всички редове и общата средна.
    [Fact]
    public async Task StudentReport_WithNoGrades_ReturnsNullAverages()
    {
        await using var ctx = await SetupAsync();

        var result = await ctx.Service.GetStudentReportForUserAsync(
            ctx.Ids.Student2UserId, null, ctx.Ids.YearId, null);

        Assert.True(result.Success, result.Error);
        Assert.Equal(0, result.Data!.TotalGrades);
        Assert.Null(result.Data.OverallAverage);
        Assert.NotEmpty(result.Data.Rows);
        Assert.All(result.Data.Rows, r =>
        {
            Assert.Null(r.Average);
            Assert.False(r.HasGrades);
        });
    }

    // 10. Дневник на преподавател: достъп само за назначените му клас+предмет.
    [Fact]
    public async Task TeacherGradebook_RequiresAssignment_AndReturnsOnlyStudentsInClass()
    {
        await using var ctx = await SetupAsync();
        var created = await ctx.Service.CreateAsync(
            TestData.Grade(ctx.Ids, ctx.Ids.Student1Id, ctx.Ids.MathId, ctx.Ids.Term1Id, 5),
            ctx.Ids.Teacher1UserId);
        Assert.True(created.Success, created.Error);

        // Анна Иванова преподава Математика в 8А → има достъп.
        var allowed = await ctx.Service.GetTeacherGradebookAsync(
            ctx.Ids.Teacher1UserId, ctx.Ids.Class8AId, ctx.Ids.MathId, ctx.Ids.YearId, ctx.Ids.Term1Id);
        Assert.True(allowed.Success, allowed.Error);
        Assert.Equal(2, allowed.Data!.Students.Count); // Мария и Георги (8А), без Елена (8Б)
        var maria = Assert.Single(allowed.Data.Students, s => s.StudentId == ctx.Ids.Student1Id);
        Assert.Single(maria.Grades);
        Assert.Equal(5m, maria.Average);
        var georgi = Assert.Single(allowed.Data.Students, s => s.StudentId == ctx.Ids.Student2Id);
        Assert.Null(georgi.Average);
        Assert.Equal(5m, allowed.Data.OverallAverage);

        // Борис Петров НЕ преподава Математика в 8А → отказ.
        var denied = await ctx.Service.GetTeacherGradebookAsync(
            ctx.Ids.Teacher2UserId, ctx.Ids.Class8AId, ctx.Ids.MathId, ctx.Ids.YearId, ctx.Ids.Term1Id);
        Assert.False(denied.Success);
        Assert.Contains("Нямате достъп до оценките по този предмет в този клас", denied.Error);
    }

    // 11. Невалиден срок (от друга учебна година) се отхвърля.
    [Fact]
    public async Task Create_WithTermFromAnotherAcademicYear_Fails()
    {
        await using var ctx = await SetupAsync();
        var otherYear = new AcademicYear
        {
            Name = "2025/2026",
            StartDate = new DateOnly(2025, 9, 15),
            EndDate = new DateOnly(2026, 6, 30),
            IsActive = false
        };
        ctx.Db.Db.AcademicYears.Add(otherYear);
        await ctx.Db.Db.SaveChangesAsync();

        var input = TestData.Grade(ctx.Ids, ctx.Ids.Student1Id, ctx.Ids.MathId, ctx.Ids.Term1Id, 5);
        input.AcademicYearId = otherYear.Id;

        var result = await ctx.Service.CreateAsync(input, ctx.Ids.Teacher1UserId);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("срок не принадлежи на избраната учебна година"));
    }

    // 12. Преподавателят може да изтрие собствена оценка; тя изчезва от базата и от дневника.
    [Fact]
    public async Task Delete_OwnGrade_RemovesItAndUpdatesGradebook()
    {
        await using var ctx = await SetupAsync();
        var first = await ctx.Service.CreateAsync(
            TestData.Grade(ctx.Ids, ctx.Ids.Student1Id, ctx.Ids.MathId, ctx.Ids.Term1Id, 2),
            ctx.Ids.Teacher1UserId);
        var second = await ctx.Service.CreateAsync(
            TestData.Grade(ctx.Ids, ctx.Ids.Student1Id, ctx.Ids.MathId, ctx.Ids.Term1Id, 6),
            ctx.Ids.Teacher1UserId);
        Assert.True(first.Success && second.Success);

        var result = await ctx.Service.DeleteAsync(first.Data, ctx.Ids.Teacher1UserId);

        Assert.True(result.Success, result.Error);
        Assert.False(await ctx.Db.Db.Grades.AnyAsync(g => g.Id == first.Data));
        var remaining = await ctx.Db.Db.Grades.AsNoTracking().SingleAsync();
        Assert.Equal(second.Data, remaining.Id);

        var gradebook = await ctx.Service.GetTeacherGradebookAsync(
            ctx.Ids.Teacher1UserId, ctx.Ids.Class8AId, ctx.Ids.MathId, ctx.Ids.YearId, ctx.Ids.Term1Id);
        Assert.True(gradebook.Success, gradebook.Error);
        var maria = Assert.Single(gradebook.Data!.Students, s => s.StudentId == ctx.Ids.Student1Id);
        var grade = Assert.Single(maria.Grades);
        Assert.Equal(6, grade.Value);
        Assert.Equal(6m, maria.Average);
    }

    // 13. Преподавателят НЕ може да изтрие оценка, въведена от друг преподавател.
    [Fact]
    public async Task Delete_OtherTeachersGrade_IsDeniedAndGradeRemains()
    {
        await using var ctx = await SetupAsync();
        var created = await ctx.Service.CreateAsync(
            TestData.Grade(ctx.Ids, ctx.Ids.Student1Id, ctx.Ids.MathId, ctx.Ids.Term1Id, 4),
            ctx.Ids.Teacher1UserId);
        Assert.True(created.Success, created.Error);

        // Опит за изтриване от друг преподавател (Борис Петров) → отказ по собственост.
        var result = await ctx.Service.DeleteAsync(created.Data, ctx.Ids.Teacher2UserId);

        Assert.False(result.Success);
        Assert.Contains("Нямате право да изтриете тази оценка", result.Error);
        var unchanged = await ctx.Db.Db.Grades.AsNoTracking().SingleAsync(g => g.Id == created.Data);
        Assert.Equal(4, unchanged.Value);
    }

    // 14. Несъществуваща оценка не може да бъде изтрита.
    [Fact]
    public async Task Delete_NonExistentGrade_Fails()
    {
        await using var ctx = await SetupAsync();

        var result = await ctx.Service.DeleteAsync(9999, ctx.Ids.Teacher1UserId);

        Assert.False(result.Success);
        Assert.Contains("Оценката не е намерена", result.Error);
    }

    // 15. Непознат/неактивен преподавателски профил не може да изтрива оценки.
    [Fact]
    public async Task Delete_WithUnknownTeacherIdentity_FailsAndGradeRemains()
    {
        await using var ctx = await SetupAsync();
        var created = await ctx.Service.CreateAsync(
            TestData.Grade(ctx.Ids, ctx.Ids.Student1Id, ctx.Ids.MathId, ctx.Ids.Term1Id, 5),
            ctx.Ids.Teacher1UserId);
        Assert.True(created.Success, created.Error);

        var result = await ctx.Service.DeleteAsync(created.Data, "unknown-user-id");

        Assert.False(result.Success);
        Assert.Contains("Няма свързан активен преподавателски профил", result.Error);
        Assert.True(await ctx.Db.Db.Grades.AnyAsync(g => g.Id == created.Data));
    }
}
