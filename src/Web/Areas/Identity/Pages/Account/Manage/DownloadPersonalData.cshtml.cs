using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.Infrastructure.Identity;

namespace Microsoft.eShopWeb.Web.Areas.Identity.Pages.Account.Manage;

/// <summary>
/// Replaces the default Identity page, which only exports the identity record.
/// The export also contains the user's orders, shipping addresses and basket.
/// </summary>
public class DownloadPersonalDataModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IBuyerDataService _buyerDataService;
    private readonly ILogger<DownloadPersonalDataModel> _logger;

    public DownloadPersonalDataModel(
        UserManager<ApplicationUser> userManager,
        IBuyerDataService buyerDataService,
        ILogger<DownloadPersonalDataModel> logger)
    {
        _userManager = userManager;
        _buyerDataService = buyerDataService;
        _logger = logger;
    }

    public IActionResult OnGet()
    {
        return NotFound();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
        }

        _logger.LogInformation("User with ID '{UserId}' asked for their personal data.", _userManager.GetUserId(User));

        var personalData = new Dictionary<string, object?>();
        var personalDataProps = typeof(ApplicationUser).GetProperties()
            .Where(prop => Attribute.IsDefined(prop, typeof(PersonalDataAttribute)));
        foreach (var property in personalDataProps)
        {
            personalData.Add(property.Name, property.GetValue(user)?.ToString() ?? "null");
        }

        var logins = await _userManager.GetLoginsAsync(user);
        foreach (var login in logins)
        {
            personalData.Add($"{login.LoginProvider} external login provider key", login.ProviderKey);
        }

        personalData.Add("Authenticator Key", await _userManager.GetAuthenticatorKeyAsync(user));

        var buyerId = user.UserName!;
        var orders = await _buyerDataService.GetOrdersAsync(buyerId);
        personalData.Add("Orders", orders.Select(order => new
        {
            OrderNumber = order.Id,
            order.OrderDate,
            ShipToAddress = new
            {
                order.ShipToAddress.Street,
                order.ShipToAddress.City,
                order.ShipToAddress.State,
                order.ShipToAddress.Country,
                order.ShipToAddress.ZipCode
            },
            Items = order.OrderItems.Select(item => new
            {
                item.ItemOrdered.ProductName,
                item.UnitPrice,
                item.Units
            }),
            Total = order.Total()
        }));

        var baskets = await _buyerDataService.GetBasketsAsync(buyerId);
        personalData.Add("Basket", baskets.SelectMany(basket => basket.Items).Select(item => new
        {
            item.CatalogItemId,
            item.UnitPrice,
            item.Quantity
        }));

        Response.Headers.ContentDisposition = "attachment; filename=PersonalData.json";
        return new FileContentResult(JsonSerializer.SerializeToUtf8Bytes(personalData), "application/json");
    }
}
