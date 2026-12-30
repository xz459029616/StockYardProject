<!--
  防混料批次切换
  校验切换：服务端返回 allowed=false 时切换按钮置灰，并显示余料量
  豁免弹窗：必须填原因 + 审批人（豁免不可由操作员自行放行）
-->
<template>
  <div class="sy-page mixcheck">
    <div class="sy-page__header">
      <div>
        <div class="sy-page__title">防混料批次切换</div>
        <div class="sy-page__desc">
          切换前须确认受料槽无余料；有余料时需先清槽或走豁免审批
        </div>
      </div>
    </div>

    <el-row :gutter="12">
      <el-col :span="12">
        <el-card shadow="never" class="sy-card">
          <template #header>批次切换校验</template>

          <el-form ref="formRef" :model="form" :rules="rules" label-width="140px">
            <el-form-item label="目标批次号" prop="batchNo">
              <el-input v-model="form.batchNo" placeholder="请输入目标批次号" clearable />
            </el-form-item>

            <el-form-item label="当前受料槽重量（kg）" prop="hopperWeight">
              <el-input-number
                v-model="form.hopperWeight"
                :min="0"
                :precision="3"
                :step="1"
                controls-position="right"
                style="width: 200px"
              />
              <span class="mixcheck__unit">t</span>
            </el-form-item>

            <el-form-item label="当前批次皮带累计（kg）" prop="beltAccumulation">
              <el-input-number
                v-model="form.beltAccumulation"
                :min="0"
                :precision="3"
                :step="1"
                controls-position="right"
                style="width: 200px"
              />
              <span class="mixcheck__unit">t</span>
            </el-form-item>

            <el-form-item label="操作人" prop="operator">
              <el-input v-model="form.operator" placeholder="现场作业人员" />
            </el-form-item>

            <el-form-item>
              <el-button type="primary" :loading="checking" @click="onCheck">校验切换</el-button>
              <!-- 服务端返回 allowed=false 时置灰 -->
              <el-button
                type="success"
                :disabled="!switchEnabled"
                :loading="switching"
                @click="onSwitch"
              >
                确认切换批次
              </el-button>
              <el-button @click="openExemption">申请豁免</el-button>
            </el-form-item>
          </el-form>

          <!-- 校验结果提示 -->
          <el-alert
            v-if="checkResult"
            class="mixcheck__result"
            :type="checkResult.allowed ? 'success' : 'warning'"
            :title="checkResult.allowed ? '校验通过，允许切换' : '当前不允许切换'"
            :description="checkResult.reason || ''"
            show-icon
            :closable="false"
          />

          <!-- 余料量展示 -->
          <el-descriptions v-if="checkResult && !checkResult.allowed" :column="1" border class="mixcheck__residual">
            <el-descriptions-item label="受料槽余料量">
              <span class="sy-text-danger sy-text-strong">
                {{ formatNumber(checkResult.residueQty, 3) }} kg
              </span>
            </el-descriptions-item>
            <el-descriptions-item label="皮带累计">
              {{ formatNumber(beltAccumulation, 3) }} t
            </el-descriptions-item>
            <el-descriptions-item label="处理建议">
              请先清空受料槽余料，或由有权限人员审批豁免后再切换。
            </el-descriptions-item>
          </el-descriptions>
        </el-card>
      </el-col>

      <el-col :span="12">
        <el-card shadow="never" class="sy-card">
          <template #header>批次状态说明</template>
          <ul class="mixcheck__rules">
            <li>切换批次前，受料槽余料必须为 0（或低于系统阈值）。</li>
            <li>存在余料时「确认切换批次」按钮置灰，禁止强行切换。</li>
            <li>豁免申请必须填写原因与审批人，豁免不可由操作员自行放行。</li>
            <li>皮带累计用于统计单批次输送量，切换后累计量重新计算。</li>
          </ul>

          <el-divider />

          <el-descriptions :column="1" border>
            <el-descriptions-item label="目标批次">{{ form.batchNo || '-' }}</el-descriptions-item>
            <el-descriptions-item label="受料槽重量">
              {{ formatNumber(form.hopperWeight, 3) }} t
            </el-descriptions-item>
            <el-descriptions-item label="皮带累计">
              {{ formatNumber(form.beltAccumulation, 3) }} t
            </el-descriptions-item>
          </el-descriptions>
        </el-card>
      </el-col>
    </el-row>

    <!-- 豁免申请弹窗 -->
    <el-dialog v-model="exemptionVisible" title="批次切换豁免申请" width="520px" destroy-on-close>
      <el-alert
        type="warning"
        :closable="false"
        show-icon
        title="豁免须经审批人确认，操作员不得自行放行"
        description="请如实填写豁免原因并指定审批人，提交后由审批人在系统内确认。"
        class="mixcheck__exemption-tip"
      />
      <el-form ref="exemptionFormRef" :model="exemptionForm" :rules="exemptionRules" label-width="100px">
        <el-form-item label="目标批次">
          <el-input :model-value="form.batchNo" disabled />
        </el-form-item>
        <el-form-item label="余料量">
          <el-input
            :model-value="`${formatNumber(checkResult?.residueQty ?? form.hopperWeight, 3)} kg`"
            disabled
          />
        </el-form-item>
        <el-form-item label="豁免原因" prop="reason">
          <el-input
            v-model="exemptionForm.reason"
            type="textarea"
            :rows="4"
            placeholder="请说明余料产生原因与处理方案"
          />
        </el-form-item>
        <el-form-item label="审批人" prop="approver">
          <el-input v-model="exemptionForm.approver" placeholder="请填写审批人姓名/工号" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="exemptionVisible = false">取消</el-button>
        <el-button type="warning" :loading="exemptionSubmitting" @click="submitExemption">
          提交豁免申请
        </el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
/**
 * 防混料批次切换页
 */
import { computed, onMounted, reactive, ref, watch } from 'vue'
import { ElMessage } from 'element-plus/es/components/message/index'
import type { FormInstance, FormRules } from 'element-plus'
import { applyExemption, executeBatchSwitch, switchBatch } from '@/api/mixcheck'
import { ApiError } from '@/api/request'
import { useUserStore } from '@/stores/user'
import type { MixCheckDto, MixSwitchResponseDto } from '@/types/business'
import { formatNumber } from '@/utils/format'

const userStore = useUserStore()

/** 表单引用 */
const formRef = ref<FormInstance>()
/** 校验中 */
const checking = ref(false)
/** 切换中 */
const switching = ref(false)
/** 校验结果 */
const checkResult = ref<MixSwitchResponseDto | null>(null)
/** 豁免弹窗可见 */
const exemptionVisible = ref(false)
/** 豁免表单引用 */
const exemptionFormRef = ref<FormInstance>()
/** 豁免提交中 */
const exemptionSubmitting = ref(false)
/** 已提交的豁免记录主键；执行切换时作为 waiveId 传入，引用该豁免放行 */
const waiveId = ref<number | null>(null)

/** 表单数据 */
const form = reactive({
  batchNo: '',
  hopperWeight: 0,
  beltAccumulation: 0,
  operator: ''
})

/** 校验规则 */
const rules: FormRules = {
  batchNo: [
    { required: true, message: '请输入目标批次号', trigger: 'blur' },
    { min: 2, max: 64, message: '批次号长度为 2 ~ 64 个字符', trigger: 'blur' }
  ],
  hopperWeight: [{ required: true, message: '请输入受料槽重量', trigger: 'blur' }],
  beltAccumulation: [{ required: true, message: '请输入皮带累计', trigger: 'blur' }],
  operator: [{ required: true, message: '请输入操作人', trigger: 'blur' }]
}

/** 豁免表单 */
const exemptionForm = reactive({
  reason: '',
  approver: ''
})

/** 豁免表单校验：原因与审批人均为必填 */
const exemptionRules: FormRules = {
  reason: [
    { required: true, message: '请填写豁免原因', trigger: 'blur' },
    { min: 5, max: 500, message: '豁免原因长度为 5 ~ 500 个字符', trigger: 'blur' }
  ],
  approver: [
    { required: true, message: '请填写审批人', trigger: 'blur' },
    { min: 2, max: 64, message: '审批人长度为 2 ~ 64 个字符', trigger: 'blur' }
  ]
}

/** 切换按钮是否可用：服务端允许，或已提交可引用的豁免记录 */
const switchEnabled = computed(
  () => checkResult.value !== null && (checkResult.value.allowed || waiveId.value != null)
)

/** 更换批次号时清空校验与豁免状态，避免串号误用已失效的豁免 */
watch(
  () => form.batchNo,
  () => {
    checkResult.value = null
    waiveId.value = null
  }
)

/** 校验切换 */
async function onCheck(): Promise<void> {
  if (!formRef.value) return
  const valid = await formRef.value.validate().catch(() => false)
  if (!valid) return

  checking.value = true
  try {
    checkResult.value = await switchBatch({
      batchNo: form.batchNo,
      hopperWeight: form.hopperWeight,
      beltQty: form.beltAccumulation
    })
    if (checkResult.value?.allowed) {
      ElMessage.success('校验通过，可执行批次切换')
    } else {
      ElMessage.warning(
        `存在余料 ${formatNumber(checkResult.value?.residueQty, 3)} kg，切换已锁定`
      )
    }
  } catch (e) {
    checkResult.value = null
    ElMessage.error(e instanceof ApiError ? e.message : '校验失败')
  } finally {
    checking.value = false
  }
}

/**
 * 皮带累计（千克 kg）。
 *
 * 后端的切换校验响应只返回余料量与判定结果，不回传皮带累计——
 * 所以这里取表单里操作员填的值，与请求参数保持同源。
 */
const beltAccumulation = computed(() => form.beltAccumulation)

/** 确认切换批次 */
async function onSwitch(): Promise<void> {
  if (!switchEnabled.value) return
  switching.value = true
  try {
    // 调执行接口而不是校验接口——校验不改状态，
    // 之前这里调校验接口，服务器上的批次状态从未改变，
    // 界面却提示"切换成功"并把重量清零。
    const result = await executeBatchSwitch({
      batchNo: form.batchNo,
      hopperWeight: form.hopperWeight,
      beltQty: form.beltAccumulation,
      waiveId: waiveId.value ?? undefined
    })

    if (result.success) {
      ElMessage.success(result.message || '批次切换成功')
      // 批次切换成功后皮带累计归零（下一批从零开始计）
      form.beltAccumulation = 0
      form.hopperWeight = 0
      // 本次豁免已消费，清空避免下次误操作
      waiveId.value = null
      // 重新校验一次，让界面显示切换后的状态
      await onCheck()
    } else {
      ElMessage.warning(result.message || '服务端判定不允许切换')
    }
  } catch (e) {
    ElMessage.error(e instanceof ApiError ? e.message : '批次切换失败')
  } finally {
    switching.value = false
  }
}

/** 打开豁免弹窗 */
function openExemption(): void {
  exemptionForm.reason = ''
  exemptionForm.approver = ''
  exemptionVisible.value = true
}

/** 提交豁免申请 */
async function submitExemption(): Promise<void> {
  if (!exemptionFormRef.value) return
  const valid = await exemptionFormRef.value.validate().catch(() => false)
  if (!valid) return

  exemptionSubmitting.value = true
  try {
    const dto: MixCheckDto = await applyExemption({
      batchNo: form.batchNo,
      hopperWeight: form.hopperWeight,
      beltQty: form.beltAccumulation,
      waivedReason: exemptionForm.reason,
      waivedBy: exemptionForm.approver
    })
    // 保存豁免主键，执行切换时作为 waiveId 引用，否则后端会因缺少
    // 已批准的豁免而拒绝本次有残料的切换。
    waiveId.value = dto?.id ?? null
    ElMessage.success('豁免已登记，现在可以执行批次切换')
    exemptionVisible.value = false
  } catch (e) {
    ElMessage.error(e instanceof ApiError ? e.message : '豁免申请提交失败')
  } finally {
    exemptionSubmitting.value = false
  }
}

onMounted(() => {
  form.operator = userStore.displayName
})
</script>

<style scoped lang="scss">
.mixcheck {
  &__unit {
    margin-left: 8px;
    color: #909399;
  }

  &__result {
    margin-top: 4px;
  }

  &__residual {
    margin-top: 12px;
  }

  &__rules {
    margin: 0;
    padding-left: 18px;
    line-height: 2;
    color: #606266;
    font-size: 13px;
  }

  &__exemption-tip {
    margin-bottom: 16px;
  }
}
</style>
