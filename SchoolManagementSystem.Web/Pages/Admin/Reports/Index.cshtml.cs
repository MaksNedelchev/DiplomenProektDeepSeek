using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;

namespace SchoolManagementSystem.Web.Pages.Admin.Reports;

public class IndexModel : PageModel
{
    private readonly IGradeService _gradeService;
    private readonly IAcademicYearService _yearService;
    private readonly ITermService _termService;

    public IndexModel(IGradeService gradeService, IAcademicYearService yearService, ITermService termService)
    {
        _gradeService = gradeService;
        _yearService = yearService;
        _termService = termService;
    }

    [BindProperty(SupportsGet = true)]
    public int? AcademicYearId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? TermId { get; set; }

    public List<AcademicYear> Years { get; set; } = [];
    public List<Term> Terms { get; set; } = [];
    public AdminReportData Report { get; set; } = new();
    public int SelectedYearId { get; set; }
    public int TotalGrades { get; set; }
    public decimal? OverallAverage { get; set; }

    public async Task OnGetAsync()
    {
        Years = await _yearService.GetAllAsync();
        SelectedYearId = AcademicYearId
                         ?? Years.FirstOrDefault(y => y.IsActive)?.Id
                         ?? Years.FirstOrDefault()?.Id
                         ?? 0;

        if (SelectedYearId > 0)
        {
            Terms = await _termService.GetByYearAsync(SelectedYearId);
        }

        if (TermId.HasValue && Terms.All(t => t.Id != TermId.Value))
        {
            TermId = null;
        }

        Report = await _gradeService.GetAdminReportAsync(
            SelectedYearId > 0 ? SelectedYearId : null,
            TermId);

        TotalGrades = Report.Distribution.Sum(d => d.Count);
        if (TotalGrades > 0)
        {
            decimal sum = 0m;
            foreach (var row in Report.Distribution)
            {
                sum += row.Value * row.Count;
            }

            OverallAverage = Math.Round(sum / TotalGrades, 2, MidpointRounding.AwayFromZero);
        }
    }
}
