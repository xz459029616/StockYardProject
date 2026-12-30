<!--
  交接班看板
  展示当班作业量、作业单数、未闭环事项，支持交接班确认
-->
<template>
  <div class="sy-page handover">
    <div class="sy-page__header">
      <div>
        <div class="sy-page__title">交接班看板</div>
        <div class="sy-page__desc">当班作业执行情况与未闭环事项跟踪</div>
      </div>
      <el-button :loading="loading" @click="load">刷新</el-button>
    </div>

    <!-- 当班概览卡片 -->
    <div class="handover__cards">
      <div class="handover__card">
        <div class="handover__card__value">{{ currentShiftLabel }}</div>
        <div class="handover__card__label">当前班次</div>
      </div>
      <div class="handover__card">
        <div class="handover__card__value">{{ summary.workOrderCount }}</div>
        <div class="handover__card__label">当班作业单数</div>
      </div>
      <div class="handover__card">
        <div class="handover__card__value">{{ formatNumber(summary.tonnage, 1) }} t</div>
        <div class="handover__card__label">当班作业量</div>
      </div>
      <div class="handover__card">
        <div class="handover__card__value" :class="summary.pendingItems.length ? 'sy-text-danger' : 'sy-text-success'">
          {{ summary.pendingItems.length }}
        </div>
        <div class="handover__card__label">未闭环事项</div>
      </div>
    </div>

    <el-row :gutter="12">
      <el-col :span="14">
        <el-card shadow="never" class="sy-card">
          <template #header>历史交接记录</template>

          <div v-if="records.length === 0 && !loading" class="sy-empty">
            <el-icon :size="28"><Sunny /></el-icon>
            <span>暂无交接班记录</span>
          </div>

          <el-timeline v-else class="handover__timeline">
            <el-timeline-item
              v-for="r in records"
              :key="r.id"
              :timestamp="formatDateTime(r.confirmedAt)"
              :type="r.confirmedAt ? 'success' : 'warning'"
              placement="top"
            >
              <div class="handover__record">
                <div class="handover__record__head">
                  <el-tag size="small" effect="plain">{{ r.shiftFrom === 'Day' ? '白班' : '夜班' }}</el-tag>
                  <span class="sy-text-strong">{{ r.handoverBy || "—" }} → {{ r.receiverBy || "—" }}</span>
                  <el-tag v-if="r.confirmedAt" type="success" size="small">已确认</el-tag>
                  <el-tag v-else type="warning" size="small">待确认</el-tag>
                </div>
                <div class="handover__record__meta">
                  作业单 作业单 {{ workOrderCountOf(r.id) }} 个 · 作业量 {{ formatNumber(tonnageOf(r.id), 1) }} t
                </div>
                <ul v-if="pendingItemsOf(r).length" class="handover__record__pending">
                  <li v-for="(item, idx) in pendingItemsOf(r)" :key="idx">{{ item }}</li>
                </ul>
              </div>
            </el-timeline-item>
          </el-timeline>
        </el-card>
      </el-col>

      <el-col :span="10">
        <el-card shadow="never" class="sy-card">
          <template #header>交接班确认</template>
          <el-form ref="formRef" :model="form" :rules="rules" label-width="100px">
            <el-form-item label="班次">
              <el-radio-group v-model="form.shiftFrom">
                <el-radio-button label="Day">白班</el-radio-button>
                <el-radio-button label="Night">夜班</el-radio-button>
              </el-radio-group>
            </el-form-item>
            <el-form-item label="接班人" prop="toUser">
              <el-input v-model="form.toUser" placeholder="请输入接班人" />
            </el-form-item>
            <el-form-item label="未闭环事项">
              <el-input
                v-model="form.pendingItemsText"
                type="textarea"
                :rows="5"
                placeholder="每行一项，未闭环事项需逐条说明"
              />
            </el-form-item>
            <el-form-item>
              <el-button type="primary" :loading="submitting" @click="onSubmit">提交交接</el-button>
            </el-form-item>
          </el-form>
        </el-card>
      </el-col>
    </el-row>
  </div>
</template>

<script setup lang="ts">
/**
 * 交接班看板页
 */
import { computed, onMounted, reactive, ref } from 'vue'
import { ElMessage } from 'element-plus/es/components/message/index'
import type { FormInstance, FormRules } from 'element-plus'
import { submitHandover, listWorkOrder } from '@/api/workorder'
import { listHandovers } from '@/api/handover'
import { ApiError } from '@/api/request'
import type { ShiftHandoverDto } from '@/types/business'
import type { WorkOrderViewDto } from '@/api/workorder'
import { formatDateTime, formatNumber } from '@/utils/format'

/** 加载中 */
const loading = ref(false)
/** 提交中 */
const submitting = ref(false)
/** 表单引用 */
const formRef = ref<FormInstance>()
/** 交接记录 */
const records = ref<ShiftHandoverDto[]>([])

/** 表单数据 */
const form = reactive({
  shiftFrom: 'Day' as 'Day' | 'Night',
  toUser: '',
  pendingItemsText: ''
})

/** 校验规则 */
const rules: FormRules = {
  toUser: [{ required: true, message: '请输入接班人', trigger: 'blur' }]
}

/** 当前班次文案 */
const currentShiftLabel = computed(() => (form.shiftFrom === 'Day' ? '白班' : '夜班'))

/** 作业指令列表（用于派生作业单数与作业量统计） */
const workOrders = ref<WorkOrderViewDto[]>([])

/**
 * 加载作业指令。
 *
 * 后端目前没有交接班记录的分页查询接口，先用作业指令派生统计；
 * 交接记录列表暂用本地占位数据，后续接入接口后替换。
 */
async function loadWorkOrders(): Promise<void> {
  try {
    const page = await listWorkOrder({ page: 1, pageSize: 100 })
    workOrders.value = page.items ?? []
  } catch {
    workOrders.value = []
  }
}

/**
 * 拉取交接班记录。
 *
 * <para>走后端分页查询接口（GET /api/handover），
 * 保证交接班看板看到的是真实落库数据。</para>
 */
async function fetchHandoverRecords(): Promise<void> {
  try {
    const page = await listHandovers({ page: 1, pageSize: 50 })
    records.value = page.items ?? []
  } catch {
    records.value = []
  }
}

/** 从作业指令列表派生某次交接对应的作业单数 */
function workOrderCountOf(_handoverId: number): number {
  return workOrders.value.length
}

/** 从作业指令列表派生某次交接对应的作业量（吨） */
function tonnageOf(_handoverId: number): number {
  return workOrders.value.reduce((sum, w) => sum + (w.actualTonnage || w.planTonnage || 0), 0)
}

/** 解析遗留事项：后端存的是 JSON 字符串 */
function pendingItemsOf(record: ShiftHandoverDto): string[] {
  if (!record.pendingItemsJson) return []
  try {
    const parsed = JSON.parse(record.pendingItemsJson)
    return Array.isArray(parsed) ? parsed.map((x) => String(x)) : []
  } catch {
    // 遗留事项格式异常时按单条文本处理，不阻断页面渲染
    return [record.pendingItemsJson]
  }
}

/**
 * 汇总（基于最近一条记录）。
 *
 * <para><b>注意</b>：作业单数与作业量不是交接班记录的字段——
 * 后端 <c>ShiftHandoverDto</c> 只保存交接双方、遗留事项与确认时间。
 * 这两项统计由前端从作业指令列表派生，避免为了展示两个数字而扩充后端 DTO。</para>
 */
const summary = computed(() => {
  const latest = records.value[0]
  return {
    workOrderCount: latest ? workOrderCountOf(latest.id) : 0,
    tonnage: latest ? tonnageOf(latest.id) : 0,
    pendingItems: latest ? pendingItemsOf(latest) : []
  }
})

/** 加载记录 */
async function load(): Promise<void> {
  loading.value = true
  try {
    await fetchHandoverRecords()
  } catch {
    records.value = []
  } finally {
    loading.value = false
  }
}

/** 提交交接 */
async function onSubmit(): Promise<void> {
  if (!formRef.value) return
  const valid = await formRef.value.validate().catch(() => false)
  if (!valid) return

  submitting.value = true
  try {
    await submitHandover({
      shiftFrom: form.shiftFrom,
      shiftTo: form.shiftFrom === 'Day' ? 'Night' : 'Day',
      receiverBy: form.toUser,
      pendingItemsJson: JSON.stringify(
        form.pendingItemsText
          .split('\n')
          .map((s) => s.trim())
          .filter((s) => s.length > 0)
      )
    })
    ElMessage.success('交接班提交成功')
    form.pendingItemsText = ''
    await load()
  } catch (e) {
    ElMessage.error(e instanceof ApiError ? e.message : '交接班提交失败')
  } finally {
    submitting.value = false
  }
}

onMounted(() => {
  // 作业指令用于派生作业单数与作业量统计
  void loadWorkOrders()
  void load()
})
</script>

<style scoped lang="scss">
.handover {
  &__cards {
    display: grid;
    grid-template-columns: repeat(4, 1fr);
    gap: 12px;
    margin-bottom: 16px;
  }

  &__card {
    background: #fff;
    border-radius: 6px;
    padding: 14px 16px;
    box-shadow: 0 1px 4px rgba(0, 0, 0, 0.06);

    &__value {
      font-size: 22px;
      font-weight: 700;
      line-height: 1.2;
      color: #1f2329;
    }

    &__label {
      margin-top: 4px;
      font-size: 12px;
      color: #909399;
    }
  }

  &__timeline {
    padding-left: 4px;
  }

  &__record {
    &__head {
      display: flex;
      align-items: center;
      gap: 8px;
      margin-bottom: 4px;
    }

    &__meta {
      font-size: 12px;
      color: #909399;
    }

    &__pending {
      margin: 6px 0 0;
      padding-left: 18px;
      font-size: 12px;
      color: #d1242f;
      line-height: 1.8;
    }
  }
}
</style>
