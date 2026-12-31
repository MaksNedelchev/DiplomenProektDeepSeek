# Училищна информационна система (School Management System)

## 1. Наименование на проекта

**School Management System** – уеб базирана система за управление на училище, разработена като дипломен проект с ASP.NET Core Razor Pages, C# и MySQL.

## 2. Кратко описание

Приложението автоматизира основните административни и учебни процеси в едно училище:

- управление на ученици, преподаватели, класове, предмети, учебни години и срокове;
- разпределяне на преподавателите по предмети и класове;
- създаване и редактиране на седмично разписание с автоматично откриване на конфликти;
- въвеждане, редактиране, изтриване и преглед на оценки с изчисляване на среден успех по срокове;
- отделни табла (dashboard), справки и отчети за трите роли – **Администратор**, **Преподавател** и **Ученик**.

Потребителският интерфейс е изцяло на **български език**, адаптивен е (Bootstrap 5) и включва странична навигация, горна лента, „трохи“ (breadcrumbs), таблици с филтри, потвърждение при изтриване и съобщения за успех/грешка.

## 3. Основни функционалности

### Роли и сигурност

- Вход в системата чрез ASP.NET Core Identity (имейл + парола), изход, страница „Няма достъп“.
- Три роли: **Administrator**, **Teacher**, **Student**.
- Защита на ниво папка/страница чрез authorization conventions (`/Admin`, `/Teacher`, `/Student`) и именувани политики, плюс проверки на ниво ресурс в услугите.
- Неактивните (архивирани) профили се заключват и не могат да влизат в системата.
- Ученикът се идентифицира чрез своя Identity акаунт и **никога** не може да достъпи оценките или разписанието на друг ученик чрез подаден идентификатор.

### Администратор

- **Табло** с обобщени показатели – брой ученици, учители, класове, предмети, среден успех, скорошни оценки и др.
- **Ученици** – списък с търсене и филтри по клас и статус, създаване, редактиране, детайли, архивиране/активиране.
- **Преподаватели** – списък, създаване, редактиране, детайли, архивиране/активиране, назначаване на предмети и класове (матрица клас × предмет).
- **Класове** – списък, създаване, редактиране, детайли с ученици, преместване на ученик в друг клас, архивиране/активиране, избор на класен ръководител.
- **Предмети** – списък, създаване, редактиране, архивиране/активиране.
- **Учебни години** – списък, създаване (автоматично се създават два срока в рамките на годината), редактиране, активиране на година.
- **Срокове** – преглед по учебна година, създаване/редактиране (максимум 2 срока в година, без припокриване, в границите на годината).
- **Разписание** – седмичен изглед по клас и учебна година, добавяне, редактиране и изтриване (с потвърждение) на часове; автоматична проверка за конфликти.
- **Оценки** – глобален преглед с филтри по учебна година, срок, клас, предмет, ученик и търсене.
- **Отчети** – справки и обобщени данни (успех по класове/предмети/срокове и др.).

### Преподавател

- **Табло** с обобщение на назначенията, класовете и последните оценки.
- **Разписание** – собственото седмично разписание.
- **Класове** – списък с класовете, в които преподава, и детайли с учениците.
- **Оценки** – избор на учебна година, клас, предмет и срок само измежду своите назначения; преглед на дневника на класа; въвеждане на нова оценка; редактиране и изтриване (с потвърждение) **само** на собствени оценки.

### Ученик

- **Табло** – обобщение на успеха, оценките и предстоящите часове.
- **Профил** – лични данни, клас, класен ръководител.
- **Разписание** – седмичното разписание на собствения клас.
- **Оценки** – собствени оценки с филтри по срок/предмет, среден успех по всеки срок и общ среден успех; при липса на оценки се показва „Няма въведени оценки“.

### Бизнес правила за разписание

- Отказ при застъпващи се интервали за един и същ клас (съобщение с името на класа).
- Отказ при застъпващи се интервали за един и същ преподавател (съобщение с името на преподавателя).
- Отказ при двойно ангажиране на преподавател в един и същ ден и номер на час.
- Отказ при дублиран час на клас в един и същ ден и номер на час.
- Отказ при дублиран час на преподавател в един и същ ден и номер на час.
- Условие за застъпване: `Existing.StartTime < New.EndTime AND Existing.EndTime > New.StartTime`.
- При редактиране текущият запис се изключва от проверката.
- Час може да се въведе само за двойка клас + предмет, която преподавателят действително преподава.
- Едновременните заявки се защитават с MySQL `GET_LOCK` и транзакция `Serializable`; уникалните индекси в базата са допълнителна защита.

### Бизнес правила за оценки

- Оценките са цели числа от **2 до 6** (проверка в услугата + `CHECK` ограничение в MySQL).
- Видове оценки: `Oral` (устна), `Written` (писмена), `Test` (тест), `Practical` (практическа), `Other` (друга).
- Средният успех се изчислява с `decimal` и се закръглява явно до 2 знака с `MidpointRounding.AwayFromZero`.
- Форматиране в българска култура: `5,00`, `5,50`.
- Примери: оценки 4, 5 и 6 → среден успех **5,00**; оценки 5 и 6 → **5,50**.
- Средният успех се изчислява отделно за всеки срок и общо за всички оценки.
- Без оценки → `null` и текст **„Няма въведени оценки“**.
- Преподавателят може да въвежда оценки само по своите назначения (клас + предмет) и да редактира и изтрива само собствените си оценки.

## 4. Използвани технологии

| Технология                             | Версия / употреба                                 |
| -------------------------------------- | ------------------------------------------------- |
| C# / .NET                              | .NET 10 (`net10.0`)                               |
| ASP.NET Core Razor Pages               | Уеб интерфейс, server-side rendering              |
| ASP.NET Core Identity                  | Автентикация, роли, заключване на профили         |
| Entity Framework Core                  | 10.0.16 – ORM, Fluent API, миграции               |
| `MySql.EntityFrameworkCore`            | 10.0.12 (Oracle официален доставчик за MySQL)     |
| MySQL / MariaDB                        | MySQL 8.x или MariaDB 10.4+ (XAMPP)               |
| Bootstrap 5 + Bootstrap Icons          | Локално копирани в `wwwroot/lib`, адаптивен UI    |
| jQuery / jQuery Validation             | Клиентска валидация на формите                    |
| xUnit                                  | Автоматизирани тестове                            |
| `Microsoft.EntityFrameworkCore.Sqlite` | 10.0.16 – in-memory SQLite база за unit тестовете |

## 5. Архитектура

Проектът следва **слоева (Clean) архитектура** с еднопосочни зависимости между проектите:

```
Web (Razor Pages, UI, Program.cs)
  │  зависи от
  ├──> Application (услуги, интерфейси, модели, бизнес правила)
  │        │  зависи от
  │        └──> Core (Entity класове, enum-и, константи – без зависимости)
  │
  └──> Infrastructure (EF Core DbContext, конфигурации, миграции, seeding, MySQL интеграции)
           │  зависи от
           ├──> Application (интерфейси IAppDbContext, IScheduleLock)
           └──> Core
```

- **Core** – домейн модел: `Student`, `Teacher`, `SchoolClass`, `Subject`, `TeacherClassSubject`, `AcademicYear`, `Term`, `ScheduleEntry`, `Grade`, `ApplicationUser`; enum-и `AppRoles`, `GradeType`, `SchoolDayOfWeek`.
- **Application** – бизнес логиката е в услуги: `StudentService`, `TeacherService`, `ClassService`, `SubjectService`, `AcademicYearService`, `TermService`, `ScheduleService`, `GradeService`, `DashboardService`, `GradeMath`. Всички операции с базата са асинхронни (`async`/`await`, `CancellationToken` не се изисква). Резултатите от операциите се връщат чрез `ServiceResult` / `ServiceResult<T>` с ясни съобщения за грешки на български.
- **Infrastructure** – `AppDbContext`, Fluent API конфигурации в `Configurations/EntityConfigurations.cs`, миграции, `DbInitializer` (идемпотентно зареждане на начални данни), `MySqlScheduleLock`, `CompatibleMySqlHistoryRepository`, `AppDbContextFactory` (design-time factory за `dotnet ef`).
- **Web** – Razor Pages страници по роли в `Pages/Admin`, `Pages/Teacher`, `Pages/Student`, `Pages/Account`; `Program.cs` конфигурира Identity, политики, localization (bg-BG), pipeline и извиква `DbInitializer.InitializeAsync` при стартиране; `Helpers/Display.cs` форматира оценки, среден успех, дни и типове на български.
- **Tests** – xUnit тестове: unit тестове на бизнес правилата (SQLite in-memory база), тестове на `GradeMath` и интеграционни тестове срещу реален MySQL/MariaDB сървър.

### Съвместимост с MariaDB (XAMPP)

- `CompatibleMySqlHistoryRepository` замества стандартното заключване на миграциите (`GET_LOCK(name, -1)`) с `GET_LOCK(name, 10)`, тъй като MariaDB 10.4 не приема отрицателен timeout.
- `DateOnly` полетата (`AcademicYear`/`Term` `StartDate`, `EndDate`) се преобразуват явно към MySQL тип `date` чрез value converter (миграция `FixDateOnlyConversion`).
- Проверката за застъпващи се интервали в разписанието се извършва в паметта върху филтрирани в базата кандидати, тъй като сравненията на `TimeSpan` не се транслират еднакво от MySQL и SQLite доставчиците.

## 6. Структура на проекта

```
Diplomna/
├── SchoolManagementSystem.slnx                # Solution файл
├── README.md                                  # Тази документация
├── docs/
│   └── DATABASE.md                            # Документация на базата данни
├── database/
│   └── init.sql                               # SQL скрипт за първоначално създаване на схемата
├── SchoolManagementSystem.Core/
│   ├── Entities/                              # Домейн модели
│   └── Enums/Enums.cs                         # AppRoles, GradeType, SchoolDayOfWeek
├── SchoolManagementSystem.Application/
│   ├── DependencyInjection.cs                 # AddApplication()
│   ├── Interfaces/IAppDbContext.cs            # Абстракция над DbContext
│   ├── Interfaces/IScheduleLock.cs            # Абстракция за разпределено заключване
│   ├── Interfaces/IServices.cs                # Интерфейси на услугите
│   ├── Models/InputModels.cs                  # Входни модели (форми)
│   ├── Models/ServiceResult.cs                # Резултат от операция
│   ├── Models/ViewModels.cs                   # Модели за изгледи/табла/отчети
│   └── Services/                              # Бизнес услуги и GradeMath
├── SchoolManagementSystem.Infrastructure/
│   ├── Configurations/EntityConfigurations.cs # Fluent API: таблици, индекси, FK, CHECK
│   ├── Data/AppDbContext.cs                   # EF Core контекст
│   ├── Data/AppDbContextFactory.cs            # Design-time factory за миграции
│   ├── Data/CompatibleMySqlHistoryRepository.cs
│   ├── Data/DbInitializer.cs                  # Идемпотентни миграции + начални данни
│   ├── Data/MySqlScheduleLock.cs              # GET_LOCK/RELEASE_LOCK за разписание
│   ├── DependencyInjection.cs                 # AddInfrastructure()
│   └── Migrations/                            # EF Core миграции
├── SchoolManagementSystem.Web/
│   ├── Program.cs                             # Конфигурация на приложението
│   ├── appsettings.json                       # Конфигурация без пароли/connection string
│   ├── appsettings.Development.json           # Локална development конфигурация
│   ├── Helpers/Display.cs                     # Форматиране на български
│   ├── Pages/
│   │   ├── Account/                           # Login, Logout, AccessDenied
│   │   ├── Admin/                             # Dashboard, Students, Teachers, Classes,
│   │   │                                      # Subjects, AcademicYears, Terms, Schedule,
│   │   │                                      # Grades, Reports
│   │   ├── Teacher/                           # Dashboard, Schedule, Classes, Grades
│   │   ├── Student/                           # Dashboard, Profile, Schedule, Grades
│   │   └── Shared/_Layout.cshtml              # Основен layout (sidebar, navbar)
│   └── wwwroot/                               # Bootstrap 5, Bootstrap Icons, site.css, site.js
└── SchoolManagementSystem.Tests/
    ├── TestInfrastructure/TestDatabase.cs     # SQLite тестова база, seed helper, NoOpScheduleLock
    ├── ScheduleServiceTests.cs                # 14 теста за разписанието
    ├── GradeServiceTests.cs                   # 21 теста за оценките
    ├── GradeMathTests.cs                      # 2 теста за изчисляване/закръгляване
    └── MySqlIntegrationTests.cs               # 4 интеграционни теста срещу реален MySQL/MariaDB
```

## 7. Изисквания за инсталация

- **.NET 10 SDK** (или по-нова 10.x версия) – https://dotnet.microsoft.com/download
- **MySQL 8.x** или **MariaDB 10.4+** (може и с XAMPP/MariaDB) с достъп до локален или отдалечен сървър
- **MySQL клиент** (`mysql.exe`) – по избор, за ръчно изпълнение на `database/init.sql`
- **Git** – по избор
- `dotnet-ef` инструмент – по избор, само ако ще създавате нови миграции:

  ```powershell
  dotnet tool install --global dotnet-ef --version 10.*
  ```

Проверка на инсталацията:

```powershell
dotnet --version
& 'C:\xampp\mysql\bin\mysql.exe' --version
```

## 8. Настройка на MySQL

1. Стартирайте MySQL/MariaDB сървъра (при XAMPP – стартирайте модул **MySQL** от XAMPP Control Panel).
2. По избор създайте отделен потребител за приложението (препоръчително вместо `root`):

   ```sql
   CREATE USER 'school_app'@'localhost' IDENTIFIED BY '<силна-парола>';
   GRANT ALL PRIVILEGES ON SchoolManagementDb.* TO 'school_app'@'localhost';
   GRANT ALL PRIVILEGES ON SchoolManagementDb_Tests.* TO 'school_app'@'localhost'; -- за интеграционните тестове
   FLUSH PRIVILEGES;
   ```

3. **Базата не е нужно да се създава ръчно** – приложението (чрез EF Core миграциите) или `database/init.sql` ще я създадат.
4. По избор (алтернатива на автоматичните миграции) създайте схемата чрез SQL скрипта:

   ```powershell
   & 'C:\xampp\mysql\bin\mysql.exe' -uroot -p -e "source database/init.sql"
   ```

   Скриптът е идемпотентен: създава базата `SchoolManagementDb`, всички таблици, индекси, външни ключове и CHECK ограничения и маркира миграциите като приложени в `__efmigrationshistory`. Не изтрива съществуващи данни.

## 9. Настройка на connection string

Connection string-ът се намира в ключ `ConnectionStrings:DefaultConnection` и **не съдържа реални пароли в споделените файлове**.

- `appsettings.json` съдържа празен connection string и празни начални пароли.
- `appsettings.Development.json` съдържа локален development connection string за XAMPP по подразбиране:

  ```json
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Port=3306;Database=SchoolManagementDb;User=root;Password=;"
  }
  ```

- За собствена среда задайте стойност чрез **user-secrets** (препоръчително за Development):

  ```powershell
  cd SchoolManagementSystem.Web
  dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=SchoolManagementDb;User=school_app;Password=<силна-парола>;"
  ```

  или чрез environment variable (например за production):

  ```powershell
  $env:ConnectionStrings__DefaultConnection = "Server=localhost;Port=3306;Database=SchoolManagementDb;User=school_app;Password=<силна-парола>;"
  ```

Ако connection string-ът липсва, приложението спира с ясно съобщение за грешка.

## 10. Изпълнение на миграциите

Миграциите са в `SchoolManagementSystem.Infrastructure/Migrations/`:

1. `20261215174823_InitialCreate` – начална схема;
2. `20261215181950_FixDateOnlyConversion` – преобразуване на `DateOnly` към MySQL `date`.

**Автоматично (препоръчително):** при стартиране на приложението `DbInitializer` извиква `Database.MigrateAsync()` и прилага всички неприложени миграции.

**Ръчно чрез `dotnet ef`** (по избор):

```powershell
# Прилагане на миграциите върху базата
# (design-time factory използва environment variable ConnectionStrings__DefaultConnection
#  или локалния XAMPP connection string по подразбиране)
dotnet ef database update --project SchoolManagementSystem.Infrastructure --startup-project SchoolManagementSystem.Web

# Преглед на миграциите
dotnet ef migrations list --project SchoolManagementSystem.Infrastructure --startup-project SchoolManagementSystem.Web

# Създаване на нова миграция след промяна в модела
dotnet ef migrations add <ИмеНаМиграция> --project SchoolManagementSystem.Infrastructure --startup-project SchoolManagementSystem.Web
```

> Ако сте изпълнили `database/init.sql`, миграциите вече са отбелязани като приложени и `database update` няма да промени нищо.
>
> За ръчно изпълнение на `dotnet ef` с други credentials задайте предварително environment variable `ConnectionStrings__DefaultConnection` в текущата конзола – design-time factory (`AppDbContextFactory`) чете от нея.

## 11. Зареждане на начални данни

Началните данни се зареждат **автоматично** при стартиране на приложението от `DbInitializer.InitializeAsync` (в `SchoolManagementSystem.Infrastructure/Data/DbInitializer.cs`). Операцията е **идемпотентна** – проверява съществуващите записи и не създава дубликати при повторно стартиране.

Зареждат се:

- роли: `Administrator`, `Teacher`, `Student`;
- 1 администратор (`admin@school.bg`);
- 2 учебни години – `2025/2026` (неактивна) и `2026/2027` (**активна**), с по 2 срока;
- 3 преподаватели, 5 предмета, 2 класа (`8А`, `9Б`), 10 ученици (по 5 във всеки клас);
- 10 назначения преподавател – предмет – клас;
- 33 часа седмично разписание за активната учебна година (без конфликти);
- 56 примерни оценки за `Първи срок` на активната учебна година.

### Пароли за началните профили

Паролите **не се съхраняват в кода, в `appsettings.json` или в README**. Преди **първото** стартиране задайте силни пароли (мин. 8 знака, главна буква, малка буква и цифра) чрез user-secrets:

```powershell
cd SchoolManagementSystem.Web
dotnet user-secrets set "Seed:AdminPassword" "<силна-парола-за-администратор>"
dotnet user-secrets set "Seed:TeacherPassword" "<силна-парола-за-преподавателите>"
dotnet user-secrets set "Seed:StudentPassword" "<силна-парола-за-учениците>"
```

По избор имейлът на администратора може да се промени чрез `Seed:AdminEmail` (по подразбиране `admin@school.bg`).

Ако парола липсва при първо стартиране, приложението спира с указание кой ключ трябва да бъде зададен. След като потребителите вече съществуват в базата, паролите не се четат и не се променят при следващи стартирания (промяна на парола става през самата система/Identity).

## 12. Стартиране на приложението

```powershell
# От коренната папка на решението
dotnet restore SchoolManagementSystem.slnx
dotnet build SchoolManagementSystem.slnx
dotnet run --project SchoolManagementSystem.Web
```

По подразбиране (профил `http` в `Properties/launchSettings.json`) приложението слуша на:

**http://localhost:5028**

Отворете адреса в браузър. При стартиране в конзолата се виждат съобщенията на EF Core за миграциите и на `Seed` за заредените начални данни:

```
No migrations were applied. The database is already up to date.
Началните данни са заредени успешно.
Now listening on: http://localhost:5028
```

Алтернативен порт:

```powershell
dotnet run --no-build --project SchoolManagementSystem.Web --no-launch-profile --urls http://127.0.0.1:5082
```

При първо стартиране срещу празна база приложението създава базата, прилага миграциите и зарежда началните данни автоматично.

## 13. Примерни потребителски роли

| Роля              | Имейл за вход                  | Забележка                                                                                                     |
| ----------------- | ------------------------------ | ------------------------------------------------------------------------------------------------------------- |
| **Администратор** | `admin@school.bg`              | Пълен достъп до `/Admin` – управление на всички справочници, разписание, оценки и отчети                      |
| **Преподавател**  | `ivan.petrov@school.bg`        | Математика в `8А` и `9Б`; Физика в `9Б`; класен ръководител на `9Б`                                           |
| **Преподавател**  | `maria.georgieva@school.bg`    | Български език и литература в `8А` и `9Б`; История в `8А`; класен ръководител на `8А`                         |
| **Преподавател**  | `georgi.dimitrov@school.bg`    | История в `9Б`; Физика и Английски език в `8А`; Английски език в `9Б`                                         |
| **Ученик**        | `ivan.ivanov@school.bg`        | `8А` – с примерни оценки по Математика (4, 5, 6 → среден успех 5,00), Български език, Физика и Английски език |
| **Ученик**        | `maria.stoyanova@school.bg`    | `8А` – показателен профил с оценки по няколко предмета                                                        |
| **Ученик**        | `nikolay.kolev@school.bg`      | `8А` – примерни оценки, включително ниски оценки (2, 3)                                                       |
| **Ученик**        | `sofia.nikolova@school.bg`     | `9Б` – примерни оценки                                                                                        |
| **Ученик**        | `aleksandar.hristov@school.bg` | `9Б`                                                                                                          |
| **Ученик**        | `viktoria.marinova@school.bg`  | `9Б`                                                                                                          |
| **Ученик**        | `daniel.kostov@school.bg`      | `9Б`                                                                                                          |
| **Ученик**        | `gabriela.simeonova@school.bg` | `9Б`                                                                                                          |

> Паролите за всички примерни профили се задават от вас чрез `dotnet user-secrets` (виж т. 11) и **не са публикувани в това README**. Всички преподаватели използват стойността на `Seed:TeacherPassword`, а всички ученици – `Seed:StudentPassword`.

Примерни сценарии за проверка:

- Влезте като администратор и опитайте да добавите час в разписанието на `8А` в понеделник, 1-ви час – системата трябва да откаже със съобщение, че класът вече има час в този интервал.
- Влезте като `ivan.petrov@school.bg` и опитайте да въведете оценка по предмет, който не преподава (напр. История в `8А`) – опцията няма да е налична/операцията ще бъде отказана.
- Влезте като `ivan.ivanov@school.bg` – виждате само собствените си оценки и разписанието на `8А`; средният успех по Математика за Първи срок е `5,00`.
- Опитайте да отворите `/Admin/Dashboard`, докато сте влезли като ученик или учител – пренасочва ви към страница „Няма достъп“.

## 14. Инструкции за изпълнение на тестовете

```powershell
# Всички тестове
dotnet test SchoolManagementSystem.slnx

# Само unit тестове (без интеграционните, чрез филтър)
dotnet test SchoolManagementSystem.slnx --filter "FullyQualifiedName!~MySqlIntegrationTests"

# Подробен списък с резултатите
dotnet test SchoolManagementSystem.slnx -v n
```

Тестовият проект е `SchoolManagementSystem.Tests` и съдържа **41 теста**:

- **`ScheduleServiceTests` – 14 теста** върху реалния `ScheduleService` с in-memory SQLite база:
  - застъпващ се интервал за клас → конфликт със съобщение, съдържащо името на класа;
  - застъпващ се интервал за преподавател → конфликт със съобщение, съдържащо името на преподавателя;
  - двойно ангажиране на преподавател (същият ден и номер на час);
  - дублиран час на клас (същият ден и номер на час);
  - долепени интервали (14:00–14:40 и 14:40–15:20) **не** са конфликт;
  - различен ден/час без конфликт;
  - един преподавател в различни непрепокриващи се интервали – позволено;
  - едновременни часове в различни класове с различни преподаватели – позволено;
  - преподавател без назначение за клас + предмет – отказ;
  - редактиране на собствен запис изключва текущия запис от проверката;
  - преместване на запис върху друг зает час – конфликт и запазени стари данни;
  - конфликт при редакция в друг ден;
  - невалиден интервал (`EndTime <= StartTime`);
  - успешно изтриване на запис.
- **`GradeServiceTests` – 21 теста** (вкл. theory с 4 стойности):
  - валидно създаване на оценка;
  - отказ за стойности извън 2–6 (1, 0, 7, 10);
  - отказ, ако преподавателят не е назначен за клас + предмет;
  - отказ, ако ученикът е от друг клас;
  - редакция на собствена оценка;
  - отказ за редакция на чужда оценка (и `GetGradeForEditAsync`);
  - изолация на ученическия отчет по Identity потребител (чужд `StudentId` е отказан);
  - изчисляване на среден успех по срок и общо + липсващи оценки;
  - 4 + 5 + 6 → **5,00**; 5 + 6 → **5,50**;
  - при липса на оценки → `null` стойности;
  - дневникът на преподавателя изисква назначение и връща само учениците от класа;
  - отказ при срок от друга учебна година;
  - изтриване на собствена оценка и отразяване в дневника и средния успех;
  - отказ за изтриване на чужда оценка, на несъществуваща оценка и без активен преподавателски профил.
- **`GradeMathTests` – 2 теста** за `GradeMath.CalculateAverage` (без оценки → `null`; `decimal` закръгляване до 2 знака `AwayFromZero`).
- **`MySqlIntegrationTests` – 4 теста** срещу **реален MySQL/MariaDB** сървър:
  1. миграциите създават схемата в реална MySQL база и `DateOnly`/връзки работят коректно;
  2. `ScheduleService` върху реален MySQL записва валиден час и отхвърля конфликти (с `MySqlScheduleLock` и Serializable транзакция);
  3. уникалните индекси и `CHECK` ограниченията в базата отхвърлят дублиран слот в разписанието и невалидна оценка;
  4. `GradeService` върху реален MySQL изчислява закръглен среден успех и филтрира по срок.

  Интеграционните тестове използват отделна база **`SchoolManagementDb_Tests`** (изтрива се и се пресъздава при всяко пускане) с connection string по подразбиране:

  ```
  Server=localhost;Port=3306;Database=SchoolManagementDb_Tests;User=root;Password=;
  ```

  Може да го промените чрез environment variable `SCHOOL_TEST_MYSQL_CONNECTION`. Ако MySQL сървърът не е достъпен (напр. в CI среда без база), интеграционните тестове се маркират като пропуснати (връщат се без грешка), без да чупят общия резултат. За пълна проверка стартирайте MySQL преди `dotnet test`.

---

## Допълнителна информация

- Пълно описание на таблиците, връзките, индексите и правилата за изтриване: [`docs/DATABASE.md`](docs/DATABASE.md)
- SQL скрипт за първоначално създаване на схемата: [`database/init.sql`](database/init.sql)

### Отстраняване на често срещани проблеми

| Проблем | Причина / решение |
|---|---|
| `Липсва connection string 'DefaultConnection'` | Задайте `ConnectionStrings:DefaultConnection` в `appsettings.Development.json`, user-secrets или environment variable (т. 9). |
| `Липсва начална парола „Seed:...“` | Задайте `Seed:AdminPassword`, `Seed:TeacherPassword` и `Seed:StudentPassword` чрез user-secrets преди първо стартиране (т. 11). |
| `Unable to connect to any of the specified MySQL hosts` | MySQL/MariaDB сървърът не работи или портът/адресът в connection string са грешни. |
| Грешка при миграции на MariaDB 10.4 | Уверете се, че приложението използва вградения `CompatibleMySqlHistoryRepository` (регистриран в `AddInfrastructure`). |
| Интеграционните тестове не правят нищо | MySQL сървърът не е достъпен или `SCHOOL_TEST_MYSQL_CONNECTION` сочи към недостъпна база. |
