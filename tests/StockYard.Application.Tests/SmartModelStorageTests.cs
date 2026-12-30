using System.Text;
using StockYard.Application.SmartOperation;

namespace StockYard.Application.Tests;

/// <summary>
/// 固定模型存储目录解析与 GLB 校验单测。
/// </summary>
public class SmartModelStorageTests
{
    [Theory]
    [InlineData("A101.glb", true)]
    [InlineData("b101.glb", true)]
    [InlineData("E101.glb", true)]
    [InlineData("../A101.glb", false)]
    [InlineData("sub/A101.glb", false)]
    [InlineData("sub\\A101.glb", false)]
    [InlineData("A101.glb.bak", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsAllowedFileName_仅允许初始模型白名单且防路径穿越(string? fileName, bool expected)
    {
        Assert.Equal(expected, SmartModelStorage.IsAllowedFileName(fileName));
    }

    [Fact]
    public void ResolveDirectory_默认配置可从测试输出目录定位到固定模型目录()
    {
        var directory = SmartModelStorage.ResolveDirectory(null, AppContext.BaseDirectory);
        Assert.NotNull(directory);
        Assert.EndsWith(Path.Combine("web", "StockYardWeb", "public", "storagemodels"), directory!);
        Assert.All(SmartModelStorage.DefaultModels, name =>
            Assert.True(File.Exists(Path.Combine(directory!, name)), $"缺少初始模型 {name}"));
    }

    [Fact]
    public void ResolveDirectory_支持绝对路径与不存在的配置()
    {
        var temp = Path.Combine(Path.GetTempPath(), "stockyard-models-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            Assert.Equal(Path.GetFullPath(temp), SmartModelStorage.ResolveDirectory(temp, AppContext.BaseDirectory));
        }
        finally
        {
            Directory.Delete(temp);
        }

        Assert.Null(SmartModelStorage.ResolveDirectory("not-exists-models-dir", AppContext.BaseDirectory));
    }

    [Fact]
    public void ValidateGlb_校验文件头版本与声明长度()
    {
        var valid = CreateGlb(28);
        Assert.True(SmartModelStorage.ValidateGlb(valid).Valid);

        var tooSmall = SmartModelStorage.ValidateGlb(new byte[8]);
        Assert.False(tooSmall.Valid);
        Assert.Contains("过小", tooSmall.Error);

        var badMagic = (byte[])valid.Clone();
        Encoding.ASCII.GetBytes("JUNK").CopyTo(badMagic, 0);
        Assert.Contains("magic", SmartModelStorage.ValidateGlb(badMagic).Error);

        var badVersion = (byte[])valid.Clone();
        BitConverter.GetBytes(1u).CopyTo(badVersion, 4);
        Assert.Contains("版本", SmartModelStorage.ValidateGlb(badVersion).Error);

        var badLength = (byte[])valid.Clone();
        BitConverter.GetBytes(1024u).CopyTo(badLength, 8);
        Assert.Contains("声明长度", SmartModelStorage.ValidateGlb(badLength).Error);
    }

    [Fact]
    public void BuildSourceUrl_仅拼接白名单模型地址()
    {
        Assert.Equal("http://prod/models/A101.glb", SmartModelStorage.BuildSourceUrl("http://prod/models/", "A101.glb"));
        Assert.Equal("http://minio:9000/bucket/B101.glb", SmartModelStorage.BuildSourceUrl("http://minio:9000/bucket", "B101.glb"));
        Assert.Null(SmartModelStorage.BuildSourceUrl("", "A101.glb"));
        Assert.Null(SmartModelStorage.BuildSourceUrl("http://prod/models", "../appsettings.json"));
    }

    [Fact]
    public async Task AtomicWriteAsync_写入并覆盖固定目录中的模型()
    {
        var temp = Path.Combine(Path.GetTempPath(), "stockyard-atomic-" + Guid.NewGuid().ToString("N"));
        try
        {
            var first = CreateGlb(24);
            var second = CreateGlb(40);
            var path = await SmartModelStorage.AtomicWriteAsync(temp, "A101.glb", first);
            Assert.Equal(24, new FileInfo(path).Length);
            path = await SmartModelStorage.AtomicWriteAsync(temp, "A101.glb", second);
            Assert.Equal(40, new FileInfo(path).Length);
            Assert.Empty(Directory.GetFiles(temp, "*.tmp"));
        }
        finally
        {
            if (Directory.Exists(temp)) Directory.Delete(temp, true);
        }
    }

    [Fact]
    public void ResolveWritableDirectory_沿父目录定位固定模型目录()
    {
        var root = Path.Combine(Path.GetTempPath(), "stockyard-resolve-" + Guid.NewGuid().ToString("N"));
        var contentRoot = Path.Combine(root, "src", "StockYard.Api");
        var publicDir = Path.Combine(root, "web", "StockYardWeb", "public");
        try
        {
            Directory.CreateDirectory(contentRoot);
            Directory.CreateDirectory(publicDir);

            var expected = Path.Combine(publicDir, "storagemodels");
            Assert.Equal(expected, SmartModelStorage.ResolveWritableDirectory(
                SmartModelStorage.DefaultRelativePath, contentRoot));

            var absolute = Path.Combine(root, "custom", "models");
            Assert.Equal(absolute, SmartModelStorage.ResolveWritableDirectory(absolute, contentRoot));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    private static byte[] CreateGlb(int length)
    {
        var bytes = new byte[length];
        Encoding.ASCII.GetBytes("glTF").CopyTo(bytes, 0);
        BitConverter.GetBytes(2u).CopyTo(bytes, 4);
        BitConverter.GetBytes((uint)length).CopyTo(bytes, 8);
        return bytes;
    }
}
