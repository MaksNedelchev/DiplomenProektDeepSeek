using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SchoolManagementSystem.Core.Entities;
using SchoolManagementSystem.Core.Enums;

namespace SchoolManagementSystem.Infrastructure.Data;

/// <summary>
/// Идемпотентно зареждане на начални данни. Паролите се четат единствено от конфигурация/секрети
/// (Seed:AdminPassword, Seed:TeacherPassword, Seed:StudentPassword) и не се съхраняват в кода.
/// </summary>
public static class DbInitializer
{
    private static readonly string[] AdminRoles = AppRoles.All;

    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        var db = serviceProvider.GetRequiredService<AppDbContext>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var configuration = serviceProvider.GetRequiredService<IConfiguration>();
        var logger = serviceProvider.GetService<Microsoft.Extensions.Logging.ILoggerFactory>()?.CreateLogger("Seed");

        await db.Database.MigrateAsync();

        foreach (var role in AdminRoles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 1. Администратор
        var adminEmail = configuration["Seed:AdminEmail"] ?? "admin@school.bg";
        if (await userManager.FindByEmailAsync(adminEmail) is null)
        {
            var password = GetRequiredPassword(configuration, "Seed:AdminPassword");
            var admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                LockoutEnabled = true
            };
            await CreateUserOrThrowAsync(userManager, admin, password, AppRoles.Administrator);
            logger?.LogInformation("Създаден е начален администратор {Email}.", adminEmail);
        }

        // 2. Учебни години и срокове
        var previousYear = await EnsureYearAsync(db, "2025/2026", new DateOnly(2025, 9, 15), new DateOnly(2026, 6, 30), false);
        var activeYear = await EnsureYearAsync(db, "2026/2027", new DateOnly(2026, 9, 15), new DateOnly(2027, 6, 30), true);
        await EnsureTermAsync(db, previousYear, "Първи срок", new DateOnly(2025, 9, 15), new DateOnly(2026, 1, 31));
        await EnsureTermAsync(db, previousYear, "Втори срок", new DateOnly(2026, 2, 1), new DateOnly(2026, 6, 30));
        var firstTerm = await EnsureTermAsync(db, activeYear, "Първи срок", new DateOnly(2026, 9, 15), new DateOnly(2027, 1, 31));
        await EnsureTermAsync(db, activeYear, "Втори срок", new DateOnly(2027, 2, 1), new DateOnly(2027, 6, 30));

        // 3. Преподаватели
        var teacherPassword = configuration["Seed:TeacherPassword"];
        var teachers = new Dictionary<string, Teacher>();
        var teacherSeeds = new[]
        {
            new { Email = "ivan.petrov@school.bg", First = "Иван", Middle = "Петров", Last = "Петров", Phone = "+359881110001" },
            new { Email = "maria.georgieva@school.bg", First = "Мария", Middle = "Иванова", Last = "Георгиева", Phone = "+359881110002" },
            new { Email = "georgi.dimitrov@school.bg", First = "Георги", Middle = "Стоянов", Last = "Димитров", Phone = "+359881110003" }
        };

        foreach (var seed in teacherSeeds)
        {
            var user = await EnsureUserAsync(userManager, configuration, seed.Email, "Seed:TeacherPassword", teacherPassword, AppRoles.Teacher);
            var teacher = await db.Teachers.FirstOrDefaultAsync(t => t.IdentityUserId == user.Id);
            if (teacher is null)
            {
                teacher = new Teacher
                {
                    FirstName = seed.First,
                    MiddleName = seed.Middle,
                    LastName = seed.Last,
                    Email = seed.Email,
                    PhoneNumber = seed.Phone,
                    IdentityUserId = user.Id,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                db.Teachers.Add(teacher);
                await db.SaveChangesAsync();
            }

            teachers[seed.Email] = teacher;
        }

        // 4. Предмети
        var subjectSeeds = new (string Name, string Description)[]
        {
            ("Математика", "Алгебра, геометрия и математически анализ."),
            ("Български език и литература", "Български език, литература и развиване на комуникативни умения."),
            ("История", "История на България и света."),
            ("Физика", "Механика, електричество, оптика и съвременна физика."),
            ("Английски език", "Комуникативни умения по английски език.")
        };

        var subjects = new Dictionary<string, Subject>();
        foreach (var (name, description) in subjectSeeds)
        {
            var subject = await db.Subjects.FirstOrDefaultAsync(s => s.Name == name);
            if (subject is null)
            {
                subject = new Subject { Name = name, Description = description, IsActive = true };
                db.Subjects.Add(subject);
                await db.SaveChangesAsync();
            }

            subjects[name] = subject;
        }

        // 5. Класове
        var class8A = await EnsureClassAsync(db, "8А", 8, activeYear, teachers["maria.georgieva@school.bg"].Id);
        var class9B = await EnsureClassAsync(db, "9Б", 9, activeYear, teachers["ivan.petrov@school.bg"].Id);

        // 6. Ученици
        var studentPassword = configuration["Seed:StudentPassword"];
        var studentSeeds = new[]
        {
            new { Email = "ivan.ivanov@school.bg", First = "Иван", Middle = "Димитров", Last = "Иванов", Phone = "+359882220001", ClassId = class8A.Id },
            new { Email = "maria.stoyanova@school.bg", First = "Мария", Middle = "Петрова", Last = "Стоянова", Phone = "+359882220002", ClassId = class8A.Id },
            new { Email = "georgi.todorov@school.bg", First = "Георги", Middle = "Николов", Last = "Тодоров", Phone = "+359882220003", ClassId = class8A.Id },
            new { Email = "elena.marinova@school.bg", First = "Елена", Middle = "Василева", Last = "Маринова", Phone = "+359882220004", ClassId = class8A.Id },
            new { Email = "nikolay.kolev@school.bg", First = "Николай", Middle = "Иванов", Last = "Колев", Phone = "+359882220005", ClassId = class8A.Id },
            new { Email = "sofia.nikolova@school.bg", First = "София", Middle = "Александрова", Last = "Николова", Phone = "+359882220006", ClassId = class9B.Id },
            new { Email = "aleksandar.hristov@school.bg", First = "Александър", Middle = "Петров", Last = "Христов", Phone = "+359882220007", ClassId = class9B.Id },
            new { Email = "viktoria.marinova@school.bg", First = "Виктория", Middle = "Георгиева", Last = "Маринова", Phone = "+359882220008", ClassId = class9B.Id },
            new { Email = "daniel.kostov@school.bg", First = "Даниел", Middle = "Стоянов", Last = "Костов", Phone = "+359882220009", ClassId = class9B.Id },
            new { Email = "gabriela.simeonova@school.bg", First = "Габриела", Middle = "Иванова", Last = "Симеонова", Phone = "+359882220010", ClassId = class9B.Id }
        };

        var students = new Dictionary<string, Student>();
        foreach (var seed in studentSeeds)
        {
            var user = await EnsureUserAsync(userManager, configuration, seed.Email, "Seed:StudentPassword", studentPassword, AppRoles.Student, "Ученик", "Демо");
            var student = await db.Students.FirstOrDefaultAsync(s => s.IdentityUserId == user.Id);
            if (student is null)
            {
                student = new Student
                {
                    FirstName = seed.First,
                    MiddleName = seed.Middle,
                    LastName = seed.Last,
                    Email = seed.Email,
                    PhoneNumber = seed.Phone,
                    ClassId = seed.ClassId,
                    IdentityUserId = user.Id,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                db.Students.Add(student);
                await db.SaveChangesAsync();
            }

            students[seed.Email] = student;
        }

        // 7. Преподавател – предмет – клас
        var assignmentSeeds = new (string Class, string Subject, string Teacher)[]
        {
            ("8А", "Математика", "ivan.petrov@school.bg"),
            ("8А", "Български език и литература", "maria.georgieva@school.bg"),
            ("8А", "История", "maria.georgieva@school.bg"),
            ("8А", "Физика", "georgi.dimitrov@school.bg"),
            ("8А", "Английски език", "georgi.dimitrov@school.bg"),
            ("9Б", "Математика", "ivan.petrov@school.bg"),
            ("9Б", "Български език и литература", "maria.georgieva@school.bg"),
            ("9Б", "История", "georgi.dimitrov@school.bg"),
            ("9Б", "Физика", "ivan.petrov@school.bg"),
            ("9Б", "Английски език", "georgi.dimitrov@school.bg")
        };

        var classesByName = new Dictionary<string, SchoolClass> { ["8А"] = class8A, ["9Б"] = class9B };
        foreach (var (className, subjectName, teacherEmail) in assignmentSeeds)
        {
            var classId = classesByName[className].Id;
            var subjectId = subjects[subjectName].Id;
            var teacherId = teachers[teacherEmail].Id;
            if (!await db.TeacherClassSubjects.AnyAsync(a => a.ClassId == classId && a.SubjectId == subjectId && a.TeacherId == teacherId))
            {
                db.TeacherClassSubjects.Add(new TeacherClassSubject
                {
                    ClassId = classId,
                    SubjectId = subjectId,
                    TeacherId = teacherId
                });
            }
        }

        await db.SaveChangesAsync();

        // 8. Седмично разписание (без конфликти)
        var lessonTimes = new Dictionary<int, (TimeSpan Start, TimeSpan End)>
        {
            [1] = (new TimeSpan(8, 0, 0), new TimeSpan(8, 40, 0)),
            [2] = (new TimeSpan(8, 50, 0), new TimeSpan(9, 30, 0)),
            [3] = (new TimeSpan(9, 40, 0), new TimeSpan(10, 20, 0)),
            [4] = (new TimeSpan(10, 35, 0), new TimeSpan(11, 15, 0)),
            [5] = (new TimeSpan(11, 25, 0), new TimeSpan(12, 5, 0)),
            [6] = (new TimeSpan(12, 20, 0), new TimeSpan(13, 0, 0)),
            [7] = (new TimeSpan(13, 10, 0), new TimeSpan(13, 50, 0))
        };

        var scheduleSeeds = new (string Class, SchoolDayOfWeek Day, int Lesson, string Subject, string Teacher)[]
        {
            ("8А", SchoolDayOfWeek.Monday, 1, "Математика", "ivan.petrov@school.bg"),
            ("8А", SchoolDayOfWeek.Monday, 2, "Български език и литература", "maria.georgieva@school.bg"),
            ("8А", SchoolDayOfWeek.Monday, 3, "История", "maria.georgieva@school.bg"),
            ("8А", SchoolDayOfWeek.Monday, 4, "Английски език", "georgi.dimitrov@school.bg"),
            ("8А", SchoolDayOfWeek.Tuesday, 1, "Физика", "georgi.dimitrov@school.bg"),
            ("8А", SchoolDayOfWeek.Tuesday, 2, "Математика", "ivan.petrov@school.bg"),
            ("8А", SchoolDayOfWeek.Tuesday, 3, "Български език и литература", "maria.georgieva@school.bg"),
            ("8А", SchoolDayOfWeek.Wednesday, 1, "История", "maria.georgieva@school.bg"),
            ("8А", SchoolDayOfWeek.Wednesday, 2, "Английски език", "georgi.dimitrov@school.bg"),
            ("8А", SchoolDayOfWeek.Wednesday, 3, "Математика", "ivan.petrov@school.bg"),
            ("8А", SchoolDayOfWeek.Thursday, 1, "Физика", "georgi.dimitrov@school.bg"),
            ("8А", SchoolDayOfWeek.Thursday, 2, "Български език и литература", "maria.georgieva@school.bg"),
            ("8А", SchoolDayOfWeek.Friday, 1, "Математика", "ivan.petrov@school.bg"),
            ("8А", SchoolDayOfWeek.Friday, 2, "История", "maria.georgieva@school.bg"),
            ("8А", SchoolDayOfWeek.Friday, 3, "Английски език", "georgi.dimitrov@school.bg"),

            ("9Б", SchoolDayOfWeek.Monday, 1, "История", "georgi.dimitrov@school.bg"),
            ("9Б", SchoolDayOfWeek.Monday, 2, "Физика", "ivan.petrov@school.bg"),
            ("9Б", SchoolDayOfWeek.Monday, 3, "Английски език", "georgi.dimitrov@school.bg"),
            ("9Б", SchoolDayOfWeek.Monday, 4, "Български език и литература", "maria.georgieva@school.bg"),
            ("9Б", SchoolDayOfWeek.Tuesday, 1, "Български език и литература", "maria.georgieva@school.bg"),
            ("9Б", SchoolDayOfWeek.Tuesday, 2, "История", "georgi.dimitrov@school.bg"),
            ("9Б", SchoolDayOfWeek.Tuesday, 3, "Математика", "ivan.petrov@school.bg"),
            ("9Б", SchoolDayOfWeek.Wednesday, 1, "Английски език", "georgi.dimitrov@school.bg"),
            ("9Б", SchoolDayOfWeek.Wednesday, 2, "Математика", "ivan.petrov@school.bg"),
            ("9Б", SchoolDayOfWeek.Wednesday, 3, "История", "georgi.dimitrov@school.bg"),
            ("9Б", SchoolDayOfWeek.Wednesday, 4, "Български език и литература", "maria.georgieva@school.bg"),
            ("9Б", SchoolDayOfWeek.Thursday, 1, "Български език и литература", "maria.georgieva@school.bg"),
            ("9Б", SchoolDayOfWeek.Thursday, 2, "Математика", "ivan.petrov@school.bg"),
            ("9Б", SchoolDayOfWeek.Thursday, 3, "Английски език", "georgi.dimitrov@school.bg"),
            ("9Б", SchoolDayOfWeek.Friday, 1, "История", "georgi.dimitrov@school.bg"),
            ("9Б", SchoolDayOfWeek.Friday, 2, "Физика", "ivan.petrov@school.bg"),
            ("9Б", SchoolDayOfWeek.Friday, 3, "Български език и литература", "maria.georgieva@school.bg"),
            ("9Б", SchoolDayOfWeek.Friday, 4, "Английски език", "georgi.dimitrov@school.bg")
        };

        foreach (var seed in scheduleSeeds)
        {
            var classId = classesByName[seed.Class].Id;
            var exists = await db.ScheduleEntries.AnyAsync(e =>
                e.ClassId == classId &&
                e.AcademicYearId == activeYear.Id &&
                e.DayOfWeek == seed.Day &&
                e.LessonNumber == seed.Lesson);
            if (exists)
            {
                continue;
            }

            var times = lessonTimes[seed.Lesson];
            db.ScheduleEntries.Add(new ScheduleEntry
            {
                ClassId = classId,
                SubjectId = subjects[seed.Subject].Id,
                TeacherId = teachers[seed.Teacher].Id,
                DayOfWeek = seed.Day,
                LessonNumber = seed.Lesson,
                StartTime = times.Start,
                EndTime = times.End,
                AcademicYearId = activeYear.Id
            });
        }

        await db.SaveChangesAsync();

        // 9. Примерни оценки за Първи срок на активната учебна година
        var gradeSeeds = new (string StudentEmail, string Class, string Subject, string Teacher, int Value, GradeType Type, string Description)[]
        {
            ("ivan.ivanov@school.bg", "8А", "Математика", "ivan.petrov@school.bg", 4, GradeType.Oral, "Устно изпитване"),
            ("ivan.ivanov@school.bg", "8А", "Математика", "ivan.petrov@school.bg", 5, GradeType.Written, "Писмено изпитване"),
            ("ivan.ivanov@school.bg", "8А", "Математика", "ivan.petrov@school.bg", 6, GradeType.Test, "Контролно"),
            ("ivan.ivanov@school.bg", "8А", "Български език и литература", "maria.georgieva@school.bg", 5, GradeType.Oral, "Устно изпитване"),
            ("ivan.ivanov@school.bg", "8А", "Български език и литература", "maria.georgieva@school.bg", 6, GradeType.Written, "Съчинение"),
            ("ivan.ivanov@school.bg", "8А", "Физика", "georgi.dimitrov@school.bg", 4, GradeType.Practical, "Лабораторно упражнение"),
            ("ivan.ivanov@school.bg", "8А", "Физика", "georgi.dimitrov@school.bg", 5, GradeType.Test, "Тест"),
            ("ivan.ivanov@school.bg", "8А", "Английски език", "georgi.dimitrov@school.bg", 6, GradeType.Oral, "Диалог"),

            ("maria.stoyanova@school.bg", "8А", "Математика", "ivan.petrov@school.bg", 3, GradeType.Written, "Домашно"),
            ("maria.stoyanova@school.bg", "8А", "Математика", "ivan.petrov@school.bg", 4, GradeType.Test, "Тест"),
            ("maria.stoyanova@school.bg", "8А", "Български език и литература", "maria.georgieva@school.bg", 4, GradeType.Oral, "Устно изпитване"),
            ("maria.stoyanova@school.bg", "8А", "Български език и литература", "maria.georgieva@school.bg", 5, GradeType.Written, "Съчинение"),
            ("maria.stoyanova@school.bg", "8А", "История", "maria.georgieva@school.bg", 5, GradeType.Oral, "Устно изпитване"),
            ("maria.stoyanova@school.bg", "8А", "Физика", "georgi.dimitrov@school.bg", 4, GradeType.Test, "Тест"),
            ("maria.stoyanova@school.bg", "8А", "Английски език", "georgi.dimitrov@school.bg", 5, GradeType.Oral, "Представяне"),

            ("georgi.todorov@school.bg", "8А", "Математика", "ivan.petrov@school.bg", 5, GradeType.Test, "Тест"),
            ("georgi.todorov@school.bg", "8А", "Български език и литература", "maria.georgieva@school.bg", 3, GradeType.Oral, "Устно изпитване"),
            ("georgi.todorov@school.bg", "8А", "История", "maria.georgieva@school.bg", 4, GradeType.Oral, "Устно изпитване"),
            ("georgi.todorov@school.bg", "8А", "Физика", "georgi.dimitrov@school.bg", 3, GradeType.Test, "Тест"),

            ("elena.marinova@school.bg", "8А", "Математика", "ivan.petrov@school.bg", 6, GradeType.Test, "Контролно"),
            ("elena.marinova@school.bg", "8А", "Математика", "ivan.petrov@school.bg", 5, GradeType.Oral, "Устно изпитване"),
            ("elena.marinova@school.bg", "8А", "Математика", "ivan.petrov@school.bg", 6, GradeType.Written, "Писмено изпитване"),
            ("elena.marinova@school.bg", "8А", "Български език и литература", "maria.georgieva@school.bg", 6, GradeType.Written, "Съчинение"),
            ("elena.marinova@school.bg", "8А", "История", "maria.georgieva@school.bg", 6, GradeType.Oral, "Устно изпитване"),
            ("elena.marinova@school.bg", "8А", "Физика", "georgi.dimitrov@school.bg", 5, GradeType.Test, "Тест"),
            ("elena.marinova@school.bg", "8А", "Английски език", "georgi.dimitrov@school.bg", 6, GradeType.Oral, "Представяне"),

            ("nikolay.kolev@school.bg", "8А", "Математика", "ivan.petrov@school.bg", 2, GradeType.Written, "Писмено изпитване"),
            ("nikolay.kolev@school.bg", "8А", "Български език и литература", "maria.georgieva@school.bg", 3, GradeType.Oral, "Устно изпитване"),
            ("nikolay.kolev@school.bg", "8А", "История", "maria.georgieva@school.bg", 3, GradeType.Oral, "Устно изпитване"),
            ("nikolay.kolev@school.bg", "8А", "Физика", "georgi.dimitrov@school.bg", 2, GradeType.Test, "Тест"),

            ("sofia.nikolova@school.bg", "9Б", "Математика", "ivan.petrov@school.bg", 5, GradeType.Test, "Тест"),
            ("sofia.nikolova@school.bg", "9Б", "Математика", "ivan.petrov@school.bg", 6, GradeType.Oral, "Устно изпитване"),
            ("sofia.nikolova@school.bg", "9Б", "Български език и литература", "maria.georgieva@school.bg", 5, GradeType.Written, "Съчинение"),
            ("sofia.nikolova@school.bg", "9Б", "История", "georgi.dimitrov@school.bg", 5, GradeType.Oral, "Устно изпитване"),
            ("sofia.nikolova@school.bg", "9Б", "Физика", "ivan.petrov@school.bg", 4, GradeType.Test, "Тест"),
            ("sofia.nikolova@school.bg", "9Б", "Английски език", "georgi.dimitrov@school.bg", 6, GradeType.Oral, "Представяне"),

            ("aleksandar.hristov@school.bg", "9Б", "Математика", "ivan.petrov@school.bg", 4, GradeType.Written, "Домашно"),
            ("aleksandar.hristov@school.bg", "9Б", "Български език и литература", "maria.georgieva@school.bg", 5, GradeType.Oral, "Устно изпитване"),
            ("aleksandar.hristov@school.bg", "9Б", "История", "georgi.dimitrov@school.bg", 4, GradeType.Oral, "Устно изпитване"),
            ("aleksandar.hristov@school.bg", "9Б", "Физика", "ivan.petrov@school.bg", 3, GradeType.Test, "Тест"),
            ("aleksandar.hristov@school.bg", "9Б", "Английски език", "georgi.dimitrov@school.bg", 4, GradeType.Oral, "Диалог"),

            ("viktoria.marinova@school.bg", "9Б", "Математика", "ivan.petrov@school.bg", 6, GradeType.Test, "Контролно"),
            ("viktoria.marinova@school.bg", "9Б", "Български език и литература", "maria.georgieva@school.bg", 6, GradeType.Written, "Съчинение"),
            ("viktoria.marinova@school.bg", "9Б", "История", "georgi.dimitrov@school.bg", 6, GradeType.Oral, "Устно изпитване"),
            ("viktoria.marinova@school.bg", "9Б", "Физика", "ivan.petrov@school.bg", 5, GradeType.Practical, "Лабораторно упражнение"),
            ("viktoria.marinova@school.bg", "9Б", "Английски език", "georgi.dimitrov@school.bg", 6, GradeType.Oral, "Представяне"),

            ("daniel.kostov@school.bg", "9Б", "Математика", "ivan.petrov@school.bg", 3, GradeType.Written, "Писмено изпитване"),
            ("daniel.kostov@school.bg", "9Б", "Български език и литература", "maria.georgieva@school.bg", 4, GradeType.Oral, "Устно изпитване"),
            ("daniel.kostov@school.bg", "9Б", "История", "georgi.dimitrov@school.bg", 3, GradeType.Oral, "Устно изпитване"),
            ("daniel.kostov@school.bg", "9Б", "Физика", "ivan.petrov@school.bg", 4, GradeType.Test, "Тест"),
            ("daniel.kostov@school.bg", "9Б", "Английски език", "georgi.dimitrov@school.bg", 4, GradeType.Oral, "Диалог"),

            ("gabriela.simeonova@school.bg", "9Б", "Математика", "ivan.petrov@school.bg", 5, GradeType.Test, "Тест"),
            ("gabriela.simeonova@school.bg", "9Б", "Български език и литература", "maria.georgieva@school.bg", 5, GradeType.Written, "Съчинение"),
            ("gabriela.simeonova@school.bg", "9Б", "История", "georgi.dimitrov@school.bg", 5, GradeType.Oral, "Устно изпитване"),
            ("gabriela.simeonova@school.bg", "9Б", "Физика", "ivan.petrov@school.bg", 5, GradeType.Test, "Тест"),
            ("gabriela.simeonova@school.bg", "9Б", "Английски език", "georgi.dimitrov@school.bg", 5, GradeType.Oral, "Представяне")
        };

        foreach (var seed in gradeSeeds)
        {
            var studentId = students[seed.StudentEmail].Id;
            var subjectId = subjects[seed.Subject].Id;
            var teacherId = teachers[seed.Teacher].Id;
            var exists = await db.Grades.AnyAsync(g =>
                g.StudentId == studentId &&
                g.SubjectId == subjectId &&
                g.TermId == firstTerm.Id &&
                g.TeacherId == teacherId &&
                g.Value == seed.Value &&
                g.Description == seed.Description);
            if (exists)
            {
                continue;
            }

            db.Grades.Add(new Grade
            {
                StudentId = studentId,
                SubjectId = subjectId,
                TeacherId = teacherId,
                TermId = firstTerm.Id,
                AcademicYearId = activeYear.Id,
                Value = seed.Value,
                GradeType = seed.Type,
                Description = seed.Description,
                DateCreated = DateTime.UtcNow.AddDays(-seedsAge(seed.Value, seed.Description)),
                DateModified = DateTime.UtcNow.AddDays(-seedsAge(seed.Value, seed.Description))
            });
        }

        await db.SaveChangesAsync();
        logger?.LogInformation("Началните данни са заредени успешно.");
    }

    private static int seedsAge(int value, string description) => Math.Abs(HashCode.Combine(value, description)) % 40 + 1;

    private static string GetRequiredPassword(IConfiguration configuration, string key)
    {
        var password = configuration[key];
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                $"Липсва начална парола „{key}“. Задайте я чрез user-secrets или environment variable преди първо стартиране " +
                "(например: dotnet user-secrets set \"Seed:AdminPassword\" \"<силна парола>\" --project SchoolManagementSystem.Web).");
        }

        return password;
    }

    private static async Task CreateUserOrThrowAsync(UserManager<ApplicationUser> userManager, ApplicationUser user, string password, string role)
    {
        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException("Грешка при създаване на потребител: " + string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        var roleResult = await userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException("Грешка при добавяне на роля: " + string.Join("; ", roleResult.Errors.Select(e => e.Description)));
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        string email,
        string passwordKey,
        string? cachedPassword,
        string role,
        string? firstName = null,
        string? lastName = null)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            var password = cachedPassword ?? GetRequiredPassword(configuration, passwordKey);
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                LockoutEnabled = true
            };
            await CreateUserOrThrowAsync(userManager, user, password, role);
        }
        else if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }

    private static async Task<AcademicYear> EnsureYearAsync(AppDbContext db, string name, DateOnly start, DateOnly end, bool active)
    {
        var year = await db.AcademicYears.FirstOrDefaultAsync(y => y.Name == name);
        if (year is not null)
        {
            return year;
        }

        if (active)
        {
            var others = await db.AcademicYears.Where(y => y.IsActive).ToListAsync();
            foreach (var other in others)
            {
                other.IsActive = false;
            }
        }

        year = new AcademicYear { Name = name, StartDate = start, EndDate = end, IsActive = active };
        db.AcademicYears.Add(year);
        await db.SaveChangesAsync();
        return year;
    }

    private static async Task<Term> EnsureTermAsync(AppDbContext db, AcademicYear year, string name, DateOnly start, DateOnly end)
    {
        var term = await db.Terms.FirstOrDefaultAsync(t => t.AcademicYearId == year.Id && t.Name == name);
        if (term is not null)
        {
            return term;
        }

        term = new Term { Name = name, StartDate = start, EndDate = end, AcademicYearId = year.Id };
        db.Terms.Add(term);
        await db.SaveChangesAsync();
        return term;
    }

    private static async Task<SchoolClass> EnsureClassAsync(AppDbContext db, string name, int grade, AcademicYear year, int classTeacherId)
    {
        var schoolClass = await db.Classes.FirstOrDefaultAsync(c => c.AcademicYearId == year.Id && c.Name == name);
        if (schoolClass is not null)
        {
            return schoolClass;
        }

        schoolClass = new SchoolClass
        {
            Name = name,
            Grade = grade,
            ClassTeacherId = classTeacherId,
            AcademicYearId = year.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        db.Classes.Add(schoolClass);
        await db.SaveChangesAsync();
        return schoolClass;
    }
}

