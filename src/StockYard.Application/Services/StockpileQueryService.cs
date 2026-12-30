using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 料堆台账查询服务（A2）。
/// </summary>
/// <remarks>
/// <para><strong>为什么单独成服务？</strong>标定写入与台账读取的职责不同：写入要保证"只增不改"的事务语义，
/// 读取则要提供带版本号的追溯信息。分离后，读取路径不会意外引入写操作。</para>
/// <para><strong>追溯要求</strong>：返回的每一条料堆记录都必须携带 <c>CalibVer</c>（标定版本号），
/// 前端据此展示"本数据基于哪次标定"，这是数字与实物对不上时的唯一追溯依据。</para>
/// </remarks>
public sealed class StockpileQueryService
{
    private readonly IStockpileRepository _repository;

    /// <summary>构造台账查询服务。</summary>
    /// <param name="repository">料堆仓储。</param>
    public StockpileQueryService(IStockpileRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// 查询料堆当前状态列表。
    /// </summary>
    /// <param name="pileNo">堆号，为空表示不过滤。</param>
    /// <param name="pileType">料种，为空表示不过滤。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>料堆当前状态列表。</returns>
    public async Task<IReadOnlyList<PileDto>> ListAsync(
        string? pileNo,
        string? pileType,
        CancellationToken cancellationToken = default)
    {
        var piles = await _repository.ListAsync(cancellationToken);

        var query = piles.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(pileNo))
        {
            query = query.Where(p => string.Equals(p.PileNo, pileNo, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(pileType))
        {
            query = query.Where(p => string.Equals(p.PileType, pileType, StringComparison.OrdinalIgnoreCase));
        }

        return query
            .OrderBy(p => p.PileNo, StringComparer.Ordinal)
            .Select(ToDto)
            .ToList();
    }

    /// <summary>
    /// 按堆号查询单个料堆。
    /// </summary>
    /// <param name="pileNo">堆号。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>料堆 DTO；不存在时返回 <c>null</c>。</returns>
    public async Task<PileDto?> GetAsync(string pileNo, CancellationToken cancellationToken = default)
    {
        var pile = await _repository.GetByPileNoAsync(pileNo, cancellationToken);
        return pile is null ? null : ToDto(pile);
    }

    private static PileDto ToDto(Pile pile) => new()
    {
        PileNo = pile.PileNo,
        PileType = pile.PileType ?? string.Empty,
        Volume = pile.Volume,
        Tonnage = pile.Tonnage,
        CalibVer = pile.CalibVer ?? string.Empty,
        CloudPath = pile.CloudPath,
        UpdatedAt = pile.UpdatedAt
    };
}
