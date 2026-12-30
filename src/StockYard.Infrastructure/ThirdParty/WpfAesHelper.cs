using System.Security.Cryptography;
using System.Text;

namespace StockYard.Infrastructure.ThirdParty;

/// <summary>
/// 与原 WPF AESHelper.AESEncrypt 完全兼容的加密实现。
/// </summary>
/// <remarks>
/// <para>原实现（StockYard/common/AESHelper.cs）：AES/CFB/PKCS7、128 位密钥，
/// 密钥和 IV 都取配置字符串的 UTF-8 字节（不足 16 位补 0，超过截断），
/// 加密后转 Base64，再取「前 13 位 + 后 3 位」共 16 位作为密码密文。</para>
/// <para>这个截断规则看起来奇怪，但第三方服务端就是按这个格式校验，
/// 不能改成标准 Base64 输出，否则登录会失败。</para>
/// </remarks>
public static class WpfAesHelper
{
    /// <summary>按原 WPF 规则加密密码。</summary>
    /// <param name="plainText">明文密码。</param>
    /// <param name="password">AES 密钥字符串。</param>
    /// <param name="iv">AES IV 字符串。</param>
    /// <returns>16 位 Base64 片段。</returns>
    public static string Encrypt(string plainText, string password, string iv)
    {
        if (string.IsNullOrEmpty(plainText))
        {
            return string.Empty;
        }

        var keyBytes = Build16Bytes(password);
        var ivBytes = Build16Bytes(iv);

        // 原 WPF 用的是 RijndaelManaged；.NET 8 的 Aes.Create() 在 CFB 模式下
        // 与其结果不同（实测密文不一致），这里坚持用同一类型保证兼容。
#pragma warning disable SYSLIB0022 // 类型已过时，但必须与原 WPF 行为一致
        using var aes = new RijndaelManaged();
#pragma warning restore SYSLIB0022
        aes.Mode = CipherMode.CFB;
        aes.Padding = PaddingMode.PKCS7;
        aes.KeySize = 128;
        aes.BlockSize = 128;
        aes.Key = keyBytes;
        aes.IV = ivBytes;

        using var transform = aes.CreateEncryptor();
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var cipherBytes = transform.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
        var base64 = Convert.ToBase64String(cipherBytes);

        if (base64.Length < 16)
        {
            return base64;
        }

        return base64[..13] + base64[^3..];
    }

    private static byte[] Build16Bytes(string value)
    {
        var source = Encoding.UTF8.GetBytes(value ?? string.Empty);
        var result = new byte[16];
        var length = Math.Min(source.Length, result.Length);
        Array.Copy(source, result, length);
        return result;
    }
}
