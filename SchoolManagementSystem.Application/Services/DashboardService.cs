using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;
using SchoolManagementSystem.Core.Enums;

namespace SchoolManagementSystem.Application.Services;

public class DashboardService : IDashboardService
{
    private readonly IAppDbContext _db;
    private readonly IGradeService _gradeService;

    public DashboardService(IAppDbContext db, IGradeService gradeService)
    {
        _db = db;
        _gradeService = gradeService;
    }

    public async Task<AdminDashboard> GetAdminDashboardAsync()
    {
        var activeYear = await _db.AcademicYears.AsNoTracking().FirstOrDefaultAsync(y => y.IsActive);

        var scheduleQuery = _db.ScheduleEntries.AsNoTracking().AsQueryable();
        if (activeYear is not null)
        {
            scheduleQuery = scheduleQuery.Where(e => e.AcademicYearId == activeYear.Id);
        }

        return new AdminDashboard
        {
            StudentsCount = await _db.Students.CountAsync(s => s.IsActive),
            TeachersCount = await _db.Teachers.CountAsync(t => t.IsActive),
            ClassesCount = await _db.Classes.CountAsync(c => c.IsActive),
            SubjectsCount = await _db.Subjects.CountAsync(s => s.IsActive),
            ScheduleEntriesCount = await scheduleQuery.CountAsync(),
            GradesCount = await _db.Grades.CountAsync(),
            ActiveYearName = activeYear?.Name,
            RecentStudents = await _db.Students.AsNoTracking()
                .Include(s => s.SchoolClass)
                .OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.Id)
                .Take(5)
                .ToListAsync(),
            RecentGrades = await _db.Grades.AsNoTracking()
                .Include(g => g.Student)
                .Include(g => g.Subject)
                .Include(g => g.Teacher)
                .Include(g => g.Term)
                .OrderByDescending(g => g.DateCreated).ThenByDescending(g => g.Id)
                .Take(5)
                .ToListAsync()
        };
    }

    public async Task<TeacherDashboard?> GetTeacherDashboardAsync(string identityUserId)
    {
        var teacher = await _db.Teachers.AsNoTracking()
            .FirstOrDefaultAsync(t => t.IdentityUserId == identityUserId && t.IsActive);
        if (teacher is null)
        {
            return null;
        }

        var activeYear = await _db.AcademicYears.AsNoTracking().FirstOrDefaultAsync(y => y.IsActive);
        var today = DateTime.Today;
        var todaySchoolDay = MapDay(today.DayOfWeek);
        var dashboard = new TeacherDashboard
        {
            Teacher = teacher,
            DayName = FormatDate(today)
        };

        if (activeYear is not null)
        {
            if (todaySchoolDay.HasValue)
            {
                dashboard.TodaySchedule = await _db.ScheduleEntries.AsNoTracking()
                    .Where(e => e.TeacherId == teacher.Id &&
                                e.AcademicYearId == activeYear.Id &&
                                e.DayOfWeek == todaySchoolDay.Value)
                    .Include(e => e.Subject)
                    .Include(e => e.SchoolClass)
                    .OrderBy(e => e.LessonNumber)
                    .ToListAsync();
            }

            dashboard.Assignments = await _db.TeacherClassSubjects.AsNoTracking()
                .Where(a => a.TeacherId == teacher.Id &&
                            a.SchoolClass.IsActive &&
                            a.Subject.IsActive &&
                            a.SchoolClass.AcademicYearId == activeYear.Id)
                .OrderBy(a => a.SchoolClass.Name).ThenBy(a => a.Subject.Name)
                .Select(a => new TeacherAssignmentItem
                {
                    ClassId = a.ClassId,
                    ClassName = a.SchoolClass.Name,
                    SubjectId = a.SubjectId,
                    SubjectName = a.Subject.Name,
                    AcademicYearId = activeYear.Id,
                    AcademicYearName = activeYear.Name
                })
                .ToListAsync();
        }

        dashboard.RecentGrades = await _gradeService.GetRecentForTeacherAsync(teacher.Id, 8);
        return dashboard;
    }

    public async Task<StudentDashboard?> GetStudentDashboardAsync(string identityUserId)
    {
        var student = await _db.Students.AsNoTracking()
            .Include(s => s.SchoolClass).ThenInclude(c => c.AcademicYear)
            .Include(s => s.SchoolClass).ThenInclude(c => c.ClassTeacher)
            .FirstOrDefaultAsync(s => s.IdentityUserId == identityUserId && s.IsActive);
        if (student is null)
        {
            return null;
        }

        var today = DateTime.Today;
        var todaySchoolDay = MapDay(today.DayOfWeek);
        var dashboard = new StudentDashboard
        {
            Student = student,
            DayName = FormatDate(today)
        };

        var activeYear = await _db.AcademicYears.AsNoTracking().FirstOrDefaultAsync(y => y.IsActive)
                         ?? await _db.AcademicYears.AsNoTracking().OrderByDescending(y => y.StartDate).FirstOrDefaultAsync();

        if (activeYear is not null)
        {
            if (todaySchoolDay.HasValue)
            {
                dashboard.TodaySchedule = await _db.ScheduleEntries.AsNoTracking()
                    .Where(e => e.ClassId == student.ClassId &&
                                e.AcademicYearId == activeYear.Id &&
                                e.DayOfWeek == todaySchoolDay.Value)
                    .Include(e => e.Subject)
                    .Include(e => e.Teacher)
                    .OrderBy(e => e.LessonNumber)
                    .ToListAsync();
            }

            var terms = await _db.Terms.AsNoTracking()
                .Where(t => t.AcademicYearId == activeYear.Id)
                .OrderBy(t => t.StartDate)
                .ToListAsync();
            var todayDate = DateOnly.FromDateTime(today);
            var currentTerm = terms.FirstOrDefault(t => t.StartDate <= todayDate && t.EndDate >= todayDate)
                              ?? terms.FirstOrDefault();

            if (currentTerm is not null)
            {
                dashboard.Report = await _gradeService.GetStudentReportAsync(student.Id, activeYear.Id, currentTerm.Id);
            }
        }

        dashboard.RecentGrades = await _gradeService.GetRecentForStudentAsync(student.Id, 8);
        return dashboard;
    }

    private static SchoolDayOfWeek? MapDay(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => SchoolDayOfWeek.Monday,
        DayOfWeek.Tuesday => SchoolDayOfWeek.Tuesday,
        DayOfWeek.Wednesday => SchoolDayOfWeek.Wednesday,
        DayOfWeek.Thursday => SchoolDayOfWeek.Thursday,
        DayOfWeek.Friday => SchoolDayOfWeek.Friday,
        _ => null
    };

    private static string FormatDate(DateTime date) => date.ToString("dd.MM.yyyy");
}
