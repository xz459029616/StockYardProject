<!--
  料堆台账列表
  支持关键字 / 料堆类型过滤、分页、查看详情
-->
<template>
  <div class="sy-page pile-list">
    <div class="sy-page__header">
      <div>
        <div class="sy-page__title">料堆台账</div>
        <div class="sy-page__desc">全量料堆的体积、吨位、标定版本与入库状态</div>
      </div>
      <el-button :loading="loading" @click="load">刷新</el-button>
    </div>

    <el-card shadow="never" class="sy-card">
      <el-form :inline="true" class="pile-list__filter">
        <el-form-item label="关键字">
          <el-input
            v-model="query.keyword"
            placeholder="堆号 / 物料"
            clearable
            style="width: 200px"
            @keyup.enter="handleSearch"
            @clear="handleSearch"
          />
        </el-form-item>
        <el-form-item label="料堆类型">
          <el-select v-model="query.pileType" placeholder="全部" clearable style="width: 160px" @change="handleSearch">
            <el-option v-for="t in pileTypes" :key="t" :label="t" :value="t" />
          </el-select>
        </el-form-item>
        <el-form-item>
          <el-button type="primary" @click="handleSearch">查询</el-button>
          <el-button @click="handleReset">重置</el-button>
        </el-form-item>
      </el-form>

      <!-- 空状态占位 -->
      <div v-if="rows.length === 0 && !loading" class="sy-empty">
        <el-icon :size="28"><Files /></el-icon>
        <span>暂无料堆台账数据</span>
      </div>

      <el-table v-else :data="rows" border stripe v-loading="loading">
        <el-table-column prop="pileNo" label="堆号" min-width="130" fixed />
        <el-table-column prop="pileType" label="物料类型" min-width="120" />
        <el-table-column prop="yard" label="料场" min-width="110" />
        <el-table-column label="体积（m³）" min-width="120" align="right">
          <template #default="{ row }">{{ formatNumber(row.volume) }}</template>
        </el-table-column>
        <el-table-column label="吨位（t）" min-width="120" align="right">
          <template #default="{ row }">{{ formatNumber(row.tonnage, 3) }}</template>
        </el-table-column>
        <el-table-column prop="calibVer" label="标定版本" min-width="110" />
        <el-table-column prop="cloudPath" label="点云路径" min-width="180" show-overflow-tooltip />
        <el-table-column label="入库状态" width="100" align="center">
          <template #default="{ row }">
            <el-tag :type="postStatusType(row.postStatus)" size="small">
              {{ postStatusLabel(row.postStatus) }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="更新时间" min-width="160">
          <template #default="{ row }">{{ formatDateTime(row.updatedAt) }}</template>
        </el-table-column>
        <el-table-column label="操作" width="150" align="center" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" size="small" @click="showDetail(row)">详情</el-button>
            <el-button link type="primary" size="small" @click="openEditType(row)">改料种</el-button>
          </template>
        </el-table-column>
      </el-table>

      <el-pagination
        v-if="total > 0"
        class="pile-list__pager"
        layout="total, sizes, prev, pager, next, jumper"
        :total="total"
        :page-size="query.pageSize"
        :current-page="query.page"
        :page-sizes="[10, 20, 50, 100]"
        @current-change="handlePageChange"
        @size-change="handleSizeChange"
      />
    </el-card>

    <!-- 详情抽屉 -->
    <el-drawer v-model="detailVisible" title="料堆详情" size="420px">
      <el-descriptions v-if="current" :column="1" border>
        <el-descriptions-item label="堆号">{{ current.pileNo }}</el-descriptions-item>
        <el-descriptions-item label="物料类型">{{ current.pileType }}</el-descriptions-item>
        <el-descriptions-item label="料场">{{ orDash(current.yard) }}</el-descriptions-item>
        <el-descriptions-item label="体积">{{ formatNumber(current.volume) }} m³</el-descriptions-item>
        <el-descriptions-item label="吨位">{{ formatNumber(current.tonnage, 3) }} t</el-descriptions-item>
        <el-descriptions-item label="标定版本">{{ current.calibVer }}</el-descriptions-item>
        <el-descriptions-item label="点云路径">{{ current.cloudPath }}</el-descriptions-item>
        <el-descriptions-item label="入库状态">
          {{ postStatusLabel(current.postStatus) }}
        </el-descriptions-item>
        <el-descriptions-item label="更新时间">{{ formatDateTime(current.updatedAt) }}</el-descriptions-item>
        <el-descriptions-item label="备注">{{ orDash(current.remark) }}</el-descriptions-item>
      </el-descriptions>
    </el-drawer>

    <!-- 料种补录弹窗：第三方未传料种时显示 UNKNOWN，现场核实后在此补录 -->
    <el-dialog v-model="editTypeVisible" title="补录料种" width="420px" destroy-on-close>
      <div class="pile-list__edit-hint">
        堆号 <strong>{{ editTarget?.pileNo }}</strong> 当前料种为
        <el-tag type="warning" size="small" effect="plain">{{ editTarget?.pileType || 'UNKNOWN' }}</el-tag>
        。补录后看板、报表与双库对比会显示新料种；不影响吨位、体积与标定版本。
      </div>
      <el-form label-width="90px" style="margin-top: 16px">
        <el-form-item label="料种">
          <el-select
            v-model="editTypeValue"
            filterable
            allow-create
            default-first-option
            placeholder="选择或输入料种名称"
            style="width: 100%"
          >
            <el-option v-for="t in knownPileTypes" :key="t" :label="t" :value="t" />
          </el-select>
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="editTypeVisible = false">取消</el-button>
        <el-button type="primary" :loading="editTypeSaving" @click="submitEditType">保存</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
/**
 * 料堆台账列表页
 */
import { computed, onMounted, reactive, ref } from 'vue'
import { ElMessage } from 'element-plus'
import { fetchPileTypes, fetchPiles, updatePileType } from '@/api/pile'
import type { PileDto } from '@/types/business'
import type { LooseRow } from '@/types/api'
import { formatDateTime, formatNumber, orDash } from '@/utils/format'

/** 加载中 */
const loading = ref(false)
/** 表格数据 */
const rows = ref<PileDto[]>([])
/** 总数 */
const total = ref(0)
/** 料堆类型字典 */
const pileTypes = ref<string[]>([])
/** 详情抽屉可见 */
const detailVisible = ref(false)
/** 当前详情 */
const current = ref<PileDto | null>(null)

/** 料种补录弹窗 */
const editTypeVisible = ref(false)
const editTypeSaving = ref(false)
const editTarget = ref<PileDto | null>(null)
const editTypeValue = ref('')
/** 可选料种（已知料种 + 常用，不含 UNKNOWN）；下拉支持直接输入新料种 */
const knownPileTypes = computed(() =>
  Array.from(new Set([
    ...pileTypes.value.filter((t) => t && t.toUpperCase() !== 'UNKNOWN'),
    '铁矿粉', '球团矿', '烧结矿', '返矿', '焦炭', '煤', '辅料'
  ]))
)

/** 查询条件 */
const query = reactive({
  page: 1,
  pageSize: 20,
  keyword: '',
  pileType: ''
})

/** 加载列表 */
async function load(): Promise<void> {
  loading.value = true
  try {
    const list: PileDto[] = await fetchPiles({ ...query })
    rows.value = list ?? []
    total.value = list?.length ?? 0
  } catch {
    rows.value = []
    total.value = 0
  } finally {
    loading.value = false
  }
}

/** 查询 */
function handleSearch(): void {
  query.page = 1
  void load()
}

/** 重置条件 */
function handleReset(): void {
  query.keyword = ''
  query.pileType = ''
  query.page = 1
  void load()
}

/** 翻页 */
function handlePageChange(page: number): void {
  query.page = page
  void load()
}

/** 每页条数变化 */
function handleSizeChange(size: number): void {
  query.pageSize = size
  query.page = 1
  void load()
}

/** 打开详情（表格行类型为宽松的 Record，此处收窄） */
function showDetail(row: LooseRow): void {
  current.value = row as unknown as PileDto
  detailVisible.value = true
}

/** 打开料种补录弹窗 */
function openEditType(row: LooseRow): void {
  editTarget.value = row as unknown as PileDto
  const currentType = editTarget.value?.pileType || ''
  editTypeValue.value = currentType.toUpperCase() === 'UNKNOWN' ? '' : currentType
  editTypeVisible.value = true
}

/** 提交料种补录 */
async function submitEditType(): Promise<void> {
  const pileNo = editTarget.value?.pileNo
  const pileType = editTypeValue.value.trim()
  if (!pileNo || !pileType) {
    ElMessage.warning('请填写料种名称')
    return
  }
  if (pileType.toUpperCase() === 'UNKNOWN') {
    ElMessage.warning('料种不能填 UNKNOWN')
    return
  }
  editTypeSaving.value = true
  try {
    await updatePileType(pileNo, pileType)
    ElMessage.success(`${pileNo} 料种已更新为「${pileType}」`)
    editTypeVisible.value = false
    await load()
  } catch (e) {
    ElMessage.error(`更新失败：${e instanceof Error ? e.message : '未知错误'}`)
  } finally {
    editTypeSaving.value = false
  }
}

/** 入库状态标签 */
function postStatusType(status?: string): 'success' | 'warning' | 'danger' | 'info' {
  switch (status) {
    case 'Posted':
      return 'success'
    case 'Pending':
      return 'warning'
    case 'Failed':
      return 'danger'
    default:
      return 'info'
  }
}

/** 入库状态文案 */
function postStatusLabel(status?: string): string {
  switch (status) {
    case 'Posted':
      return '已入库'
    case 'Pending':
      return '入库中'
    case 'Failed':
      return '入库失败'
    case 'NotPosted':
      return '未入库'
    default:
      return '未知'
  }
}

onMounted(async () => {
  await load()
  pileTypes.value = await fetchPileTypes().catch(() => [])
})
</script>

<style scoped lang="scss">
.pile-list {
  &__filter {
    margin-bottom: 4px;
  }

  &__pager {
    margin-top: 16px;
    justify-content: flex-end;
  }

  &__edit-hint {
    font-size: 13px;
    line-height: 1.8;
    color: #606266;
  }
}
</style>
