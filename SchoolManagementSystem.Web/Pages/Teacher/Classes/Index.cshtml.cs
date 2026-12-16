using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;

namespace SchoolManagementSystem.Web.Pages.Teacher.Classes;

public class IndexModel : PageModel
{
    private readonly IGradeService _gradeService;

    public IndexModel(IGradeService gradeService)
    {
        _gradeService = gradeService;
    }

    public List<TeacherClassGroup> Groups { get; set; } = [];

    public async Task OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return;
        }

        var assignments = await _gradeService.GetTeacherAssignmentsAsync(userId);
        Groups = assignments
            .GroupBy(a => new { a.AcademicYearId, a.ClassId })
            .Select(g => new TeacherClassGroup
            {
                AcademicYearId = g.Key.AcademicYearId,
                AcademicYearName = g.First().AcademicYearName,
                ClassId = g.Key.ClassId,
                ClassName = g.First().ClassName,
                Subjects = g.OrderBy(a => a.SubjectName).ToList()
            })
            .OrderBy(g => g.ClassName)
            .ThenBy(g => g.AcademicYearName)
            .ToList();
    }

    public class TeacherClassGroup
    {
        public int AcademicYearId { get; set; }
        public string AcademicYearName { get; set; } = string.Empty;
        public int ClassId { get; set; }
        public string ClassName { get; set; } = string.Empty;
        public List<TeacherAssignmentItem> Subjects { get; set; } = [];
    }
}
