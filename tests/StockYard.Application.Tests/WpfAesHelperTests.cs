using StockYard.Infrastructure.ThirdParty;
using Xunit;

namespace StockYard.Application.Tests;

/// <summary>
/// 与原 WPF AESHelper.AESEncrypt 的兼容性测试。
/// </summary>
public class WpfAesHelperTests
{
    /// <summary>
    /// 期望值由原 WPF 代码（RijndaelManaged / CFB / PKCS7 / Base64 截断）计算得到：
    /// 明文 Ctzk#90404 → VhDkjoFTLiT5bg==。
    /// </summary>
    [Fact]
    public void Encrypt_ShouldMatchOriginalWpfResult()
    {
        var actual = WpfAesHelper.Encrypt("Ctzk#90404", "pigxpigxpigxpigx", "pigxpigxpigxpigx");

        Assert.Equal("VhDkjoFTLiT5bg==", actual);
    }

    /// <summary>空明文不应抛异常。</summary>
    [Fact]
    public void Encrypt_EmptyText_ShouldReturnEmpty()
    {
        Assert.Equal(string.Empty, WpfAesHelper.Encrypt(string.Empty, "pigxpigxpigxpigx", "pigxpigxpigxpigx"));
    }
}
