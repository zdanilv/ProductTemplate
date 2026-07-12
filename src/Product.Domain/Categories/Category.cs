using Product.Domain.Common;

namespace Product.Domain.Categories;

public sealed class Category
{
    private Category(long id, string name, bool isActive)
    {
        Id = id;
        Name = name;
        IsActive = isActive;
    }

    public long Id { get; private set; }
    public string Name { get; private set; }
    public bool IsActive { get; private set; }

    public static DomainResult<Category> Create(string? name)
    {
        var result = TextRules.Required(name, "Наименование", 200);
        return result.IsSuccess
            ? DomainResult<Category>.Success(new Category(0, result.Value!, true))
            : DomainResult<Category>.Failure(result.Error!);
    }

    public static Category Restore(long id, string name, bool isActive) => new(id, name, isActive);

    public DomainResult Update(string? name)
    {
        var result = TextRules.Required(name, "Наименование", 200);
        if (!result.IsSuccess)
            return DomainResult.Failure(result.Error!);

        Name = result.Value!;
        return DomainResult.Success();
    }

    public void Deactivate() => IsActive = false;
}
