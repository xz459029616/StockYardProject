/**
 * 类型统一出口。
 *
 * <para><b>约定</b>：业务类型一律从 <c>@/types</c> 导入，不要深入到具体子文件。
 * 这样类型文件可以自由拆分/合并，调用方不受影响。</para>
 *
 * <para>历史上存在多份同名字段不一致的类型文件（如 <c>deviation</c> vs <c>diffQty</c>），
 * 导致前后端反复出现类型不匹配。统一出口 + 单一来源即是对那个问题的根治。</para>
 */
export * from './api'
export * from './auth'
export * from './business'
export * from './analytics'
export * from './intelligence'
