using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Core.Entities;

namespace SchoolManagementSystem.Web.Pages.Admin.Terms;

public class EditModel : PageModel
{
    private readonly ITermService _termService;
    private readonly IAcademicYearService _yearService;

    public EditModel(ITermService termService, IAcademicYearService yearService)
    {
        _termService = termService;
        _yearService = yearService;
    }

    [BindProperty]
    public TermInput Input { get; set; } = new();

    public int TermId { get; set; }
    public List<AcademicYear> Years { get; set; } = [];

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var term = await _termService.GetByIdAsync(id);
        if (term is null)
        {
            return NotFound();
        }

        TermId = id;
        Input = new TermInput
        {
            Name = term.Name,
            StartDate = term.StartDate,
            EndDate = term.EndDate,
            AcademicYearId = term.AcademicYearId
        };
        Years = await _yearService.GetAllAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        TermId = id;
        Years = await _yearService.GetAllAsync();
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _termService.UpdateAsync(id, Input);
        if (!result.Success)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return Page();
        }

        TempData["Success"] = "Срокът е обновен успешно.";
        return RedirectToPage("Index", new { academicYearId = Input.AcademicYearId });
    }
}
