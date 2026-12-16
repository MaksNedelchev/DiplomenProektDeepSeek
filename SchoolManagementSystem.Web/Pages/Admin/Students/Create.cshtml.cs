using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;

namespace SchoolManagementSystem.Web.Pages.Admin.Students;

public class CreateModel : PageModel
{
    private readonly IStudentService _studentService;
    private readonly IClassService _classService;

    public CreateModel(IStudentService studentService, IClassService classService)
    {
        _studentService = studentService;
        _classService = classService;
    }

    [BindProperty]
    public StudentInput Input { get; set; } = new();

    public List<SchoolClass> Classes { get; set; } = [];

    public async Task OnGetAsync()
    {
        await LoadClassesAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadClassesAsync();
        if (string.IsNullOrWhiteSpace(Input.Password))
        {
            ModelState.AddModelError(nameof(Input.Password), "Началната парола е задължителна.");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _studentService.CreateAsync(Input);
        if (!result.Success)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return Page();
        }

        TempData["Success"] = "Ученикът е създаден успешно.";
        return RedirectToPage("Details", new { id = result.Data });
    }

    private async Task LoadClassesAsync()
    {
        Classes = await _classService.GetAllAsync(active: true);
    }
}
