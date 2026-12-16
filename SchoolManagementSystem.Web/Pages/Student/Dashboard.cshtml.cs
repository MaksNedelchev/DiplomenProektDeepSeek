using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Models;
using SchoolManagementSystem.Application.Services;

namespace SchoolManagementSystem.Web.Pages.Student;

public class DashboardModel : PageModel
{
    private readonly IDashboardService _dashboardService;

    public DashboardModel(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    public StudentDashboard? Dashboard { get; set; }

    public async Task OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrEmpty(userId))
        {
            Dashboard = await _dashboardService.GetStudentDashboardAsync(userId);
        }
    }

    public decimal? OverallAverage => Dashboard?.Report?.OverallAverage;
}
