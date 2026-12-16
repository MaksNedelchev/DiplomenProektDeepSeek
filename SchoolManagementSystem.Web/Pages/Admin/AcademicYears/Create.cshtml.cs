using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;

namespace SchoolManagementSystem.Web.Pages.Admin.AcademicYears;

public class CreateModel : PageModel
{
    private readonly IAcademicYearService _yearService;

    public CreateModel(IAcademicYearService yearService)
    {
        _yearService = yearService;
    }

    [BindProperty]
    public AcademicYearInput Input { get; set; } = new();

    public void OnGet()
    {
        Input.StartDate = new DateOnly(DateTime.Today.Year, 9, 15);
        Input.EndDate = new DateOnly(DateTime.Today.Year + 1, 6, 30);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _yearService.CreateAsync(Input);
        if (!result.Success)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return Page();
        }

        TempData["Success"] = "Учебната година е създадена заедно с два автоматични срока. Можете да редактирате датите на сроковете.";
        return RedirectToPage("Index");
    }
}
