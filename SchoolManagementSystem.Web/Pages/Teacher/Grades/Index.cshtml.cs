using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;

namespace SchoolManagementSystem.Web.Pages.Teacher.Grades;

public class IndexModel : PageModel
{
    private readonly IGradeService _gradeService;
    private readonly ITermService _termService;
    private readonly IAcademicYearService _yearService;
    private readonly ITeacherService _teacherService;

    public IndexModel(
        IGradeService gradeService,
        ITermService termService,
        IAcademicYearService yearService,
        ITeacherService teacherService)
    {
        _gradeService = gradeService;
        _termService = termService;
        _yearService = yearService;
        _teacherService = teacherService;
    }

    [BindProperty(SupportsGet = true)]
    public int? YearId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? ClassId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? SubjectId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? TermId { get; set; }

    public List<TeacherAssignmentItem> Assignments { get; set; } = [];
    public List<OptionItem> Years { get; set; } = [];
    public List<OptionItem> Classes { get; set; } = [];
    public List<OptionItem> Subjects { get; set; } = [];
    public List<Term> Terms { get; set; } = [];
    public int SelectedYearId { get; set; }
    public int SelectedClassId { get; set; }
    public int SelectedSubjectId { get; set; }
    public int SelectedTermId { get; set; }
    public int? CurrentTeacherId { get; set; }
    public TeacherGradebook? Gradebook { get; set; }
    public string? Error { get; set; }

    public async Task OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            Error = "Няма свързан активен преподавателски профил.";
            return;
        }

        var teacher = await _teacherService.GetByIdentityUserIdAsync(userId);
        CurrentTeacherId = teacher?.Id;

        Assignments = await _gradeService.GetTeacherAssignmentsAsync(userId);
        if (Assignments.Count == 0)
        {
            Error = "Няма назначени класове и предмети за вашия профил.";
            return;
        }

        Years = Assignments
            .GroupBy(a => new { a.AcademicYearId, a.AcademicYearName })
            .Select(g => new OptionItem(g.Key.AcademicYearId, g.Key.AcademicYearName))
            .OrderByDescending(o => o.Name)
            .ToList();

        var activeYear = await _yearService.GetActiveAsync();
        SelectedYearId = YearId.HasValue && Years.Any(y => y.Id == YearId.Value)
            ? YearId.Value
            : Years.FirstOrDefault(y => y.Id == activeYear?.Id)?.Id ?? Years[0].Id;

        Classes = Assignments
            .Where(a => a.AcademicYearId == SelectedYearId)
            .GroupBy(a => a.ClassId)
            .Select(g => new OptionItem(g.Key, g.First().ClassName))
            .OrderBy(o => o.Name)
            .ToList();

        SelectedClassId = ClassId.HasValue && Classes.Any(c => c.Id == ClassId.Value)
            ? ClassId.Value
            : Classes[0].Id;

        Subjects = Assignments
            .Where(a => a.AcademicYearId == SelectedYearId && a.ClassId == SelectedClassId)
            .GroupBy(a => a.SubjectId)
            .Select(g => new OptionItem(g.Key, g.First().SubjectName))
            .OrderBy(o => o.Name)
            .ToList();

        SelectedSubjectId = SubjectId.HasValue && Subjects.Any(s => s.Id == SubjectId.Value)
            ? SubjectId.Value
            : Subjects[0].Id;

        Terms = await _termService.GetByYearAsync(SelectedYearId);
        if (Terms.Count == 0)
        {
            Error = "За избраната учебна година няма въведени срокове.";
            return;
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        SelectedTermId = TermId.HasValue && Terms.Any(t => t.Id == TermId.Value)
            ? TermId.Value
            : (Terms.FirstOrDefault(t => t.StartDate <= today && t.EndDate >= today) ?? Terms[0]).Id;

        var result = await _gradeService.GetTeacherGradebookAsync(
            userId, SelectedClassId, SelectedSubjectId, SelectedYearId, SelectedTermId);
        if (result.Success)
        {
            Gradebook = result.Data;
        }
        else
        {
            Error = result.Error;
        }
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, int? yearId, int? classId, int? subjectId, int? termId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            TempData["Error"] = "Няма свързан активен преподавателски профил.";
        }
        else
        {
            var result = await _gradeService.DeleteAsync(id, userId);
            if (result.Success)
            {
                TempData["Success"] = "Оценката е изтрита успешно.";
            }
            else
            {
                TempData["Error"] = result.Error;
            }
        }

        return RedirectToPage("Index", new { yearId, classId, subjectId, termId });
    }

    public class OptionItem
    {
        public OptionItem(int id, string name)
        {
            Id = id;
            Name = name;
        }

        public int Id { get; }
        public string Name { get; }
    }
}
