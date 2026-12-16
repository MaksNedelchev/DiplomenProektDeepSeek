using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;
using SchoolManagementSystem.Core.Enums;

namespace SchoolManagementSystem.Web.Pages.Admin.Schedule;

public class EditModel : PageModel
{
    private readonly IScheduleService _scheduleService;
    private readonly IClassService _classService;

    public EditModel(IScheduleService scheduleService, IClassService classService)
    {
        _scheduleService = scheduleService;
        _classService = classService;
    }

    [BindProperty]
    public ScheduleEntryInput Input { get; set; } = new();

    public int EntryId { get; set; }
    public string AcademicYearName { get; set; } = string.Empty;
    public List<TeacherClassSubject> Eligible { get; set; } = [];
    public List<SchoolClass> Classes { get; set; } = [];
    public string EligibleJson { get; set; } = "[]";
    public bool CurrentAssignmentMissing { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var entry = await _scheduleService.GetByIdAsync(id);
        if (entry is null)
        {
            return NotFound();
        }

        EntryId = id;
        AcademicYearName = entry.AcademicYear.Name;
        Input = new ScheduleEntryInput
        {
            ClassId = entry.ClassId,
            SubjectId = entry.SubjectId,
            TeacherId = entry.TeacherId,
            DayOfWeek = entry.DayOfWeek,
            LessonNumber = entry.LessonNumber,
            StartTime = entry.StartTime,
            EndTime = entry.EndTime,
            AcademicYearId = entry.AcademicYearId
        };
        await LoadEligibleAsync(Input.AcademicYearId, ensureClass: entry.SchoolClass);
        CurrentAssignmentMissing = !Eligible.Any(a =>
            a.ClassId == entry.ClassId && a.SubjectId == entry.SubjectId && a.TeacherId == entry.TeacherId);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        EntryId = id;
        var existing = await _scheduleService.GetByIdAsync(id);
        if (existing is null)
        {
            return NotFound();
        }

        AcademicYearName = existing.AcademicYear.Name;
        Input.AcademicYearId = existing.AcademicYearId;
        await LoadEligibleAsync(Input.AcademicYearId, ensureClass: null);

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _scheduleService.UpdateAsync(id, Input);
        if (!result.Success)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return Page();
        }

        TempData["Success"] = "Учебният час е обновен успешно.";
        return RedirectToPage("Index", new { yearId = Input.AcademicYearId, classId = Input.ClassId });
    }

    private async Task LoadEligibleAsync(int yearId, SchoolClass? ensureClass)
    {
        Eligible = await _scheduleService.GetEligibleAssignmentsAsync(yearId);
        Classes = Eligible
            .GroupBy(a => a.ClassId)
            .Select(g => g.First().SchoolClass)
            .OrderBy(c => c.Name)
            .ToList();

        if (ensureClass is not null && Classes.All(c => c.Id != ensureClass.Id))
        {
            Classes.Insert(0, ensureClass);
        }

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
