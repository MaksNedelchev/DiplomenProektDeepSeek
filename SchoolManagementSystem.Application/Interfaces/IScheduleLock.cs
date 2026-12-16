namespace SchoolManagementSystem.Application.Interfaces;

/// <summary>
/// Междупроцесова ключалка за записи в седмичното разписание.
/// Гарантира, че проверката за конфликт и записът са атомарни дори при паралелни заявки.
/// </summary>
public interface IScheduleLock
{
    Task<IAsyncDisposable> AcquireAsync(CancellationToken cancellationToken = default);
}
