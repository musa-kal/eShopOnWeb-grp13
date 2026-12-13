using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.eShopWeb.ApplicationCore.Entities.BasketAggregate;
using Microsoft.eShopWeb.ApplicationCore.Entities.OrderAggregate;

namespace Microsoft.eShopWeb.ApplicationCore.Interfaces;

/// <summary>
/// Personal data that the shop keeps about a buyer outside the identity database.
/// </summary>
public interface IBuyerDataService
{
    Task<List<Order>> GetOrdersAsync(string buyerId);
    Task<List<Basket>> GetBasketsAsync(string buyerId);
    Task RemoveBuyerDataAsync(string buyerId);
}
