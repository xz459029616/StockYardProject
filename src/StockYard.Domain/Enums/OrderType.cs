namespace StockYard.Domain.Enums;

/// <summary>
/// 作业指令类型。
/// </summary>
public enum OrderType
{
    /// <summary>堆料：向料堆输送物料。</summary>
    Stocking = 0,

    /// <summary>取料：从料堆取走物料。</summary>
    Reclaiming = 1,

    /// <summary>扩堆：在既有料堆上继续扩大堆型。</summary>
    Expanding = 2,

    /// <summary>减堆：对料堆进行削坡减量。</summary>
    Reducing = 3
}
