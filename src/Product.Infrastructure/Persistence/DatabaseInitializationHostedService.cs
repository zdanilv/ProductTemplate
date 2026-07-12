using System.Reflection;
using Dapper;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Product.Infrastructure.Persistence;

public sealed class DatabaseInitializationHostedService(
    SqliteConnectionFactory connectionFactory,
    IOptions<DatabaseOptions> options) : IHostedService
{
    private const int CurrentVersion = 1;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition("PRAGMA journal_mode = WAL;", cancellationToken: cancellationToken));

        var version = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "PRAGMA user_version;", cancellationToken: cancellationToken));

        if (version > CurrentVersion)
            throw new InvalidOperationException($"Версия базы {version} новее поддерживаемой версии {CurrentVersion}.");

        var isNew = version == 0;
        if (isNew)
        {
            var migration = await ReadMigrationAsync(cancellationToken);
            await using var transaction = connection.BeginTransaction(deferred: false);
            await connection.ExecuteAsync(new CommandDefinition(migration, transaction: transaction, cancellationToken: cancellationToken));
            await connection.ExecuteAsync(new CommandDefinition(
                $"PRAGMA user_version = {CurrentVersion};", transaction: transaction, cancellationToken: cancellationToken));
            await transaction.CommitAsync(cancellationToken);
        }

        if (isNew && options.Value.SeedDemoData)
            await SeedAsync(connection, cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static async Task<string> ReadMigrationAsync(CancellationToken cancellationToken)
    {
        var assembly = typeof(DatabaseInitializationHostedService).Assembly;
        var name = assembly.GetManifestResourceNames().Single(x => x.EndsWith("001_initial.sql", StringComparison.Ordinal));
        await using var stream = assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException("Не найден встроенный ресурс миграции.");
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync(cancellationToken);
    }

    private static async Task SeedAsync(System.Data.IDbConnection connection, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT OR IGNORE INTO units (name, short_name) VALUES
                ('Штука', 'шт.'), ('Килограмм', 'кг'), ('Метр', 'м');

            INSERT OR IGNORE INTO categories (name) VALUES
                ('Электрика'), ('Кабельная продукция'), ('Крепёж');

            INSERT OR IGNORE INTO items (article, name, category_id, unit_id, created_at)
            SELECT 'CAB-001', 'Кабель ВВГнг 3×2,5', c.id, u.id, @CreatedAt
            FROM categories c, units u
            WHERE c.name = 'Кабельная продукция' AND u.short_name = 'м';

            INSERT INTO receipts (item_id, quantity, price, operation_date, document_number, note, created_at)
            SELECT id, 100, 85.50, @OperationDate, 'ПР-000001', 'Первоначальный приход', @CreatedAt
            FROM items WHERE article = 'CAB-001';

            INSERT INTO issues (item_id, quantity, operation_date, document_number, note, created_at)
            SELECT id, 15, @OperationDate, 'РС-000001', 'Передано в производство', @CreatedAt
            FROM items WHERE article = 'CAB-001';
            """;

        var now = DateTimeOffset.UtcNow;
        await connection.ExecuteAsync(new CommandDefinition(sql, new
        {
            CreatedAt = now.ToString("O"),
            OperationDate = DateOnly.FromDateTime(now.LocalDateTime).ToString("yyyy-MM-dd")
        }, cancellationToken: cancellationToken));
    }
}
