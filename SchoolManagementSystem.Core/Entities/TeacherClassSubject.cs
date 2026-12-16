namespace SchoolManagementSystem.Core.Entities;

/// <summary>
/// Междинна таблица Many-to-Many между преподавател, предмет и клас.
/// Определя кои предмети в кои класове преподава даден учител.
/// </summary>
public class TeacherClassSubject
{
    public int Id { get; set; }
    public int TeacherId { get; set; }
    public int SubjectId { get; set; }
    public int ClassId { get; set; }

    public Teacher Teacher { get; set; } = null!;
    public Subject Subject { get; set; } = null!;
    public SchoolClass SchoolClass { get; set; } = null!;
}
