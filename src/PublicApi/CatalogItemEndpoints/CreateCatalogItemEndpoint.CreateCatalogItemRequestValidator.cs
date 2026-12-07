using FastEndpoints;
using FluentValidation;

namespace Microsoft.eShopWeb.PublicApi.CatalogItemEndpoints;

public class CreateCatalogItemRequestValidator : Validator<CreateCatalogItemRequest>
{
    public CreateCatalogItemRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(CatalogItemLimits.NameMaxLength);
        RuleFor(request => request.Description).NotEmpty().MaximumLength(CatalogItemLimits.DescriptionMaxLength);
        RuleFor(request => request.Price).GreaterThan(0).LessThanOrEqualTo(CatalogItemLimits.MaxPrice);
        RuleFor(request => request.PictureUri).MaximumLength(CatalogItemLimits.PictureUriMaxLength);
        RuleFor(request => request.CatalogBrandId).GreaterThan(0);
        RuleFor(request => request.CatalogTypeId).GreaterThan(0);
    }
}
