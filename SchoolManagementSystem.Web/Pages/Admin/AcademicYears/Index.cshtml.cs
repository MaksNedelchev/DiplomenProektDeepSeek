using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Core.Entities;

namespace SchoolManagementSystem.Web.Pages.Admin.AcademicYears;

public class IndexModel : PageModel
{
    private readonly IAcademicYearService _yearService;

    public IndexModel(IAcademicYearService yearService)
    {
        _yearService = yearService;
    }

    public List<AcademicYear> Years { get; set; } = [];

    public async Task OnGetAsync()
    {
        Years = await _yearService.GetAllAsync();
    }

    public async Task<IActionResult> OnPostActivateAsync(int id)
    {
        var result = await _yearService.SetActiveAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? "Учебната година е активирана успешно."
            : result.Error;
        return RedirectToPage();
    }
}
