using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;
using SchoolManagementSystem.Core.Enums;
using StudentEntity = SchoolManagementSystem.Core.Entities.Student;

namespace SchoolManagementSystem.Web.Pages.Teacher.Grades;

public class CreateModel : PageModel
{
    private readonly IGradeService _gradeService;
    private readonly ITermService _termService;
    private readonly IAcademicYearService _yearService;
    private readonly IClassService _classService;

    public CreateModel(
        IGradeService gradeService,
        ITermService termService,
        IAcademicYearService yearService,
        IClassService classService)
    {
        _gradeService = gradeService;
        _termService = termService;
        _yearService = yearService;
        _classService = classService;
    }

    [BindProperty]
    public GradeInput Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public int? YearId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? ClassId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? SubjectId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? TermId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? StudentId { get; set; }

    public List<TeacherAssignmentItem> Assignments { get; set; } = [];
    public List<OptionItem> Years { get; set; } = [];
    public List<OptionItem> Classes { get; set; } = [];
    public List<OptionItem> Subjects { get; set; } = [];
    public List<Term> Terms { get; set; } = [];
    public List<StudentEntity> Students { get; set; } = [];
    public string? Error { get; set; }
    public int SelectedYearId { get; set; }
    public int SelectedClassId { get; set; }
    public int SelectedSubjectId { get; set; }

    public async Task OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            Error = "Няма свързан активен преподавателски профил.";
            return;
        }

        Assignments = await _gradeService.GetTeacherAssignmentsAsync(userId);
        if (Assignments.Count == 0)
        {
            Error = "Няма назначени класове и предмети за вашия профил.";
            return;
        }

        var activeYear = await _yearService.GetActiveAsync();
        var yearId = YearId.HasValue && Assignments.Any(a => a.AcademicYearId == YearId.Value)
            ? YearId.Value
            : Assignments.FirstOrDefault(a => a.AcademicYearId == activeYear?.Id)?.AcademicYearId
              ?? Assignments[0].AcademicYearId;

        var classIdsInYear = Assignments.Where(a => a.AcademicYearId == yearId).Select(a => a.ClassId).Distinct().ToList();
        var classId = ClassId.HasValue && classIdsInYear.Contains(ClassId.Value)
            ? ClassId.Value
            : classIdsInYear[0];

        var subjectIdsInClass = Assignments
            .Where(a => a.AcademicYearId == yearId && a.ClassId == classId)
            .Select(a => a.SubjectId)
            .Distinct()
            .ToList();
        var subjectId = SubjectId.HasValue && subjectIdsInClass.Contains(SubjectId.Value)
            ? SubjectId.Value
            : subjectIdsInClass[0];

        BuildFilterOptions(yearId, classId);
        Terms = await _termService.GetByYearAsync(yearId);
        Students = await _classService.GetStudentsAsync(classId, onlyActive: true);

        var today = DateOnly.FromDateTime(DateTime.Today);
        var termId = TermId.HasValue && Terms.Any(t => t.Id == TermId.Value)
            ? TermId.Value
            : (Terms.FirstOrDefault(t => t.StartDate <= today && t.EndDate >= today) ?? Terms.FirstOrDefault())?.Id ?? 0;

        SelectedYearId = yearId;
        SelectedClassId = classId;
        SelectedSubjectId = subjectId;

        Input = new GradeInput
        {
            AcademicYearId = yearId,
            ClassId = classId,
            SubjectId = subjectId,
            TermId = termId,
            StudentId = StudentId.HasValue && Students.Any(s => s.Id == StudentId.Value) ? StudentId.Value : 0,
            Value = 5,
            GradeType = GradeType.Oral
        };
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            Error = "Няма свързан активен преподавателски профил.";
            return Page();
        }

        Assignments = await _gradeService.GetTeacherAssignmentsAsync(userId);
        SelectedYearId = Input.AcademicYearId;
        SelectedClassId = Input.ClassId;
        SelectedSubjectId = Input.SubjectId;
        BuildFilterOptions(Input.AcademicYearId, Input.ClassId);
        Terms = Input.AcademicYearId > 0 ? await _termService.GetByYearAsync(Input.AcademicYearId) : [];
        Students = Input.ClassId > 0 ? await _classService.GetStudentsAsync(Input.ClassId, onlyActive: true) : [];

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _gradeService.CreateAsync(Input, userId);
        if (!result.Success)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return Page();
        }

        TempData["Success"] = "Оценката е въведена успешно.";
        return RedirectToPage("Index", new
        {
            yearId = Input.AcademicYearId,
            classId = Input.ClassId,
            subjectId = Input.SubjectId,
            termId = Input.TermId
        });
    }

    private void BuildFilterOptions(int yearId, int classId)
    {
        Years = Assignments
            .GroupBy(a => new { a.AcademicYearId, a.AcademicYearName })
            .Select(g => new OptionItem(g.Key.AcademicYearId, g.Key.AcademicYearName))
            .OrderByDescending(o => o.Name)
            .ToList();

        Classes = Assignments
            .Where(a => a.AcademicYearId == yearId)
            .GroupBy(a => a.ClassId)
            .Select(g => new OptionItem(g.Key, g.First().ClassName))
            .OrderBy(o => o.Name)
            .ToList();

        Subjects = Assignments
            .Where(a => a.AcademicYearId == yearId && a.ClassId == classId)
            .GroupBy(a => a.SubjectId)
            .Select(g => new OptionItem(g.Key, g.First().SubjectName))
            .OrderBy(o => o.Name)
            .ToList();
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
