using PhotoshopPatch.Core;
using Xunit;

namespace PhotoshopPatch.Tests;

public class ProductKeyTests
{
    [Fact]
    public void Derive_is_deterministic()
    {
        Assert.Equal(ProductKey.Derive("desk-01"), ProductKey.Derive("desk-01"));
    }

    [Fact]
    public void Derive_keeps_the_format()
    {
        var serial = ProductKey.Derive("desk-01");
        Assert.Matches(@"^\d{6}-\d{6}-\d{6}-\d{6}$", serial);
    }

    [Theory]
    [InlineData("desk-01")]
    [InlineData("WORKSTATION")]
    [InlineData("a")]
    public void Derived_serial_validates(string seed)
    {
        Assert.True(ProductKey.Validate(ProductKey.Derive(seed)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("1234")]
    [InlineData("1330-1234-5678-9012")]
    public void Junk_is_rejected(string serial)
    {
        Assert.False(ProductKey.Validate(serial));
    }

    [Fact]
    public void Mask_hides_the_middle()
    {
        var masked = ProductKey.Mask("1330123456789012");
        Assert.Contains("....", masked);
        Assert.Equal(11, masked.Length);
    }
}
