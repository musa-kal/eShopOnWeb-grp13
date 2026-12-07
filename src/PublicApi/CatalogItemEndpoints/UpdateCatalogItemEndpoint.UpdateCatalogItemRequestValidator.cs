using FastEndpoints;
using FluentValidation;

namespace Microsoft.eShopWeb.PublicApi.CatalogItemEndpoints;

public class UpdateCatalogItemRequestValidator : Validator<UpdateCatalogItemRequest>
{
    public UpdateCatalogItemRequestValidator()
    {
        RuleFor(request => request.Id).GreaterThan(0);
        RuleFor(request => request.Name).NotEmpty().MaximumLength(CatalogItemLimits.NameMaxLength);
        RuleFor(request => request.Description).NotEmpty().MaximumLength(CatalogItemLimits.DescriptionMaxLength);
        RuleFor(request => request.Price).GreaterThan(0).LessThanOrEqualTo(CatalogItemLimits.MaxPrice);
        RuleFor(request => request.CatalogBrandId).GreaterThan(0);
        RuleFor(request => request.CatalogTypeId).GreaterThan(0);
    }
}
