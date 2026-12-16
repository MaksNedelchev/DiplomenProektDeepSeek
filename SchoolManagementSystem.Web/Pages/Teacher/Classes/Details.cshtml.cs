using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;
using StudentEntity = SchoolManagementSystem.Core.Entities.Student;

namespace SchoolManagementSystem.Web.Pages.Teacher.Classes;

public class DetailsModel : PageModel
{
    private readonly IGradeService _gradeService;
    private readonly IClassService _classService;

    public DetailsModel(IGradeService gradeService, IClassService classService)
    {
        _gradeService = gradeService;
        _classService = classService;
    }

    public SchoolClass? SchoolClass { get; set; }
    public List<StudentEntity> Students { get; set; } = [];
    public List<TeacherAssignmentItem> Subjects { get; set; } = [];

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Forbid();
        }

        var assignments = await _gradeService.GetTeacherAssignmentsAsync(userId);
        Subjects = assignments.Where(a => a.ClassId == id).ToList();

        // Resource-level authorization: преподавателят вижда само класове, на които преподава.
        if (Subjects.Count == 0)
        {
            return Forbid();
        }

        SchoolClass = await _classService.GetByIdAsync(id);
        if (SchoolClass is null)
        {
            return NotFound();
        }

        Students = await _classService.GetStudentsAsync(id, onlyActive: true);
        return Page();
    }
}
