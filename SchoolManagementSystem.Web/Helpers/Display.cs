using System.Globalization;
using SchoolManagementSystem.Core.Enums;

namespace SchoolManagementSystem.Web.Helpers;

public static class Display
{
    private static readonly CultureInfo Bulgarian = CultureInfo.GetCultureInfo("bg-BG");

    public static string FormatAverage(decimal? value) =>
        value.HasValue ? value.Value.ToString("F2", Bulgarian) : "Няма въведени оценки";

    public static string FormatDecimal(decimal? value, string fallback = "—") =>
        value.HasValue ? value.Value.ToString("F2", Bulgarian) : fallback;

    public static string GradeTypeName(GradeType type) => type switch
    {
        GradeType.Oral => "Устно изпитване",
        GradeType.Written => "Писмено изпитване",
        GradeType.Test => "Тест",
        GradeType.Practical => "Практическа работа",
        GradeType.Other => "Друга",
        _ => type.ToString()
    };

    public static string DayName(SchoolDayOfWeek day) => day switch
    {
        SchoolDayOfWeek.Monday => "Понеделник",
        SchoolDayOfWeek.Tuesday => "Вторник",
        SchoolDayOfWeek.Wednesday => "Сряда",
        SchoolDayOfWeek.Thursday => "Четвъртък",
        SchoolDayOfWeek.Friday => "Петък",
        _ => day.ToString()
    };

    public static string DayShort(SchoolDayOfWeek day) => day switch
    {
        SchoolDayOfWeek.Monday => "Пон",
        SchoolDayOfWeek.Tuesday => "Вто",
        SchoolDayOfWeek.Wednesday => "Сря",
        SchoolDayOfWeek.Thursday => "Чет",
        SchoolDayOfWeek.Friday => "Пет",
        _ => day.ToString()
    };

    public static string FormatTime(TimeSpan time) => time.ToString(@"hh\:mm");

    public static string FormatDate(DateTime date) => date.ToLocalTime().ToString("dd.MM.yyyy HH:mm", Bulgarian);

    public static string FormatDate(DateTime? date) => date.HasValue ? FormatDate(date.Value) : "—";

    public static string FormatDate(DateOnly date) => date.ToString("dd.MM.yyyy", Bulgarian);

    public static (TimeSpan Start, TimeSpan End) SlotTimes(int lessonNumber) => lessonNumber switch
    {
        1 => (new TimeSpan(8, 0, 0), new TimeSpan(8, 40, 0)),
        2 => (new TimeSpan(8, 50, 0), new TimeSpan(9, 30, 0)),
        3 => (new TimeSpan(9, 45, 0), new TimeSpan(10, 25, 0)),
        4 => (new TimeSpan(10, 35, 0), new TimeSpan(11, 15, 0)),
        5 => (new TimeSpan(11, 30, 0), new TimeSpan(12, 10, 0)),
        6 => (new TimeSpan(12, 20, 0), new TimeSpan(13, 0, 0)),
        _ => (new TimeSpan(13, 10, 0), new TimeSpan(13, 50, 0))
    };

    public static string GradeBadgeClass(int value) => value switch
    {
        <= 2 => "bg-danger",
        3 => "bg-warning text-dark",
        4 => "bg-info text-dark",
        5 => "bg-primary",
        _ => "bg-success"
    };

    public static string Truncate(string? text, int maxLength = 60)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "—";
        }

        return text.Length <= maxLength ? text : text[..maxLength] + "…";
    }
}
