using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;
using SchoolManagementSystem.Core.Enums;

namespace SchoolManagementSystem.Application.Services;

public class GradeService : IGradeService
{
    private readonly IAppDbContext _db;

    public GradeService(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResult<int>> CreateAsync(GradeInput input, string identityUserId)
    {
        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.IdentityUserId == identityUserId);
        if (teacher is null || !teacher.IsActive)
        {
            return ServiceResult<int>.Fail("Няма свързан активен преподавателски профил.");
        }

        var errors = await ValidateInputAsync(input, teacher.Id);
        if (errors.Count > 0)
        {
            return ServiceResult<int>.Fail(errors);
        }

        var now = DateTime.UtcNow;
        var grade = new Grade
        {
            StudentId = input.StudentId,
            TeacherId = teacher.Id,
            SubjectId = input.SubjectId,
            TermId = input.TermId,
            AcademicYearId = input.AcademicYearId,
            Value = input.Value,
            GradeType = input.GradeType,
            Description = NullIfWhiteSpace(input.Description),
            DateCreated = now,
            DateModified = now
        };

        _db.Grades.Add(grade);
        await _db.SaveChangesAsync();
        return ServiceResult<int>.Ok(grade.Id);
    }

    public async Task<ServiceResult> UpdateAsync(int gradeId, GradeInput input, string identityUserId)
    {
        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.IdentityUserId == identityUserId);
        if (teacher is null || !teacher.IsActive)
        {
            return ServiceResult.Fail("Няма свързан активен преподавателски профил.");
        }

        var grade = await _db.Grades.FirstOrDefaultAsync(g => g.Id == gradeId);
        if (grade is null)
        {
            return ServiceResult.Fail("Оценката не е намерена.");
        }

        if (grade.TeacherId != teacher.Id)
        {
            return ServiceResult.Fail("Нямате право да редактирате тази оценка. Можете да управлявате само оценките, които сте въвели.");
        }

        var errors = await ValidateInputAsync(input, teacher.Id);
        if (errors.Count > 0)
        {
            return ServiceResult.Fail(errors);
        }

        grade.StudentId = input.StudentId;
        grade.SubjectId = input.SubjectId;
        grade.TermId = input.TermId;
        grade.AcademicYearId = input.AcademicYearId;
        grade.Value = input.Value;
        grade.GradeType = input.GradeType;
        grade.Description = NullIfWhiteSpace(input.Description);
        grade.DateModified = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int gradeId, string identityUserId)
    {
        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.IdentityUserId == identityUserId);
        if (teacher is null || !teacher.IsActive)
        {
            return ServiceResult.Fail("Няма свързан активен преподавателски профил.");
        }

        var grade = await _db.Grades.FirstOrDefaultAsync(g => g.Id == gradeId);
        if (grade is null)
        {
            return ServiceResult.Fail("Оценката не е намерена.");
        }

        if (grade.TeacherId != teacher.Id)
        {
            return ServiceResult.Fail("Нямате право да изтриете тази оценка. Можете да управлявате само оценките, които сте въвели.");
        }

        _db.Grades.Remove(grade);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<Grade?> GetByIdAsync(int gradeId) =>
        await _db.Grades.AsNoTracking()
            .Include(g => g.Student)
            .Include(g => g.Subject)
            .Include(g => g.Teacher)
            .Include(g => g.Term)
            .FirstOrDefaultAsync(g => g.Id == gradeId);

    public async Task<ServiceResult<StudentReport>> GetStudentReportForUserAsync(
        string identityUserId, int? requestedStudentId, int academicYearId, int? termId)
    {
        var student = await _db.Students.AsNoTracking()
            .FirstOrDefaultAsync(s => s.IdentityUserId == identityUserId);
        if (student is null)
        {
            return ServiceResult<StudentReport>.Fail("Профилът на ученика не е намерен.");
        }

        // Resource-level authorization: ученик никога не може да поиска чужд studentId.
        if (requestedStudentId.HasValue && requestedStudentId.Value != student.Id)
        {
            return ServiceResult<StudentReport>.Fail("Нямате право да преглеждате оценките на друг ученик.");
        }

        var report = await BuildStudentReportAsync(student.Id, academicYearId, termId);
        return ServiceResult<StudentReport>.Ok(report);
    }

    public Task<StudentReport> GetStudentReportAsync(int studentId, int academicYearId, int? termId) =>
        BuildStudentReportAsync(studentId, academicYearId, termId);

    public async Task<List<Grade>> GetRecentForStudentAsync(int studentId, int count) =>
        await _db.Grades.AsNoTracking()
            .Where(g => g.StudentId == studentId)
            .Include(g => g.Subject)
            .Include(g => g.Teacher)
            .Include(g => g.Term)
            .OrderByDescending(g => g.DateCreated).ThenByDescending(g => g.Id)
            .Take(count)
            .ToListAsync();

    public async Task<List<Grade>> GetRecentForTeacherAsync(int teacherId, int count) =>
        await _db.Grades.AsNoTracking()
            .Where(g => g.TeacherId == teacherId)
            .Include(g => g.Subject)
            .Include(g => g.Student)
            .Include(g => g.Term)
            .OrderByDescending(g => g.DateCreated).ThenByDescending(g => g.Id)
            .Take(count)
            .ToListAsync();

    public async Task<List<TeacherAssignmentItem>> GetTeacherAssignmentsAsync(string identityUserId)
    {
        var teacherId = await _db.Teachers.AsNoTracking()
            .Where(t => t.IdentityUserId == identityUserId && t.IsActive)
            .Select(t => (int?)t.Id)
            .FirstOrDefaultAsync();
        if (!teacherId.HasValue)
        {
            return [];
        }

        return await _db.TeacherClassSubjects.AsNoTracking()
            .Where(a => a.TeacherId == teacherId.Value && a.SchoolClass.IsActive && a.Subject.IsActive)
            .OrderBy(a => a.SchoolClass.Name).ThenBy(a => a.Subject.Name)
            .Select(a => new TeacherAssignmentItem
            {
                ClassId = a.ClassId,
                ClassName = a.SchoolClass.Name,
                SubjectId = a.SubjectId,
                SubjectName = a.Subject.Name,
                AcademicYearId = a.SchoolClass.AcademicYearId,
                AcademicYearName = a.SchoolClass.AcademicYear.Name
            })
            .ToListAsync();
    }

    public async Task<ServiceResult<TeacherGradebook>> GetTeacherGradebookAsync(
        string identityUserId, int classId, int subjectId, int academicYearId, int termId)
    {
        var teacher = await _db.Teachers.AsNoTracking()
            .FirstOrDefaultAsync(t => t.IdentityUserId == identityUserId && t.IsActive);
        if (teacher is null)
        {
            return ServiceResult<TeacherGradebook>.Fail("Няма свързан активен преподавателски профил.");
        }

        var hasAssignment = await _db.TeacherClassSubjects.AnyAsync(a =>
            a.TeacherId == teacher.Id && a.ClassId == classId && a.SubjectId == subjectId);
        if (!hasAssignment)
        {
            return ServiceResult<TeacherGradebook>.Fail("Нямате достъп до оценките по този предмет в този клас.");
        }

        var schoolClass = await _db.Classes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == classId);
        var subject = await _db.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.Id == subjectId);
        var year = await _db.AcademicYears.AsNoTracking().FirstOrDefaultAsync(y => y.Id == academicYearId);
        var term = await _db.Terms.AsNoTracking().FirstOrDefaultAsync(t => t.Id == termId && t.AcademicYearId == academicYearId);
        if (schoolClass is null || subject is null || year is null || term is null)
        {
            return ServiceResult<TeacherGradebook>.Fail("Невалидни клас, предмет, учебна година или срок.");
        }

        var students = await _db.Students.AsNoTracking()
            .Where(s => s.ClassId == classId && s.IsActive)
            .OrderBy(s => s.FirstName).ThenBy(s => s.LastName)
            .ToListAsync();

        var studentIds = students.Select(s => s.Id).ToList();
        var grades = await _db.Grades.AsNoTracking()
            .Where(g => studentIds.Contains(g.StudentId) &&
                        g.SubjectId == subjectId &&
                        g.AcademicYearId == academicYearId &&
                        g.TermId == termId)
            .Include(g => g.Teacher)
            .OrderBy(g => g.DateCreated).ThenBy(g => g.Id)
            .ToListAsync();

        var book = new TeacherGradebook
        {
            ClassId = classId,
            ClassName = schoolClass.Name,
            SubjectId = subjectId,
            SubjectName = subject.Name,
            AcademicYearId = academicYearId,
            AcademicYearName = year.Name,
            TermId = termId,
            TermName = term.Name,
            Students = students.Select(s =>
            {
                var studentGrades = grades.Where(g => g.StudentId == s.Id).ToList();
                return new GradebookStudentRow
                {
                    StudentId = s.Id,
                    StudentName = s.FullName,
                    Grades = studentGrades.Select(g => new GradeEntryView
                    {
                        Id = g.Id,
                        Value = g.Value,
                        GradeType = g.GradeType,
                        Description = g.Description,
                        DateCreated = g.DateCreated,
                        DateModified = g.DateModified,
                        TeacherId = g.TeacherId,
                        TeacherName = g.Teacher.FullName
                    }).ToList(),
                    Average = GradeMath.CalculateAverage(studentGrades.Select(g => g.Value))
                };
            }).ToList(),
            OverallAverage = GradeMath.CalculateAverage(grades.Select(g => g.Value))
        };

        return ServiceResult<TeacherGradebook>.Ok(book);
    }

    public async Task<ServiceResult<GradeInput>> GetGradeForEditAsync(int gradeId, string identityUserId)
    {
        var teacher = await _db.Teachers.AsNoTracking()
            .FirstOrDefaultAsync(t => t.IdentityUserId == identityUserId && t.IsActive);
        if (teacher is null)
        {
            return ServiceResult<GradeInput>.Fail("Няма свързан активен преподавателски профил.");
        }

        var grade = await _db.Grades.AsNoTracking()
            .Include(g => g.Student)
            .FirstOrDefaultAsync(g => g.Id == gradeId);
        if (grade is null)
        {
            return ServiceResult<GradeInput>.Fail("Оценката не е намерена.");
        }

        if (grade.TeacherId != teacher.Id)
        {
            return ServiceResult<GradeInput>.Fail("Нямате право да редактирате тази оценка.");
        }

        return ServiceResult<GradeInput>.Ok(new GradeInput
        {
            ClassId = grade.Student.ClassId,
            SubjectId = grade.SubjectId,
            StudentId = grade.StudentId,
            TermId = grade.TermId,
            AcademicYearId = grade.AcademicYearId,
            Value = grade.Value,
            GradeType = grade.GradeType,
            Description = grade.Description
        });
    }

    public async Task<List<GradeListItem>> GetAllAsync(
        int? academicYearId = null, int? termId = null, int? classId = null, int? subjectId = null, string? search = null)
    {
        var query = _db.Grades.AsNoTracking()
            .Include(g => g.Student).ThenInclude(s => s.SchoolClass)
            .Include(g => g.Subject)
            .Include(g => g.Teacher)
            .Include(g => g.Term)
            .Include(g => g.AcademicYear)
            .AsQueryable();

        if (academicYearId.HasValue)
        {
            query = query.Where(g => g.AcademicYearId == academicYearId.Value);
        }

        if (termId.HasValue)
        {
            query = query.Where(g => g.TermId == termId.Value);
        }

        if (classId.HasValue)
        {
            query = query.Where(g => g.Student.ClassId == classId.Value);
        }

        if (subjectId.HasValue)
        {
            query = query.Where(g => g.SubjectId == subjectId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(g =>
                g.Student.FirstName.Contains(term) ||
                g.Student.LastName.Contains(term) ||
                g.Subject.Name.Contains(term) ||
                g.Teacher.FirstName.Contains(term) ||
                g.Teacher.LastName.Contains(term));
        }

        return await query
            .OrderByDescending(g => g.DateCreated).ThenByDescending(g => g.Id)
            .Select(g => new GradeListItem
            {
                Id = g.Id,
                StudentId = g.StudentId,
                StudentName = (g.Student.FirstName + " " + (g.Student.MiddleName ?? "") + " " + g.Student.LastName).Trim(),
                ClassName = g.Student.SchoolClass.Name,
                SubjectName = g.Subject.Name,
                TeacherName = (g.Teacher.FirstName + " " + (g.Teacher.MiddleName ?? "") + " " + g.Teacher.LastName).Trim(),
                TermName = g.Term.Name,
                AcademicYearName = g.AcademicYear.Name,
                Value = g.Value,
                GradeType = g.GradeType,
                Description = g.Description,
                DateCreated = g.DateCreated,
                DateModified = g.DateModified
            })
            .ToListAsync();
    }

    public async Task<AdminReportData> GetAdminReportAsync(int? academicYearId = null, int? termId = null)
    {
        var query = _db.Grades.AsNoTracking()
            .Include(g => g.Subject)
            .Include(g => g.Term)
            .Include(g => g.Student).ThenInclude(s => s.SchoolClass)
            .AsQueryable();

        if (academicYearId.HasValue)
        {
            query = query.Where(g => g.AcademicYearId == academicYearId.Value);
        }

        if (termId.HasValue)
        {
            query = query.Where(g => g.TermId == termId.Value);
        }

        var grades = await query.ToListAsync();

        return new AdminReportData
        {
            SubjectAverages = grades
                .GroupBy(g => new { g.SubjectId, SubjectName = g.Subject.Name, g.TermId, TermName = g.Term.Name })
                .Select(grp => new SubjectAverageReportRow
                {
                    SubjectName = grp.Key.SubjectName,
                    TermName = grp.Key.TermName,
                    GradesCount = grp.Count(),
                    Average = GradeMath.CalculateAverage(grp.Select(g => g.Value))
                })
                .OrderBy(r => r.SubjectName).ThenBy(r => r.TermName)
                .ToList(),
            Distribution = Enumerable.Range(2, 5)
                .Select(value => new GradeDistributionRow
                {
                    Value = value,
                    Count = grades.Count(g => g.Value == value)
                })
                .ToList(),
            ClassAverages = grades
                .GroupBy(g => g.Student.SchoolClass.Name)
                .Select(grp => new ClassAverageRow
                {
                    ClassName = grp.Key,
                    StudentsCount = grp.Select(g => g.StudentId).Distinct().Count(),
                    GradesCount = grp.Count(),
                    Average = GradeMath.CalculateAverage(grp.Select(g => g.Value))
                })
                .OrderBy(r => r.ClassName)
                .ToList()
        };
    }

    private async Task<List<string>> ValidateInputAsync(GradeInput input, int teacherId)
    {
        var errors = new List<string>();

        if (input.Value < 2 || input.Value > 6)
        {
            errors.Add("Оценката трябва да бъде между 2 и 6.");
        }

        if (!Enum.IsDefined(typeof(GradeType), input.GradeType))
        {
            errors.Add("Изберете валиден тип оценка.");
        }

        if (!string.IsNullOrWhiteSpace(input.Description) && input.Description.Trim().Length > 500)
        {
            errors.Add("Коментарът не може да надвишава 500 символа.");
        }

        var year = await _db.AcademicYears.AsNoTracking().FirstOrDefaultAsync(y => y.Id == input.AcademicYearId);
        if (year is null)
        {
            errors.Add("Избраната учебна година не съществува.");
        }

        var term = await _db.Terms.AsNoTracking().FirstOrDefaultAsync(t => t.Id == input.TermId);
        if (term is null || term.AcademicYearId != input.AcademicYearId)
        {
            errors.Add("Избраният срок не принадлежи на избраната учебна година.");
        }

        var schoolClass = await _db.Classes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == input.ClassId);
        if (schoolClass is null)
        {
            errors.Add("Избраният клас не съществува.");
        }

        var student = await _db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == input.StudentId);
        if (student is null)
        {
            errors.Add("Избраният ученик не съществува.");
        }
        else
        {
            if (student.ClassId != input.ClassId)
            {
                errors.Add("Ученикът не принадлежи към избрания клас.");
            }

            if (!student.IsActive)
            {
                errors.Add("Ученикът е архивиран и не може да получава оценки.");
            }
        }

        var subject = await _db.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.Id == input.SubjectId);
        if (subject is null)
        {
            errors.Add("Избраният предмет не съществува.");
        }

        var hasAssignment = await _db.TeacherClassSubjects.AsNoTracking().AnyAsync(a =>
            a.TeacherId == teacherId && a.SubjectId == input.SubjectId && a.ClassId == input.ClassId);
        if (!hasAssignment)
        {
            errors.Add("Нямате право да въвеждате оценки по избрания предмет в избрания клас.");
        }

        return errors;
    }

    private async Task<StudentReport> BuildStudentReportAsync(int studentId, int academicYearId, int? termId)
    {
        var report = new StudentReport
        {
            StudentId = studentId,
            AcademicYearId = academicYearId,
            TermId = termId
        };

        var student = await _db.Students.AsNoTracking()
            .Include(s => s.SchoolClass)
            .FirstOrDefaultAsync(s => s.Id == studentId);
        if (student is null)
        {
            return report;
        }

        var year = await _db.AcademicYears.AsNoTracking().FirstOrDefaultAsync(y => y.Id == academicYearId);
        report.StudentName = student.FullName;
        report.ClassName = student.SchoolClass.Name;
        report.AcademicYearName = year?.Name ?? string.Empty;

        var termsQuery = _db.Terms.AsNoTracking().Where(t => t.AcademicYearId == academicYearId);
        if (termId.HasValue)
        {
            termsQuery = termsQuery.Where(t => t.Id == termId.Value);
        }

        var terms = await termsQuery.OrderBy(t => t.StartDate).ToListAsync();
        if (termId.HasValue)
        {
            report.TermName = terms.FirstOrDefault()?.Name ?? string.Empty;
        }

        // Всички оценки на ученика за избраната година (и срок, ако е избран).
        var grades = await _db.Grades.AsNoTracking()
            .Where(g => g.StudentId == studentId &&
                        g.AcademicYearId == academicYearId &&
                        (!termId.HasValue || g.TermId == termId.Value))
            .OrderBy(g => g.DateCreated).ThenBy(g => g.Id)
            .ToListAsync();

        // Учебният план на класа: всички предмети, преподавани в класа, за да се показват и предмети без оценки.
        var curriculumSubjectIds = await _db.TeacherClassSubjects.AsNoTracking()
            .Where(a => a.ClassId == student.ClassId)
            .Select(a => a.SubjectId)
            .Distinct()
            .ToListAsync();

        var gradedSubjectIds = grades.Select(g => g.SubjectId).Distinct().ToList();
        var subjectIds = curriculumSubjectIds.Union(gradedSubjectIds).Distinct().ToList();
        var subjects = await _db.Subjects.AsNoTracking()
            .Where(s => subjectIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.Name);

        foreach (var term in terms)
        {
            foreach (var subjectId in subjectIds.OrderBy(id => subjects.GetValueOrDefault(id) ?? string.Empty))
            {
                var values = grades
                    .Where(g => g.TermId == term.Id && g.SubjectId == subjectId)
                    .Select(g => g.Value)
                    .ToList();

                report.Rows.Add(new SubjectReportRow
                {
                    SubjectId = subjectId,
                    SubjectName = subjects.GetValueOrDefault(subjectId) ?? "Неизвестен предмет",
                    TermId = term.Id,
                    TermName = term.Name,
                    Values = values,
                    Average = GradeMath.CalculateAverage(values)
                });
            }
        }

        report.OverallAverage = GradeMath.CalculateAverage(report.Rows.SelectMany(r => r.Values));
        return report;
    }

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
