import { ref, computed } from 'vue'

/**
 * 表格勾选状态管理。
 *
 * @param rowsRef 数据源（ref 数组）
 */
export function useTableSelection<T extends { id: number | string }>(rowsRef: { value: T[] }) {
  /** 已勾选行的 id 集合 */
  const selectedIds = ref<Set<number | string>>(new Set())

  /** 是否全选 */
  const allSelected = computed(
    () => rowsRef.value.length > 0 && selectedIds.value.size === rowsRef.value.length
  )

  /** 是否部分选中（用于 indeterminate 状态） */
  const indeterminate = computed(
    () => selectedIds.value.size > 0 && !allSelected.value
  )

  /** 已勾选的行对象 */
  const selectedRows = computed(() =>
    rowsRef.value.filter((r) => selectedIds.value.has(r.id))
  )

  /** 切换单行勾选 */
  function toggleRow(row: T): void {
    const next = new Set(selectedIds.value)
    if (next.has(row.id)) {
      next.delete(row.id)
    } else {
      next.add(row.id)
    }
    selectedIds.value = next
  }

  /** 切换全选 */
  function toggleAll(): void {
    selectedIds.value = allSelected.value
      ? new Set()
      : new Set(rowsRef.value.map((r) => r.id))
  }

  /** 清空选择 */
  function clear(): void {
    selectedIds.value = new Set()
  }

  return { selectedIds, selectedRows, allSelected, indeterminate, toggleRow, toggleAll, clear }
}
