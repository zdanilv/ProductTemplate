using FluentAssertions;
using Product.Domain.Categories;
using Product.Domain.Warehouse;

namespace Product.UnitTests.Domain;

public sealed class WarehouseValueTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Quantity_Should_Reject_NonPositive_Values(decimal value)
    {
        Quantity.Create(value).IsSuccess.Should().BeFalse();
    }

    [Fact]
    public void Quantity_Should_Reject_More_Than_Three_Decimals()
    {
        Quantity.Create(1.0001m).IsSuccess.Should().BeFalse();
    }

    [Fact]
    public void Price_Should_Reject_Negative_Value()
    {
        UnitPrice.Create(-0.01m).IsSuccess.Should().BeFalse();
    }

    [Fact]
    public void StockBalance_Should_Reject_Negative_Projection()
    {
        var result = StockBalance.EnsureProjected(5m, -5.001m);
        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public void Category_Should_Change_To_Inactive()
    {
        var category = Category.Create("Электрика").Value!;
        category.Deactivate();
        category.IsActive.Should().BeFalse();
    }
}
