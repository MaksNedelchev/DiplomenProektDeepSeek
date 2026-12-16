using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;
using TeacherEntity = SchoolManagementSystem.Core.Entities.Teacher;

namespace SchoolManagementSystem.Web.Pages.Admin.Classes;

public class EditModel : PageModel
{
    private readonly IClassService _classService;
    private readonly ITeacherService _teacherService;
    private readonly IAcademicYearService _yearService;

    public EditModel(IClassService classService, ITeacherService teacherService, IAcademicYearService yearService)
    {
        _classService = classService;
        _teacherService = teacherService;
        _yearService = yearService;
    }

    [BindProperty]
    public ClassInput Input { get; set; } = new();

    public int ClassId { get; set; }
    public List<TeacherEntity> Teachers { get; set; } = [];
    public List<AcademicYear> Years { get; set; } = [];

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var entity = await _classService.GetByIdAsync(id);
        if (entity is null)
        {
            return NotFound();
        }

        ClassId = id;
        Input = new ClassInput
        {
            Name = entity.Name,
            Grade = entity.Grade,
            ClassTeacherId = entity.ClassTeacherId,
            AcademicYearId = entity.AcademicYearId,
            IsActive = entity.IsActive
        };
        await LoadOptionsAsync(entity.ClassTeacherId);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        ClassId = id;
        await LoadOptionsAsync(Input.ClassTeacherId);
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _classService.UpdateAsync(id, Input);
        if (!result.Success)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return Page();
        }

        TempData["Success"] = "Класът е обновен успешно.";
        return RedirectToPage("Details", new { id });
    }

    private async Task LoadOptionsAsync(int? currentTeacherId)
    {
        Teachers = await _teacherService.GetAllActiveAsync();
        if (currentTeacherId.HasValue && Teachers.All(t => t.Id != currentTeacherId.Value))
        {
            var current = await _teacherService.GetByIdAsync(currentTeacherId.Value);
            if (current is not null)
            {
                Teachers.Insert(0, current);
            }
        }

        Years = await _yearService.GetAllAsync();
    }
}
