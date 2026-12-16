using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Core.Entities;

namespace SchoolManagementSystem.Web.Pages.Admin.Subjects;

public class IndexModel : PageModel
{
    private readonly ISubjectService _subjectService;

    public IndexModel(ISubjectService subjectService)
    {
        _subjectService = subjectService;
    }

    [BindProperty(SupportsGet = true)]
    public bool? Active { get; set; }

    public List<Subject> Subjects { get; set; } = [];

    public async Task OnGetAsync()
    {
        var all = await _subjectService.GetAllAsync(includeInactive: true);
        Subjects = Active.HasValue ? all.Where(s => s.IsActive == Active.Value).ToList() : all;
    }

    public async Task<IActionResult> OnPostToggleAsync(int id, bool active)
    {
        var result = await _subjectService.SetActiveAsync(id, active);
        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? (active ? "Предметът е активиран успешно." : "Предметът е архивиран успешно.")
            : result.Error;
        return RedirectToPage();
    }
}
