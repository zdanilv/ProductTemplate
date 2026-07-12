using Product.Domain.Common;

namespace Product.Domain.Units;

public sealed class Unit
{
    private Unit(long id, string name, string shortName, bool isActive)
    {
        Id = id;
        Name = name;
        ShortName = shortName;
        IsActive = isActive;
    }

    public long Id { get; private set; }
    public string Name { get; private set; }
    public string ShortName { get; private set; }
    public bool IsActive { get; private set; }

    public static DomainResult<Unit> Create(string? name, string? shortName)
    {
        var nameResult = TextRules.Required(name, "Наименование", 100);
        if (!nameResult.IsSuccess)
            return DomainResult<Unit>.Failure(nameResult.Error!);

        var shortNameResult = TextRules.Required(shortName, "Сокращение", 20);
        return shortNameResult.IsSuccess
            ? DomainResult<Unit>.Success(new Unit(0, nameResult.Value!, shortNameResult.Value!, true))
            : DomainResult<Unit>.Failure(shortNameResult.Error!);
    }

    public static Unit Restore(long id, string name, string shortName, bool isActive) =>
        new(id, name, shortName, isActive);

    public DomainResult Update(string? name, string? shortName)
    {
        var result = Create(name, shortName);
        if (!result.IsSuccess)
            return DomainResult.Failure(result.Error!);

        Name = result.Value!.Name;
        ShortName = result.Value.ShortName;
        return DomainResult.Success();
    }

    public void Deactivate() => IsActive = false;
}
