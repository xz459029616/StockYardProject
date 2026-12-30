using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using StockYard.Api.Authorization;
using StockYard.Application.Interfaces;
using StockYard.Application.Options;
using StockYard.Application.SmartOperation;
using StockYard.Shared;

namespace StockYard.Api.Controllers;

/// <summary>
/// 3D 模型固定存储目录的读取与更新接口。
/// </summary>
/// <remarks>
/// <para><c>GET /storagemodels/{fileName}</c> 与前端 Vite public / dist 使用同一路径，
/// 使开发、测试与部署都能从固定目录 <c>web/StockYardWeb/public/storagemodels</c> 加载初始模型。</para>
/// </remarks>
[ApiController]
[Produces("application/json")]
public sealed class SmartModelController : ControllerBase
{
    private readonly IOptions<SmartOperationOptions> _options;
    private readonly IWebHostEnvironment _environment;
    private readonly ISmartModelSyncService _syncService;

    /// <summary>创建控制器。</summary>
    public SmartModelController(
        IOptions<SmartOperationOptions> options,
        IWebHostEnvironment environment,
        ISmartModelSyncService syncService)
    {
        _options = options;
        _environment = environment;
        _syncService = syncService;
    }

    /// <summary>按白名单读取初始 GLB 模型（静态资源，无需鉴权）。</summary>
    /// <param name="fileName">模型文件名，如 A101.glb。</param>
    /// <returns>GLB 二进制流。</returns>
    [AllowAnonymous]
    [HttpGet("/storagemodels/{fileName}")]
    [Produces("model/gltf-binary")]
    public IActionResult GetModel(string fileName)
    {
        if (!SmartModelStorage.IsAllowedFileName(fileName))
        {
            return NotFound();
        }

        var directory = SmartModelStorage.ResolveDirectory(_options.Value.ModelStoragePath, _environment.ContentRootPath);
        if (directory is null)
        {
            return NotFound();
        }

        var path = Path.Combine(directory, fileName);
        if (!System.IO.File.Exists(path))
        {
            return NotFound();
        }

        return PhysicalFile(path, "model/gltf-binary", enableRangeProcessing: true);
    }

    /// <summary>查询固定模型存储目录与初始模型清单。</summary>
    /// <returns>目录路径与文件状态。</returns>
    [Authorize]
    [HttpGet("api/smart-operation/model-storage")]
    public ActionResult<ApiResponse<object>> GetStorageInfo()
    {
        var directory = SmartModelStorage.ResolveDirectory(_options.Value.ModelStoragePath, _environment.ContentRootPath);
        var files = SmartModelStorage.DefaultModels.Select(name =>
        {
            var path = directory is null ? null : Path.Combine(directory, name);
            var exists = path is not null && System.IO.File.Exists(path);
            return new
            {
                fileName = name,
                url = $"/storagemodels/{name}",
                exists,
                bytes = exists ? new FileInfo(path!).Length : 0
            };
        }).ToList();

        return Ok(ApiResponse<object>.Ok(new
        {
            directory,
            configuredPath = _options.Value.ModelStoragePath,
            modelSourceConfigured = !string.IsNullOrWhiteSpace(_options.Value.ModelSourceBaseUrl),
            files
        }));
    }

    /// <summary>
    /// 将生成/下载的新模型原子写入固定存储目录（替代原项目写入 bin/Debug/net8.0/wwwroot/storagemodels 的逻辑）。
    /// </summary>
    /// <param name="fileName">目标模型文件名（限白名单）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>写入结果。</returns>
    [Authorize(Roles = ApiRoles.WorkOrder)]
    [HttpPost("api/smart-operation/model-storage/{fileName}")]
    [RequestSizeLimit(200_000_000)]
    public async Task<ActionResult<ApiResponse<object>>> SaveModel(string fileName, CancellationToken cancellationToken)
    {
        if (!SmartModelStorage.IsAllowedFileName(fileName))
        {
            return BadRequest(ApiResponse<object>.Fail(ApiErrorCodes.ValidationFailed, "模型文件名不在允许列表中"));
        }

        // 兼容原始 GLB 二进制流（application/octet-stream / model/gltf-binary）与 JSON base64 字符串
        byte[] content;
        if (Request.ContentType?.Contains("application/json", StringComparison.OrdinalIgnoreCase) == true)
        {
            using var reader = new StreamReader(Request.Body);
            var raw = (await reader.ReadToEndAsync(cancellationToken)).Trim().Trim('"');
            try
            {
                content = Convert.FromBase64String(raw);
            }
            catch (FormatException)
            {
                return BadRequest(ApiResponse<object>.Fail(ApiErrorCodes.ValidationFailed, "模型内容不是合法的 base64 字符串"));
            }
        }
        else
        {
            using var buffer = new MemoryStream();
            await Request.Body.CopyToAsync(buffer, cancellationToken);
            content = buffer.ToArray();
        }

        var (valid, error) = SmartModelStorage.ValidateGlb(content);
        if (!valid)
        {
            return BadRequest(ApiResponse<object>.Fail(ApiErrorCodes.ValidationFailed, error ?? "GLB 校验失败"));
        }

        var contentRoot = Path.GetFullPath(_environment.ContentRootPath);
        var directories = SmartModelStorage.GetWriteDirectories(_options.Value.ModelStoragePath, contentRoot);
        if (directories.Count == 0)
        {
            var fallback = SmartModelStorage.ResolveWritableDirectory(_options.Value.ModelStoragePath, contentRoot);
            Directory.CreateDirectory(fallback);
            directories = new[] { fallback };
        }

        string? lastPath = null;
        foreach (var directory in directories)
        {
            lastPath = await SmartModelStorage.AtomicWriteAsync(directory, fileName, content, cancellationToken);
        }

        return Ok(ApiResponse<object>.Ok(new { fileName, path = lastPath, bytes = content.Length }, "模型已更新到固定存储目录"));
    }

    /// <summary>立即执行一次生产模型同步（生产接口可用时覆盖当前模型，不可用则沿用初始模型）。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>同步结果。</returns>
    [Authorize(Roles = ApiRoles.WorkOrder)]
    [HttpPost("api/smart-operation/model-storage/sync")]
    public async Task<ActionResult<ApiResponse<SmartModelSyncResultDto>>> SyncProductionModels(CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<SmartModelSyncResultDto>.Ok(await _syncService.SyncAsync(cancellationToken)));
    }
}
