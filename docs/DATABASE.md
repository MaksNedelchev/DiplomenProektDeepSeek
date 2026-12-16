# Документация на базата данни

## 1. Общ преглед

- **СУБД:** MySQL 8.x (проверена съвместимост и с MariaDB 10.4 от XAMPP)
- **База данни (production/development):** `SchoolManagementDb`
- **База данни за интеграционни тестове:** `SchoolManagementDb_Tests` (създава се и се изтрива автоматично от тестовете)
- **Кодиране:** `utf8mb4` / `utf8mb4_general_ci`
- **Двигател:** InnoDB (транзакции, външни ключове, заключвания на редове)
- **Достъп до данните:** Entity Framework Core 10 с Fluent API конфигурации в
  `SchoolManagementSystem.Infrastructure/Configurations/EntityConfigurations.cs`
- **Схема:** генерира се от EF Core миграциите в `SchoolManagementSystem.Infrastructure/Migrations/`:
  - `20261215174823_InitialCreate` – начална схема;
  - `20261215181950_FixDateOnlyConversion` – коригира преобразуването на `DateOnly` колоните
    (`StartDate`, `EndDate`) към MySQL тип `date` (без нея MySQL доставчикът хвърля
    `InvalidCastException` при четене на `DateOnly`).

Схемата може да бъде създадена по два начина:

1. **Автоматично** – при стартиране на приложението `DbInitializer` извиква
   `Database.MigrateAsync()`, след което зарежда началните данни.
2. **Чрез SQL скрипта** `database/init.sql` – създава базата и всички таблици, индекси,
   външни ключове и CHECK ограничения и маркира миграциите като приложени в
   `__efmigrationshistory`. Скриптът е идемпотентен (`CREATE TABLE IF NOT EXISTS`) и не
   изтрива съществуващи данни. След него приложението само зарежда началните данни.

```powershell
# Примерно изпълнение на SQL скрипта (MySQL клиентът на XAMPP):
& 'C:\xampp\mysql\bin\mysql.exe' -uroot -p -e "source database/init.sql"
```

> **Забележка:** Имената на таблиците в MySQL на Windows са с малки букви
> (`lower_case_table_names=1`), но EF Core ги адресира без значение от регистъра.

---

## 2. Диаграма на връзките

```
AcademicYears 1 ──── * Terms
AcademicYears 1 ──── * Classes
AcademicYears 1 ──── * ScheduleEntries
AcademicYears 1 ──── * Grades

Teachers 1 ──── * Classes            (ClassTeacherId – класен ръководител, SET NULL)
Teachers 1 ──── * TeacherClassSubjects
Teachers 1 ──── * ScheduleEntries
Teachers 1 ──── * Grades

Classes 1 ──── * Students
Classes 1 ──── * TeacherClassSubjects
Classes 1 ──── * ScheduleEntries

Subjects 1 ──── * TeacherClassSubjects
Subjects 1 ──── * ScheduleEntries
Subjects 1 ──── * Grades

Terms 1 ──── * Grades
Students 1 ──── * Grades

AspNetUsers 1 ──── 1 Students   (IdentityUserId)
AspNetUsers 1 ──── 1 Teachers   (IdentityUserId)

Student ──< Grade >── Subject
Grade   ──> Teacher, Term, AcademicYear
```

Ключова връзка за бизнес правилата е **`TeacherClassSubjects`** (преподавател – предмет – клас):
тя определя кои двойки „клас + предмет“ преподава даден учител. Само по такава двойка
учителят може да въвежда/редактира оценки и да получава часове в разписанието.

---

## 3. Описание на таблиците

### 3.1. `AcademicYears` – учебни години

| Колона | Тип | Ограничения | Описание |
|---|---|---|---|
| `Id` | int | PK, AUTO_INCREMENT | Идентификатор |
| `Name` | varchar(20) | NOT NULL, UNIQUE (`UX_AcademicYears_Name`) | Наименование, напр. `2026/2027` |
| `StartDate` | date | NOT NULL | Начална дата |
| `EndDate` | date | NOT NULL | Крайна дата |
| `IsActive` | tinyint(1) | NOT NULL, INDEX (`IX_AcademicYears_IsActive`) | Активна учебна година (само една активна) |

### 3.2. `Terms` – срокове

| Колона | Тип | Ограничения | Описание |
|---|---|---|---|
| `Id` | int | PK, AUTO_INCREMENT | Идентификатор |
| `Name` | varchar(50) | NOT NULL | Наименование, напр. `Първи срок` |
| `StartDate` | date | NOT NULL | Начална дата (в рамките на учебната година) |
| `EndDate` | date | NOT NULL | Крайна дата (в рамките на учебната година) |
| `AcademicYearId` | int | NOT NULL, FK → `AcademicYears.Id` (RESTRICT) | Учебна година |

- UNIQUE (`AcademicYearId`, `Name`) – `UX_Terms_AcademicYear_Name`.
- Бизнес правило (в `TermService`): учебна година има най-много **2 срока**; сроковете не
  се припокриват; датите са в интервала на учебната година.

### 3.3. `Classes` – класове (паралелки)

| Колона | Тип | Ограничения | Описание |
|---|---|---|---|
| `Id` | int | PK, AUTO_INCREMENT | Идентификатор |
| `Name` | varchar(20) | NOT NULL | Име, напр. `8А` |
| `Grade` | int | NOT NULL | Клас (1–13), напр. 8 |
| `ClassTeacherId` | int | NULL, FK → `Teachers.Id` (SET NULL) | Класен ръководител (по избор) |
| `AcademicYearId` | int | NOT NULL, FK → `AcademicYears.Id` (RESTRICT) | Учебна година |
| `IsActive` | tinyint(1) | NOT NULL | Активен/архивиран |
| `CreatedAt` | datetime(6) | NOT NULL | Дата на създаване (UTC) |

- UNIQUE (`AcademicYearId`, `Name`) – `UX_Classes_AcademicYear_Name` (едно и също име на клас
  не може да се дублира в една учебна година).
- Индекси: `IX_Classes_AcademicYearId`, `IX_Classes_ClassTeacherId`.

### 3.4. `Teachers` – преподаватели

| Колона | Тип | Ограничения | Описание |
|---|---|---|---|
| `Id` | int | PK, AUTO_INCREMENT | Идентификатор |
| `FirstName` | varchar(50) | NOT NULL | Име |
| `MiddleName` | varchar(50) | NULL | Бащино име |
| `LastName` | varchar(50) | NOT NULL | Фамилия |
| `Email` | varchar(256) | NOT NULL, UNIQUE (`UX_Teachers_Email`) | Имейл (съвпада с потребителското име за вход) |
| `PhoneNumber` | varchar(30) | NULL | Телефон |
| `IdentityUserId` | varchar(450) | NOT NULL, UNIQUE (`UX_Teachers_IdentityUserId`), FK → `AspNetUsers.Id` (RESTRICT) | Връзка към Identity потребителя |
| `IsActive` | tinyint(1) | NOT NULL, INDEX (`IX_Teachers_IsActive`) | Активен профил |
| `CreatedAt` | datetime(6) | NOT NULL | Дата на създаване (UTC) |

### 3.5. `Students` – ученици

| Колона | Тип | Ограничения | Описание |
|---|---|---|---|
| `Id` | int | PK, AUTO_INCREMENT | Идентификатор |
| `FirstName` | varchar(50) | NOT NULL | Име |
| `MiddleName` | varchar(50) | NULL | Бащино име |
| `LastName` | varchar(50) | NOT NULL | Фамилия |
| `Email` | varchar(256) | NOT NULL, UNIQUE (`UX_Students_Email`) | Имейл |
| `PhoneNumber` | varchar(30) | NULL | Телефон |
| `ClassId` | int | NOT NULL, FK → `Classes.Id` (RESTRICT), INDEX (`IX_Students_ClassId`) | Клас |
| `IdentityUserId` | varchar(450) | NOT NULL, UNIQUE (`UX_Students_IdentityUserId`), FK → `AspNetUsers.Id` (RESTRICT) | Връзка към Identity потребителя |
| `IsActive` | tinyint(1) | NOT NULL, INDEX (`IX_Students_IsActive`) | Активен профил |
| `CreatedAt` | datetime(6) | NOT NULL | Дата на създаване (UTC) |

Ученикът се свързва с профила си **само** чрез `IdentityUserId` (от бисквитката на Identity),
никога чрез подаден от потребителя `StudentId`.

### 3.6. `Subjects` – предмети

| Колона | Тип | Ограничения | Описание |
|---|---|---|---|
| `Id` | int | PK, AUTO_INCREMENT | Идентификатор |
| `Name` | varchar(100) | NOT NULL, UNIQUE (`UX_Subjects_Name`) | Наименование |
| `Description` | varchar(500) | NULL | Описание |
| `IsActive` | tinyint(1) | NOT NULL | Активен/архивиран |

### 3.7. `TeacherClassSubjects` – преподавател – предмет – клас

| Колона | Тип | Ограничения | Описание |
|---|---|---|---|
| `Id` | int | PK, AUTO_INCREMENT | Идентификатор |
| `TeacherId` | int | NOT NULL, FK → `Teachers.Id` (RESTRICT) | Преподавател |
| `SubjectId` | int | NOT NULL, FK → `Subjects.Id` (RESTRICT) | Предмет |
| `ClassId` | int | NOT NULL, FK → `Classes.Id` (RESTRICT) | Клас |

- UNIQUE (`TeacherId`, `SubjectId`, `ClassId`) – `UX_TeacherClassSubjects_Teacher_Subject_Class`.
- Индекси: `IX_TeacherClassSubjects_ClassId`, `IX_TeacherClassSubjects_SubjectId`.
- Уникалността не позволява един и същ преподавател да е назначен двукратно за една и съща
  двойка клас + предмет.

### 3.8. `ScheduleEntries` – седмично разписание

| Колона | Тип | Ограничения | Описание |
|---|---|---|---|
| `Id` | int | PK, AUTO_INCREMENT | Идентификатор |
| `ClassId` | int | NOT NULL, FK → `Classes.Id` (RESTRICT) | Клас |
| `SubjectId` | int | NOT NULL, FK → `Subjects.Id` (RESTRICT) | Предмет |
| `TeacherId` | int | NOT NULL, FK → `Teachers.Id` (RESTRICT) | Преподавател |
| `DayOfWeek` | varchar(20) | NOT NULL | Ден от седмицата (`Monday` … `Saturday`, съхранен като текст) |
| `LessonNumber` | int | NOT NULL | Номер на часа (1–7) |
| `StartTime` | time(6) | NOT NULL | Начален час |
| `EndTime` | time(6) | NOT NULL | Краен час |
| `AcademicYearId` | int | NOT NULL, FK → `AcademicYears.Id` (RESTRICT) | Учебна година |

Индекси и ограничения:

- `UX_ScheduleEntries_Class_Year_Day_Lesson` – UNIQUE (`ClassId`, `AcademicYearId`, `DayOfWeek`, `LessonNumber`):
  един клас не може да има два часа в един и същ ден и номер на час.
- `UX_ScheduleEntries_Teacher_Year_Day_Lesson` – UNIQUE (`TeacherId`, `AcademicYearId`, `DayOfWeek`, `LessonNumber`):
  един преподавател не може да води два часа в един и същ ден и номер на час.
- `IX_ScheduleEntries_Year_Day_Time` – (`AcademicYearId`, `DayOfWeek`, `StartTime`, `EndTime`) –
  ускорява проверката за застъпване.
- `IX_ScheduleEntries_TeacherId`, `IX_ScheduleEntries_SubjectId`.

**Проверка за конфликт на интервали** (в `ScheduleService`): два часа си пречат, ако
`Existing.StartTime < New.EndTime AND Existing.EndTime > New.StartTime` в рамките на същата
учебна година и ден, за един и същ клас **или** за един и същ преподавател. При редактиране
текущият запис се изключва от проверката. Припокриващите се проверки се извършват в паметта
(кандидатите се филтрират в базата по година/ден/клас/учител), тъй като MySQL доставчикът и
SQLite не преобразуват еднакво сравненията на `TimeSpan`. Уникалните индекси са втора линия
на защита срещу двойно записване.

**Конкурентност:** `ScheduleService` придобива разпределено заключване `GET_LOCK` в MySQL
(`MySqlScheduleLock`) и отваря транзакция с `IsolationLevel.Serializable` около проверката и
записа, така че два едновременни опита за добавяне на конфликтни часове не могат да минат
едновременно.

### 3.9. `Grades` – оценки

| Колона | Тип | Ограничения | Описание |
|---|---|---|---|
| `Id` | int | PK, AUTO_INCREMENT | Идентификатор |
| `StudentId` | int | NOT NULL, FK → `Students.Id` (RESTRICT) | Ученик |
| `TeacherId` | int | NOT NULL, FK → `Teachers.Id` (RESTRICT) | Преподавател, поставил оценката |
| `SubjectId` | int | NOT NULL, FK → `Subjects.Id` (RESTRICT) | Предмет |
| `TermId` | int | NOT NULL, FK → `Terms.Id` (RESTRICT) | Срок |
| `AcademicYearId` | int | NOT NULL, FK → `AcademicYears.Id` (RESTRICT) | Учебна година |
| `Value` | int | NOT NULL, CHECK `CK_Grades_Value` (`Value` >= 2 AND `Value` <= 6) | Оценка (2–6) |
| `GradeType` | varchar(20) | NOT NULL | Вид: `Oral`, `Written`, `Test`, `Practical`, `Other` |
| `Description` | varchar(500) | NULL | Описание/бележка |
| `DateCreated` | datetime(6) | NOT NULL, INDEX (`IX_Grades_DateCreated`) | Дата на създаване (UTC) |
| `DateModified` | datetime(6) | NOT NULL | Дата на последна промяна (UTC) |

Индекси: `IX_Grades_Student_Subject_Term`, `IX_Grades_AcademicYear_Term`, `IX_Grades_TeacherId`,
`IX_Grades_SubjectId`, `IX_Grades_DateCreated`.

Бизнес правила (в `GradeService`/`GradeMath`):

- Оценката е цяло число от **2 до 6** (проверка в услугата + CHECK ограничение в базата).
- Учителят може да въвежда оценка само ако е назначен за двойката `(ClassId, SubjectId)` на
  ученика (чрез `TeacherClassSubjects`), ученикът е в този клас, а срокът е от съответната
  учебна година.
- Учителят може да редактира само оценки, които сам е поставил (`TeacherId`).
- Средният успех се изчислява с `decimal` и се закръглява явно до 2 знака с
  `MidpointRounding.AwayFromZero`; форматира се в българска култура (`5,00`, `5,50`).
- При липса на оценки средният успех е `null` и UI показва `Няма въведени оценки`.
- Средният успех се изчислява поотделно за всеки срок и общо за всички оценки.

### 3.10. Таблици на ASP.NET Core Identity

Стандартни таблици на Identity (генерирани от EF Core):

| Таблица | Предназначение |
|---|---|
| `AspNetUsers` | Потребителски акаунти (имейл/потребителско име, хеш на парола, lockout и др.) |
| `AspNetRoles` | Роли: `Administrator`, `Teacher`, `Student` |
| `AspNetUserRoles` | Връзка потребител – роля |
| `AspNetRoleClaims` | Claims на ролите |
| `AspNetUserClaims` | Claims на потребителите |
| `AspNetUserLogins` | Външни входове (не се използват активно) |
| `AspNetUserTokens` | Токени (напр. за смяна на парола) |

`Students.IdentityUserId` и `Teachers.IdentityUserId` сочат към `AspNetUsers.Id`. При
архивиране на ученик/учител (`IsActive = false`) профилът се заключва чрез
`LockoutEnd = DateTimeOffset.MaxValue`, а при активиране заключването се премахва.

### 3.11. `__efmigrationshistory`

Служебна таблица на EF Core със списък на приложените миграции. При използване на
`database/init.sql` в нея се вмъкват двата записа на миграциите, за да не се опитва
приложението да пресъздава вече съществуващи таблици.

---

## 4. Правила за изтриване (ON DELETE)

| Връзка | Поведение |
|---|---|
| `Classes.ClassTeacherId` → `Teachers.Id` | `SET NULL` (изтриване на учител не блокира заради клас, но учителите не се изтриват физически – архивират се) |
| Всички останали външни ключове в приложните таблици | `RESTRICT` – не се позволява изтриване на родител с деца (напр. клас с ученици или предмет с оценки) |
| Identity таблици (`AspNetUserRoles`, `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens`) | `CASCADE` (стандартно за Identity) |
| `Students.IdentityUserId`, `Teachers.IdentityUserId` → `AspNetUsers.Id` | `RESTRICT` |

В приложението не се използва физическо изтриване на ученици, учители, класове, предмети,
учебни години и срокове – те се **архивират/деактивират** (`IsActive = false`) или чрез
действия като „Преместване на ученик“ и „Смяна на активна година“. Физическо изтриване има
само за часовете в разписанието (с потвърждение в UI).

---

## 5. Начални (seed) данни

Зареждат се от `DbInitializer.InitializeAsync` при всяко стартиране на приложението
**идемпотентно** – съществуващите записи се проверяват преди добавяне.

| Същност | Брой | Примерни стойности |
|---|---|---|
| Роли | 3 | `Administrator`, `Teacher`, `Student` |
| Администратор | 1 | `admin@school.bg` |
| Учебни години | 2 | `2025/2026` (неактивна), `2026/2027` (активна) |
| Срокове | 4 | по 2 за всяка учебна година (`Първи срок`, `Втори срок`) |
| Преподаватели | 3 | `ivan.petrov@school.bg`, `maria.georgieva@school.bg`, `georgi.dimitrov@school.bg` |
| Предмети | 5 | Математика, Български език и литература, История, Физика, Английски език |
| Класове | 2 | `8А` (класен ръководител Мария Георгиева), `9Б` (класен ръководител Иван Петров) |
| Ученици | 10 | по 5 в `8А` и `9Б`, напр. `ivan.ivanov@school.bg` |
| Назначения | 10 | по 5 предмета във всеки клас |
| Часове в разписание | 33 | за активната учебна година, без конфликти |
| Оценки | 56 | за `Първи срок` на активната учебна година |

Паролите на началните потребители **не се съхраняват в кода или в README**. Те се задават
чрез user-secrets (в Development) или environment variables преди първото стартиране:

- `Seed:AdminPassword` – парола за `admin@school.bg` (имейлът се конфигурира чрез `Seed:AdminEmail`);
- `Seed:TeacherPassword` – парола за трите начални учителски профила;
- `Seed:StudentPassword` – парола за десетте начални ученически профила.

Ако потребителят вече съществува, паролата не се чете и не се променя. Изискванията към
паролите на Identity са: минимум 8 знака, поне главна буква, малка буква и цифра.

---

## 6. Полезни заявки за проверка

```sql
-- Брой записи по таблици
SELECT 'Students' AS Entity, COUNT(*) AS Cnt FROM Students
UNION ALL SELECT 'Teachers', COUNT(*) FROM Teachers
UNION ALL SELECT 'Classes', COUNT(*) FROM Classes
UNION ALL SELECT 'Subjects', COUNT(*) FROM Subjects
UNION ALL SELECT 'AcademicYears', COUNT(*) FROM AcademicYears
UNION ALL SELECT 'Terms', COUNT(*) FROM Terms
UNION ALL SELECT 'TeacherClassSubjects', COUNT(*) FROM TeacherClassSubjects
UNION ALL SELECT 'ScheduleEntries', COUNT(*) FROM ScheduleEntries
UNION ALL SELECT 'Grades', COUNT(*) FROM Grades;

-- Разписание на клас 8А за активната учебна година
SELECT s.Id, se.DayOfWeek, se.LessonNumber, se.StartTime, se.EndTime,
       sub.Name AS Subject, CONCAT(t.FirstName, ' ', t.LastName) AS Teacher
FROM ScheduleEntries se
JOIN Subjects sub ON sub.Id = se.SubjectId
JOIN Teachers t ON t.Id = se.TeacherId
WHERE se.ClassId = 1 AND se.AcademicYearId = 2
ORDER BY FIELD(se.DayOfWeek,'Monday','Tuesday','Wednesday','Thursday','Friday','Saturday'), se.LessonNumber;

-- Оценки на ученик Иван Иванов (8А) по предмети и срокове
SELECT sub.Name AS Subject, tm.Name AS Term, g.Value, g.GradeType, g.Description
FROM Grades g
JOIN Subjects sub ON sub.Id = g.SubjectId
JOIN Terms tm ON tm.Id = g.TermId
WHERE g.StudentId = 1
ORDER BY sub.Name, g.Id;
```

### Пълно нулиране на development базата

```powershell
& 'C:\xampp\mysql\bin\mysql.exe' -uroot -e "DROP DATABASE IF EXISTS SchoolManagementDb;"
# След това стартирайте приложението – миграциите и началните данни се изпълняват отново.
```

---

## 7. Съвместимост с MariaDB 10.4 (XAMPP)

Доставчикът `MySql.EntityFrameworkCore` използва `GET_LOCK(name, -1)` за заключване на
миграциите, което MariaDB 10.4 не приема (изисква неотрицателен timeout). Затова в
`DependencyInjection.AddInfrastructure` и в тестовия `MySqlTestFixture` е регистриран
`CompatibleMySqlHistoryRepository`, който използва `GET_LOCK(name, 10)`.

За защита на разписанието от едновременни заявки се използва `MySqlScheduleLock` с
`GET_LOCK('sms_schedule_lock', 10)` / `RELEASE_LOCK('sms_schedule_lock')` и транзакция
`Serializable`. И двете са част от `SchoolManagementSystem.Infrastructure/Data/`.
