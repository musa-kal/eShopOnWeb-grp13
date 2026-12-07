using Microsoft.eShopWeb.ApplicationCore.Entities.OrderAggregate;
using Microsoft.eShopWeb.ApplicationCore.Specifications;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.ApplicationCore.Specifications;

public class OrderWithItemsByIdSpecification
{
    private const string OwnerBuyerId = "owner@example.com";
    private const string OtherBuyerId = "other@example.com";

    [Fact]
    public void MatchesOrderGivenOwningBuyer()
    {
        var order = GetTestOrder();
        var spec = new OrderWithItemsByIdSpec(order.Id, OwnerBuyerId);

        var result = spec.Evaluate(new[] { order }).FirstOrDefault();

        Assert.NotNull(result);
        Assert.Equal(order.Id, result.Id);
    }

    [Fact]
    public void MatchesNoOrderGivenDifferentBuyer()
    {
        var order = GetTestOrder();
        var spec = new OrderWithItemsByIdSpec(order.Id, OtherBuyerId);

        var result = spec.Evaluate(new[] { order }).FirstOrDefault();

        Assert.Null(result);
    }

    [Fact]
    public void MatchesNoOrderGivenUnknownOrderId()
    {
        var order = GetTestOrder();
        var spec = new OrderWithItemsByIdSpec(order.Id + 1, OwnerBuyerId);

        var result = spec.Evaluate(new[] { order }).FirstOrDefault();

        Assert.Null(result);
    }

    private static Order GetTestOrder()
    {
        var item = new OrderItem(new CatalogItemOrdered(1, "Product", "http://test.com/image.jpg"), 1.23m, 1);
        return new Order(OwnerBuyerId, new Address("Street", "City", "State", "Country", "12345"), new List<OrderItem> { item });
    }
}
