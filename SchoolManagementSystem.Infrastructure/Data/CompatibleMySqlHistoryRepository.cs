using System.Text;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage;

namespace SchoolManagementSystem.Infrastructure.Data;

/// <summary>
/// Съвместим history repository за MySQL/MariaDB. Официалният MySQL provider използва
/// GET_LOCK(..., -1), който MariaDB интерпретира като невалиден timeout и връща NULL.
/// Тук използваме положителен timeout и безопасно преобразуване на резултата.
/// </summary>
public class CompatibleMySqlHistoryRepository : HistoryRepository
{
    private const string LockName = "__EFMigrationsLock";

    public CompatibleMySqlHistoryRepository(HistoryRepositoryDependencies dependencies)
        : base(dependencies)
    {
    }

    public override LockReleaseBehavior LockReleaseBehavior => LockReleaseBehavior.Connection;

    protected override string ExistsSql
    {
        get
        {
            var mapping = Dependencies.TypeMappingSource.GetMapping(typeof(string));
            var schema = TableSchema ?? Dependencies.Connection.DbConnection.Database;
            var builder = new StringBuilder();
            builder.Append("SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE ");
            builder.Append("TABLE_SCHEMA=").Append(mapping.GenerateSqlLiteral(schema));
            builder.Append(" AND TABLE_NAME=").Append(mapping.GenerateSqlLiteral(TableName));
            builder.Append(';');
            return builder.ToString();
        }
    }

    protected override bool InterpretExistsResult(object? value) => value is not null && value is not DBNull;

    public override IMigrationsDatabaseLock AcquireDatabaseLock()
    {
        var databaseLock = CreateLock();
        try
        {
            var result = Convert.ToInt64(CreateGetLockCommand().ExecuteScalar(CreateParameters()));
            if (result == 1)
            {
                return databaseLock;
            }
        }
        catch
        {
            databaseLock.Dispose();
            throw;
        }

        databaseLock.Dispose();
        throw new TimeoutException("Неуспешно получаване на ключалка за миграции.");
    }

    public override async Task<IMigrationsDatabaseLock> AcquireDatabaseLockAsync(CancellationToken cancellationToken = default)
    {
        var databaseLock = CreateLock();
        try
        {
            var raw = await CreateGetLockCommand().ExecuteScalarAsync(CreateParameters(), cancellationToken);
            if (raw is not null && raw is not DBNull && Convert.ToInt64(raw) == 1)
            {
                return databaseLock;
            }
        }
        catch
        {
            await databaseLock.DisposeAsync();
            throw;
        }

        await databaseLock.DisposeAsync();
        throw new TimeoutException("Неуспешно получаване на ключалка за миграции.");
    }

    public override string GetCreateIfNotExistsScript()
    {
        var createScript = GetCreateScript();
        var index = createScript.IndexOf("CREATE TABLE", StringComparison.Ordinal);
        return index < 0 ? createScript : createScript.Insert(index + 12, " IF NOT EXISTS");
    }

    public override string GetBeginIfNotExistsScript(string migrationId)
    {
        ArgumentException.ThrowIfNullOrEmpty(migrationId);
        var mapping = Dependencies.TypeMappingSource.GetMapping(typeof(string));
        return new StringBuilder()
            .Append("IF NOT EXISTS(SELECT * FROM ")
            .Append(SqlGenerationHelper.DelimitIdentifier(TableName, TableSchema))
            .Append(" WHERE ")
            .Append(SqlGenerationHelper.DelimitIdentifier(MigrationIdColumnName))
            .Append(" = ")
            .Append(mapping.GenerateSqlLiteral(migrationId))
            .AppendLine(")")
            .Append("BEGIN")
            .ToString();
    }

    public override string GetBeginIfExistsScript(string migrationId)
    {
        ArgumentException.ThrowIfNullOrEmpty(migrationId);
        var mapping = Dependencies.TypeMappingSource.GetMapping(typeof(string));
        return new StringBuilder()
            .Append("IF EXISTS(SELECT * FROM ")
            .Append(SqlGenerationHelper.DelimitIdentifier(TableName, TableSchema))
            .Append(" WHERE ")
            .Append(SqlGenerationHelper.DelimitIdentifier(MigrationIdColumnName))
            .Append(" = ")
            .Append(mapping.GenerateSqlLiteral(migrationId))
            .AppendLine(")")
            .Append("BEGIN")
            .ToString();
    }

    public override string GetEndIfScript() => "END;" + Environment.NewLine;

    private IRelationalCommand CreateGetLockCommand() =>
        Dependencies.RawSqlCommandBuilder.Build($"SELECT GET_LOCK('{LockName}', 10);");

    private IRelationalCommand CreateReleaseLockCommand() =>
        Dependencies.RawSqlCommandBuilder.Build($"SELECT RELEASE_LOCK('{LockName}');");

    private IMigrationsDatabaseLock CreateLock() =>
        new MigrationDatabaseLock(CreateReleaseLockCommand(), CreateParameters(), this);

    private RelationalCommandParameterObject CreateParameters() =>
        new(Dependencies.Connection,
            null,
            null,
            Dependencies.CurrentContext.Context,
            Dependencies.CommandLogger,
            CommandSource.Migrations);

    private sealed class MigrationDatabaseLock : IMigrationsDatabaseLock
    {
        private readonly IRelationalCommand _releaseLockCommand;
        private readonly RelationalCommandParameterObject _parameters;
        private bool _disposed;

        public MigrationDatabaseLock(
            IRelationalCommand releaseLockCommand,
            RelationalCommandParameterObject parameters,
            IHistoryRepository historyRepository)
        {
            _releaseLockCommand = releaseLockCommand;
            _parameters = parameters;
            HistoryRepository = historyRepository;
        }

        public IHistoryRepository HistoryRepository { get; }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            try
            {
                _releaseLockCommand.ExecuteScalar(_parameters);
            }
            catch
            {
                // Ключалката се освобождава автоматично и при затваряне на връзката.
            }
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
                await _releaseLockCommand.ExecuteScalarAsync(_parameters);
            }
            catch
            {
                // Ключалката се освобождава автоматично и при затваряне на връзката.
            }
        }
    }
}

