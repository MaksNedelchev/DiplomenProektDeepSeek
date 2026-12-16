using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;

namespace SchoolManagementSystem.Web.Pages.Admin.AcademicYears;

public class EditModel : PageModel
{
    private readonly IAcademicYearService _yearService;

    public EditModel(IAcademicYearService yearService)
    {
        _yearService = yearService;
    }

    [BindProperty]
    public AcademicYearInput Input { get; set; } = new();

    public int YearId { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var year = await _yearService.GetByIdAsync(id);
        if (year is null)
        {
            return NotFound();
        }

        YearId = id;
        Input = new AcademicYearInput
        {
            Name = year.Name,
            StartDate = year.StartDate,
            EndDate = year.EndDate,
            IsActive = year.IsActive
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        YearId = id;
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _yearService.UpdateAsync(id, Input);
        if (!result.Success)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return Page();
        }

        TempData["Success"] = "Учебната година е обновена успешно.";
        return RedirectToPage("Index");
    }
}
