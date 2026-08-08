using Ebanking.SharedKernel.ValueObjects;

namespace Ebanking.SharedKernel.Tests;

public sealed class IbanTests
{
    [Fact]
    public void Create_NormalizesAndAcceptsValidIban()
    {
        var iban = Iban.Create("gb82 west 1234 5698 7654 32");

        Assert.Equal("GB82WEST12345698765432", iban.Value);
        Assert.Equal("GB", iban.CountryCode);
        Assert.False(iban.IsIranian);
    }

    [Fact]
    public void Create_RejectsInvalidChecksum()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => Iban.Create("GB00WEST12345698765432"));

        Assert.Contains("checksum", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void GenerateIranian_CreatesValidIranianIban()
    {
        var iban = Iban.GenerateIranian("0540102680020817909002");

        Assert.StartsWith("IR", iban.Value);
        Assert.Equal(26, iban.Value.Length);
        Assert.True(iban.IsIranian);
        Assert.True(Iban.TryCreate(iban.Value, out var parsed));
        Assert.Equal(iban, parsed);
    }

    [Theory]
    [InlineData("")]
    [InlineData("GB82")]
    [InlineData("not-an-iban")]
    public void TryCreate_ReturnsFalseForInvalidInput(string raw)
    {
        Assert.False(Iban.TryCreate(raw, out var iban));
        Assert.Null(iban);
    }
}
