using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Core.Entities;
using SchoolManagementSystem.Core.Enums;
using StudentEntity = SchoolManagementSystem.Core.Entities.Student;

namespace SchoolManagementSystem.Web.Pages.Student;

public class ScheduleModel : PageModel
{
    private readonly IScheduleService _scheduleService;
    private readonly IStudentService _studentService;
    private readonly IAcademicYearService _yearService;

    public ScheduleModel(IScheduleService scheduleService, IStudentService studentService, IAcademicYearService yearService)
    {
        _scheduleService = scheduleService;
        _studentService = studentService;
        _yearService = yearService;
    }

    [BindProperty(SupportsGet = true)]
    public int? YearId { get; set; }

    public StudentEntity? Student { get; set; }
    public List<AcademicYear> Years { get; set; } = [];
    public List<ScheduleEntry> Entries { get; set; } = [];
    public int SelectedYearId { get; set; }

    public static readonly SchoolDayOfWeek[] Days =
    [
        SchoolDayOfWeek.Monday, SchoolDayOfWeek.Tuesday, SchoolDayOfWeek.Wednesday,
        SchoolDayOfWeek.Thursday, SchoolDayOfWeek.Friday
    ];

    public static readonly int[] Lessons = [1, 2, 3, 4, 5, 6, 7];

    public async Task OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrEmpty(userId))
        {
            Student = await _studentService.GetByIdentityUserIdAsync(userId);
        }

        Years = await _yearService.GetAllAsync();
        SelectedYearId = YearId.HasValue && Years.Any(y => y.Id == YearId.Value)
            ? YearId.Value
            : Years.FirstOrDefault(y => y.IsActive)?.Id ?? Years.FirstOrDefault()?.Id ?? 0;

        if (Student is not null && SelectedYearId > 0)
        {
            Entries = await _scheduleService.GetWeeklyScheduleAsync(Student.ClassId, SelectedYearId);
        }
    }

    public ScheduleEntry? FindEntry(SchoolDayOfWeek day, int lesson) =>
        Entries.FirstOrDefault(e => e.DayOfWeek == day && e.LessonNumber == lesson);
}
