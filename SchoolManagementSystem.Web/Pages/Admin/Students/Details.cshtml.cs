using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Core.Entities;
using StudentEntity = SchoolManagementSystem.Core.Entities.Student;

namespace SchoolManagementSystem.Web.Pages.Admin.Students;

public class DetailsModel : PageModel
{
    private readonly IStudentService _studentService;
    private readonly IGradeService _gradeService;

    public DetailsModel(IStudentService studentService, IGradeService gradeService)
    {
        _studentService = studentService;
        _gradeService = gradeService;
    }

    public StudentEntity? Student { get; set; }
    public List<Grade> RecentGrades { get; set; } = [];

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Student = await _studentService.GetByIdAsync(id);
        if (Student is null)
        {
            return NotFound();
        }

        RecentGrades = await _gradeService.GetRecentForStudentAsync(id, 12);
        return Page();
    }
}
