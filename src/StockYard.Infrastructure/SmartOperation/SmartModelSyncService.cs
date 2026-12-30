using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StockYard.Application.Interfaces;
using StockYard.Application.Options;
using StockYard.Application.SmartOperation;
using StockYard.Shared;

namespace StockYard.Infrastructure.SmartOperation;

/// <summary>
/// 生产模型同步后台服务：生产模型接口可达时下载最新 GLB 并覆盖固定存储目录，
/// 非生产环境或接口不可达时保留项目自带初始模型，保证页面始终能显示具体模型。
/// </summary>
/// <remarks>
/// <para>下载内容先经过 GLB 头/版本/长度校验，再以临时文件原子替换，
/// 避免接口异常导致已有可用模型被覆盖为损坏文件。</para>
/// </remarks>
public sealed class SmartModelSyncService : BackgroundService, ISmartModelSyncService
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(20) };
    private readonly SemaphoreSlim _syncLock = new(1, 1);
    private readonly IOptions<SmartOperationOptions> _options;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<SmartModelSyncService> _logger;

    /// <summary>创建同步服务。</summary>
    public SmartModelSyncService(
        IOptions<SmartOperationOptions> options,
        IHostEnvironment environment,
        ILogger<SmartModelSyncService> logger)
    {
        _options = options;
        _environment = environment;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var baseUrl = _options.Value.ModelSourceBaseUrl;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            _logger.LogInformation("未配置生产模型下载地址（SmartOperation:ModelSourceBaseUrl），沿用项目自带初始 GLB 模型");
            return;
        }

        var interval = TimeSpan.FromMinutes(Math.Max(1, _options.Value.ModelSyncIntervalMinutes));
        using var timer = new PeriodicTimer(interval);
        do
        {
            try
            {
                var result = await SyncAsync(stoppingToken);
                _logger.LogInformation("生产模型同步完成：更新 {Count} 个，跳过 {Skip} 个，失败 {Fail} 个，说明：{Message}",
                    result.UpdatedFiles.Count, result.SkippedFiles, result.FailedFiles.Count, result.Message);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "生产模型同步异常，保留当前模型文件");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    /// <inheritdoc />
    public async Task<SmartModelSyncResultDto> SyncAsync(CancellationToken cancellationToken = default)
    {
        var result = new SmartModelSyncResultDto();
        var options = _options.Value;
        if (string.IsNullOrWhiteSpace(options.ModelSourceBaseUrl))
        {
            result.Configured = false;
            result.Message = "未配置生产模型地址，沿用项目自带初始模型";
            return result;
        }

        await _syncLock.WaitAsync(cancellationToken);
        try
        {
            result.Configured = true;
            var directories = SmartModelStorage.GetWriteDirectories(
                options.ModelStoragePath, _environment.ContentRootPath);
            if (directories.Count == 0)
            {
                result.Message = "未找到可写的模型存储目录，沿用现有模型";
                return result;
            }

            foreach (var fileName in SmartModelStorage.DefaultModels)
            {
                var url = SmartModelStorage.BuildSourceUrl(options.ModelSourceBaseUrl, fileName);
                if (url is null)
                {
                    continue;
                }

                try
                {
                    using var response = await Client.GetAsync(url, cancellationToken);
                    if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                    {
                        result.SkippedFiles++;
                        continue;
                    }
                    if (!response.IsSuccessStatusCode)
                    {
                        result.FailedFiles[fileName] = $"HTTP {(int)response.StatusCode}";
                        continue;
                    }

                    var content = await response.Content.ReadAsByteArrayAsync(cancellationToken);
                    var (valid, error) = SmartModelStorage.ValidateGlb(content);
                    if (!valid)
                    {
                        result.FailedFiles[fileName] = error ?? "GLB 校验失败";
                        continue;
                    }

                    foreach (var directory in directories)
                    {
                        await SmartModelStorage.AtomicWriteAsync(directory, fileName, content, cancellationToken);
                    }
                    result.UpdatedFiles.Add(fileName);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    result.FailedFiles[fileName] = ex.Message;
                    _logger.LogDebug(ex, "同步生产模型 {FileName} 失败，保留现有文件", fileName);
                }
            }

            result.Message = result.UpdatedFiles.Count > 0
                ? $"已同步 {result.UpdatedFiles.Count} 个生产模型到固定目录"
                : "生产模型接口暂不可用，沿用现有模型";
            return result;
        }
        finally
        {
            _syncLock.Release();
        }
    }

    /// <inheritdoc />
    public override void Dispose()
    {
        _syncLock.Dispose();
        base.Dispose();
    }
}
