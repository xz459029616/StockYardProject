<!--
  作业下发
  下发作业单表单 + 作业单列表（进度、状态流转）
-->
<template>
  <div class="sy-page workorder">
    <div class="sy-page__header">
      <div>
        <div class="sy-page__title">作业下发</div>
        <div class="sy-page__desc">下发装车/倒堆等作业任务，跟踪计划量与实际量</div>
      </div>
      <el-button :loading="loading" @click="load">刷新</el-button>
    </div>

    <el-row :gutter="12">
      <el-col :span="9">
        <el-card shadow="never" class="sy-card">
          <template #header>下发作业单</template>
          <el-form ref="formRef" :model="form" :rules="rules" label-width="110px">
            <el-form-item label="作业类型" prop="workType">
              <el-select v-model="form.workType" placeholder="请选择" class="workorder__full">
                <!--
                  作业类型的值必须是后端 OrderType 枚举的<b>数值</b>。
                  用字符串（'Loading' 等）时后端枚举绑定失败，返回 400，
                  而页面又取不到错误信息，只显示"数据校验未通过"。
                -->
                <el-option label="堆料" :value="OrderType.Stocking" />
                <el-option label="取料" :value="OrderType.Reclaiming" />
                <el-option label="扩堆" :value="OrderType.Expanding" />
                <el-option label="减堆" :value="OrderType.Reducing" />
              </el-select>
            </el-form-item>
            <el-form-item label="目标堆号" prop="pileNo">
              <el-input v-model="form.pileNo" placeholder="请输入堆号" clearable />
            </el-form-item>
            <el-form-item label="物料类型" prop="pileType">
              <el-input v-model="form.pileType" placeholder="请输入物料类型" clearable />
            </el-form-item>
            <el-form-item label="计划量（t）" prop="planTonnage">
              <el-input-number
                v-model="form.planTonnage"
                :min="0"
                :precision="3"
                :step="1"
                controls-position="right"
                class="workorder__full"
              />
            </el-form-item>
            <el-form-item label="作业设备" prop="equipment">
              <el-input v-model="form.equipment" placeholder="如 3# 装载机" clearable />
            </el-form-item>
            <el-form-item label="责任班组" prop="team">
              <el-input v-model="form.team" placeholder="如 甲班" clearable />
            </el-form-item>
            <el-form-item label="备注" prop="remark">
              <el-input v-model="form.remark" type="textarea" :rows="3" placeholder="选填" />
            </el-form-item>
            <el-form-item>
              <el-button type="primary" :loading="submitting" @click="onSubmit">下发</el-button>
              <el-button @click="handleReset">重置</el-button>
            </el-form-item>
          </el-form>
        </el-card>
      </el-col>

      <el-col :span="15">
        <el-card shadow="never" class="sy-card">
          <template #header>
            <div class="workorder__list-header">
              <span>作业单列表</span>
              <el-select
                v-model="query.status"
                placeholder="全部状态"
                clearable
                size="small"
                style="width: 140px"
                @change="handleSearch"
              >
                <!-- 状态值同样必须是数值枚举，字符串会绑定失败 -->
                <el-option label="待执行" :value="WorkOrderStatus.Pending" />
                <el-option label="执行中" :value="WorkOrderStatus.InProgress" />
                <el-option label="已完成" :value="WorkOrderStatus.Completed" />
                <el-option label="已取消" :value="WorkOrderStatus.Cancelled" />
              </el-select>
            </div>
          </template>

          <div v-if="rows.length === 0 && !loading" class="sy-empty">
            <el-icon :size="28"><Tickets /></el-icon>
            <span>暂无作业单</span>
          </div>

          <el-table v-else :data="rows" border stripe v-loading="loading" size="default">
            <el-table-column prop="orderNo" label="单号" min-width="140" fixed />
            <el-table-column prop="workType" label="类型" width="90" />
            <el-table-column prop="pileNo" label="堆号" min-width="110" />
            <el-table-column label="计划/实际" min-width="170">
              <template #default="{ row }">
                {{ formatNumber(row.planTonnage, 0) }} / {{ formatNumber(row.actualTonnage, 0) }} t
              </template>
            </el-table-column>
            <el-table-column prop="equipment" label="设备" min-width="110" />
            <el-table-column prop="team" label="班组" min-width="90" />
            <el-table-column label="状态" width="100" align="center">
              <template #default="{ row }">
                <el-tag :type="statusType(row.status)" size="small">{{ statusLabel(row.status) }}</el-tag>
              </template>
            </el-table-column>

            <!-- S3.2：指令-反馈配对的三项评价指标，只有已配对的行才有值 -->
            <el-table-column label="偏差率" width="100" align="right">
              <template #default="{ row }">
                <span v-if="row.deviationRate !== null && row.deviationRate !== undefined">
                  {{ formatNumber(row.deviationRate, 2) }}%
                </span>
                <span v-else class="sy-text-muted">—</span>
              </template>
            </el-table-column>
            <el-table-column label="响应" width="95" align="right">
              <template #default="{ row }">
                <span v-if="row.responseMinutes !== null && row.responseMinutes !== undefined">
                  {{ row.responseMinutes }} min
                </span>
                <span v-else class="sy-text-muted">—</span>
              </template>
            </el-table-column>
            <el-table-column label="超调" width="100" align="right">
              <template #default="{ row }">
                <span v-if="row.supershootRatio !== null && row.supershootRatio !== undefined">
                  {{ formatNumber(row.supershootRatio * 100, 2) }}%
                </span>
                <span v-else class="sy-text-muted">—</span>
              </template>
            </el-table-column>
            <el-table-column label="偏差原因" min-width="120">
              <template #default="{ row }">
                <span v-if="row.deviationCauseLabel">{{ row.deviationCauseLabel }}</span>
                <span v-else class="sy-text-muted">—</span>
              </template>
            </el-table-column>
            <el-table-column label="配对标定" min-width="140">
              <template #default="{ row }">
                <el-tag v-if="row.pairedCalibVer" size="small" effect="plain">
                  {{ row.pairedCalibVer }}
                </el-tag>
                <span v-else class="sy-text-muted">—</span>
              </template>
            </el-table-column>

            <el-table-column label="操作" width="150" align="center" fixed="right">
              <template #default="{ row }">
                <el-button
                  v-if="row.status === WorkOrderStatus.Pending"
                  link
                  type="primary"
                  size="small"
                  @click="changeStatus(row, 1)"
                >
                  开始作业
                </el-button>
                <el-button
                  v-if="row.status === 1"
                  link
                  type="success"
                  size="small"
                  @click="changeStatus(row, 2)"
                >
                  完工
                </el-button>
                <el-button
                  v-if="row.status !== 2 && row.status !== 3"
                  link
                  type="danger"
                  size="small"
                  @click="changeStatus(row, 3)"
                >
                  取消
                </el-button>
              </template>
            </el-table-column>
          </el-table>

          <el-pagination
            v-if="total > 0"
            class="workorder__pager"
            layout="total, prev, pager, next"
            :total="total"
            :page-size="query.pageSize"
            :current-page="query.page"
            @current-change="handlePageChange"
          />
        </el-card>
      </el-col>
    </el-row>
  </div>
</template>

<script setup lang="ts">
/**
 * 作业下发页
 */
import { onMounted, reactive, ref } from 'vue'
import { ElMessage } from 'element-plus/es/components/message/index'
import type { FormInstance, FormRules } from 'element-plus'
import { fetchWorkOrders, issueWorkOrder, updateWorkOrderStatus } from '@/api/workorder'
import { ApiError } from '@/api/request'
import {
  WorkOrderStatus,
  WorkOrderStatusLabel,
  OrderType,
  type OrderTypeValue
} from '@/types/business'
import type { WorkOrderViewDto } from '@/api/workorder'
import type { LooseRow } from '@/types/api'
import { useUserStore } from '@/stores/user'
import { formatNumber } from '@/utils/format'

const userStore = useUserStore()

/** 表单引用 */
const formRef = ref<FormInstance>()
/** 提交中 */
const submitting = ref(false)
/** 加载中 */
const loading = ref(false)
/** 表格数据 */
const rows = ref<WorkOrderViewDto[]>([])
/** 总数 */
const total = ref(0)

/** 查询条件 */
const query = reactive({
  page: 1,
  pageSize: 20,
  status: '' as number | ''
})

/** 下发表单 */
const form = reactive({
  workType: OrderType.Stocking,
  pileNo: '',
  pileType: '',
  planTonnage: 0,
  equipment: '',
  team: '',
  remark: ''
})

/** 校验规则 */
const rules: FormRules = {
  workType: [{ required: true, message: '请选择作业类型', trigger: 'change' }],
  pileNo: [{ required: true, message: '请输入目标堆号', trigger: 'blur' }],
  pileType: [{ required: true, message: '请输入物料类型', trigger: 'blur' }],
  planTonnage: [
    { required: true, message: '请输入计划量', trigger: 'blur' },
    {
      validator: (_r: unknown, v: number, cb: (e?: Error) => void) => {
        if (v <= 0) cb(new Error('计划量必须大于 0'))
        else cb()
      },
      trigger: 'blur'
    }
  ]
}

/** 加载列表 */
async function load(): Promise<void> {
  loading.value = true
  try {
    const page = await fetchWorkOrders({
      page: query.page,
      pageSize: query.pageSize,
      status: query.status || undefined
    })
    rows.value = page.items ?? []
    total.value = page.total ?? 0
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

/** 翻页 */
function handlePageChange(page: number): void {
  query.page = page
  void load()
}

/** 重置表单 */
function handleReset(): void {
  form.workType = OrderType.Stocking
  form.pileNo = ''
  form.pileType = ''
  form.planTonnage = 0
  form.equipment = ''
  form.team = ''
  form.remark = ''
  formRef.value?.clearValidate()
}

/** 提交下发 */
async function onSubmit(): Promise<void> {
  if (!formRef.value) return
  const valid = await formRef.value.validate().catch(() => false)
  if (!valid) return

  submitting.value = true
  try {
    await issueWorkOrder({
      orderType: form.workType as OrderTypeValue,
      pileNo: form.pileNo,
      machineNo: form.equipment || form.pileType,
      planQty: form.planTonnage,
      issuedBy: userStore.displayName
    })
    ElMessage.success('作业单下发成功')
    handleReset()
    await load()
  } catch (e) {
    ElMessage.error(e instanceof ApiError ? e.message : '作业单下发失败')
  } finally {
    submitting.value = false
  }
}

/** 状态流转（表格行类型为宽松的 Record，此处收窄） */
async function changeStatus(row: LooseRow, status: number): Promise<void> {
  const item = row as unknown as WorkOrderViewDto
  try {
    await updateWorkOrderStatus(item.id, status)
    ElMessage.success(`已更新为「${WorkOrderStatusLabel[status]}」`)
    await load()
  } catch (e) {
    ElMessage.error(e instanceof ApiError ? e.message : '状态更新失败')
  }
}

/** 状态标签色 */
function statusType(status: number): 'info' | 'warning' | 'primary' | 'success' | 'danger' {
  const map: Record<number, 'info' | 'warning' | 'primary' | 'success' | 'danger'> = {
    0: 'warning',
    1: 'primary',
    2: 'success',
    3: 'danger'
  }
  return map[status] ?? 'info'
}

/** 状态文案 */
function statusLabel(status: number): string {
  return WorkOrderStatusLabel[status] ?? '未知'
}

onMounted(() => {
  void load()
})
</script>

<style scoped lang="scss">
.workorder {
  &__full {
    width: 100%;
  }

  &__list-header {
    display: flex;
    align-items: center;
    justify-content: space-between;
  }

  &__pager {
    margin-top: 16px;
    justify-content: flex-end;
  }
}
</style>
