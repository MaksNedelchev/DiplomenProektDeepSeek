using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Core.Entities;

namespace SchoolManagementSystem.Web.Pages.Admin.Classes;

public class IndexModel : PageModel
{
    private readonly IClassService _classService;
    private readonly IAcademicYearService _yearService;

    public IndexModel(IClassService classService, IAcademicYearService yearService)
    {
        _classService = classService;
        _yearService = yearService;
    }

    [BindProperty(SupportsGet = true)]
    public int? AcademicYearId { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool? Active { get; set; }

    public List<SchoolClass> Classes { get; set; } = [];
    public List<AcademicYear> Years { get; set; } = [];

    public async Task OnGetAsync()
    {
        Classes = await _classService.GetAllAsync(AcademicYearId, Active);
        Years = await _yearService.GetAllAsync();
    }

    public async Task<IActionResult> OnPostToggleAsync(int id, bool active)
    {
        var result = await _classService.SetActiveAsync(id, active);
        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? (active ? "Класът е активиран успешно." : "Класът е архивиран успешно.")
            : result.Error;
        return RedirectToPage();
    }
}
