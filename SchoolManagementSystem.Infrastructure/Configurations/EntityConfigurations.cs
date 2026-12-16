using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManagementSystem.Core.Entities;

namespace SchoolManagementSystem.Infrastructure.Configurations;

public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("Students");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.FirstName).HasMaxLength(50).IsRequired();
        builder.Property(s => s.MiddleName).HasMaxLength(50);
        builder.Property(s => s.LastName).HasMaxLength(50).IsRequired();
        builder.Property(s => s.Email).HasMaxLength(256).IsRequired();
        builder.Property(s => s.PhoneNumber).HasMaxLength(30);
        builder.Property(s => s.IdentityUserId).HasMaxLength(450).IsRequired();
        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Ignore(s => s.FullName);

        builder.HasIndex(s => s.Email).IsUnique().HasDatabaseName("UX_Students_Email");
        builder.HasIndex(s => s.IdentityUserId).IsUnique().HasDatabaseName("UX_Students_IdentityUserId");
        builder.HasIndex(s => s.ClassId).HasDatabaseName("IX_Students_ClassId");
        builder.HasIndex(s => s.IsActive).HasDatabaseName("IX_Students_IsActive");

        builder.HasOne(s => s.IdentityUser)
            .WithOne()
            .HasForeignKey<Student>(s => s.IdentityUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.SchoolClass)
            .WithMany(c => c.Students)
            .HasForeignKey(s => s.ClassId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class TeacherConfiguration : IEntityTypeConfiguration<Teacher>
{
    public void Configure(EntityTypeBuilder<Teacher> builder)
    {
        builder.ToTable("Teachers");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.FirstName).HasMaxLength(50).IsRequired();
        builder.Property(t => t.MiddleName).HasMaxLength(50);
        builder.Property(t => t.LastName).HasMaxLength(50).IsRequired();
        builder.Property(t => t.Email).HasMaxLength(256).IsRequired();
        builder.Property(t => t.PhoneNumber).HasMaxLength(30);
        builder.Property(t => t.IdentityUserId).HasMaxLength(450).IsRequired();
        builder.Property(t => t.CreatedAt).IsRequired();
        builder.Ignore(t => t.FullName);

        builder.HasIndex(t => t.Email).IsUnique().HasDatabaseName("UX_Teachers_Email");
        builder.HasIndex(t => t.IdentityUserId).IsUnique().HasDatabaseName("UX_Teachers_IdentityUserId");
        builder.HasIndex(t => t.IsActive).HasDatabaseName("IX_Teachers_IsActive");

        builder.HasOne(t => t.IdentityUser)
            .WithOne()
            .HasForeignKey<Teacher>(t => t.IdentityUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SchoolClassConfiguration : IEntityTypeConfiguration<SchoolClass>
{
    public void Configure(EntityTypeBuilder<SchoolClass> builder)
    {
        builder.ToTable("Classes");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name).HasMaxLength(20).IsRequired();
        builder.Property(c => c.Grade).IsRequired();
        builder.Property(c => c.CreatedAt).IsRequired();

        builder.HasIndex(c => new { c.AcademicYearId, c.Name }).IsUnique().HasDatabaseName("UX_Classes_AcademicYear_Name");
        builder.HasIndex(c => c.ClassTeacherId).HasDatabaseName("IX_Classes_ClassTeacherId");
        builder.HasIndex(c => c.AcademicYearId).HasDatabaseName("IX_Classes_AcademicYearId");

        builder.HasOne(c => c.AcademicYear)
            .WithMany(y => y.Classes)
            .HasForeignKey(c => c.AcademicYearId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.ClassTeacher)
            .WithMany(t => t.ClassTeacherOf)
            .HasForeignKey(c => c.ClassTeacherId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class SubjectConfiguration : IEntityTypeConfiguration<Subject>
{
    public void Configure(EntityTypeBuilder<Subject> builder)
    {
        builder.ToTable("Subjects");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name).HasMaxLength(100).IsRequired();
        builder.Property(s => s.Description).HasMaxLength(500);

        builder.HasIndex(s => s.Name).IsUnique().HasDatabaseName("UX_Subjects_Name");
    }
}

public class TeacherClassSubjectConfiguration : IEntityTypeConfiguration<TeacherClassSubject>
{
    public void Configure(EntityTypeBuilder<TeacherClassSubject> builder)
    {
        builder.ToTable("TeacherClassSubjects");
        builder.HasKey(t => t.Id);

        builder.HasIndex(t => new { t.TeacherId, t.SubjectId, t.ClassId })
            .IsUnique()
            .HasDatabaseName("UX_TeacherClassSubjects_Teacher_Subject_Class");
        builder.HasIndex(t => t.ClassId).HasDatabaseName("IX_TeacherClassSubjects_ClassId");
        builder.HasIndex(t => t.SubjectId).HasDatabaseName("IX_TeacherClassSubjects_SubjectId");

        builder.HasOne(t => t.Teacher)
            .WithMany(x => x.TeacherClassSubjects)
            .HasForeignKey(t => t.TeacherId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Subject)
            .WithMany(s => s.TeacherClassSubjects)
            .HasForeignKey(t => t.SubjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.SchoolClass)
            .WithMany(c => c.TeacherClassSubjects)
            .HasForeignKey(t => t.ClassId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class AcademicYearConfiguration : IEntityTypeConfiguration<AcademicYear>
{
    public void Configure(EntityTypeBuilder<AcademicYear> builder)
    {
        builder.ToTable("AcademicYears");
        builder.HasKey(y => y.Id);

        builder.Property(y => y.Name).HasMaxLength(20).IsRequired();
        builder.Property(y => y.StartDate)
            .HasConversion(v => v.ToDateTime(TimeOnly.MinValue), v => DateOnly.FromDateTime(v))
            .HasColumnType("date")
            .IsRequired();
        builder.Property(y => y.EndDate)
            .HasConversion(v => v.ToDateTime(TimeOnly.MinValue), v => DateOnly.FromDateTime(v))
            .HasColumnType("date")
            .IsRequired();

        builder.HasIndex(y => y.Name).IsUnique().HasDatabaseName("UX_AcademicYears_Name");
        builder.HasIndex(y => y.IsActive).HasDatabaseName("IX_AcademicYears_IsActive");
    }
}

public class TermConfiguration : IEntityTypeConfiguration<Term>
{
    public void Configure(EntityTypeBuilder<Term> builder)
    {
        builder.ToTable("Terms");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Name).HasMaxLength(50).IsRequired();
        builder.Property(t => t.StartDate)
            .HasConversion(v => v.ToDateTime(TimeOnly.MinValue), v => DateOnly.FromDateTime(v))
            .HasColumnType("date")
            .IsRequired();
        builder.Property(t => t.EndDate)
            .HasConversion(v => v.ToDateTime(TimeOnly.MinValue), v => DateOnly.FromDateTime(v))
            .HasColumnType("date")
            .IsRequired();

        builder.HasIndex(t => new { t.AcademicYearId, t.Name }).IsUnique().HasDatabaseName("UX_Terms_AcademicYear_Name");

        builder.HasOne(t => t.AcademicYear)
            .WithMany(y => y.Terms)
            .HasForeignKey(t => t.AcademicYearId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ScheduleEntryConfiguration : IEntityTypeConfiguration<ScheduleEntry>
{
    public void Configure(EntityTypeBuilder<ScheduleEntry> builder)
    {
        builder.ToTable("ScheduleEntries");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.DayOfWeek)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(e => e.LessonNumber).IsRequired();
        builder.Property(e => e.StartTime).IsRequired();
        builder.Property(e => e.EndTime).IsRequired();

        builder.HasIndex(e => new { e.ClassId, e.AcademicYearId, e.DayOfWeek, e.LessonNumber })
            .IsUnique()
            .HasDatabaseName("UX_ScheduleEntries_Class_Year_Day_Lesson");
        builder.HasIndex(e => new { e.TeacherId, e.AcademicYearId, e.DayOfWeek, e.LessonNumber })
            .IsUnique()
            .HasDatabaseName("UX_ScheduleEntries_Teacher_Year_Day_Lesson");
        builder.HasIndex(e => new { e.AcademicYearId, e.DayOfWeek, e.StartTime, e.EndTime })
            .HasDatabaseName("IX_ScheduleEntries_Year_Day_Time");
        builder.HasIndex(e => e.TeacherId).HasDatabaseName("IX_ScheduleEntries_TeacherId");
        builder.HasIndex(e => e.SubjectId).HasDatabaseName("IX_ScheduleEntries_SubjectId");

        builder.HasOne(e => e.SchoolClass)
            .WithMany(c => c.ScheduleEntries)
            .HasForeignKey(e => e.ClassId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Subject)
            .WithMany(s => s.ScheduleEntries)
            .HasForeignKey(e => e.SubjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Teacher)
            .WithMany(t => t.ScheduleEntries)
            .HasForeignKey(e => e.TeacherId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.AcademicYear)
            .WithMany(y => y.ScheduleEntries)
            .HasForeignKey(e => e.AcademicYearId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class GradeConfiguration : IEntityTypeConfiguration<Grade>
{
    public void Configure(EntityTypeBuilder<Grade> builder)
    {
        builder.ToTable("Grades", t =>
            t.HasCheckConstraint("CK_Grades_Value", "`Value` >= 2 AND `Value` <= 6"));
        builder.HasKey(g => g.Id);

        builder.Property(g => g.GradeType)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(g => g.Description).HasMaxLength(500);
        builder.Property(g => g.DateCreated).IsRequired();
        builder.Property(g => g.DateModified).IsRequired();

        builder.HasIndex(g => new { g.StudentId, g.SubjectId, g.TermId }).HasDatabaseName("IX_Grades_Student_Subject_Term");
        builder.HasIndex(g => new { g.AcademicYearId, g.TermId }).HasDatabaseName("IX_Grades_AcademicYear_Term");
        builder.HasIndex(g => g.TeacherId).HasDatabaseName("IX_Grades_TeacherId");
        builder.HasIndex(g => g.SubjectId).HasDatabaseName("IX_Grades_SubjectId");
        builder.HasIndex(g => g.DateCreated).HasDatabaseName("IX_Grades_DateCreated");

        // Всички връзки на оценките са с Restrict – забранено е каскадно изтриване на учебна история.
        builder.HasOne(g => g.Student)
            .WithMany(s => s.Grades)
            .HasForeignKey(g => g.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(g => g.Teacher)
            .WithMany(t => t.Grades)
            .HasForeignKey(g => g.TeacherId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(g => g.Subject)
            .WithMany(s => s.Grades)
            .HasForeignKey(g => g.SubjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(g => g.Term)
            .WithMany(t => t.Grades)
            .HasForeignKey(g => g.TermId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(g => g.AcademicYear)
            .WithMany(y => y.Grades)
            .HasForeignKey(g => g.AcademicYearId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
