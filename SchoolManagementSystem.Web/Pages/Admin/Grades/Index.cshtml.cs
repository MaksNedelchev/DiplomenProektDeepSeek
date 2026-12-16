using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Application.Services;
using SchoolManagementSystem.Core.Entities;

namespace SchoolManagementSystem.Web.Pages.Admin.Grades;

public class IndexModel : PageModel
{
    private readonly IGradeService _gradeService;
    private readonly IAcademicYearService _yearService;
    private readonly ITermService _termService;
    private readonly IClassService _classService;
    private readonly ISubjectService _subjectService;

    public IndexModel(
        IGradeService gradeService,
        IAcademicYearService yearService,
        ITermService termService,
        IClassService classService,
        ISubjectService subjectService)
    {
        _gradeService = gradeService;
        _yearService = yearService;
        _termService = termService;
        _classService = classService;
        _subjectService = subjectService;
    }

    [BindProperty(SupportsGet = true)]
    public int? AcademicYearId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? TermId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? ClassId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? SubjectId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    public List<AcademicYear> Years { get; set; } = [];
    public List<Term> Terms { get; set; } = [];
    public List<SchoolClass> Classes { get; set; } = [];
    public List<Subject> Subjects { get; set; } = [];
    public List<GradeListItem> Grades { get; set; } = [];
    public int SelectedYearId { get; set; }
    public decimal? Average { get; set; }

    public async Task OnGetAsync()
    {
        Years = await _yearService.GetAllAsync();
        Subjects = await _subjectService.GetAllAsync(includeInactive: true);

        SelectedYearId = AcademicYearId
                         ?? Years.FirstOrDefault(y => y.IsActive)?.Id
                         ?? Years.FirstOrDefault()?.Id
                         ?? 0;

        if (SelectedYearId > 0)
        {
            Terms = await _termService.GetByYearAsync(SelectedYearId);
            Classes = await _classService.GetAllAsync(SelectedYearId);
        }

        if (TermId.HasValue && Terms.All(t => t.Id != TermId.Value))
        {
            TermId = null;
        }

        if (ClassId.HasValue && Classes.All(c => c.Id != ClassId.Value))
        {
            ClassId = null;
        }

        if (SelectedYearId > 0)
        {
            Grades = await _gradeService.GetAllAsync(SelectedYearId, TermId, ClassId, SubjectId, Search);
            Average = GradeMath.CalculateAverage(Grades.Select(g => g.Value));
        }
    }
}
