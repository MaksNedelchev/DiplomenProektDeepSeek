using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Core.Entities;
using StudentEntity = SchoolManagementSystem.Core.Entities.Student;

namespace SchoolManagementSystem.Web.Pages.Admin.Classes;

public class DetailsModel : PageModel
{
    private readonly IClassService _classService;

    public DetailsModel(IClassService classService)
    {
        _classService = classService;
    }

    public SchoolClass? SchoolClass { get; set; }
    public List<StudentEntity> Students { get; set; } = [];
    public List<StudentEntity> MovableStudents { get; set; } = [];

    public async Task<IActionResult> OnGetAsync(int id)
    {
        SchoolClass = await _classService.GetByIdAsync(id);
        if (SchoolClass is null)
        {
            return NotFound();
        }

        Students = await _classService.GetStudentsAsync(id, onlyActive: false);
        MovableStudents = await _classService.GetMovableStudentsAsync(id);
        return Page();
    }

    public async Task<IActionResult> OnPostMoveAsync(int id, int studentId)
    {
        var result = await _classService.MoveStudentAsync(studentId, id);
        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? "Ученикът е преместен в класа успешно."
            : result.Error;
        return RedirectToPage("Details", new { id });
    }
}
