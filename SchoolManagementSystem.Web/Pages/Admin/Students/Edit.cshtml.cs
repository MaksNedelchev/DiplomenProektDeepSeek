using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;

namespace SchoolManagementSystem.Web.Pages.Admin.Students;

public class EditModel : PageModel
{
    private readonly IStudentService _studentService;
    private readonly IClassService _classService;

    public EditModel(IStudentService studentService, IClassService classService)
    {
        _studentService = studentService;
        _classService = classService;
    }

    [BindProperty]
    public StudentInput Input { get; set; } = new();

    public int StudentId { get; set; }
    public List<SchoolClass> Classes { get; set; } = [];

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var student = await _studentService.GetByIdAsync(id);
        if (student is null)
        {
            return NotFound();
        }

        StudentId = id;
        Input = new StudentInput
        {
            FirstName = student.FirstName,
            MiddleName = student.MiddleName,
            LastName = student.LastName,
            Email = student.Email,
            PhoneNumber = student.PhoneNumber,
            ClassId = student.ClassId,
            IsActive = student.IsActive
        };
        await LoadClassesAsync(student.ClassId);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        StudentId = id;
        await LoadClassesAsync(Input.ClassId);
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _studentService.UpdateAsync(id, Input);
        if (!result.Success)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return Page();
        }

        TempData["Success"] = "Данните на ученика са обновени успешно.";
        return RedirectToPage("Details", new { id });
    }

    private async Task LoadClassesAsync(int currentClassId)
    {
        Classes = await _classService.GetAllAsync();
        if (Classes.All(c => c.Id != currentClassId))
        {
            var current = await _classService.GetByIdAsync(currentClassId);
            if (current is not null)
            {
                Classes.Insert(0, current);
            }
        }
    }
}
