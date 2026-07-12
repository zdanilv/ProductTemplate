using Product.Domain.Common;
using Product.Domain.Warehouse;

namespace Product.Domain.Items;

public sealed class Item
{
    private Item(long id, Article article, string name, long categoryId, long unitId, bool isActive, DateTimeOffset createdAt)
    {
        Id = id;
        Article = article;
        Name = name;
        CategoryId = categoryId;
        UnitId = unitId;
        IsActive = isActive;
        CreatedAt = createdAt;
    }

    public long Id { get; private set; }
    public Article Article { get; private set; }
    public string Name { get; private set; }
    public long CategoryId { get; private set; }
    public long UnitId { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; }

    public static DomainResult<Item> Create(string? article, string? name, long categoryId, long unitId, DateTimeOffset createdAt)
    {
        var articleResult = Article.Create(article);
        if (!articleResult.IsSuccess)
            return DomainResult<Item>.Failure(articleResult.Error!);

        var nameResult = TextRules.Required(name, "Наименование", 300);
        if (!nameResult.IsSuccess)
            return DomainResult<Item>.Failure(nameResult.Error!);

        if (categoryId <= 0 || unitId <= 0)
            return DomainResult<Item>.Failure("Необходимо выбрать категорию и единицу измерения.");

        return DomainResult<Item>.Success(new Item(0, articleResult.Value, nameResult.Value!, categoryId, unitId, true, createdAt));
    }

    public static Item Restore(long id, string article, string name, long categoryId, long unitId, bool isActive, DateTimeOffset createdAt) =>
        new(id, new Article(article), name, categoryId, unitId, isActive, createdAt);

    public DomainResult Update(string? article, string? name, long categoryId, long unitId)
    {
        var result = Create(article, name, categoryId, unitId, CreatedAt);
        if (!result.IsSuccess)
            return DomainResult.Failure(result.Error!);

        Article = result.Value!.Article;
        Name = result.Value.Name;
        CategoryId = result.Value.CategoryId;
        UnitId = result.Value.UnitId;
        return DomainResult.Success();
    }

    public void Deactivate() => IsActive = false;
}
