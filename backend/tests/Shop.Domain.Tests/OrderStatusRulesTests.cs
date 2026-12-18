using Shop.Domain.Orders;

namespace Shop.Domain.Tests;

/// <summary>
/// 08's transition table, the stock rule from BR-2 and the sales-count rule from BR-4, all in one place so
/// the order endpoint and the admin screen cannot drift apart.
/// </summary>
public sealed class OrderStatusRulesTests
{
    [Theory]
    [InlineData(OrderStatus.New, OrderStatus.Confirmed, true)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Processing, true)]
    [InlineData(OrderStatus.Processing, OrderStatus.OutForDelivery, true)]
    [InlineData(OrderStatus.OutForDelivery, OrderStatus.Delivered, true)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Returned, true)]
    [InlineData(OrderStatus.New, OrderStatus.Cancelled, true)]
    [InlineData(OrderStatus.OutForDelivery, OrderStatus.Cancelled, true)]
    [InlineData(OrderStatus.New, OrderStatus.Delivered, false)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Confirmed, false)]
    [InlineData(OrderStatus.Returned, OrderStatus.Delivered, false)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Cancelled, false)]
    public void The_transition_table_matches_the_spec(OrderStatus from, OrderStatus to, bool allowed)
    {
        Assert.Equal(allowed, OrderStatusRules.CanTransition(from, to));
    }

    [Fact]
    public void Cancelling_restores_stock_and_nothing_else_does()
    {
        Assert.True(OrderStatusRules.RestoresStock(OrderStatus.New, OrderStatus.Cancelled));
        Assert.True(OrderStatusRules.RestoresStock(OrderStatus.OutForDelivery, OrderStatus.Cancelled));
        Assert.False(OrderStatusRules.RestoresStock(OrderStatus.New, OrderStatus.Confirmed));
        Assert.False(OrderStatusRules.RestoresStock(OrderStatus.Confirmed, OrderStatus.Processing));
        Assert.False(OrderStatusRules.RestoresStock(OrderStatus.Delivered, OrderStatus.Returned));
    }

    [Fact]
    public void Sales_count_rises_on_the_first_delivery_and_falls_on_a_return()
    {
        Assert.Equal(1, OrderStatusRules.SalesCountDelta(OrderStatus.OutForDelivery, OrderStatus.Delivered));
        Assert.Equal(-1, OrderStatusRules.SalesCountDelta(OrderStatus.Delivered, OrderStatus.Returned));
        Assert.Equal(0, OrderStatusRules.SalesCountDelta(OrderStatus.New, OrderStatus.Confirmed));
        Assert.Equal(0, OrderStatusRules.SalesCountDelta(OrderStatus.New, OrderStatus.Cancelled));
    }
}
