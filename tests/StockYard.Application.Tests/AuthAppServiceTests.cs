using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StockYard.Application.Interfaces;
using StockYard.Application.Options;
using StockYard.Application.Services;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Shared;
using Xunit;

namespace StockYard.Application.Tests;

/// <summary>
/// 认证服务测试。
/// </summary>
/// <remarks>
/// 覆盖登录的核心安全语义：密码校验、账号枚举防护、失败锁定、令牌签发、密码修改。
/// </remarks>
public class AuthAppServiceTests
{
    private const string ValidPassword = "Stock@2026";
    private const string OtherPassword = "Wrong@2026";

    private static AuthAppService CreateService(InMemoryUserRepository repo, AuthOptions? authOptions = null)
    {
        var jwt = Microsoft.Extensions.Options.Options.Create(new JwtOptions
        {
            Key = "单元测试专用密钥_长度必须超过32位_用于签发测试令牌_ABCDEFGH",
            Issuer = "StockYard",
            Audience = "StockYardClient",
            ExpireMinutes = 60
        });

        var auth = Microsoft.Extensions.Options.Options.Create(authOptions ?? new AuthOptions
        {
            MaxLoginFailures = 5,
            LockoutMinutes = 15,
            MinPasswordLength = 6,
            BcryptWorkFactor = 4 // 测试用低 work factor，加速
        });

        return new AuthAppService(repo, jwt, auth, NullLogger<AuthAppService>.Instance);
    }

    [Fact]
    public async Task Login_正确密码_签发令牌并返回用户信息()
    {
        var repo = new InMemoryUserRepository();
        await repo.AddAsync(new SysUser("u1001", "张三", BCrypt.Net.BCrypt.HashPassword(ValidPassword, 4), JobRole.Scheduler));

        var result = await CreateService(repo).LoginAsync(
            new LoginRequestDto { UserName = "u1001", Password = ValidPassword });

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.False(string.IsNullOrWhiteSpace(result.Data!.Token));
        Assert.Equal("u1001", result.Data.User.UserName);
        Assert.Equal("张三", result.Data.User.RealName);
        Assert.Equal(JobRole.Scheduler, result.Data.User.Role);
        Assert.Equal("调度员", result.Data.User.RoleName);
    }

    [Fact]
    public async Task Login_密码错误_返回未授权且不泄露账号是否存在()
    {
        var repo = new InMemoryUserRepository();
        await repo.AddAsync(new SysUser("u1001", "张三", BCrypt.Net.BCrypt.HashPassword(ValidPassword, 4), JobRole.Scheduler));

        var result = await CreateService(repo).LoginAsync(
            new LoginRequestDto { UserName = "u1001", Password = OtherPassword });

        Assert.False(result.Success);
        Assert.Equal(ApiErrorCodes.Unauthorized, result.Code);
        Assert.Equal("账号或密码错误", result.Message);
    }

    [Fact]
    public async Task Login_账号不存在_返回与密码错误完全相同的提示()
    {
        // 关键安全语义：不区分"账号不存在"与"密码错误"，避免被枚举有效账号。
        var repo = new InMemoryUserRepository();
        await repo.AddAsync(new SysUser("u1001", "张三", BCrypt.Net.BCrypt.HashPassword(ValidPassword, 4), JobRole.Scheduler));

        var svc = CreateService(repo);

        var wrongPwd = await svc.LoginAsync(new LoginRequestDto { UserName = "u1001", Password = OtherPassword });
        var noUser = await svc.LoginAsync(new LoginRequestDto { UserName = "nobody", Password = OtherPassword });

        Assert.Equal(wrongPwd.Code, noUser.Code);
        Assert.Equal(wrongPwd.Message, noUser.Message);
    }

    [Fact]
    public async Task Login_连续失败达阈值_账号被锁定()
    {
        var repo = new InMemoryUserRepository();
        await repo.AddAsync(new SysUser("u1001", "张三", BCrypt.Net.BCrypt.HashPassword(ValidPassword, 4), JobRole.Scheduler));

        var svc = CreateService(repo, new AuthOptions
        {
            MaxLoginFailures = 3,
            LockoutMinutes = 15,
            MinPasswordLength = 6,
            BcryptWorkFactor = 4
        });

        for (var i = 0; i < 3; i++)
        {
            await svc.LoginAsync(new LoginRequestDto { UserName = "u1001", Password = OtherPassword });
        }

        // 锁定后即使密码正确也应被拒
        var result = await svc.LoginAsync(new LoginRequestDto { UserName = "u1001", Password = ValidPassword });

        Assert.False(result.Success);
        Assert.Equal(ApiErrorCodes.Forbidden, result.Code);
        Assert.Contains("锁定", result.Message);
    }

    [Fact]
    public async Task Login_账号停用_拒绝登录()
    {
        var repo = new InMemoryUserRepository();
        var user = new SysUser("u1001", "张三", BCrypt.Net.BCrypt.HashPassword(ValidPassword, 4), JobRole.Scheduler);
        user.SetEnabled(false);
        await repo.AddAsync(user);

        var result = await CreateService(repo).LoginAsync(
            new LoginRequestDto { UserName = "u1001", Password = ValidPassword });

        Assert.False(result.Success);
        Assert.Equal(ApiErrorCodes.Forbidden, result.Code);
    }

    [Fact]
    public async Task Login_账号或密码为空_返回缺少必填字段()
    {
        var result = await CreateService(new InMemoryUserRepository()).LoginAsync(
            new LoginRequestDto { UserName = "", Password = "" });

        Assert.False(result.Success);
        Assert.Equal(ApiErrorCodes.MissingRequiredField, result.Code);
    }

    [Fact]
    public async Task ChangePassword_原密码正确_密码更新成功()
    {
        var repo = new InMemoryUserRepository();
        var user = new SysUser("u1001", "张三", BCrypt.Net.BCrypt.HashPassword(ValidPassword, 4), JobRole.Scheduler);
        await repo.AddAsync(user);

        var result = await CreateService(repo).ChangePasswordAsync(user.Id,
            new ChangePasswordRequestDto { OldPassword = ValidPassword, NewPassword = "NewPass@2026" });

        Assert.True(result.Success);
        // 用新密码应能登录
        var login = await CreateService(repo).LoginAsync(
            new LoginRequestDto { UserName = "u1001", Password = "NewPass@2026" });
        Assert.True(login.Success);
    }

    [Fact]
    public async Task ChangePassword_原密码错误_拒绝修改()
    {
        var repo = new InMemoryUserRepository();
        var user = new SysUser("u1001", "张三", BCrypt.Net.BCrypt.HashPassword(ValidPassword, 4), JobRole.Scheduler);
        await repo.AddAsync(user);

        var result = await CreateService(repo).ChangePasswordAsync(user.Id,
            new ChangePasswordRequestDto { OldPassword = OtherPassword, NewPassword = "NewPass@2026" });

        Assert.False(result.Success);
        Assert.Equal(ApiErrorCodes.Unauthorized, result.Code);
    }

    [Fact]
    public async Task ChangePassword_新密码过短_拒绝修改()
    {
        var repo = new InMemoryUserRepository();
        var user = new SysUser("u1001", "张三", BCrypt.Net.BCrypt.HashPassword(ValidPassword, 4), JobRole.Scheduler);
        await repo.AddAsync(user);

        var result = await CreateService(repo).ChangePasswordAsync(user.Id,
            new ChangePasswordRequestDto { OldPassword = ValidPassword, NewPassword = "123" });

        Assert.False(result.Success);
        Assert.Equal(ApiErrorCodes.ValidationFailed, result.Code);
    }

    [Fact]
    public async Task ChangePassword_新旧密码相同_拒绝修改()
    {
        var repo = new InMemoryUserRepository();
        var user = new SysUser("u1001", "张三", BCrypt.Net.BCrypt.HashPassword(ValidPassword, 4), JobRole.Scheduler);
        await repo.AddAsync(user);

        var result = await CreateService(repo).ChangePasswordAsync(user.Id,
            new ChangePasswordRequestDto { OldPassword = ValidPassword, NewPassword = ValidPassword });

        Assert.False(result.Success);
        Assert.Equal(ApiErrorCodes.ValidationFailed, result.Code);
    }

    [Theory]
    [InlineData(JobRole.Scheduler)]
    [InlineData(JobRole.Inventory)]
    [InlineData(JobRole.Operator)]
    [InlineData(JobRole.Reporter)]
    public async Task ChangePassword_岗位1到4_允许修改(JobRole role)
    {
        var repo = new InMemoryUserRepository();
        var user = new SysUser("u1001", "张三", BCrypt.Net.BCrypt.HashPassword(ValidPassword, 4), role);
        await repo.AddAsync(user);

        var result = await CreateService(repo).ChangePasswordAsync(user.Id,
            new ChangePasswordRequestDto { OldPassword = ValidPassword, NewPassword = "NewPass@2026" });

        Assert.True(result.Success);
    }

    [Theory]
    [InlineData(JobRole.Administrator)]
    [InlineData(JobRole.ThirdPartyReadOnly)]
    [InlineData(JobRole.ThirdParty)]
    public async Task ChangePassword_非岗位1到4_拒绝修改(JobRole role)
    {
        var repo = new InMemoryUserRepository();
        var user = new SysUser("admin", "管理员", BCrypt.Net.BCrypt.HashPassword(ValidPassword, 4), role);
        await repo.AddAsync(user);

        var result = await CreateService(repo).ChangePasswordAsync(user.Id,
            new ChangePasswordRequestDto { OldPassword = ValidPassword, NewPassword = "NewPass@2026" });

        Assert.False(result.Success);
        Assert.Equal(ApiErrorCodes.Forbidden, result.Code);
        // 密码必须保持原样
        Assert.True(BCrypt.Net.BCrypt.Verify(ValidPassword, user.PasswordHash));
    }

    private static async Task<long> SeedAdminAsync(InMemoryUserRepository repo)
    {
        var admin = new SysUser("admin", "系统管理员", BCrypt.Net.BCrypt.HashPassword(ValidPassword, 4), JobRole.Administrator);
        await repo.AddAsync(admin);
        return admin.Id;
    }

    [Theory]
    [InlineData(JobRole.Scheduler, "调度员")]
    [InlineData(JobRole.Inventory, "库存分析员")]
    [InlineData(JobRole.Operator, "标定操作员")]
    [InlineData(JobRole.Reporter, "报表员")]
    public async Task CreateAccount_管理员创建岗位1到4_创建成功并可用新密码登录(JobRole role, string roleName)
    {
        var repo = new InMemoryUserRepository();
        var adminId = await SeedAdminAsync(repo);
        var svc = CreateService(repo);

        var result = await svc.CreateAccountAsync(adminId, new CreateAccountRequestDto
        {
            UserName = " u2001 ",
            RealName = " 新同事 ",
            Password = "NewPass@2026",
            Role = role,
            Shift = " 甲班 "
        });

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("u2001", result.Data!.UserName);
        Assert.Equal("新同事", result.Data.RealName);
        Assert.Equal(role, result.Data.Role);
        Assert.Equal(roleName, result.Data.RoleName);
        Assert.Equal("甲班", result.Data.Shift);

        var login = await svc.LoginAsync(new LoginRequestDto { UserName = "u2001", Password = "NewPass@2026" });
        Assert.True(login.Success);
        Assert.NotNull(login.Data);
        Assert.Equal(role, login.Data!.User.Role);
    }

    [Theory]
    [InlineData(JobRole.Administrator)]
    [InlineData(JobRole.ThirdPartyReadOnly)]
    [InlineData(JobRole.ThirdParty)]
    [InlineData((JobRole)99)]
    public async Task CreateAccount_非1到4岗位_拒绝创建(JobRole role)
    {
        var repo = new InMemoryUserRepository();
        var adminId = await SeedAdminAsync(repo);
        var result = await CreateService(repo).CreateAccountAsync(adminId, new CreateAccountRequestDto
        {
            UserName = "u2001",
            RealName = "新同事",
            Password = "NewPass@2026",
            Role = role
        });

        Assert.False(result.Success);
        Assert.Equal(ApiErrorCodes.ValidationFailed, result.Code);
        Assert.Single(await repo.ListAsync()); // 仅种子管理员，未新增账号
    }

    [Fact]
    public async Task CreateAccount_账号已存在_返回冲突()
    {
        var repo = new InMemoryUserRepository();
        await repo.AddAsync(new SysUser("u1001", "张三", BCrypt.Net.BCrypt.HashPassword(ValidPassword, 4), JobRole.Scheduler));
        var adminId = await SeedAdminAsync(repo);

        var result = await CreateService(repo).CreateAccountAsync(adminId, new CreateAccountRequestDto
        {
            UserName = "u1001",
            RealName = "重名",
            Password = "NewPass@2026",
            Role = JobRole.Inventory
        });

        Assert.False(result.Success);
        Assert.Equal(ApiErrorCodes.Conflict, result.Code);
    }

    [Fact]
    public async Task CreateAccount_缺少必填或密码过短或api_partner_拒绝创建()
    {
        var repo = new InMemoryUserRepository();
        var adminId = await SeedAdminAsync(repo);
        var svc = CreateService(repo);

        var missing = await svc.CreateAccountAsync(adminId, new CreateAccountRequestDto
        {
            UserName = "u2001", RealName = "", Password = "NewPass@2026", Role = JobRole.Scheduler
        });
        Assert.False(missing.Success);
        Assert.Equal(ApiErrorCodes.MissingRequiredField, missing.Code);

        var shortPwd = await svc.CreateAccountAsync(adminId, new CreateAccountRequestDto
        {
            UserName = "u2001", RealName = "新同事", Password = "123", Role = JobRole.Scheduler
        });
        Assert.False(shortPwd.Success);
        Assert.Equal(ApiErrorCodes.ValidationFailed, shortPwd.Code);

        var partner = await svc.CreateAccountAsync(adminId, new CreateAccountRequestDto
        {
            UserName = "api_partner", RealName = "第三方", Password = "NewPass@2026", Role = JobRole.Operator
        });
        Assert.False(partner.Success);
        Assert.Equal(ApiErrorCodes.Forbidden, partner.Code);
    }

    [Theory]
    [InlineData(JobRole.Scheduler)]
    [InlineData(JobRole.Inventory)]
    [InlineData(JobRole.Operator)]
    [InlineData(JobRole.Reporter)]
    [InlineData(JobRole.ThirdParty)]
    [InlineData(JobRole.ThirdPartyReadOnly)]
    public async Task CreateAccount_非管理员_拒绝创建(JobRole role)
    {
        var repo = new InMemoryUserRepository();
        var hash = BCrypt.Net.BCrypt.HashPassword(ValidPassword, 4);
        var caller = new SysUser("u1001", "张三", hash, role);
        await repo.AddAsync(caller);

        var result = await CreateService(repo).CreateAccountAsync(caller.Id, new CreateAccountRequestDto
        {
            UserName = "u2001",
            RealName = "新同事",
            Password = "NewPass@2026",
            Role = JobRole.Operator
        });

        Assert.False(result.Success);
        Assert.Equal(ApiErrorCodes.Forbidden, result.Code);
        Assert.Single(await repo.ListAsync());
    }

    private static async Task<InMemoryUserRepository> SeedUsersForAdminResetAsync()
    {
        var repo = new InMemoryUserRepository();
        var hash = BCrypt.Net.BCrypt.HashPassword(ValidPassword, 4);
        await repo.AddAsync(new SysUser("admin", "系统管理员", hash, JobRole.Administrator));
        await repo.AddAsync(new SysUser("u1001", "调度员张三", hash, JobRole.Scheduler));
        await repo.AddAsync(new SysUser("u1004", "报表员赵六", hash, JobRole.Reporter));
        await repo.AddAsync(new SysUser("api_partner", "第三方系统接口账号", hash, JobRole.ThirdParty));
        await repo.AddAsync(new SysUser("api_readonly", "第三方只读", hash, JobRole.ThirdPartyReadOnly));
        return repo;
    }

    [Fact]
    public async Task GetManageableUsers_排除第三方账号与api_partner()
    {
        var repo = await SeedUsersForAdminResetAsync();
        var result = await CreateService(repo).GetManageableUsersAsync();

        Assert.True(result.Success);
        var names = result.Data!.Select(u => u.UserName).ToList();
        Assert.Contains("admin", names);
        Assert.Contains("u1001", names);
        Assert.Contains("u1004", names);
        Assert.DoesNotContain("api_partner", names);
        Assert.DoesNotContain("api_readonly", names);
    }

    [Theory]
    [InlineData("u1001")]
    [InlineData("u1004")]
    public async Task AdminResetPassword_重置内部岗位用户_新密码可登录旧密码失效(string targetName)
    {
        var repo = await SeedUsersForAdminResetAsync();
        var admin = (await repo.ListAsync()).First(u => u.UserName == "admin");
        var target = (await repo.ListAsync()).First(u => u.UserName == targetName);
        var svc = CreateService(repo);

        var result = await svc.AdminResetPasswordAsync(admin.Id,
            new AdminResetPasswordRequestDto { UserId = target.Id, NewPassword = "Reset@2026" });

        Assert.True(result.Success);
        Assert.True((await svc.LoginAsync(new LoginRequestDto { UserName = targetName, Password = "Reset@2026" })).Success);
        Assert.False((await svc.LoginAsync(new LoginRequestDto { UserName = targetName, Password = ValidPassword })).Success);
    }

    [Theory]
    [InlineData("api_partner")]
    [InlineData("api_readonly")]
    public async Task AdminResetPassword_第三方账号_拒绝重置(string targetName)
    {
        var repo = await SeedUsersForAdminResetAsync();
        var admin = (await repo.ListAsync()).First(u => u.UserName == "admin");
        var target = (await repo.ListAsync()).First(u => u.UserName == targetName);

        var result = await CreateService(repo).AdminResetPasswordAsync(admin.Id,
            new AdminResetPasswordRequestDto { UserId = target.Id, NewPassword = "Reset@2026" });

        Assert.False(result.Success);
        Assert.Equal(ApiErrorCodes.Forbidden, result.Code);
        Assert.True(BCrypt.Net.BCrypt.Verify(ValidPassword, target.PasswordHash));
    }

    [Fact]
    public async Task AdminResetPassword_非管理员_拒绝重置()
    {
        var repo = await SeedUsersForAdminResetAsync();
        var users = await repo.ListAsync();
        var operatorUser = users.First(u => u.UserName == "u1001");
        var target = users.First(u => u.UserName == "u1004");

        var result = await CreateService(repo).AdminResetPasswordAsync(operatorUser.Id,
            new AdminResetPasswordRequestDto { UserId = target.Id, NewPassword = "Reset@2026" });

        Assert.False(result.Success);
        Assert.Equal(ApiErrorCodes.Forbidden, result.Code);
    }

    [Fact]
    public async Task AdminResetPassword_管理员修改自己密码_新密码可登录旧密码失效()
    {
        var repo = await SeedUsersForAdminResetAsync();
        var admin = (await repo.ListAsync()).First(u => u.UserName == "admin");
        var svc = CreateService(repo);

        var result = await svc.AdminResetPasswordAsync(admin.Id,
            new AdminResetPasswordRequestDto { UserId = admin.Id, NewPassword = "AdminNew@2026" });

        Assert.True(result.Success);
        Assert.True((await svc.LoginAsync(new LoginRequestDto { UserName = "admin", Password = "AdminNew@2026" })).Success);
        Assert.False((await svc.LoginAsync(new LoginRequestDto { UserName = "admin", Password = ValidPassword })).Success);
    }

    [Fact]
    public async Task AdminResetPassword_密码过短或目标不存在_拒绝()
    {
        var repo = await SeedUsersForAdminResetAsync();
        var users = await repo.ListAsync();
        var admin = users.First(u => u.UserName == "admin");
        var target = users.First(u => u.UserName == "u1001");
        var svc = CreateService(repo);

        var shortPwd = await svc.AdminResetPasswordAsync(admin.Id,
            new AdminResetPasswordRequestDto { UserId = target.Id, NewPassword = "123" });
        Assert.False(shortPwd.Success);
        Assert.Equal(ApiErrorCodes.ValidationFailed, shortPwd.Code);

        var missing = await svc.AdminResetPasswordAsync(admin.Id,
            new AdminResetPasswordRequestDto { UserId = 99999, NewPassword = "Reset@2026" });
        Assert.False(missing.Success);
        Assert.Equal(ApiErrorCodes.NotFound, missing.Code);
    }
}

/// <summary>
/// 内存用户仓储（测试替身）。
/// </summary>
internal sealed class InMemoryUserRepository : ISysUserRepository
{
    private readonly List<SysUser> _users = new();

    public Task<SysUser?> GetByUserNameAsync(string userName, CancellationToken cancellationToken = default)
        => Task.FromResult(_users.FirstOrDefault(u => u.UserName == userName));

    public Task<SysUser?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => Task.FromResult(_users.FirstOrDefault(u => u.Id == id));

    public Task<long> AddAsync(SysUser user, CancellationToken cancellationToken = default)
    {
        // 与真实数据库一致：为新实体分配递增主键，否则所有用户 Id 都是 0，
        // 按 Id 查找/比对（如"不能重置自己"）会全部误判。
        var nextId = _users.Count == 0 ? 1L : _users.Max(u => u.Id) + 1;
        typeof(SysUser).GetProperty(nameof(SysUser.Id))!.SetValue(user, nextId);
        _users.Add(user);
        return Task.FromResult(nextId);
    }

    public Task UpdateAsync(SysUser user, CancellationToken cancellationToken = default)
    {
        var idx = _users.FindIndex(u => u.Id == user.Id);
        if (idx >= 0) _users[idx] = user;
        return Task.CompletedTask;
    }

    public Task<List<SysUser>> ListAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(_users.ToList());
}
