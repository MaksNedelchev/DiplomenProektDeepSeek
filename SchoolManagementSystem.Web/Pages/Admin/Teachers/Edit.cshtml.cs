using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;

namespace SchoolManagementSystem.Web.Pages.Admin.Teachers;

public class EditModel : PageModel
{
    private readonly ITeacherService _teacherService;

    public EditModel(ITeacherService teacherService)
    {
        _teacherService = teacherService;
    }

    [BindProperty]
    public TeacherInput Input { get; set; } = new();

    public int TeacherId { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var teacher = await _teacherService.GetByIdAsync(id);
        if (teacher is null)
        {
            return NotFound();
        }

        TeacherId = id;
        Input = new TeacherInput
        {
            FirstName = teacher.FirstName,
            MiddleName = teacher.MiddleName,
            LastName = teacher.LastName,
            Email = teacher.Email,
            PhoneNumber = teacher.PhoneNumber,
            IsActive = teacher.IsActive
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        TeacherId = id;
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _teacherService.UpdateAsync(id, Input);
        if (!result.Success)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return Page();
        }

        TempData["Success"] = "Данните на преподавателя са обновени успешно.";
        return RedirectToPage("Details", new { id });
    }
}
