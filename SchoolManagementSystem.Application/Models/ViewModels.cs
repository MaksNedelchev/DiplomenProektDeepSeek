using SchoolManagementSystem.Core.Entities;
using SchoolManagementSystem.Core.Enums;

namespace SchoolManagementSystem.Application.Models;

public class SubjectReportRow
{
    public int SubjectId { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public int TermId { get; set; }
    public string TermName { get; set; } = string.Empty;
    public List<int> Values { get; set; } = [];
    public decimal? Average { get; set; }
    public bool HasGrades => Values.Count > 0;
}

public class StudentReport
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string ClassName { get; set; } = string.Empty;
    public int AcademicYearId { get; set; }
    public string AcademicYearName { get; set; } = string.Empty;
    public int? TermId { get; set; }
    public string TermName { get; set; } = "Всички срокове";
    public List<SubjectReportRow> Rows { get; set; } = [];
    public decimal? OverallAverage { get; set; }
    public int TotalGrades => Rows.Sum(r => r.Values.Count);
}

public class TeacherAssignmentItem
{
    public int ClassId { get; set; }
    public string ClassName { get; set; } = string.Empty;
    public int SubjectId { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public int AcademicYearId { get; set; }
    public string AcademicYearName { get; set; } = string.Empty;
}

public class GradeEntryView
{
    public int Id { get; set; }
    public int Value { get; set; }
    public GradeType GradeType { get; set; }
    public string? Description { get; set; }
    public DateTime DateCreated { get; set; }
    public DateTime DateModified { get; set; }
    public int TeacherId { get; set; }
    public string TeacherName { get; set; } = string.Empty;
}

public class GradeListItem
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string ClassName { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public string TermName { get; set; } = string.Empty;
    public string AcademicYearName { get; set; } = string.Empty;
    public int Value { get; set; }
    public GradeType GradeType { get; set; }
    public string? Description { get; set; }
    public DateTime DateCreated { get; set; }
    public DateTime DateModified { get; set; }
}

public class GradebookStudentRow
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public List<GradeEntryView> Grades { get; set; } = [];
    public decimal? Average { get; set; }
}

public class TeacherGradebook
{
    public int ClassId { get; set; }
    public string ClassName { get; set; } = string.Empty;
    public int SubjectId { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public int AcademicYearId { get; set; }
    public string AcademicYearName { get; set; } = string.Empty;
    public int TermId { get; set; }
    public string TermName { get; set; } = string.Empty;
    public List<GradebookStudentRow> Students { get; set; } = [];
    public decimal? OverallAverage { get; set; }
}

public class TeacherClassDetails
{
    public int ClassId { get; set; }
    public string ClassName { get; set; } = string.Empty;
    public string AcademicYearName { get; set; } = string.Empty;
    public string? ClassTeacherName { get; set; }
    public List<Student> Students { get; set; } = [];
    public List<Subject> Subjects { get; set; } = [];
}

public class AdminDashboard
{
    public int StudentsCount { get; set; }
    public int TeachersCount { get; set; }
    public int ClassesCount { get; set; }
    public int SubjectsCount { get; set; }
    public int ScheduleEntriesCount { get; set; }
    public int GradesCount { get; set; }
    public string? ActiveYearName { get; set; }
    public List<Student> RecentStudents { get; set; } = [];
    public List<Grade> RecentGrades { get; set; } = [];
}

public class TeacherDashboard
{
    public Teacher? Teacher { get; set; }
    public List<ScheduleEntry> TodaySchedule { get; set; } = [];
    public List<TeacherAssignmentItem> Assignments { get; set; } = [];
    public List<Grade> RecentGrades { get; set; } = [];
    public string DayName { get; set; } = string.Empty;
}

public class StudentDashboard
{
    public Student? Student { get; set; }
    public List<ScheduleEntry> TodaySchedule { get; set; } = [];
    public List<Grade> RecentGrades { get; set; } = [];
    public StudentReport? Report { get; set; }
    public string DayName { get; set; } = string.Empty;
}

public class AdminReportData
{
    public List<SubjectAverageReportRow> SubjectAverages { get; set; } = [];
    public List<GradeDistributionRow> Distribution { get; set; } = [];
    public List<ClassAverageRow> ClassAverages { get; set; } = [];
}

public class SubjectAverageReportRow
{
    public string SubjectName { get; set; } = string.Empty;
    public string TermName { get; set; } = string.Empty;
    public int GradesCount { get; set; }
    public decimal? Average { get; set; }
}

public class GradeDistributionRow
{
    public int Value { get; set; }
    public int Count { get; set; }
}

public class ClassAverageRow
{
    public string ClassName { get; set; } = string.Empty;
    public int StudentsCount { get; set; }
    public int GradesCount { get; set; }
    public decimal? Average { get; set; }
}

public class SubjectSelectionOption
{
    public int ClassId { get; set; }
    public string ClassName { get; set; } = string.Empty;
    public int SubjectId { get; set; }
    public string SubjectName { get; set; } = string.Empty;
}
