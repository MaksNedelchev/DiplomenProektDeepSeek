namespace SchoolManagementSystem.Core.Entities;

public class AcademicYear
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool IsActive { get; set; }

    public ICollection<Term> Terms { get; set; } = new List<Term>();
    public ICollection<SchoolClass> Classes { get; set; } = new List<SchoolClass>();
    public ICollection<ScheduleEntry> ScheduleEntries { get; set; } = new List<ScheduleEntry>();
    public ICollection<Grade> Grades { get; set; } = new List<Grade>();
}
