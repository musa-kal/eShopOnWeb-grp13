using System.Collections.Generic;
using System.Threading.Tasks;
using Ardalis.GuardClauses;
using Microsoft.eShopWeb.ApplicationCore.Entities.BasketAggregate;
using Microsoft.eShopWeb.ApplicationCore.Entities.OrderAggregate;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.ApplicationCore.Specifications;

namespace Microsoft.eShopWeb.ApplicationCore.Services;

public class BuyerDataService : IBuyerDataService
{
    private readonly IRepository<Order> _orderRepository;
    private readonly IRepository<Basket> _basketRepository;

    public BuyerDataService(IRepository<Order> orderRepository, IRepository<Basket> basketRepository)
    {
        _orderRepository = orderRepository;
        _basketRepository = basketRepository;
    }

    public Task<List<Order>> GetOrdersAsync(string buyerId)
    {
        Guard.Against.NullOrEmpty(buyerId, nameof(buyerId));
        return _orderRepository.ListAsync(new CustomerOrdersWithItemsSpecification(buyerId));
    }

    public Task<List<Basket>> GetBasketsAsync(string buyerId)
    {
        Guard.Against.NullOrEmpty(buyerId, nameof(buyerId));
        return _basketRepository.ListAsync(new BasketWithItemsSpecification(buyerId));
    }

    public async Task RemoveBuyerDataAsync(string buyerId)
    {
        var baskets = await GetBasketsAsync(buyerId);
        await _basketRepository.DeleteRangeAsync(baskets);

        var orders = await GetOrdersAsync(buyerId);
        foreach (var order in orders)
        {
            order.RemoveBuyerData();
        }
        await _orderRepository.UpdateRangeAsync(orders);
    }
}
