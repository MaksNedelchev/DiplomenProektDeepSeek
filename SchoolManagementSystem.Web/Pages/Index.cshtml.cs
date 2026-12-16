using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Core.Enums;

namespace SchoolManagementSystem.Web.Pages;

public class IndexModel : PageModel
{
    public IActionResult OnGet()
    {
        if (!User.Identity?.IsAuthenticated ?? true)
        {
            return RedirectToPage("/Account/Login");
        }

        if (User.IsInRole(AppRoles.Administrator))
        {
            return RedirectToPage("/Admin/Dashboard");
        }

        if (User.IsInRole(AppRoles.Teacher))
        {
            return RedirectToPage("/Teacher/Dashboard");
        }

        if (User.IsInRole(AppRoles.Student))
        {
            return RedirectToPage("/Student/Dashboard");
        }

        return RedirectToPage("/Account/Login");
    }
}
