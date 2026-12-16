using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;

namespace SchoolManagementSystem.Web.Pages.Admin.Teachers;

public class CreateModel : PageModel
{
    private readonly ITeacherService _teacherService;

    public CreateModel(ITeacherService teacherService)
    {
        _teacherService = teacherService;
    }

    [BindProperty]
    public TeacherInput Input { get; set; } = new();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(Input.Password))
        {
            ModelState.AddModelError(nameof(Input.Password), "Началната парола е задължителна.");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _teacherService.CreateAsync(Input);
        if (!result.Success)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return Page();
        }

        TempData["Success"] = "Преподавателят е създаден успешно. Задайте му предмети и класове от бутона „Предмети и класове“.";
        return RedirectToPage("Assignments", new { id = result.Data });
    }
}
