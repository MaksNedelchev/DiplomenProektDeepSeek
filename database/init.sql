-- ============================================================================
-- School Management System - SQL скрипт за първоначално създаване на базата
-- СУБД: MySQL 8.x / MariaDB 10.4+ (InnoDB, utf8mb4)
--
-- Предназначение:
--   Създава базата SchoolManagementDb и всички таблици, индекси, външни ключове
--   и CHECK ограничения, отговарящи на EF Core миграциите на приложението.
--   Скриптът е идемпотентен (IF NOT EXISTS) и НЕ изтрива съществуващи данни.
--
-- Употреба (MySQL клиент):
--   mysql -u root -p < database/init.sql
--
-- След изпълнението на скрипта:
--   - таблицата __efmigrationshistory съдържа двете миграции като приложени,
--     поради което при стартиране на приложението EF Core няма да създава
--     таблиците повторно;
--   - DbInitializer при стартиране на приложението добавя ролите и началните
--     (seed) данни, ако те още не съществуват.
--
-- Алтернативен начин: без този скрипт приложението самостоятелно изпълнява
--   Database.MigrateAsync() и seed логиката при първото си стартиране.
-- Подробно описание на схемата: docs/DATABASE.md
-- ============================================================================

SET NAMES utf8mb4;

CREATE DATABASE IF NOT EXISTS `SchoolManagementDb`
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_general_ci;

USE `SchoolManagementDb`;

SET @OLD_UNIQUE_CHECKS=@@UNIQUE_CHECKS, UNIQUE_CHECKS=0;
SET @OLD_FOREIGN_KEY_CHECKS=@@FOREIGN_KEY_CHECKS, FOREIGN_KEY_CHECKS=0;
SET @OLD_SQL_MODE=@@SQL_MODE, SQL_MODE='NO_AUTO_VALUE_ON_ZERO';

-- ----------------------------------------------------------------------------
-- История на EF Core миграциите
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS `__efmigrationshistory` (
  `MigrationId` varchar(150) NOT NULL,
  `ProductVersion` varchar(32) NOT NULL,
  PRIMARY KEY (`MigrationId`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

-- Маркиране на EF Core миграциите като приложени (схемата по-долу отговаря на тях).
INSERT IGNORE INTO `__efmigrationshistory` (`MigrationId`, `ProductVersion`) VALUES
  ('20261215174823_InitialCreate', '10.0.16'),
  ('20261215181950_FixDateOnlyConversion', '10.0.16');

-- ----------------------------------------------------------------------------
-- Учебни години и срокове
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS `academicyears` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `Name` varchar(20) NOT NULL,
  `StartDate` date NOT NULL,
  `EndDate` date NOT NULL,
  `IsActive` tinyint(1) NOT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `UX_AcademicYears_Name` (`Name`),
  KEY `IX_AcademicYears_IsActive` (`IsActive`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

CREATE TABLE IF NOT EXISTS `terms` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `Name` varchar(50) NOT NULL,
  `StartDate` date NOT NULL,
  `EndDate` date NOT NULL,
  `AcademicYearId` int(11) NOT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `UX_Terms_AcademicYear_Name` (`AcademicYearId`,`Name`),
  CONSTRAINT `FK_Terms_AcademicYears_AcademicYearId` FOREIGN KEY (`AcademicYearId`) REFERENCES `academicyears` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

-- ----------------------------------------------------------------------------
-- ASP.NET Core Identity
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS `aspnetroles` (
  `Id` varchar(255) NOT NULL,
  `Name` varchar(256) DEFAULT NULL,
  `NormalizedName` varchar(256) DEFAULT NULL,
  `ConcurrencyStamp` longtext DEFAULT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `RoleNameIndex` (`NormalizedName`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

CREATE TABLE IF NOT EXISTS `aspnetusers` (
  `Id` varchar(255) NOT NULL,
  `UserName` varchar(256) DEFAULT NULL,
  `NormalizedUserName` varchar(256) DEFAULT NULL,
  `Email` varchar(256) DEFAULT NULL,
  `NormalizedEmail` varchar(256) DEFAULT NULL,
  `EmailConfirmed` tinyint(1) NOT NULL,
  `PasswordHash` longtext DEFAULT NULL,
  `SecurityStamp` longtext DEFAULT NULL,
  `ConcurrencyStamp` longtext DEFAULT NULL,
  `PhoneNumber` longtext DEFAULT NULL,
  `PhoneNumberConfirmed` tinyint(1) NOT NULL,
  `TwoFactorEnabled` tinyint(1) NOT NULL,
  `LockoutEnd` datetime DEFAULT NULL,
  `LockoutEnabled` tinyint(1) NOT NULL,
  `AccessFailedCount` int(11) NOT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `UserNameIndex` (`NormalizedUserName`),
  KEY `EmailIndex` (`NormalizedEmail`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

CREATE TABLE IF NOT EXISTS `aspnetroleclaims` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `RoleId` varchar(255) NOT NULL,
  `ClaimType` longtext DEFAULT NULL,
  `ClaimValue` longtext DEFAULT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_AspNetRoleClaims_RoleId` (`RoleId`),
  CONSTRAINT `FK_AspNetRoleClaims_AspNetRoles_RoleId` FOREIGN KEY (`RoleId`) REFERENCES `aspnetroles` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

CREATE TABLE IF NOT EXISTS `aspnetuserclaims` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `UserId` varchar(255) NOT NULL,
  `ClaimType` longtext DEFAULT NULL,
  `ClaimValue` longtext DEFAULT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_AspNetUserClaims_UserId` (`UserId`),
  CONSTRAINT `FK_AspNetUserClaims_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `aspnetusers` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

CREATE TABLE IF NOT EXISTS `aspnetuserlogins` (
  `LoginProvider` varchar(255) NOT NULL,
  `ProviderKey` varchar(255) NOT NULL,
  `ProviderDisplayName` longtext DEFAULT NULL,
  `UserId` varchar(255) NOT NULL,
  PRIMARY KEY (`LoginProvider`,`ProviderKey`),
  KEY `IX_AspNetUserLogins_UserId` (`UserId`),
  CONSTRAINT `FK_AspNetUserLogins_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `aspnetusers` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

CREATE TABLE IF NOT EXISTS `aspnetuserroles` (
  `UserId` varchar(255) NOT NULL,
  `RoleId` varchar(255) NOT NULL,
  PRIMARY KEY (`UserId`,`RoleId`),
  KEY `IX_AspNetUserRoles_RoleId` (`RoleId`),
  CONSTRAINT `FK_AspNetUserRoles_AspNetRoles_RoleId` FOREIGN KEY (`RoleId`) REFERENCES `aspnetroles` (`Id`) ON DELETE CASCADE,
  CONSTRAINT `FK_AspNetUserRoles_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `aspnetusers` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

CREATE TABLE IF NOT EXISTS `aspnetusertokens` (
  `UserId` varchar(255) NOT NULL,
  `LoginProvider` varchar(255) NOT NULL,
  `Name` varchar(255) NOT NULL,
  `Value` longtext DEFAULT NULL,
  PRIMARY KEY (`UserId`,`LoginProvider`,`Name`),
  CONSTRAINT `FK_AspNetUserTokens_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `aspnetusers` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

-- ----------------------------------------------------------------------------
-- Класове, преподаватели, ученици, предмети
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS `classes` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `Name` varchar(20) NOT NULL,
  `Grade` int(11) NOT NULL,
  `ClassTeacherId` int(11) DEFAULT NULL,
  `AcademicYearId` int(11) NOT NULL,
  `IsActive` tinyint(1) NOT NULL,
  `CreatedAt` datetime(6) NOT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `UX_Classes_AcademicYear_Name` (`AcademicYearId`,`Name`),
  KEY `IX_Classes_AcademicYearId` (`AcademicYearId`),
  KEY `IX_Classes_ClassTeacherId` (`ClassTeacherId`),
  CONSTRAINT `FK_Classes_AcademicYears_AcademicYearId` FOREIGN KEY (`AcademicYearId`) REFERENCES `academicyears` (`Id`),
  CONSTRAINT `FK_Classes_Teachers_ClassTeacherId` FOREIGN KEY (`ClassTeacherId`) REFERENCES `teachers` (`Id`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

CREATE TABLE IF NOT EXISTS `teachers` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `FirstName` varchar(50) NOT NULL,
  `MiddleName` varchar(50) DEFAULT NULL,
  `LastName` varchar(50) NOT NULL,
  `Email` varchar(256) NOT NULL,
  `PhoneNumber` varchar(30) DEFAULT NULL,
  `IdentityUserId` varchar(450) NOT NULL,
  `IsActive` tinyint(1) NOT NULL,
  `CreatedAt` datetime(6) NOT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `UX_Teachers_Email` (`Email`),
  UNIQUE KEY `UX_Teachers_IdentityUserId` (`IdentityUserId`),
  KEY `IX_Teachers_IsActive` (`IsActive`),
  CONSTRAINT `FK_Teachers_AspNetUsers_IdentityUserId` FOREIGN KEY (`IdentityUserId`) REFERENCES `aspnetusers` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

CREATE TABLE IF NOT EXISTS `students` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `FirstName` varchar(50) NOT NULL,
  `MiddleName` varchar(50) DEFAULT NULL,
  `LastName` varchar(50) NOT NULL,
  `Email` varchar(256) NOT NULL,
  `PhoneNumber` varchar(30) DEFAULT NULL,
  `ClassId` int(11) NOT NULL,
  `IdentityUserId` varchar(450) NOT NULL,
  `IsActive` tinyint(1) NOT NULL,
  `CreatedAt` datetime(6) NOT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `UX_Students_Email` (`Email`),
  UNIQUE KEY `UX_Students_IdentityUserId` (`IdentityUserId`),
  KEY `IX_Students_ClassId` (`ClassId`),
  KEY `IX_Students_IsActive` (`IsActive`),
  CONSTRAINT `FK_Students_AspNetUsers_IdentityUserId` FOREIGN KEY (`IdentityUserId`) REFERENCES `aspnetusers` (`Id`),
  CONSTRAINT `FK_Students_Classes_ClassId` FOREIGN KEY (`ClassId`) REFERENCES `classes` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

CREATE TABLE IF NOT EXISTS `subjects` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `Name` varchar(100) NOT NULL,
  `Description` varchar(500) DEFAULT NULL,
  `IsActive` tinyint(1) NOT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `UX_Subjects_Name` (`Name`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

-- ----------------------------------------------------------------------------
-- Преподаване: кои предмети в кои класове води даден преподавател
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS `teacherclasssubjects` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `TeacherId` int(11) NOT NULL,
  `SubjectId` int(11) NOT NULL,
  `ClassId` int(11) NOT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `UX_TeacherClassSubjects_Teacher_Subject_Class` (`TeacherId`,`SubjectId`,`ClassId`),
  KEY `IX_TeacherClassSubjects_ClassId` (`ClassId`),
  KEY `IX_TeacherClassSubjects_SubjectId` (`SubjectId`),
  CONSTRAINT `FK_TeacherClassSubjects_Classes_ClassId` FOREIGN KEY (`ClassId`) REFERENCES `classes` (`Id`),
  CONSTRAINT `FK_TeacherClassSubjects_Subjects_SubjectId` FOREIGN KEY (`SubjectId`) REFERENCES `subjects` (`Id`),
  CONSTRAINT `FK_TeacherClassSubjects_Teachers_TeacherId` FOREIGN KEY (`TeacherId`) REFERENCES `teachers` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

-- ----------------------------------------------------------------------------
-- Седмично разписание
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS `scheduleentries` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `ClassId` int(11) NOT NULL,
  `SubjectId` int(11) NOT NULL,
  `TeacherId` int(11) NOT NULL,
  `DayOfWeek` varchar(20) NOT NULL,
  `LessonNumber` int(11) NOT NULL,
  `StartTime` time(6) NOT NULL,
  `EndTime` time(6) NOT NULL,
  `AcademicYearId` int(11) NOT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `UX_ScheduleEntries_Class_Year_Day_Lesson` (`ClassId`,`AcademicYearId`,`DayOfWeek`,`LessonNumber`),
  UNIQUE KEY `UX_ScheduleEntries_Teacher_Year_Day_Lesson` (`TeacherId`,`AcademicYearId`,`DayOfWeek`,`LessonNumber`),
  KEY `IX_ScheduleEntries_SubjectId` (`SubjectId`),
  KEY `IX_ScheduleEntries_TeacherId` (`TeacherId`),
  KEY `IX_ScheduleEntries_Year_Day_Time` (`AcademicYearId`,`DayOfWeek`,`StartTime`,`EndTime`),
  CONSTRAINT `FK_ScheduleEntries_AcademicYears_AcademicYearId` FOREIGN KEY (`AcademicYearId`) REFERENCES `academicyears` (`Id`),
  CONSTRAINT `FK_ScheduleEntries_Classes_ClassId` FOREIGN KEY (`ClassId`) REFERENCES `classes` (`Id`),
  CONSTRAINT `FK_ScheduleEntries_Subjects_SubjectId` FOREIGN KEY (`SubjectId`) REFERENCES `subjects` (`Id`),
  CONSTRAINT `FK_ScheduleEntries_Teachers_TeacherId` FOREIGN KEY (`TeacherId`) REFERENCES `teachers` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

-- ----------------------------------------------------------------------------
-- Оценки
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS `grades` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `StudentId` int(11) NOT NULL,
  `TeacherId` int(11) NOT NULL,
  `SubjectId` int(11) NOT NULL,
  `TermId` int(11) NOT NULL,
  `AcademicYearId` int(11) NOT NULL,
  `Value` int(11) NOT NULL,
  `GradeType` varchar(20) NOT NULL,
  `Description` varchar(500) DEFAULT NULL,
  `DateCreated` datetime(6) NOT NULL,
  `DateModified` datetime(6) NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_Grades_AcademicYear_Term` (`AcademicYearId`,`TermId`),
  KEY `IX_Grades_DateCreated` (`DateCreated`),
  KEY `IX_Grades_Student_Subject_Term` (`StudentId`,`SubjectId`,`TermId`),
  KEY `IX_Grades_SubjectId` (`SubjectId`),
  KEY `IX_Grades_TeacherId` (`TeacherId`),
  KEY `IX_Grades_TermId` (`TermId`),
  CONSTRAINT `CK_Grades_Value` CHECK (`Value` >= 2 and `Value` <= 6),
  CONSTRAINT `FK_Grades_AcademicYears_AcademicYearId` FOREIGN KEY (`AcademicYearId`) REFERENCES `academicyears` (`Id`),
  CONSTRAINT `FK_Grades_Students_StudentId` FOREIGN KEY (`StudentId`) REFERENCES `students` (`Id`),
  CONSTRAINT `FK_Grades_Subjects_SubjectId` FOREIGN KEY (`SubjectId`) REFERENCES `subjects` (`Id`),
  CONSTRAINT `FK_Grades_Teachers_TeacherId` FOREIGN KEY (`TeacherId`) REFERENCES `teachers` (`Id`),
  CONSTRAINT `FK_Grades_Terms_TermId` FOREIGN KEY (`TermId`) REFERENCES `terms` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS;
SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS;
SET SQL_MODE=@OLD_SQL_MODE;

-- Край на скрипта.
