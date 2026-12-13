namespace Microsoft.eShopWeb.PublicApi.CatalogItemEndpoints;

/// <summary>
/// Server-side limits for catalog item input. Name matches the column length; Description and
/// PictureUri are nvarchar(max) in the database, so the limit is enforced here.
/// </summary>
public static class CatalogItemLimits
{
    public const int NameMaxLength = 50;
    public const int DescriptionMaxLength = 1000;
    public const int PictureUriMaxLength = 2048;
    public const decimal MaxPrice = 10000m;
}
