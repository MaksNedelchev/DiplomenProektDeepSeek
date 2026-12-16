using System.Data;
using MySql.Data.MySqlClient;
using SchoolManagementSystem.Application.Interfaces;

namespace SchoolManagementSystem.Infrastructure.Data;

/// <summary>
/// Междупроцесова ключалка чрез MySQL GET_LOCK/RELEASE_LOCK.
/// Ключалката е обвързана с отделна връзка и се освобождава автоматично при изтриване на обекта.
/// </summary>
public sealed class MySqlScheduleLock : IScheduleLock
{
    private const string LockName = "school_schedule_write_lock";
    private readonly string _connectionString;

    public MySqlScheduleLock(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<IAsyncDisposable> AcquireAsync(CancellationToken cancellationToken = default)
    {
        var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        try
        {
            await using var command = new MySqlCommand("SELECT GET_LOCK(@lockName, @timeout)", connection);
            command.Parameters.AddWithValue("@lockName", LockName);
            command.Parameters.AddWithValue("@timeout", 15);

            var result = await command.ExecuteScalarAsync(cancellationToken);
            if (result is null || result == DBNull.Value || Convert.ToInt32(result) != 1)
            {
                await connection.DisposeAsync();
                throw new TimeoutException("Системата е заета със запис на разписание. Опитайте отново след няколко секунди.");
            }

            return new Releaser(connection);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    private sealed class Releaser : IAsyncDisposable
    {
        private readonly MySqlConnection _connection;
        private bool _disposed;

        public Releaser(MySqlConnection connection)
        {
            _connection = connection;
        }

        public async ValueTask DisposeAsync()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            try
            {
                if (_connection.State == ConnectionState.Open)
                {
                    await using var command = new MySqlCommand("SELECT RELEASE_LOCK(@lockName)", _connection);
                    command.Parameters.AddWithValue("@lockName", LockName);
                    await command.ExecuteScalarAsync();
                }
            }
            finally
            {
                await _connection.DisposeAsync();
            }
        }
    }
}
