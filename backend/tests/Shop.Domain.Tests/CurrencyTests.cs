using Shop.Domain;

namespace Shop.Domain.Tests;

public class CurrencyTests
{
    [Fact]
    public void Currency_is_fixed_to_egyptian_pounds()
    {
        // BR-1: the currency is a code constant, not an admin setting.
        Assert.Equal("EGP", Currency.Egp);
        Assert.Equal("ج.م", Currency.EgpSymbol);
    }
}
