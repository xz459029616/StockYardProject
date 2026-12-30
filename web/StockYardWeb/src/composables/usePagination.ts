import { computed, ref, watch } from 'vue'

/**
 * 分页列表的通用状态与加载逻辑。
 *
 * <para>料场系统里台账、对比、作业、交接班等多个页面都是"查询条件 + 分页表格"的结构，
 * 抽成组合式函数后，各页面只需提供一个取数函数。</para>
 *
 * @param fetcher 取数函数，接收页码与每页条数
 * @param defaultPageSize 默认每页条数
 */
export function usePagination<T>(
  fetcher: (params: { page: number; pageSize: number }) => Promise<{ items: T[]; total: number }>,
  defaultPageSize = 20
) {
  /** 当前页码（从 1 开始） */
  const page = ref(1)
  /** 每页条数 */
  const pageSize = ref(defaultPageSize)
  /** 总条数 */
  const total = ref(0)
  /** 当前页数据 */
  const items = ref<T[]>([]) as { value: T[] }
  /** 加载中 */
  const loading = ref(false)
  /** 加载错误 */
  const error = ref('')

  /** 加载当前页 */
  async function load(): Promise<void> {
    loading.value = true
    error.value = ''
    try {
      const result = await fetcher({ page: page.value, pageSize: pageSize.value })
      items.value = result.items ?? []
      total.value = result.total ?? 0
    } catch (e) {
      error.value = e instanceof Error ? e.message : '加载失败'
      items.value = []
      total.value = 0
    } finally {
      loading.value = false
    }
  }

  /** 页码或每页条数变化时自动重载 */
  watch([page, pageSize], () => {
    void load()
  })

  /** 查询条件变化后回到第一页 */
  function reset(): void {
    page.value = 1
  }

  /** 总页数 */
  const totalPages = computed(() =>
    pageSize.value > 0 ? Math.ceil(total.value / pageSize.value) : 0
  )

  return { page, pageSize, total, items, loading, error, load, reset, totalPages }
}
