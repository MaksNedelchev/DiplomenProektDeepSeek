using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;
using TeacherEntity = SchoolManagementSystem.Core.Entities.Teacher;

namespace SchoolManagementSystem.Web.Pages.Admin.Teachers;

public class AssignmentsModel : PageModel
{
    private readonly ITeacherService _teacherService;
    private readonly IClassService _classService;
    private readonly ISubjectService _subjectService;

    public AssignmentsModel(ITeacherService teacherService, IClassService classService, ISubjectService subjectService)
    {
        _teacherService = teacherService;
        _classService = classService;
        _subjectService = subjectService;
    }

    public TeacherEntity? Teacher { get; set; }
    public List<SchoolClass> Classes { get; set; } = [];
    public List<Subject> Subjects { get; set; } = [];

    [BindProperty]
    public List<string> SelectedPairs { get; set; } = [];

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Teacher = await _teacherService.GetByIdAsync(id);
        if (Teacher is null)
        {
            return NotFound();
        }

        await LoadOptionsAsync();
        var existing = await _teacherService.GetAssignmentsAsync(id);
        SelectedPairs = existing.Select(a => $"{a.ClassId}-{a.SubjectId}").ToList();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        Teacher = await _teacherService.GetByIdAsync(id);
        if (Teacher is null)
        {
            return NotFound();
        }

        await LoadOptionsAsync();

        var selections = new List<SubjectSelectionOption>();
        foreach (var pair in SelectedPairs.Distinct())
        {
            var parts = pair.Split('-');
            if (parts.Length == 2 &&
                int.TryParse(parts[0], out var classId) &&
                int.TryParse(parts[1], out var subjectId))
            {
                selections.Add(new SubjectSelectionOption { ClassId = classId, SubjectId = subjectId });
            }
        }

        var result = await _teacherService.SetAssignmentsAsync(id, selections);
        if (!result.Success)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return Page();
        }

        TempData["Success"] = "Назначенията на преподавателя са запазени успешно.";
        return RedirectToPage("Details", new { id });
    }

    private async Task LoadOptionsAsync()
    {
        Classes = await _classService.GetAllAsync();
        Subjects = await _subjectService.GetAllAsync(includeInactive: true);
    }
}
