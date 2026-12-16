namespace SchoolManagementSystem.Core.Entities;

public class Term
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public int AcademicYearId { get; set; }

    public AcademicYear AcademicYear { get; set; } = null!;
    public ICollection<Grade> Grades { get; set; } = new List<Grade>();
}
