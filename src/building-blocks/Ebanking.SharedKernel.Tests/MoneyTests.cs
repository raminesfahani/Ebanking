using Ebanking.SharedKernel.ValueObjects;

namespace Ebanking.SharedKernel.Tests;

public sealed class MoneyTests
{
    [Fact]
    public void Create_NormalizesCurrencyAndRoundsToFourDecimals()
    {
        var money = Money.Create(12.34565m, "usd");

        Assert.Equal(12.3457m, money.Amount);
        Assert.Equal("USD", money.Currency);
    }

    [Fact]
    public void AddAndSubtract_ReturnNewValuesInSameCurrency()
    {
        var original = Money.Create(10m, "EUR");

        var increased = original.Add(Money.Create(2.50m, "EUR"));
        var restored = increased.Subtract(Money.Create(2.50m, "EUR"));

        Assert.Equal(Money.Create(12.50m, "EUR"), increased);
        Assert.Equal(original, restored);
    }

    [Fact]
    public void Operations_RejectCurrencyMismatch()
    {
        var usd = Money.Create(10m, "USD");
        var eur = Money.Create(10m, "EUR");

        Assert.Throws<InvalidOperationException>(() => usd.Add(eur));
        Assert.Throws<InvalidOperationException>(() => usd.Subtract(eur));
        Assert.Throws<InvalidOperationException>(() => usd.IsGreaterThan(eur));
    }

    [Theory]
    [InlineData("")]
    [InlineData("US")]
    [InlineData("USDD")]
    public void Create_RejectsInvalidCurrency(string currency)
    {
        Assert.Throws<ArgumentException>(() => Money.Create(1m, currency));
    }

    [Fact]
    public void ZeroAndComparison_UseRequestedCurrency()
    {
        var zero = Money.Zero("irr");
        var positive = Money.Create(1m, "IRR");

        Assert.Equal(0m, zero.Amount);
        Assert.Equal("IRR", zero.Currency);
        Assert.True(positive.IsGreaterThan(zero));
    }
}
