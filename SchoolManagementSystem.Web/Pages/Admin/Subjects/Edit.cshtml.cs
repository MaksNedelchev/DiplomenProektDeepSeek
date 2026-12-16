using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;

namespace SchoolManagementSystem.Web.Pages.Admin.Subjects;

public class EditModel : PageModel
{
    private readonly ISubjectService _subjectService;

    public EditModel(ISubjectService subjectService)
    {
        _subjectService = subjectService;
    }

    [BindProperty]
    public SubjectInput Input { get; set; } = new();

    public int SubjectId { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var subject = await _subjectService.GetByIdAsync(id);
        if (subject is null)
        {
            return NotFound();
        }

        SubjectId = id;
        Input = new SubjectInput
        {
            Name = subject.Name,
            Description = subject.Description,
            IsActive = subject.IsActive
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        SubjectId = id;
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _subjectService.UpdateAsync(id, Input);
        if (!result.Success)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return Page();
        }

        TempData["Success"] = "Предметът е обновен успешно.";
        return RedirectToPage("Index");
    }
}
