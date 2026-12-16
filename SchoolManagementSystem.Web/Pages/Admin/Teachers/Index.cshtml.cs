using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Core.Entities;
using TeacherEntity = SchoolManagementSystem.Core.Entities.Teacher;

namespace SchoolManagementSystem.Web.Pages.Admin.Teachers;

public class IndexModel : PageModel
{
    private readonly ITeacherService _teacherService;

    public IndexModel(ITeacherService teacherService)
    {
        _teacherService = teacherService;
    }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool? Active { get; set; }

    public List<TeacherEntity> Teachers { get; set; } = [];
    public Dictionary<int, int> AssignmentCounts { get; set; } = [];

    public async Task OnGetAsync()
    {
        Teachers = await _teacherService.SearchAsync(Search, Active);
        foreach (var teacher in Teachers)
        {
            AssignmentCounts[teacher.Id] = (await _teacherService.GetAssignmentsAsync(teacher.Id)).Count;
        }
    }

    public async Task<IActionResult> OnPostToggleAsync(int id, bool active)
    {
        var result = await _teacherService.SetActiveAsync(id, active);
        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? (active ? "Преподавателят е активиран успешно." : "Преподавателят е архивиран успешно.")
            : result.Error;
        return RedirectToPage();
    }
}
