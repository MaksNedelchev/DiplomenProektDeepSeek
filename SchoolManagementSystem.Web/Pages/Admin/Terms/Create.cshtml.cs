using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;

namespace SchoolManagementSystem.Web.Pages.Admin.Terms;

public class CreateModel : PageModel
{
    private readonly ITermService _termService;
    private readonly IAcademicYearService _yearService;

    public CreateModel(ITermService termService, IAcademicYearService yearService)
    {
        _termService = termService;
        _yearService = yearService;
    }

    [BindProperty]
    public TermInput Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public int? AcademicYearId { get; set; }

    public List<AcademicYear> Years { get; set; } = [];

    public async Task OnGetAsync()
    {
        Years = await _yearService.GetAllAsync();
        if (AcademicYearId.HasValue)
        {
            Input.AcademicYearId = AcademicYearId.Value;
        }
        else
        {
            Input.AcademicYearId = Years.FirstOrDefault(y => y.IsActive)?.Id ?? 0;
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        Years = await _yearService.GetAllAsync();
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _termService.CreateAsync(Input);
        if (!result.Success)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return Page();
        }

        TempData["Success"] = "Срокът е създаден успешно.";
        return RedirectToPage("Index", new { academicYearId = Input.AcademicYearId });
    }
}
