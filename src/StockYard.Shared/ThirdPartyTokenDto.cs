using System.Text.Json;
using System.Text.Json.Serialization;

namespace StockYard.Shared;

/// <summary>
/// 第三方权限服务器 /auth/oauth2/token 返回的令牌信息。
/// </summary>
public class ThirdPartyTokenDto
{
    [JsonPropertyName("access_token")]
    public string? AccessToken { get; set; }

    [JsonPropertyName("token_type")]
    public string? TokenType { get; set; }

    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; set; }

    [JsonPropertyName("username")]
    public string? Username { get; set; }

    [JsonPropertyName("scope")]
    public JsonElement? Scope { get; set; }
}
