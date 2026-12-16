using Microsoft.AspNetCore.Identity;

namespace SchoolManagementSystem.Application.Services;

internal static class IdentityErrorHelper
{
    public static string[] ToMessages(IdentityResult result) =>
        result.Errors.Select(e => Translate(e)).ToArray();

    private static string Translate(IdentityError error) => error.Code switch
    {
        "PasswordTooShort" => "Паролата трябва да е поне 8 символа.",
        "PasswordRequiresNonAlphanumeric" => "Паролата трябва да съдържа специален символ.",
        "PasswordRequiresDigit" => "Паролата трябва да съдържа поне една цифра.",
        "PasswordRequiresLower" => "Паролата трябва да съдържа поне една малка буква.",
        "PasswordRequiresUpper" => "Паролата трябва да съдържа поне една главна буква.",
        "DuplicateUserName" or "DuplicateEmail" => "Вече съществува потребител с този имейл.",
        "InvalidEmail" or "InvalidUserName" => "Невалиден имейл адрес.",
        _ => error.Description
    };
}

/// <summary>
/// Централизирана логика за изчисляване на среден успех.
/// Използва decimal и изрично зададена стратегия за закръгляне (AwayFromZero) до втория знак.
/// </summary>
public static class GradeMath
{
    public static decimal? CalculateAverage(IEnumerable<int> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        var list = values as IReadOnlyCollection<int> ?? values.ToList();
        if (list.Count == 0)
        {
            return null;
        }

        decimal sum = 0m;
        foreach (var value in list)
        {
            sum += value;
        }

        return Math.Round(sum / list.Count, 2, MidpointRounding.AwayFromZero);
    }
}
