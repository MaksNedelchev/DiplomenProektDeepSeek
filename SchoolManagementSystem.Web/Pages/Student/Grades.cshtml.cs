using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;
using StudentEntity = SchoolManagementSystem.Core.Entities.Student;

namespace SchoolManagementSystem.Web.Pages.Student;

public class GradesModel : PageModel
{
    private readonly IGradeService _gradeService;
    private readonly IStudentService _studentService;
    private readonly IAcademicYearService _yearService;
    private readonly ITermService _termService;

    public GradesModel(
        IGradeService gradeService,
        IStudentService studentService,
        IAcademicYearService yearService,
        ITermService termService)
    {
        _gradeService = gradeService;
        _studentService = studentService;
        _yearService = yearService;
        _termService = termService;
    }

    [BindProperty(SupportsGet = true)]
    public int? YearId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? TermId { get; set; }

    public StudentEntity? Student { get; set; }
    public List<AcademicYear> Years { get; set; } = [];
    public List<Term> Terms { get; set; } = [];
    public int SelectedYearId { get; set; }
    public int? SelectedTermId { get; set; }
    public StudentReport? Report { get; set; }
    public string? Error { get; set; }

    public async Task OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            Error = "Няма свързан активен ученически профил.";
            return;
        }

        Student = await _studentService.GetByIdentityUserIdAsync(userId);
        if (Student is null)
        {
            Error = "Няма свързан активен ученически профил. Свържете се с администратор.";
            return;
        }

        Years = await _yearService.GetAllAsync();
        if (Years.Count == 0)
        {
            Error = "Няма въведени учебни години.";
            return;
        }

        SelectedYearId = YearId.HasValue && Years.Any(y => y.Id == YearId.Value)
            ? YearId.Value
            : Years.FirstOrDefault(y => y.IsActive)?.Id ?? Years[0].Id;

        Terms = await _termService.GetByYearAsync(SelectedYearId);
        SelectedTermId = TermId.HasValue && Terms.Any(t => t.Id == TermId.Value) ? TermId.Value : null;

        // Идентичността се определя САМО чрез Identity user ID на текущия потребител.
        // Не се приема studentId от заявката, така че ученик не може да преглежда чужди оценки.
        var result = await _gradeService.GetStudentReportForUserAsync(userId, null, SelectedYearId, SelectedTermId);
        if (result.Success)
        {
            Report = result.Data;
        }
        else
        {
            Error = result.Error;
        }
    }
}
