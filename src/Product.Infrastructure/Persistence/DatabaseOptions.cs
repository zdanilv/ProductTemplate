namespace Product.Infrastructure.Persistence;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public string? Path { get; init; }
    public bool SeedDemoData { get; init; }
}
