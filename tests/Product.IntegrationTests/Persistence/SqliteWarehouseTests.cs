using Dapper;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Product.Application.Abstractions;
using Product.Application.Categories;
using Product.Application.Common;
using Product.Application.Contracts;
using Product.Application.Issues;
using Product.Application.Items;
using Product.Application.Receipts;
using Product.Application.Units;
using Product.Infrastructure.Persistence;

namespace Product.IntegrationTests.Persistence;

public sealed class SqliteWarehouseTests : IAsyncLifetime
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "ProductTemplateTests", Guid.NewGuid().ToString("N"));
    private SqliteConnectionFactory _connections = null!;
    private SqliteWarehouseUnitOfWorkFactory _workFactory = null!;
    private DapperWarehouseQueries _queries = null!;
    private IOptions<DatabaseOptions> _options = null!;

    public async Task InitializeAsync()
    {
        _options = Options.Create(new DatabaseOptions
        {
            Path = Path.Combine(_directory, "warehouse.db"),
            SeedDemoData = false
        });
        _connections = new SqliteConnectionFactory(_options);
        _workFactory = new SqliteWarehouseUnitOfWorkFactory(_connections);
        _queries = new DapperWarehouseQueries(_connections);
        await new DatabaseInitializationHostedService(_connections, _options).StartAsync(CancellationToken.None);
    }

    public Task DisposeAsync()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Migration_Should_Create_Exactly_Five_Business_Tables_And_Be_Idempotent()
    {
        await new DatabaseInitializationHostedService(_connections, _options).StartAsync(CancellationToken.None);

        await using var connection = await _connections.OpenAsync();
        var tableCount = await connection.ExecuteScalarAsync<int>("""
            SELECT COUNT(*) FROM sqlite_master
            WHERE type = 'table' AND name IN ('units', 'categories', 'items', 'receipts', 'issues');
            """);
        var viewCount = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'view' AND name = 'current_stock';");

        tableCount.Should().Be(5);
        viewCount.Should().Be(1);
    }

    [Fact]
    public async Task UseCases_Should_Persist_Data_Generate_Numbers_And_Protect_Stock()
    {
        var clock = new FixedClock(new DateTimeOffset(2026, 7, 10, 10, 0, 0, TimeSpan.Zero));
        var unitResult = await new CreateUnitUseCase(_workFactory).ExecuteAsync(new CreateUnitRequest("Метр", "м"));
        unitResult.IsSuccess.Should().BeTrue(unitResult.Error?.Message);
        var unitId = unitResult.Value;

        var categoryResult = await new CreateCategoryUseCase(_workFactory).ExecuteAsync(new CreateCategoryRequest("Кабель"));
        categoryResult.IsSuccess.Should().BeTrue(categoryResult.Error?.Message);
        var categoryId = categoryResult.Value;

        var itemResult = await new CreateItemUseCase(_workFactory, clock)
            .ExecuteAsync(new CreateItemRequest("CAB-001", "Кабель", categoryId, unitId));
        itemResult.IsSuccess.Should().BeTrue(itemResult.Error?.Message);
        var itemId = itemResult.Value;

        var receipt = await new CreateReceiptUseCase(_workFactory, clock)
            .ExecuteAsync(new CreateReceiptRequest(itemId, 10m, 100.50m, new DateOnly(2026, 7, 10), "Тест"));
        var issue = await new CreateIssueUseCase(_workFactory, clock)
            .ExecuteAsync(new CreateIssueRequest(itemId, 4m, new DateOnly(2026, 7, 10), null));
        var rejected = await new CreateIssueUseCase(_workFactory, clock)
            .ExecuteAsync(new CreateIssueRequest(itemId, 7m, new DateOnly(2026, 7, 10), null));

        receipt.IsSuccess.Should().BeTrue(receipt.Error?.Message);
        issue.IsSuccess.Should().BeTrue(issue.Error?.Message);
        rejected.Error!.Code.Should().Be(OperationErrorCode.InsufficientStock);

        var items = await _queries.GetItemsAsync();
        var receipts = await _queries.GetReceiptsAsync();
        var issues = await _queries.GetIssuesAsync();
        items.Single().CurrentQuantity.Should().Be(6m);
        receipts.Single().DocumentNumber.Should().Be("ПР-000001");
        issues.Single().DocumentNumber.Should().Be("РС-000001");

        var receiptReduction = await new UpdateReceiptUseCase(_workFactory).ExecuteAsync(
            new UpdateReceiptRequest(receipt.Value, itemId, 3m, 100.50m, new DateOnly(2026, 7, 10), "Тест"));
        receiptReduction.Error!.Code.Should().Be(OperationErrorCode.InsufficientStock);

        var issueIncrease = await new UpdateIssueUseCase(_workFactory).ExecuteAsync(
            new UpdateIssueRequest(issue.Value, itemId, 11m, new DateOnly(2026, 7, 10), null));
        issueIncrease.Error!.Code.Should().Be(OperationErrorCode.InsufficientStock);

        var itemDelete = await new DeactivateItemUseCase(_workFactory).ExecuteAsync(itemId);
        itemDelete.Error!.Code.Should().Be(OperationErrorCode.DependencyExists);

        var categoryDelete = await new DeactivateCategoryUseCase(_workFactory).ExecuteAsync(categoryId);
        categoryDelete.Error!.Code.Should().Be(OperationErrorCode.DependencyExists);
        (await _queries.GetCategoriesAsync()).Single().IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Development_Seed_Should_Be_Idempotent()
    {
        var seedOptions = Options.Create(new DatabaseOptions
        {
            Path = Path.Combine(_directory, "seed.db"),
            SeedDemoData = true
        });
        var connections = new SqliteConnectionFactory(seedOptions);
        var initializer = new DatabaseInitializationHostedService(connections, seedOptions);

        await initializer.StartAsync(CancellationToken.None);
        await initializer.StartAsync(CancellationToken.None);

        var queries = new DapperWarehouseQueries(connections);
        (await queries.GetReceiptsAsync()).Should().HaveCount(1);
        (await queries.GetIssuesAsync()).Should().HaveCount(1);
        (await queries.GetItemsAsync()).Single().CurrentQuantity.Should().Be(85m);
    }

    private sealed class FixedClock(DateTimeOffset value) : IClock
    {
        public DateTimeOffset UtcNow { get; } = value;
    }
}
