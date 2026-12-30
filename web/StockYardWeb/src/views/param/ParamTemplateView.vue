<!--
  作业参数预设模板（S2.6）
  按料堆维护常用作业参数；模板只保存参数，不下发作业指令，调用后仍需人工确认
-->
<template>
  <div class="sy-page param-template">
    <div class="sy-page__header">
      <div>
        <div class="sy-page__title">作业参数预设模板</div>
        <div class="sy-page__desc">按料堆维护常用作业参数，供下发作业单时快速带入</div>
      </div>
      <div>
        <el-button :loading="loading" @click="load">刷新</el-button>
        <el-button type="primary" @click="openCreate">新增模板</el-button>
      </div>
    </div>

    <!-- 顶部约束提示：模板不下发指令、调用后仍需人工确认 -->
    <el-alert
      class="param-template__notice"
      type="warning"
      :closable="false"
      show-icon
      title="模板只保存参数，不会下发作业指令；调用后仍需人工确认"
    />

    <el-card shadow="never" class="sy-card">
      <el-form :inline="true" class="param-template__filter">
        <el-form-item label="料堆号">
          <el-input
            v-model="query.pileNo"
            placeholder="请输入料堆号"
            clearable
            style="width: 200px"
            @keyup.enter="handleSearch"
            @clear="handleSearch"
          />
        </el-form-item>
        <el-form-item>
          <el-button type="primary" @click="handleSearch">查询</el-button>
          <el-button @click="handleReset">重置</el-button>
        </el-form-item>
      </el-form>

      <!-- 空状态占位 -->
      <div v-if="rows.length === 0 && !loading" class="sy-empty">
        <el-icon :size="28"><SetUp /></el-icon>
        <span>暂无参数模板</span>
      </div>

      <el-table v-else :data="rows" border stripe v-loading="loading">
        <el-table-column prop="templateName" label="模板名" min-width="150" show-overflow-tooltip />
        <el-table-column label="料堆号" min-width="130">
          <template #default="{ row }">{{ orDash(row.pileNo) }}</template>
        </el-table-column>
        <el-table-column label="作业类型" min-width="100">
          <template #default="{ row }">{{ paramTemplateOrderTypeLabel(row.orderType) }}</template>
        </el-table-column>
        <el-table-column label="参数 JSON" min-width="220" show-overflow-tooltip>
          <template #default="{ row }">{{ orDash(row.paramsJson) }}</template>
        </el-table-column>
        <el-table-column label="创建人" min-width="110">
          <template #default="{ row }">{{ orDash(row.createdBy) }}</template>
        </el-table-column>
        <el-table-column label="创建时间" min-width="160">
          <template #default="{ row }">{{ formatDateTime(row.createdAt) }}</template>
        </el-table-column>
        <el-table-column label="操作" width="140" align="center" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" size="small" @click="openEdit(row)">编辑</el-button>
            <el-button link type="danger" size="small" @click="onDelete(row)">删除</el-button>
          </template>
        </el-table-column>
      </el-table>

      <el-pagination
        v-if="total > 0"
        class="param-template__pager"
        layout="total, sizes, prev, pager, next, jumper"
        :total="total"
        :page-size="query.pageSize"
        :current-page="query.page"
        :page-sizes="[10, 20, 50, 100]"
        @current-change="handlePageChange"
        @size-change="handleSizeChange"
      />
    </el-card>

    <!-- 新增 / 编辑 -->
    <el-dialog
      v-model="dialogVisible"
      :title="editingId === null ? '新增模板' : '编辑模板'"
      width="560px"
    >
      <el-form ref="formRef" :model="form" :rules="rules" label-width="100px">
        <el-form-item label="模板名" prop="templateName">
          <el-input v-model="form.templateName" placeholder="请输入模板名" maxlength="50" />
        </el-form-item>
        <el-form-item label="料堆号" prop="pileNo">
          <el-input v-model="form.pileNo" placeholder="可留空，表示通用模板" clearable />
        </el-form-item>
        <el-form-item label="作业类型" prop="orderType">
          <el-select v-model="form.orderType" placeholder="请选择作业类型" style="width: 100%">
            <el-option
              v-for="opt in orderTypeOptions"
              :key="opt.value"
              :label="opt.label"
              :value="opt.value"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="参数 JSON" prop="paramsJson">
          <el-input
            v-model="form.paramsJson"
            type="textarea"
            :rows="6"
            placeholder='请输入参数 JSON，例如 {"speed": 1.5, "targetQty": 200}'
          />
        </el-form-item>
        <el-form-item label="创建人" prop="createdBy">
          <el-input v-model="form.createdBy" placeholder="可留空" clearable />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="dialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="submitting" @click="onSubmit">保存</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
/**
 * 作业参数预设模板页
 */
import { onMounted, reactive, ref } from 'vue'
import { ElMessage } from 'element-plus/es/components/message/index'
import type { FormInstance, FormRules } from 'element-plus'
import { OrderType } from '@/types/business'
import {
  PARAM_TEMPLATE_ORDER_TYPE_OPTIONS,
  paramTemplateOrderTypeLabel
} from '@/types/paramTemplate'
import type {
  ParamTemplateDto,
  ParamTemplateFormModel,
  ParamTemplateRequestDto
} from '@/types/paramTemplate'
import {
  listParamTemplates,
  createParamTemplate,
  updateParamTemplate,
  deleteParamTemplate
} from '@/api/paramTemplate'
import { ApiError, confirmDanger } from '@/api/request'
import type { LooseRow } from '@/types/api'
import { formatDateTime, orDash } from '@/utils/format'

/** 加载中 */
const loading = ref(false)
/** 提交中 */
const submitting = ref(false)
/** 弹窗可见 */
const dialogVisible = ref(false)
/** 正在编辑的模板 id；null 表示新增 */
const editingId = ref<number | null>(null)
/** 表单引用 */
const formRef = ref<FormInstance>()
/** 表格数据 */
const rows = ref<ParamTemplateDto[]>([])
/** 总数 */
const total = ref(0)
/** 作业类型下拉选项 */
const orderTypeOptions = PARAM_TEMPLATE_ORDER_TYPE_OPTIONS

/** 查询条件 */
const query = reactive({
  page: 1,
  pageSize: 20,
  pileNo: ''
})

/** 表单数据 */
const form = reactive<ParamTemplateFormModel>({
  templateName: '',
  pileNo: '',
  orderType: OrderType.Stocking,
  paramsJson: '',
  createdBy: ''
})

/** 校验规则；参数 JSON 为空视为未填写，非空时必须能解析 */
const rules: FormRules = {
  templateName: [{ required: true, message: '请输入模板名', trigger: 'blur' }],
  orderType: [{ required: true, message: '请选择作业类型', trigger: 'change' }],
  paramsJson: [
    {
      validator: (_rule, value, callback) => {
        const text = typeof value === 'string' ? value.trim() : ''
        if (!text) {
          callback()
          return
        }
        try {
          JSON.parse(text)
          callback()
        } catch {
          callback(new Error('参数 JSON 格式不合法，请检查'))
        }
      },
      trigger: 'blur'
    }
  ]
}

/** 加载列表 */
async function load(): Promise<void> {
  loading.value = true
  try {
    const page = await listParamTemplates({
      pileNo: query.pileNo.trim() || undefined,
      page: query.page,
      pageSize: query.pageSize
    })
    rows.value = page.items ?? []
    total.value = page.total ?? 0
  } catch (e) {
    rows.value = []
    total.value = 0
    ElMessage.error(e instanceof ApiError ? e.message : '参数模板列表加载失败')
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
  query.pileNo = ''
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

/** 清空表单并回到新增态 */
function resetForm(): void {
  editingId.value = null
  form.templateName = ''
  form.pileNo = ''
  form.orderType = OrderType.Stocking
  form.paramsJson = ''
  form.createdBy = ''
  formRef.value?.clearValidate()
}

/** 打开新增弹窗 */
function openCreate(): void {
  resetForm()
  dialogVisible.value = true
}

/** 打开编辑弹窗（列表行已含完整 DTO，直接回填） */
function openEdit(row: LooseRow): void {
  const item = row as unknown as ParamTemplateDto
  editingId.value = item.id
  form.templateName = item.templateName
  form.pileNo = item.pileNo ?? ''
  form.orderType = item.orderType
  form.paramsJson = item.paramsJson ?? ''
  form.createdBy = item.createdBy ?? ''
  formRef.value?.clearValidate()
  dialogVisible.value = true
}

/** 提交新增 / 修改 */
async function onSubmit(): Promise<void> {
  if (!formRef.value) return
  const valid = await formRef.value.validate().catch(() => false)
  if (!valid) return

  const payload: ParamTemplateRequestDto = {
    templateName: form.templateName.trim(),
    pileNo: form.pileNo.trim() || null,
    orderType: form.orderType,
    paramsJson: form.paramsJson.trim() || null,
    createdBy: form.createdBy.trim() || null
  }

  submitting.value = true
  try {
    if (editingId.value === null) {
      await createParamTemplate(payload)
      ElMessage.success('模板新增成功')
    } else {
      await updateParamTemplate(editingId.value, payload)
      ElMessage.success('模板修改成功')
    }
    dialogVisible.value = false
    await load()
  } catch (e) {
    ElMessage.error(e instanceof ApiError ? e.message : '模板保存失败')
  } finally {
    submitting.value = false
  }
}

/** 删除模板（二次确认） */
async function onDelete(row: LooseRow): Promise<void> {
  const item = row as unknown as ParamTemplateDto
  const ok = await confirmDanger(
    `确定删除模板「${item.templateName}」吗？删除后不可恢复。`,
    '删除模板',
    '删除'
  )
  if (!ok) return
  try {
    await deleteParamTemplate(item.id)
    ElMessage.success('模板删除成功')
    await load()
  } catch (e) {
    ElMessage.error(e instanceof ApiError ? e.message : '模板删除失败')
  }
}

onMounted(() => {
  void load()
})
</script>

<style scoped lang="scss">
.param-template {
  &__notice {
    margin-bottom: 16px;
  }

  &__filter {
    margin-bottom: 4px;
  }

  &__pager {
    margin-top: 16px;
    justify-content: flex-end;
  }
}
</style>
