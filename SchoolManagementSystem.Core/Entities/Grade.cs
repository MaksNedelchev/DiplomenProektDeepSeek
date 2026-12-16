using SchoolManagementSystem.Core.Enums;

namespace SchoolManagementSystem.Core.Entities;

public class Grade
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public int TeacherId { get; set; }
    public int SubjectId { get; set; }
    public int TermId { get; set; }
    public int AcademicYearId { get; set; }
    public int Value { get; set; }
    public GradeType GradeType { get; set; }
    public string? Description { get; set; }
    public DateTime DateCreated { get; set; } = DateTime.UtcNow;
    public DateTime DateModified { get; set; } = DateTime.UtcNow;

    public Student Student { get; set; } = null!;
    public Teacher Teacher { get; set; } = null!;
    public Subject Subject { get; set; } = null!;
    public Term Term { get; set; } = null!;
    public AcademicYear AcademicYear { get; set; } = null!;
}
