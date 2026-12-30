using StockYard.Domain.Entities;
using Xunit;

namespace StockYard.Domain.Tests;

/// <summary>
/// 料堆料种补录测试（把 UNKNOWN 改成实际料种）。
/// </summary>
public class PileTypeUpdateTests
{
    [Fact]
    public void UpdatePileType_UNKNOWN可改为实际料种()
    {
        var pile = new Pile("C2-04", "UNKNOWN");

        pile.UpdatePileType("铁矿粉");

        Assert.Equal("铁矿粉", pile.PileType);
    }

    [Fact]
    public void UpdatePileType_去除首尾空格()
    {
        var pile = new Pile("A-06", "UNKNOWN");

        pile.UpdatePileType("  球团矿  ");

        Assert.Equal("球团矿", pile.PileType);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("UNKNOWN")]
    [InlineData("unknown")]
    public void UpdatePileType_空值或UNKNOWN被拒绝(string value)
    {
        var pile = new Pile("A-01", "UNKNOWN");

        Assert.Throws<ArgumentException>(() => pile.UpdatePileType(value));
        Assert.Equal("UNKNOWN", pile.PileType); // 拒绝时保持原值
    }

    [Fact]
    public void UpdatePileType_不影响吨位与标定版本()
    {
        var pile = new Pile("B-01", "UNKNOWN");
        pile.ApplyCalibration(392m, 862m, "V20261214-05", null, DateTime.UtcNow);
        var beforeUpdatedAt = pile.UpdatedAt;

        pile.UpdatePileType("球团矿");

        Assert.Equal(392m, pile.Volume);
        Assert.Equal(862m, pile.Tonnage);
        Assert.Equal("V20261214-05", pile.CalibVer);
        Assert.Equal(beforeUpdatedAt, pile.UpdatedAt);
    }
}
