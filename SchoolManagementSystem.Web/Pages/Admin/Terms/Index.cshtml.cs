using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Core.Entities;

namespace SchoolManagementSystem.Web.Pages.Admin.Terms;

public class IndexModel : PageModel
{
    private readonly ITermService _termService;
    private readonly IAcademicYearService _yearService;

    public IndexModel(ITermService termService, IAcademicYearService yearService)
    {
        _termService = termService;
        _yearService = yearService;
    }

    [BindProperty(SupportsGet = true)]
    public int? AcademicYearId { get; set; }

    public List<Term> Terms { get; set; } = [];
    public List<AcademicYear> Years { get; set; } = [];

    public async Task OnGetAsync()
    {
        Years = await _yearService.GetAllAsync();
        Terms = AcademicYearId.HasValue
            ? await _termService.GetByYearAsync(AcademicYearId.Value)
            : await _termService.GetAllAsync();
    }
}
