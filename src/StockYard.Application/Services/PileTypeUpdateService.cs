using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 料堆料种维护服务。
/// </summary>
/// <remarks>
/// 第三方标定未传 pileType 时会以 UNKNOWN 建堆，导致看板/报表/双库对比的"物料"列显示 UNKNOWN。
/// 本服务提供人工补录料种的能力，与 StockpileQueryService（只读）职责分离。
/// 只改 pile_type 字段，不动吨位/体积/标定版本，也不改任何标定流水。
/// </remarks>
public sealed class PileTypeUpdateService
{
    private readonly IStockpileRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public PileTypeUpdateService(IStockpileRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// 更新指定料堆的料种。
    /// </summary>
    /// <param name="pileNo">堆号。</param>
    /// <param name="pileType">新料种。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<PileDto>> UpdateAsync(
        string pileNo, string pileType, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(pileNo))
        {
            return Result<PileDto>.Fail(ApiErrorCodes.MissingRequiredField, "堆号不能为空。");
        }

        if (string.IsNullOrWhiteSpace(pileType) ||
            string.Equals(pileType.Trim(), "UNKNOWN", StringComparison.OrdinalIgnoreCase))
        {
            return Result<PileDto>.Fail(ApiErrorCodes.ValidationFailed, "请填写实际料种名称，不能为空或 UNKNOWN。");
        }

        var pile = await _repository.GetByPileNoAsync(pileNo.Trim(), cancellationToken);
        if (pile is null)
        {
            return Result<PileDto>.Fail(ApiErrorCodes.NotFound, $"料堆 {pileNo} 不存在。");
        }

        pile.UpdatePileType(pileType);
        await _repository.UpdateAsync(pile, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<PileDto>.Ok(new PileDto
        {
            PileNo = pile.PileNo,
            PileType = pile.PileType,
            Volume = pile.Volume,
            Tonnage = pile.Tonnage,
            CalibVer = pile.CalibVer,
            CloudPath = pile.CloudPath,
            UpdatedAt = pile.UpdatedAt
        });
    }
}
