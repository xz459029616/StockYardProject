using System.Text;

namespace StockYard.Application.SmartOperation;

/// <summary>
/// 3D 模型固定存储目录解析与 GLB 文件校验（纯函数，便于单测）。
/// </summary>
/// <remarks>
/// <para>原项目 Update3DModelsAsync 使用 <c>IWebHostEnvironment.WebRootPath/storagemodels</c>，
/// 在 bin/Debug/net8.0 下运行时会写到 <c>bin\Debug\net8.0\wwwroot\storagemodels</c>，
/// 不可写时还会回退到 <c>bin\Debug\net8.0\storagemodels</c>，而前端只认 <c>/storagemodels/</c>，
/// 导致生成后的模型与页面加载路径不一致。</para>
/// <para>移植后统一固定为 <c>web/StockYardWeb/public/storagemodels</c>：
/// Vite 开发、dist 构建以及后端 <c>/storagemodels/{fileName}</c> 都读取同一份文件。</para>
/// </remarks>
public static class SmartModelStorage
{
    /// <summary>初始模型白名单（与 6 条料条一一对应）。</summary>
    public static readonly string[] DefaultModels =
    {
        "A101.glb", "B101.glb", "C101.glb", "C201.glb", "D101.glb", "E101.glb"
    };

    /// <summary>默认相对存储路径。</summary>
    public const string DefaultRelativePath = "web/StockYardWeb/public/storagemodels";

    /// <summary>校验文件名是否在允许的初始模型白名单中（防路径穿越）。</summary>
    /// <param name="fileName">文件名。</param>
    /// <returns>是否允许。</returns>
    public static bool IsAllowedFileName(string? fileName)
    {
        return !string.IsNullOrWhiteSpace(fileName) &&
               DefaultModels.Contains(fileName, StringComparer.OrdinalIgnoreCase) &&
               !fileName.Contains('/') && !fileName.Contains('\\') && !fileName.Contains("..");
    }

    /// <summary>解析固定模型存储目录。</summary>
    /// <param name="configuredPath">配置路径（可为绝对路径或相对路径）。</param>
    /// <param name="contentRoot">应用内容根目录。</param>
    /// <returns>存在的绝对目录路径；未找到返回 null。</returns>
    public static string? ResolveDirectory(string? configuredPath, string contentRoot)
    {
        var candidate = string.IsNullOrWhiteSpace(configuredPath)
            ? DefaultRelativePath
            : configuredPath.Trim();

        if (Path.IsPathRooted(candidate))
        {
            return Directory.Exists(candidate) ? Path.GetFullPath(candidate) : null;
        }

        var normalized = candidate.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);
        var roots = new List<string> { contentRoot };
        var current = new DirectoryInfo(contentRoot);
        while (current.Parent is not null)
        {
            roots.Add(current.Parent.FullName);
            current = current.Parent;
        }

        foreach (var root in roots)
        {
            var path = Path.GetFullPath(Path.Combine(root, normalized));
            if (Directory.Exists(path))
            {
                return path;
            }
        }

        return null;
    }

    /// <summary>
    /// 解析模型写入目标目录：即使目录尚不存在也返回规范化绝对路径。
    /// 沿内容根目录逐级向上查找已有父目录，避免 API 内容根在 src/StockYard.Api 时把相对路径写错位置。
    /// </summary>
    /// <param name="configuredPath">配置路径。</param>
    /// <param name="contentRoot">应用内容根目录。</param>
    /// <returns>可创建的绝对目录路径。</returns>
    public static string ResolveWritableDirectory(string? configuredPath, string contentRoot)
    {
        var candidate = string.IsNullOrWhiteSpace(configuredPath)
            ? DefaultRelativePath
            : configuredPath.Trim();

        if (Path.IsPathRooted(candidate))
        {
            return Path.GetFullPath(candidate);
        }

        var normalized = candidate.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);
        var current = new DirectoryInfo(Path.GetFullPath(contentRoot));
        while (current is not null)
        {
            var path = Path.GetFullPath(Path.Combine(current.FullName, normalized));
            var parent = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(parent) && Directory.Exists(parent))
            {
                return path;
            }
            current = current.Parent;
        }

        return Path.GetFullPath(Path.Combine(Path.GetFullPath(contentRoot), normalized));
    }

    /// <summary>拼接生产模型下载地址（仅允许白名单文件名）。</summary>
    /// <param name="baseUrl">生产模型服务基础地址。</param>
    /// <param name="fileName">模型文件名。</param>
    /// <returns>下载地址；未配置或文件名非法时返回 null。</returns>
    public static string? BuildSourceUrl(string? baseUrl, string fileName)
    {
        if (string.IsNullOrWhiteSpace(baseUrl) || !IsAllowedFileName(fileName))
        {
            return null;
        }

        return baseUrl.Trim().TrimEnd('/') + "/" + Uri.EscapeDataString(fileName);
    }

    /// <summary>
    /// 获取模型写入目录列表：固定目录 + 存在的 dist 镜像目录（使静态站点与后端接口同步更新）。
    /// </summary>
    /// <param name="configuredPath">配置路径。</param>
    /// <param name="contentRoot">内容根目录。</param>
    /// <returns>去重后的绝对目录列表。</returns>
    public static IReadOnlyList<string> GetWriteDirectories(string? configuredPath, string contentRoot)
    {
        var result = new List<string>();
        var primary = ResolveDirectory(configuredPath, contentRoot);
        if (primary is not null)
        {
            result.Add(primary);
        }

        // 若前端已构建 dist，则同步镜像一份，保证静态部署读取到最新模型
        var current = new DirectoryInfo(contentRoot);
        while (current is not null)
        {
            var candidate = Path.GetFullPath(Path.Combine(current.FullName,
                "web", "StockYardWeb", "dist", "storagemodels"));
            if (Directory.Exists(candidate) &&
                !result.Any(p => string.Equals(p, candidate, StringComparison.OrdinalIgnoreCase)))
            {
                result.Add(candidate);
                break;
            }
            current = current.Parent;
        }

        return result;
    }

    /// <summary>原子写入 GLB 到指定目录（先写临时文件再替换，避免半截文件被页面读到）。</summary>
    /// <param name="directory">目标目录。</param>
    /// <param name="fileName">白名单文件名。</param>
    /// <param name="content">GLB 字节内容。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>写入的完整路径。</returns>
    public static async Task<string> AtomicWriteAsync(
        string directory,
        string fileName,
        byte[] content,
        CancellationToken cancellationToken = default)
    {
        if (!IsAllowedFileName(fileName))
        {
            throw new ArgumentException("模型文件名不在允许列表中", nameof(fileName));
        }

        Directory.CreateDirectory(directory);
        var target = Path.GetFullPath(Path.Combine(directory, fileName));
        var temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllBytesAsync(temp, content, cancellationToken);
            File.Move(temp, target, overwrite: true);
            return target;
        }
        finally
        {
            if (File.Exists(temp))
            {
                File.Delete(temp);
            }
        }
    }

    /// <summary>校验字节流是否为合法 GLB（glTF 2.0 二进制头：magic='glTF', version=2, length 匹配）。</summary>
    /// <param name="content">文件内容。</param>
    /// <returns>(是否合法, 错误说明)。</returns>
    public static (bool Valid, string? Error) ValidateGlb(byte[] content)
    {
        if (content is null || content.Length < 20)
        {
            return (false, "文件过小，不是有效的 GLB 模型");
        }

        var magic = Encoding.ASCII.GetString(content, 0, 4);
        if (magic != "glTF")
        {
            return (false, "GLB 文件头 magic 不是 'glTF'");
        }

        var version = BitConverter.ToUInt32(content, 4);
        if (version != 2)
        {
            return (false, $"不支持的 glTF 版本：{version}");
        }

        var declaredLength = BitConverter.ToUInt32(content, 8);
        if (declaredLength > content.Length)
        {
            return (false, "GLB 声明长度超过实际文件大小");
        }

        return (true, null);
    }
}
