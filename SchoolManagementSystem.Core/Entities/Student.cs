namespace SchoolManagementSystem.Core.Entities;

public class Student
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public int ClassId { get; set; }
    public string IdentityUserId { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public SchoolClass SchoolClass { get; set; } = null!;
    public ApplicationUser IdentityUser { get; set; } = null!;
    public ICollection<Grade> Grades { get; set; } = new List<Grade>();

    public string FullName => string.Join(" ", new[] { FirstName, MiddleName, LastName }.Where(p => !string.IsNullOrWhiteSpace(p)));
}
