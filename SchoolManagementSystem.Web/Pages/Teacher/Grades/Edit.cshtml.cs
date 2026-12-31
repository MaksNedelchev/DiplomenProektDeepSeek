using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;
using SchoolManagementSystem.Core.Enums;
using StudentEntity = SchoolManagementSystem.Core.Entities.Student;

namespace SchoolManagementSystem.Web.Pages.Teacher.Grades;

public class EditModel : PageModel
{
    private readonly IGradeService _gradeService;
    private readonly ITermService _termService;
    private readonly IClassService _classService;

    public EditModel(IGradeService gradeService, ITermService termService, IClassService classService)
    {
        _gradeService = gradeService;
        _termService = termService;
        _classService = classService;
    }

    [BindProperty]
    public GradeInput Input { get; set; } = new();

    public int GradeId { get; set; }
    public List<Term> Terms { get; set; } = [];
    public List<StudentEntity> Students { get; set; } = [];
    public string AcademicYearName { get; set; } = string.Empty;
    public string ClassName { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            TempData["Error"] = "Няма свързан активен преподавателски профил.";
            return RedirectToPage("Index");
        }

        var result = await _gradeService.GetGradeForEditAsync(id, userId);
        if (!result.Success)
        {
            TempData["Error"] = result.Error;
            return RedirectToPage("Index");
        }

        GradeId = id;
        Input = result.Data!;
        await LoadLookupsAsync(userId, Input.AcademicYearId, Input.ClassId, Input.SubjectId);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            TempData["Error"] = "Няма свързан активен преподавателски профил.";
            return RedirectToPage("Index");
        }

        // Resource-level authorization: проверка дали оценката принадлежи на текущия преподавател.
        var permission = await _gradeService.GetGradeForEditAsync(id, userId);
        if (!permission.Success)
        {
            TempData["Error"] = permission.Error;
            return RedirectToPage("Index");
        }

        GradeId = id;
        await LoadLookupsAsync(userId, Input.AcademicYearId, Input.ClassId, Input.SubjectId);
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _gradeService.UpdateAsync(id, Input, userId);
        if (!result.Success)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return Page();
        }

        TempData["Success"] = "Оценката е обновена успешно.";
        return RedirectToPage("Index", new
        {
            yearId = Input.AcademicYearId,
            classId = Input.ClassId,
            subjectId = Input.SubjectId,
            termId = Input.TermId
        });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            TempData["Error"] = "Няма свързан активен преподавателски профил.";
            return RedirectToPage("Index");
        }

        // Взимаме филтрите на оценката преди изтриването, за да върнем преподавателя в същия дневник.
        var gradeInfo = await _gradeService.GetGradeForEditAsync(id, userId);
        if (!gradeInfo.Success)
        {
            TempData["Error"] = gradeInfo.Error;
            return RedirectToPage("Index");
        }

        var result = await _gradeService.DeleteAsync(id, userId);
        if (!result.Success)
        {
            TempData["Error"] = result.Error;
            return RedirectToPage("Index");
        }

        TempData["Success"] = "Оценката е изтрита успешно.";
        return RedirectToPage("Index", new
        {
            yearId = gradeInfo.Data!.AcademicYearId,
            classId = gradeInfo.Data.ClassId,
            subjectId = gradeInfo.Data.SubjectId,
            termId = gradeInfo.Data.TermId
        });
    }

    private async Task LoadLookupsAsync(string userId, int academicYearId, int classId, int subjectId)
    {
        var assignments = await _gradeService.GetTeacherAssignmentsAsync(userId);
        var assignment = assignments.FirstOrDefault(a =>
            a.AcademicYearId == academicYearId && a.ClassId == classId && a.SubjectId == subjectId);

        AcademicYearName = assignment?.AcademicYearName ?? $"№{academicYearId}";
        ClassName = assignment?.ClassName ?? $"№{classId}";
        SubjectName = assignment?.SubjectName ?? $"№{subjectId}";

        Terms = academicYearId > 0 ? await _termService.GetByYearAsync(academicYearId) : [];
        Students = classId > 0 ? await _classService.GetStudentsAsync(classId, onlyActive: true) : [];
    }
}
