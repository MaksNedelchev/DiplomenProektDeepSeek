using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using SchoolManagementSystem.Core.Entities;

namespace SchoolManagementSystem.Application.Interfaces;

/// <summary>
/// Абстракция на базата данни, използвана от бизнес слоя (Application).
/// Имплементира се от AppDbContext в Infrastructure слоя.
/// </summary>
public interface IAppDbContext
{
    DbSet<Student> Students { get; }
    DbSet<Teacher> Teachers { get; }
    DbSet<SchoolClass> Classes { get; }
    DbSet<Subject> Subjects { get; }
    DbSet<TeacherClassSubject> TeacherClassSubjects { get; }
    DbSet<AcademicYear> AcademicYears { get; }
    DbSet<Term> Terms { get; }
    DbSet<ScheduleEntry> ScheduleEntries { get; }
    DbSet<Grade> Grades { get; }
    DbSet<ApplicationUser> Users { get; }

    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
