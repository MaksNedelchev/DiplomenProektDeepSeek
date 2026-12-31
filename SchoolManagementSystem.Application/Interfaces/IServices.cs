using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;

namespace SchoolManagementSystem.Application.Interfaces;

public interface IStudentService
{
    Task<List<Student>> SearchAsync(string? search, int? classId, bool? active);
    Task<Student?> GetByIdAsync(int id);
    Task<Student?> GetByIdentityUserIdAsync(string identityUserId);
    Task<ServiceResult<int>> CreateAsync(StudentInput input);
    Task<ServiceResult> UpdateAsync(int id, StudentInput input);
    Task<ServiceResult> SetActiveAsync(int id, bool active);
    Task<List<Student>> GetRecentAsync(int count);
    Task<List<Student>> GetActiveByClassAsync(int classId);
}

public interface ITeacherService
{
    Task<List<Teacher>> SearchAsync(string? search, bool? active);
    Task<Teacher?> GetByIdAsync(int id);
    Task<Teacher?> GetByIdentityUserIdAsync(string identityUserId);
    Task<List<Teacher>> GetAllActiveAsync();
    Task<ServiceResult<int>> CreateAsync(TeacherInput input);
    Task<ServiceResult> UpdateAsync(int id, TeacherInput input);
    Task<ServiceResult> SetActiveAsync(int id, bool active);
    Task<List<TeacherClassSubject>> GetAssignmentsAsync(int teacherId);
    Task<ServiceResult> SetAssignmentsAsync(int teacherId, IEnumerable<SubjectSelectionOption> selections);
    Task<List<TeacherAssignmentItem>> GetAssignmentItemsAsync(int teacherId);
}

public interface IClassService
{
    Task<List<SchoolClass>> GetAllAsync(int? academicYearId = null, bool? active = null);
    Task<SchoolClass?> GetByIdAsync(int id);
    Task<ServiceResult<int>> CreateAsync(ClassInput input);
    Task<ServiceResult> UpdateAsync(int id, ClassInput input);
    Task<ServiceResult> SetActiveAsync(int id, bool active);
    Task<ServiceResult> MoveStudentAsync(int studentId, int toClassId);
    Task<List<Student>> GetStudentsAsync(int classId, bool onlyActive = true);
    Task<List<Student>> GetMovableStudentsAsync(int classId);
}

public interface ISubjectService
{
    Task<List<Subject>> GetAllAsync(bool includeInactive = true);
    Task<Subject?> GetByIdAsync(int id);
    Task<ServiceResult<int>> CreateAsync(SubjectInput input);
    Task<ServiceResult> UpdateAsync(int id, SubjectInput input);
    Task<ServiceResult> SetActiveAsync(int id, bool active);
}

public interface IAcademicYearService
{
    Task<List<AcademicYear>> GetAllAsync();
    Task<AcademicYear?> GetByIdAsync(int id);
    Task<AcademicYear?> GetActiveAsync();
    Task<ServiceResult<int>> CreateAsync(AcademicYearInput input);
    Task<ServiceResult> UpdateAsync(int id, AcademicYearInput input);
    Task<ServiceResult> SetActiveAsync(int id);
}

public interface ITermService
{
    Task<List<Term>> GetAllAsync();
    Task<List<Term>> GetByYearAsync(int academicYearId);
    Task<Term?> GetByIdAsync(int id);
    Task<ServiceResult<int>> CreateAsync(TermInput input);
    Task<ServiceResult> UpdateAsync(int id, TermInput input);
}

public interface IScheduleService
{
    Task<List<ScheduleEntry>> GetWeeklyScheduleAsync(int classId, int academicYearId);
    Task<List<ScheduleEntry>> GetTeacherScheduleAsync(int teacherId, int academicYearId);
    Task<ScheduleEntry?> GetByIdAsync(int id);
    Task<ServiceResult<int>> CreateAsync(ScheduleEntryInput input);
    Task<ServiceResult> UpdateAsync(int id, ScheduleEntryInput input);
    Task<ServiceResult> DeleteAsync(int id);
    Task<List<TeacherClassSubject>> GetEligibleAssignmentsAsync(int academicYearId);
}

public interface IGradeService
{
    Task<ServiceResult<int>> CreateAsync(GradeInput input, string identityUserId);
    Task<ServiceResult> UpdateAsync(int gradeId, GradeInput input, string identityUserId);
    Task<ServiceResult> DeleteAsync(int gradeId, string identityUserId);
    Task<Grade?> GetByIdAsync(int gradeId);
    Task<ServiceResult<StudentReport>> GetStudentReportForUserAsync(string identityUserId, int? requestedStudentId, int academicYearId, int? termId);
    Task<StudentReport> GetStudentReportAsync(int studentId, int academicYearId, int? termId);
    Task<List<Grade>> GetRecentForStudentAsync(int studentId, int count);
    Task<List<Grade>> GetRecentForTeacherAsync(int teacherId, int count);
    Task<ServiceResult<TeacherGradebook>> GetTeacherGradebookAsync(string identityUserId, int classId, int subjectId, int academicYearId, int termId);
    Task<List<TeacherAssignmentItem>> GetTeacherAssignmentsAsync(string identityUserId);
    Task<ServiceResult<GradeInput>> GetGradeForEditAsync(int gradeId, string identityUserId);
    Task<List<GradeListItem>> GetAllAsync(int? academicYearId = null, int? termId = null, int? classId = null, int? subjectId = null, string? search = null);
    Task<AdminReportData> GetAdminReportAsync(int? academicYearId = null, int? termId = null);
}

public interface IDashboardService
{
    Task<AdminDashboard> GetAdminDashboardAsync();
    Task<TeacherDashboard?> GetTeacherDashboardAsync(string identityUserId);
    Task<StudentDashboard?> GetStudentDashboardAsync(string identityUserId);
}
