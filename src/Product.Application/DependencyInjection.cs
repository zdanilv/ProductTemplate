using Microsoft.Extensions.DependencyInjection;
using Product.Application.Categories;
using Product.Application.Issues;
using Product.Application.Items;
using Product.Application.Receipts;
using Product.Application.Units;

namespace Product.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddTransient<GetUnitsUseCase>();
        services.AddTransient<CreateUnitUseCase>();
        services.AddTransient<UpdateUnitUseCase>();
        services.AddTransient<DeactivateUnitUseCase>();

        services.AddTransient<GetCategoriesUseCase>();
        services.AddTransient<CreateCategoryUseCase>();
        services.AddTransient<UpdateCategoryUseCase>();
        services.AddTransient<DeactivateCategoryUseCase>();

        services.AddTransient<GetItemsUseCase>();
        services.AddTransient<GetItemLookupsUseCase>();
        services.AddTransient<GetCategoryLookupsUseCase>();
        services.AddTransient<GetUnitLookupsUseCase>();
        services.AddTransient<CreateItemUseCase>();
        services.AddTransient<UpdateItemUseCase>();
        services.AddTransient<DeactivateItemUseCase>();

        services.AddTransient<GetReceiptsUseCase>();
        services.AddTransient<CreateReceiptUseCase>();
        services.AddTransient<UpdateReceiptUseCase>();

        services.AddTransient<GetIssuesUseCase>();
        services.AddTransient<CreateIssueUseCase>();
        services.AddTransient<UpdateIssueUseCase>();

        return services;
    }
}
