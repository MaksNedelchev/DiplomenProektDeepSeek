namespace SchoolManagementSystem.Core.Enums;

public enum SchoolDayOfWeek
{
    Monday = 1,
    Tuesday = 2,
    Wednesday = 3,
    Thursday = 4,
    Friday = 5
}

public enum GradeType
{
    Oral = 1,
    Written = 2,
    Test = 3,
    Practical = 4,
    Other = 5
}

public static class AppRoles
{
    public const string Administrator = "Administrator";
    public const string Teacher = "Teacher";
    public const string Student = "Student";

    public static readonly string[] All = [Administrator, Teacher, Student];
}
