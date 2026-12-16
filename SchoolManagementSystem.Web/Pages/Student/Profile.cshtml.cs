using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Core.Entities;
using StudentEntity = SchoolManagementSystem.Core.Entities.Student;

namespace SchoolManagementSystem.Web.Pages.Student;

public class ProfileModel : PageModel
{
    private readonly IStudentService _studentService;

    public ProfileModel(IStudentService studentService)
    {
        _studentService = studentService;
    }

    public StudentEntity? Student { get; set; }

    public async Task OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrEmpty(userId))
        {
            Student = await _studentService.GetByIdentityUserIdAsync(userId);
        }
    }
}
