using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;
using SchoolManagementSystem.Core.Enums;

namespace SchoolManagementSystem.Web.Pages.Admin.Schedule;

public class CreateModel : PageModel
{
    private readonly IScheduleService _scheduleService;
    private readonly IAcademicYearService _yearService;

    public CreateModel(IScheduleService scheduleService, IAcademicYearService yearService)
    {
        _scheduleService = scheduleService;
        _yearService = yearService;
    }

    [BindProperty]
    public ScheduleEntryInput Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public int? YearId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? ClassId { get; set; }

    public List<AcademicYear> Years { get; set; } = [];
    public List<TeacherClassSubject> Eligible { get; set; } = [];
    public List<SchoolClass> Classes { get; set; } = [];
    public int SelectedYearId { get; set; }
    public string EligibleJson { get; set; } = "[]";

    public async Task OnGetAsync()
    {
        await LoadYearsAsync();
        SelectedYearId = YearId
                         ?? Years.FirstOrDefault(y => y.IsActive)?.Id
                         ?? Years.FirstOrDefault()?.Id
                         ?? 0;
        await LoadEligibleAsync(SelectedYearId);

        Input = new ScheduleEntryInput
        {
            AcademicYearId = SelectedYearId,
            DayOfWeek = SchoolDayOfWeek.Monday,
            LessonNumber = 1,
            StartTime = new TimeSpan(8, 0, 0),
            EndTime = new TimeSpan(8, 40, 0)
        };

        var firstClass = Classes.FirstOrDefault(c => c.Id == ClassId) ?? Classes.FirstOrDefault();
        if (firstClass is not null)
        {
            Input.ClassId = firstClass.Id;
            var firstAssignment = Eligible.FirstOrDefault(a => a.ClassId == firstClass.Id);
            if (firstAssignment is not null)
            {
                Input.SubjectId = firstAssignment.SubjectId;
                Input.TeacherId = firstAssignment.TeacherId;
            }
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadYearsAsync();
        SelectedYearId = Input.AcademicYearId;
        await LoadEligibleAsync(SelectedYearId);

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _scheduleService.CreateAsync(Input);
        if (!result.Success)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return Page();
        }

        TempData["Success"] = "Учебният час е добавен успешно в разписанието.";
        return RedirectToPage("Index", new { yearId = Input.AcademicYearId, classId = Input.ClassId });
    }

    private async Task LoadYearsAsync()
    {
        Years = await _yearService.GetAllAsync();
    }

    private async Task LoadEligibleAsync(int yearId)
    {
        Eligible = yearId > 0 ? await _scheduleService.GetEligibleAssignmentsAsync(yearId) : [];
        Classes = Eligible
            .GroupBy(a => a.ClassId)
            .Select(g => g.First().SchoolClass)
            .OrderBy(c => c.Name)
            .ToList();

        EligibleJson = JsonSerializer.Serialize(Eligible.Select(a => new
        {
            classId = a.ClassId,
            subjectId = a.SubjectId,
            teacherId = a.TeacherId,
            subjectName = a.Subject.Name,
            teacherName = a.Teacher.FullName
        }));
    }
}
