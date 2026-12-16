using Microsoft.AspNetCore.Identity;

namespace SchoolManagementSystem.Core.Entities;

/// <summary>
/// Потребителски профил в ASP.NET Core Identity. Свързва се 1:1 със Student или Teacher
/// чрез IdentityUserId. Администраторите нямат допълнителен домейн запис.
/// </summary>
public class ApplicationUser : IdentityUser
{
}
