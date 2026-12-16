using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;

namespace SchoolManagementSystem.Web.Pages.Admin.Subjects;

public class CreateModel : PageModel
{
    private readonly ISubjectService _subjectService;

    public CreateModel(ISubjectService subjectService)
    {
        _subjectService = subjectService;
    }

    [BindProperty]
    public SubjectInput Input { get; set; } = new();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _subjectService.CreateAsync(Input);
        if (!result.Success)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return Page();
        }

        TempData["Success"] = "Предметът е създаден успешно.";
        return RedirectToPage("Index");
    }
}
