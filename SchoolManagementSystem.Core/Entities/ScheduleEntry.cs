using SchoolManagementSystem.Core.Enums;

namespace SchoolManagementSystem.Core.Entities;

public class ScheduleEntry
{
    public int Id { get; set; }
    public int ClassId { get; set; }
    public int SubjectId { get; set; }
    public int TeacherId { get; set; }
    public SchoolDayOfWeek DayOfWeek { get; set; }
    public int LessonNumber { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public int AcademicYearId { get; set; }

    public SchoolClass SchoolClass { get; set; } = null!;
    public Subject Subject { get; set; } = null!;
    public Teacher Teacher { get; set; } = null!;
    public AcademicYear AcademicYear { get; set; } = null!;
}
