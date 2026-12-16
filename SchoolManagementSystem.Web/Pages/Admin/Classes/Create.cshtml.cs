using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;
using TeacherEntity = SchoolManagementSystem.Core.Entities.Teacher;

namespace SchoolManagementSystem.Web.Pages.Admin.Classes;

public class CreateModel : PageModel
{
    private readonly IClassService _classService;
    private readonly ITeacherService _teacherService;
    private readonly IAcademicYearService _yearService;

    public CreateModel(IClassService classService, ITeacherService teacherService, IAcademicYearService yearService)
    {
        _classService = classService;
        _teacherService = teacherService;
        _yearService = yearService;
    }

    [BindProperty]
    public ClassInput Input { get; set; } = new();

    public List<TeacherEntity> Teachers { get; set; } = [];
    public List<AcademicYear> Years { get; set; } = [];

    public async Task OnGetAsync()
    {
        await LoadOptionsAsync();
        var activeYear = Years.FirstOrDefault(y => y.IsActive);
        if (activeYear is not null)
        {
            Input.AcademicYearId = activeYear.Id;
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadOptionsAsync();
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _classService.CreateAsync(Input);
        if (!result.Success)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return Page();
        }

        TempData["Success"] = "Класът е създаден успешно.";
        return RedirectToPage("Details", new { id = result.Data });
    }

    private async Task LoadOptionsAsync()
    {
        Teachers = await _teacherService.GetAllActiveAsync();
        Years = await _yearService.GetAllAsync();
    }
}
