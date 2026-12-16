using System.ComponentModel.DataAnnotations;
using SchoolManagementSystem.Core.Enums;

namespace SchoolManagementSystem.Application.Models;

public class StudentInput
{
    [Required(ErrorMessage = "Името е задължително.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Името трябва да е между 2 и 50 символа.")]
    [Display(Name = "Име")]
    public string FirstName { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Бащиното име не може да надвишава 50 символа.")]
    [Display(Name = "Бащино име")]
    public string? MiddleName { get; set; }

    [Required(ErrorMessage = "Фамилията е задължителна.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Фамилията трябва да е между 2 и 50 символа.")]
    [Display(Name = "Фамилия")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Имейлът е задължителен.")]
    [EmailAddress(ErrorMessage = "Невалиден имейл адрес.")]
    [StringLength(256)]
    [Display(Name = "Имейл")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Невалиден телефонен номер.")]
    [StringLength(30)]
    [Display(Name = "Телефон")]
    public string? PhoneNumber { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Изберете клас.")]
    [Display(Name = "Клас")]
    public int ClassId { get; set; }

    [Display(Name = "Активен профил")]
    public bool IsActive { get; set; } = true;

    [StringLength(100, MinimumLength = 8, ErrorMessage = "Паролата трябва да е поне 8 символа.")]
    [Display(Name = "Начална парола")]
    public string? Password { get; set; }
}

public class TeacherInput
{
    [Required(ErrorMessage = "Името е задължително.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Името трябва да е между 2 и 50 символа.")]
    [Display(Name = "Име")]
    public string FirstName { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "Бащино име")]
    public string? MiddleName { get; set; }

    [Required(ErrorMessage = "Фамилията е задължителна.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Фамилията трябва да е между 2 и 50 символа.")]
    [Display(Name = "Фамилия")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Имейлът е задължителен.")]
    [EmailAddress(ErrorMessage = "Невалиден имейл адрес.")]
    [StringLength(256)]
    [Display(Name = "Имейл")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Невалиден телефонен номер.")]
    [StringLength(30)]
    [Display(Name = "Телефон")]
    public string? PhoneNumber { get; set; }

    [Display(Name = "Активен профил")]
    public bool IsActive { get; set; } = true;

    [StringLength(100, MinimumLength = 8, ErrorMessage = "Паролата трябва да е поне 8 символа.")]
    [Display(Name = "Начална парола")]
    public string? Password { get; set; }
}

public class ClassInput
{
    [Required(ErrorMessage = "Името на класа е задължително.")]
    [StringLength(20, MinimumLength = 1)]
    [Display(Name = "Име на класа")]
    public string Name { get; set; } = string.Empty;

    [Range(1, 13, ErrorMessage = "Класът (степен) трябва да е между 1 и 13.")]
    [Display(Name = "Степен (клас)")]
    public int Grade { get; set; }

    [Display(Name = "Класен ръководител")]
    public int? ClassTeacherId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Изберете учебна година.")]
    [Display(Name = "Учебна година")]
    public int AcademicYearId { get; set; }

    [Display(Name = "Активен клас")]
    public bool IsActive { get; set; } = true;
}

public class SubjectInput
{
    [Required(ErrorMessage = "Името на предмета е задължително.")]
    [StringLength(100, MinimumLength = 2)]
    [Display(Name = "Име на предмета")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Описание")]
    public string? Description { get; set; }

    [Display(Name = "Активен предмет")]
    public bool IsActive { get; set; } = true;
}

public class AcademicYearInput
{
    [Required(ErrorMessage = "Името на учебната година е задължително.")]
    [StringLength(20)]
    [Display(Name = "Учебна година")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Началната дата е задължителна.")]
    [DataType(DataType.Date)]
    [Display(Name = "Начална дата")]
    public DateOnly StartDate { get; set; }

    [Required(ErrorMessage = "Крайната дата е задължителна.")]
    [DataType(DataType.Date)]
    [Display(Name = "Крайна дата")]
    public DateOnly EndDate { get; set; }

    [Display(Name = "Активна учебна година")]
    public bool IsActive { get; set; }
}

public class TermInput
{
    [Required(ErrorMessage = "Името на срока е задължително.")]
    [StringLength(50)]
    [Display(Name = "Име на срока")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Началната дата е задължителна.")]
    [DataType(DataType.Date)]
    [Display(Name = "Начална дата")]
    public DateOnly StartDate { get; set; }

    [Required(ErrorMessage = "Крайната дата е задължителна.")]
    [DataType(DataType.Date)]
    [Display(Name = "Крайна дата")]
    public DateOnly EndDate { get; set; }

    [Range(1, int.MaxValue)]
    [Display(Name = "Учебна година")]
    public int AcademicYearId { get; set; }
}

public class ScheduleEntryInput
{
    [Range(1, int.MaxValue, ErrorMessage = "Изберете клас.")]
    [Display(Name = "Клас")]
    public int ClassId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Изберете предмет.")]
    [Display(Name = "Предмет")]
    public int SubjectId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Изберете преподавател.")]
    [Display(Name = "Преподавател")]
    public int TeacherId { get; set; }

    [EnumDataType(typeof(SchoolDayOfWeek), ErrorMessage = "Изберете валиден ден от седмицата.")]
    [Display(Name = "Ден")]
    public SchoolDayOfWeek DayOfWeek { get; set; } = SchoolDayOfWeek.Monday;

    [Range(1, 7, ErrorMessage = "Номерът на часа трябва да е между 1 и 7.")]
    [Display(Name = "Пореден номер на часа")]
    public int LessonNumber { get; set; } = 1;

    [DataType(DataType.Time)]
    [Display(Name = "Начален час")]
    public TimeSpan StartTime { get; set; } = new(8, 0, 0);

    [DataType(DataType.Time)]
    [Display(Name = "Краен час")]
    public TimeSpan EndTime { get; set; } = new(8, 40, 0);

    [Range(1, int.MaxValue, ErrorMessage = "Изберете учебна година.")]
    [Display(Name = "Учебна година")]
    public int AcademicYearId { get; set; }
}

public class GradeInput
{
    [Range(1, int.MaxValue, ErrorMessage = "Изберете клас.")]
    [Display(Name = "Клас")]
    public int ClassId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Изберете предмет.")]
    [Display(Name = "Предмет")]
    public int SubjectId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Изберете ученик.")]
    [Display(Name = "Ученик")]
    public int StudentId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Изберете срок.")]
    [Display(Name = "Срок")]
    public int TermId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Изберете учебна година.")]
    [Display(Name = "Учебна година")]
    public int AcademicYearId { get; set; }

    [Range(2, 6, ErrorMessage = "Оценката трябва да бъде между 2 и 6.")]
    [Display(Name = "Оценка")]
    public int Value { get; set; }

    [EnumDataType(typeof(GradeType), ErrorMessage = "Изберете валиден тип оценка.")]
    [Display(Name = "Тип оценка")]
    public GradeType GradeType { get; set; } = GradeType.Oral;

    [StringLength(500, ErrorMessage = "Коментарът не може да надвишава 500 символа.")]
    [Display(Name = "Описание / коментар")]
    public string? Description { get; set; }
}
