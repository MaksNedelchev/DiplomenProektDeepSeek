using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Core.Entities;
using SchoolManagementSystem.Core.Enums;

namespace SchoolManagementSystem.Web.Pages.Admin.Schedule;

public class IndexModel : PageModel
{
    private readonly IScheduleService _scheduleService;
    private readonly IClassService _classService;
    private readonly IAcademicYearService _yearService;

    public IndexModel(IScheduleService scheduleService, IClassService classService, IAcademicYearService yearService)
    {
        _scheduleService = scheduleService;
        _classService = classService;
        _yearService = yearService;
    }

    [BindProperty(SupportsGet = true)]
    public int? YearId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? ClassId { get; set; }

    public List<AcademicYear> Years { get; set; } = [];
    public List<SchoolClass> Classes { get; set; } = [];
    public List<ScheduleEntry> Entries { get; set; } = [];
    public int SelectedYearId { get; set; }
    public int? SelectedClassId { get; set; }
    public SchoolClass? SelectedClass { get; set; }

    public static readonly SchoolDayOfWeek[] Days =
    [
        SchoolDayOfWeek.Monday, SchoolDayOfWeek.Tuesday, SchoolDayOfWeek.Wednesday,
        SchoolDayOfWeek.Thursday, SchoolDayOfWeek.Friday
    ];

    public static readonly int[] Lessons = [1, 2, 3, 4, 5, 6, 7];

    public async Task OnGetAsync()
    {
        Years = await _yearService.GetAllAsync();
        SelectedYearId = YearId
                         ?? Years.FirstOrDefault(y => y.IsActive)?.Id
                         ?? Years.FirstOrDefault()?.Id
                         ?? 0;

        if (SelectedYearId > 0)
        {
            Classes = await _classService.GetAllAsync(SelectedYearId);
            if (ClassId.HasValue && Classes.Any(c => c.Id == ClassId.Value))
            {
                SelectedClassId = ClassId;
            }
            else
            {
                SelectedClassId = (Classes.FirstOrDefault(c => c.IsActive) ?? Classes.FirstOrDefault())?.Id;
            }

            SelectedClass = Classes.FirstOrDefault(c => c.Id == SelectedClassId);
            if (SelectedClassId.HasValue)
            {
                Entries = await _scheduleService.GetWeeklyScheduleAsync(SelectedClassId.Value, SelectedYearId);
            }
        }
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, int? yearId, int? classId)
    {
        var result = await _scheduleService.DeleteAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? "Учебният час е изтрит успешно."
            : result.Error;
        return RedirectToPage("Index", new { yearId, classId });
    }

    public ScheduleEntry? FindEntry(SchoolDayOfWeek day, int lesson) =>
        Entries.FirstOrDefault(e => e.DayOfWeek == day && e.LessonNumber == lesson);
}
