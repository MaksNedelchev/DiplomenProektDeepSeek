using Microsoft.Extensions.DependencyInjection;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Application.Services;

namespace SchoolManagementSystem.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IStudentService, StudentService>();
        services.AddScoped<ITeacherService, TeacherService>();
        services.AddScoped<IClassService, ClassService>();
        services.AddScoped<ISubjectService, SubjectService>();
        services.AddScoped<IAcademicYearService, AcademicYearService>();
        services.AddScoped<ITermService, TermService>();
        services.AddScoped<IScheduleService, ScheduleService>();
        services.AddScoped<IGradeService, GradeService>();
        services.AddScoped<IDashboardService, DashboardService>();
        return services;
    }
}
