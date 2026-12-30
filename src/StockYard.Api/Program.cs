using System.Text.Json;
using System.Reflection;
using System.Threading.Tasks;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Events;
using StockYard.Api.Hubs;
using StockYard.Api.Middlewares;
using StockYard.Application.Options;
using StockYard.Application.Services;
using StockYard.Infrastructure;
using StockYard.Shared;

namespace StockYard.Api;

/// <summary>
/// 应用入口。配置日志、认证、授权、Swagger、SignalR、Hangfire 调度与中间件管道。
/// </summary>
public static class Program
{
    /// <summary>应用主入口。</summary>
    public static async Task Main(string[] args)
    {
        // ---------- 1. Serilog 全局日志 ----------
        // 日志早于 DI 容器建立，可保证启动期异常也能落盘。
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Application", "StockYard.Api")
            .WriteTo.Console()
            .WriteTo.File(
                path: "logs/stockyard-.log",
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {TraceId} {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        try
        {
            Log.Information("智能料场系统启动中……");
            var builder = WebApplication.CreateBuilder(args);
            builder.Host.UseSerilog();

            // ---------- 2. 配置与选项 ----------
            builder.Services.AddStockYardInfrastructure(builder.Configuration);
            builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
            builder.Services.Configure<AuthOptions>(builder.Configuration.GetSection(AuthOptions.SectionName));

            // ---------- 3. 控制器与 SignalR ----------
            // 与异常中间件共用同一份序列化选项，
    // 否则异常路径返回 PascalCase、正常路径返回 camelCase，
    // 前端按 'code' in body 判断成败就会在异常时失效。
    builder.Services.AddControllers()
        .AddJsonOptions(options =>
        {
            var shared = StockYard.Shared.ApiJsonOptions.Default;
            options.JsonSerializerOptions.PropertyNamingPolicy = shared.PropertyNamingPolicy;
            options.JsonSerializerOptions.PropertyNameCaseInsensitive = shared.PropertyNameCaseInsensitive;
            options.JsonSerializerOptions.DefaultIgnoreCondition = shared.DefaultIgnoreCondition;
            foreach (var converter in shared.Converters)
            {
                options.JsonSerializerOptions.Converters.Add(converter);
            }
        });
            builder.Services.AddSignalR()
                .AddJsonProtocol(o => o.PayloadSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);

            // Swagger 文档：必须与 UseSwagger/UseSwaggerUI 成对注册，
            // 否则 SwaggerMiddleware 找不到 ISwaggerProvider 会导致所有请求 500。
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
                {
                    Title = "智能料场系统 API",
                    Version = "v1",
                    Description = "料场台账、双库对比、防混料、作业指令与物料预警接口"
                });

                var xmlPath = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
                if (File.Exists(xmlPath))
                {
                    options.IncludeXmlComments(xmlPath);
                }

                // JWT Bearer 安全定义：让 Swagger UI 出现 Authorize 按钮/锁图标。
                // scheme 名 "Bearer" 必须与 wwwroot/swagger-ui-token.js 里 authorize() 的 key 一致，
                // 否则顶部令牌输入框调用 authorize 会静默失败（看着填了，请求仍是 401）。
                options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = Microsoft.OpenApi.Models.ParameterLocation.Header,
                    Description = " JWT 令牌。可在下方「JWT 令牌」输入框粘贴登录返回的 data.token 后点「应用」；也可直接在此输入（不含 Bearer 前缀）。"
                });

                // 全局安全要求：所有接口默认带锁。登录接口用 [AllowAnonymous] 标记，
                // Swagger 的 Try it out 仍可不填 token 直接调用（服务端不校验）。
                options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
                {
                    {
                        new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                        {
                            Reference = new Microsoft.OpenApi.Models.OpenApiReference
                            {
                                Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        Array.Empty<string>()
                    }
                });
            });

            // ---------- 4. 认证与授权 ----------
            // JWT 密钥与有效期从配置读取，缺失时给出明确提示而不是静默使用弱默认值。
            var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
            var jwtKey = jwtSection["Key"];
            if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
            {
                throw new InvalidOperationException(
                    "JWT 密钥未配置或长度不足 32 位。请在 appsettings.json 的 Jwt:Key 中设置足够强度的密钥。");
            }

            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwtSection["Issuer"],
                        ValidAudience = jwtSection["Audience"],
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                        // 允许 5 分钟时钟漂移，避免服务器间微小时间差导致误判过期。
                        ClockSkew = TimeSpan.FromMinutes(5)
                    };

                    // SignalR 的 WebSocket 握手无法自定义请求头，只能把令牌放在
                    // query 的 access_token 里。而 JwtBearer 默认只读 Authorization 头，
                    // 于是握手会返回 401 —— 表现为"物料预警实时推送连不上"。
                    // 这里补上从 query 取令牌的逻辑。
                    options.Events = new JwtBearerEvents
                    {
                        // 认证失败（401）与授权失败（403）由 ASP.NET 内置处理器返回，
                        // <b>不经过</b> ExceptionMiddleware，因此响应体不是统一信封。
                        // 前端按 'code' in body 判断成败就会失效——
                        // 表现为"服务端拒绝了，前端却当成成功但数据为空"。
                        // 这里补上统一格式。
                        OnChallenge = async context =>
                        {
                            context.HandleResponse();
                            if (context.Response.HasStarted)
                            {
                                return;
                            }

                            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                            context.Response.ContentType = "application/json; charset=utf-8";
                            context.Response.Headers["X-Retryable"] = "false";

                            var payload = ApiResponse<object>.Fail(
                                ApiErrorCodes.Unauthorized,
                                "登录已失效，请重新登录。");
                            payload.TraceId = context.HttpContext.TraceIdentifier;
                            context.Response.Headers["X-Trace-Id"] = payload.TraceId;

                            await context.Response.WriteAsync(
                                JsonSerializer.Serialize(payload, ApiJsonOptions.Default));
                        },
                        OnForbidden = async context =>
                        {
                            if (context.Response.HasStarted)
                            {
                                return;
                            }

                            context.Response.StatusCode = StatusCodes.Status403Forbidden;
                            context.Response.ContentType = "application/json; charset=utf-8";
                            context.Response.Headers["X-Retryable"] = "false";

                            var payload = ApiResponse<object>.Fail(
                                ApiErrorCodes.Forbidden,
                                "当前岗位无权执行该操作。");
                            payload.TraceId = context.HttpContext.TraceIdentifier;
                            context.Response.Headers["X-Trace-Id"] = payload.TraceId;

                            await context.Response.WriteAsync(
                                JsonSerializer.Serialize(payload, ApiJsonOptions.Default));
                        },
                        OnMessageReceived = context =>
                        {
                            var accessToken = context.Request.Query["access_token"];
                            if (!string.IsNullOrEmpty(accessToken) &&
                                context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                            {
                                context.Token = accessToken;
                            }
                            return Task.CompletedTask;
                        }
                    };
                });
            builder.Services.AddAuthorization();

            // ---------- 5. CORS ----------
            // 允许的前端来源从配置读取，默认放开开发端口。
            const string CorsPolicy = "StockYardCors";
            var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                               ?? new[] { "http://localhost:5173", "http://localhost:4173" };
            builder.Services.AddCors(options => options.AddPolicy(CorsPolicy, policy => policy
                .WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .WithExposedHeaders("X-Trace-Id")
                .AllowCredentials()));

            // ---------- 6. 定时任务 ----------
            // 采用 .NET 8 内置 BackgroundService 而非引入 Hangfire：
            // 本项目的定时任务（每日对比、日报生成、预警巡检）均为简单的周期执行，
            // 用内置定时器即可满足，省去一个外部依赖与其版本兼容问题。
            // 若后续需要可视化调度台、失败重试队列、任务管理界面，再评估引入 Hangfire。
            builder.Services.AddHostedService<StockYard.Api.Jobs.LedgerJobService>();
            builder.Services.AddHostedService<StockYard.Api.Jobs.SmartOperationSignalHostedService>();

            // ---------- 7. 健康检查 ----------
            builder.Services.AddHealthChecks();

            // ---------- 8. 应用服务注册 ----------
            builder.Services.AddScoped<CalibrationAppService>();
            builder.Services.AddScoped<CompareAppService>();
            // 计量秤第二路数据源 + 自动双库对比（P5 / S1.31 / S1.5）。
            builder.Services.AddScoped<MeterStockAppService>();
            builder.Services.AddScoped<AutoCompareAppService>();
            // 标定（存量）+ 皮带秤（增量）双源核对，只读展示用。
            builder.Services.AddScoped<DualSourceInsightService>();
            // 任务表补全：S1.4 异常波动拦截 / S3.3 参数调优台账 / S2.7 扩堆减堆建议。
            builder.Services.AddScoped<CalibrationAnomalyService>();
            builder.Services.AddScoped<TuningRecordService>();
            builder.Services.AddScoped<PileAdviceService>();
            // S2.4 作业进度看板：计划侧 work_plan + 执行侧 work_order 自动配对（含 CR-010 近 7 日趋势）
            builder.Services.AddScoped<WorkProgressService>();
            builder.Services.AddScoped<MixCheckAppService>();
            // S2.1 余料分布报告 + S2.2 豁免次数统计（阈值校准依据）
            builder.Services.AddScoped<MixCheckReportService>();
            // S3.5 岗位工作台：四岗位各看各的，底层同源台账
            builder.Services.AddScoped<WorkbenchService>();
            builder.Services.AddScoped<MaterialAlertAppService>();
            builder.Services.AddScoped<WorkOrderAppService>();
            builder.Services.AddScoped<HandoverAppService>();
            builder.Services.AddScoped<ParamTemplateAppService>();
            builder.Services.AddScoped<StockpileQueryService>();
            builder.Services.AddScoped<PileTypeUpdateService>();
            builder.Services.AddScoped<AuthAppService>();
            // 现阶段补齐的分析类服务（S1.5 / S2.5 / S4.3），只读 MySQL 现有数据。
            builder.Services.AddScoped<CompareAnalyticsService>();
            builder.Services.AddScoped<ReportValidationService>();
            builder.Services.AddScoped<ReportTrendService>();
            // 智能洞察（M2 设备健康 / M3 需求预测 / 统一建议中心）：只读，不写库、不下发指令。
            builder.Services.AddScoped<DeviceHealthService>();
            builder.Services.AddScoped<MaterialForecastService>();
            builder.Services.AddScoped<SmartAdviceService>();
            // 预警与校验参数必须与 appsettings 节绑定，否则 IOptions 只会拿到类默认值。
            builder.Services.Configure<StockYard.Application.Options.MaterialAlertOptions>(
                builder.Configuration.GetSection(StockYard.Application.Options.MaterialAlertOptions.SectionName));
            builder.Services.Configure<StockYard.Application.Options.ReportValidationOptions>(
                builder.Configuration.GetSection(StockYard.Application.Options.ReportValidationOptions.SectionName));
            builder.Services.AddSingleton<StockYard.Infrastructure.Persistence.DevelopmentDatabaseInitializer>();

            var app = builder.Build();

            // ---------- 9. 管道 ----------
            // 顺序很重要：异常在最外层，保证任何异常都能被统一捕获。
            app.UseMiddleware<ExceptionMiddleware>();
            app.UseMiddleware<TraceIdMiddleware>();
            app.UseSerilogRequestLogging();
            // 静态文件中间件：Swagger 顶部令牌输入框脚本 swagger-ui-token.js 位于 wwwroot，
            // 缺少这一行会导致脚本 404——页面能开，但没有地方填 token。
            app.UseStaticFiles();
            app.UseSwagger();
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "智能料场系统 API v1");
                // 顶部常驻 JWT 令牌输入框：第三方联调时不用去找右上角 Authorize 小按钮。
                // 脚本随 API 发布在 wwwroot/swagger-ui-token.js，缺失时 Swagger 仍可用（只是没有便捷输入框）。
                options.InjectJavascript("/swagger-ui-token.js");
                // 令牌持久化由注入脚本自身的 localStorage 逻辑实现（swagger-ui-token.js），
                // 本版本 Swashbuckle 无 PersistAuthorization 属性，不再重复设置。
            });
            app.UseCors(CorsPolicy);
            app.UseAuthentication();
            app.UseAuthorization();
            // 第三方只读账号（role=10）兜底：必须在授权之后，按 HTTP 方法统一拦截写操作，
            // 防止新增写接口漏标 [Authorize(Roles=...)] 时绕过只读承诺。
            app.UseMiddleware<ReadOnlyAccountGuardMiddleware>();

            app.MapControllers();
            app.MapHub<AlertHub>("/hubs/alert");
            app.MapHealthChecks("/health");

            // 开发模式初始化：仅当配置 Database:AutoCreate=true 时执行。
            // 生产环境必须为 false（或不配置），改由 database/deploy.sql 手工建表。
            if (builder.Configuration.GetValue<bool>("Database:AutoCreate"))
            {
                var initializer = app.Services.GetRequiredService<StockYard.Infrastructure.Persistence.DevelopmentDatabaseInitializer>();
                await initializer.InitializeAsync();
            }

            Log.Information("智能料场系统启动完成");
            app.Run();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "应用启动失败");
            throw;
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
}

