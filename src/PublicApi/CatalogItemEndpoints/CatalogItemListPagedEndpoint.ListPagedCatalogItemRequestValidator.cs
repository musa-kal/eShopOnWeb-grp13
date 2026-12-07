using FastEndpoints;
using FluentValidation;

namespace Microsoft.eShopWeb.PublicApi.CatalogItemEndpoints;

public class ListPagedCatalogItemRequestValidator : Validator<ListPagedCatalogItemRequest>
{
    public const int MaxPageSize = 100;

    public ListPagedCatalogItemRequestValidator()
    {
        // 0 means "no paging" and is what the admin panel sends
        RuleFor(request => request.PageSize).InclusiveBetween(0, MaxPageSize);
        RuleFor(request => request.PageIndex).GreaterThanOrEqualTo(0);
    }
}
