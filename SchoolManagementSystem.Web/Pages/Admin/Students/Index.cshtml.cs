using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Core.Entities;
using StudentEntity = SchoolManagementSystem.Core.Entities.Student;

namespace SchoolManagementSystem.Web.Pages.Admin.Students;

public class IndexModel : PageModel
{
    private readonly IStudentService _studentService;
    private readonly IClassService _classService;

    public IndexModel(IStudentService studentService, IClassService classService)
    {
        _studentService = studentService;
        _classService = classService;
    }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? ClassId { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool? Active { get; set; }

    public List<StudentEntity> Students { get; set; } = [];
    public List<SchoolClass> Classes { get; set; } = [];

    public async Task OnGetAsync()
    {
        Students = await _studentService.SearchAsync(Search, ClassId, Active);
        Classes = await _classService.GetAllAsync(active: true);
    }

    public async Task<IActionResult> OnPostToggleAsync(int id, bool active)
    {
        var result = await _studentService.SetActiveAsync(id, active);
        if (result.Success)
        {
            TempData["Success"] = active ? "Ученикът е активиран успешно." : "Ученикът е архивиран успешно.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToPage();
    }
}
