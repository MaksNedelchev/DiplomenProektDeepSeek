using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Core.Entities;
using TeacherEntity = SchoolManagementSystem.Core.Entities.Teacher;

namespace SchoolManagementSystem.Web.Pages.Admin.Teachers;

public class DetailsModel : PageModel
{
    private readonly ITeacherService _teacherService;

    public DetailsModel(ITeacherService teacherService)
    {
        _teacherService = teacherService;
    }

    public TeacherEntity? Teacher { get; set; }
    public List<TeacherClassSubject> Assignments { get; set; } = [];

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Teacher = await _teacherService.GetByIdAsync(id);
        if (Teacher is null)
        {
            return NotFound();
        }

        Assignments = await _teacherService.GetAssignmentsAsync(id);
        return Page();
    }
}
