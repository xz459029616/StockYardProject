<!--
  登录页
  用户名 + 密码表单，登录成功后写入 token 并跳转首页
-->
<template>
  <div class="login">
    <div class="login__box">
      <div class="login__brand">
        <el-icon :size="42"><Platform /></el-icon>
        <h1 class="login__title">智能料场管理系统</h1>
        <p class="login__subtitle">Stock Yard Management System</p>
      </div>

      <el-form
        ref="formRef"
        :model="form"
        :rules="rules"
        label-position="top"
        size="large"
        @keyup.enter="onSubmit"
      >
        <el-form-item label="用户名" prop="userName">
          <el-input v-model="form.userName" placeholder="请输入用户名" clearable>
            <template #prefix><el-icon><User /></el-icon></template>
          </el-input>
        </el-form-item>

        <el-form-item label="密码" prop="password">
          <el-input
            v-model="form.password"
            type="password"
            placeholder="请输入密码"
            show-password
            clearable
          >
            <template #prefix><el-icon><Lock /></el-icon></template>
          </el-input>
        </el-form-item>

        <!-- 登录失败时展示后端返回的 message -->
        <el-alert
          v-if="errorMessage"
          class="login__error"
          type="error"
          :title="errorMessage"
          show-icon
          :closable="false"
        />

        <el-button
          class="login__submit"
          type="primary"
          size="large"
          :loading="loading"
          @click="onSubmit"
        >
          登 录
        </el-button>
      </el-form>

      <p class="login__footer">© 2026 智能料场 · 请使用现场分配的账号登录</p>
    </div>
  </div>
</template>

<script setup lang="ts">
/**
 * 登录页
 */
import { reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElMessage } from 'element-plus/es/components/message/index'
import type { FormInstance, FormRules } from 'element-plus'
import { useUserStore } from '@/stores/user'
import { ApiError } from '@/api/request'

const route = useRoute()
const router = useRouter()
const userStore = useUserStore()

/** 表单引用 */
const formRef = ref<FormInstance>()
/** 登录中 */
const loading = ref(false)
/** 错误信息（后端返回的 message） */
const errorMessage = ref('')

/** 表单数据 */
const form = reactive({
  userName: '',
  password: ''
})

/** 校验规则 */
const rules: FormRules = {
  userName: [
    { required: true, message: '请输入用户名', trigger: 'blur' },
    { min: 2, max: 32, message: '用户名长度为 2 ~ 32 个字符', trigger: 'blur' }
  ],
  password: [
    { required: true, message: '请输入密码', trigger: 'blur' },
    { min: 6, max: 64, message: '密码长度为 6 ~ 64 个字符', trigger: 'blur' }
  ]
}

/** 提交登录 */
async function onSubmit(): Promise<void> {
  if (!formRef.value) return
  const valid = await formRef.value.validate().catch(() => false)
  if (!valid) return

  loading.value = true
  errorMessage.value = ''
  try {
    await userStore.login({ userName: form.userName, password: form.password })
    ElMessage.success('登录成功')
    const redirect = (route.query.redirect as string | undefined) || '/dashboard'
    router.push(redirect)
  } catch (e) {
    errorMessage.value = e instanceof ApiError ? e.message : '登录失败，请稍后重试'
  } finally {
    loading.value = false
  }
}
</script>

<style scoped lang="scss">
@use '@/styles/variables' as *;

.login {
  height: 100vh;
  display: flex;
  align-items: center;
  justify-content: center;
  background: linear-gradient(135deg, #1f2937 0%, #374151 50%, #1f6feb 100%);

  &__box {
    width: 400px;
    padding: 36px 40px 28px;
    background: #fff;
    border-radius: 10px;
    box-shadow: 0 12px 40px rgba(0, 0, 0, 0.25);
  }

  &__brand {
    text-align: center;
    color: $sy-primary;
    margin-bottom: 24px;
  }

  &__title {
    margin: 10px 0 4px;
    font-size: 20px;
    color: #1f2329;
  }

  &__subtitle {
    margin: 0;
    font-size: 12px;
    color: #909399;
  }

  &__error {
    margin-bottom: 16px;
  }

  &__submit {
    width: 100%;
  }

  &__footer {
    margin: 20px 0 0;
    text-align: center;
    font-size: 12px;
    color: #c0c4cc;
  }
}
</style>
