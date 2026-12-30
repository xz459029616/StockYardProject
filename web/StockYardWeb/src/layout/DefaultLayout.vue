<!--
  默认主布局：左侧菜单 + 顶部 header + 主内容区
  菜单可见性根据用户角色（pinia user store 的 roles 字段）控制
-->
<template>
  <el-container class="sy-layout">
    <!-- 左侧菜单 -->
    <el-aside :width="collapsed ? '64px' : '200px'" class="sy-layout__aside">
      <div class="sy-layout__logo">
        <el-icon><Platform /></el-icon>
        <span v-show="!collapsed">智能料场</span>
      </div>
      <el-menu
        ref="menuRef"
        :default-active="activeMenu"
        :default-openeds="defaultOpeneds"
        :collapse="collapsed"
        :collapse-transition="false"
        router
        class="sy-layout__menu"
      >
        <template v-for="group in visibleGroups" :key="group.title">
          <!-- 组内只剩一个可见项时直接提升为顶级菜单，避免"点一下只看到一个" -->
          <el-menu-item
            v-if="group.visibleItems.length === 1"
            :index="group.visibleItems[0].path"
          >
            <el-icon><component :is="group.visibleItems[0].icon" /></el-icon>
            <template #title>{{ group.visibleItems[0].title }}</template>
          </el-menu-item>
          <el-sub-menu v-else :index="`grp-${group.title}`">
            <template #title>
              <el-icon><component :is="group.icon" /></el-icon>
              <span>{{ group.title }}</span>
            </template>
            <el-menu-item
              v-for="item in group.visibleItems"
              :key="item.path"
              :index="item.path"
            >
              <el-icon><component :is="item.icon" /></el-icon>
              <template #title>{{ item.title }}</template>
            </el-menu-item>
          </el-sub-menu>
        </template>
      </el-menu>
    </el-aside>

    <el-container>
      <!-- 顶部栏 -->
      <el-header class="sy-layout__header">
        <div class="sy-layout__header-left">
          <el-icon class="sy-layout__collapse" @click="collapsed = !collapsed">
            <Fold v-if="!collapsed" />
            <Expand v-else />
          </el-icon>
          <el-breadcrumb separator="/">
            <el-breadcrumb-item :to="{ path: '/dashboard' }">首页</el-breadcrumb-item>
            <el-breadcrumb-item v-if="currentGroup">{{ currentGroup }}</el-breadcrumb-item>
            <el-breadcrumb-item v-if="route.meta.title">{{ route.meta.title }}</el-breadcrumb-item>
          </el-breadcrumb>
        </div>

        <div class="sy-layout__header-right">
          <!-- 未读预警数量 -->
          <el-badge :value="alertStore.alertCount" :hidden="alertStore.alertCount === 0" class="sy-layout__badge">
            <el-tooltip content="物料预警" placement="bottom">
              <el-icon class="sy-layout__icon-btn" @click="router.push('/dashboard')">
                <Bell />
              </el-icon>
            </el-tooltip>
          </el-badge>

          <!-- 用户信息 -->
          <el-dropdown @command="onCommand">
            <span class="sy-layout__user">
              <el-avatar :size="28" class="sy-layout__avatar">
                {{ (userStore.displayName || 'U').charAt(0) }}
              </el-avatar>
              <span class="sy-layout__username">{{ userStore.displayName }}</span>
              <el-icon><ArrowDown /></el-icon>
            </span>
            <template #dropdown>
              <el-dropdown-menu>
                <el-dropdown-item disabled>
                  角色：{{ userStore.roles.length ? userStore.roles.join('、') : '未分配' }}
                </el-dropdown-item>
                <el-dropdown-item v-if="canUseOperatorPermission" disabled>
                  权限：{{ OPERATOR_PERMISSION_NAME }}
                </el-dropdown-item>
                <el-dropdown-item v-if="canUseOperatorPermission" divided command="change-password">
                  修改密码
                </el-dropdown-item>
                <el-dropdown-item v-if="isAdmin" divided command="create-account">
                  创建账号
                </el-dropdown-item>
                <el-dropdown-item v-if="isAdmin" command="admin-reset-password">
                  账号密码管理
                </el-dropdown-item>
                <el-dropdown-item divided command="logout">退出登录</el-dropdown-item>
              </el-dropdown-menu>
            </template>
          </el-dropdown>
        </div>
      </el-header>

      <!-- 主内容区 -->
      <el-main class="sy-layout__main">
        <router-view v-slot="{ Component }">
          <keep-alive :max="5">
            <component :is="Component" :key="route.path" />
          </keep-alive>
        </router-view>
      </el-main>
    </el-container>
  </el-container>

  <!-- 修改密码：必须校验原密码 -->
  <el-dialog v-model="passwordDialogVisible" title="修改密码" width="440px" :close-on-click-modal="false">
    <el-form ref="pwdFormRef" :model="pwdForm" :rules="pwdRules" label-width="96px">
      <el-form-item label="原密码" prop="oldPassword">
        <el-input v-model="pwdForm.oldPassword" type="password" show-password placeholder="请输入当前密码" />
      </el-form-item>
      <el-form-item label="新密码" prop="newPassword">
        <el-input v-model="pwdForm.newPassword" type="password" show-password placeholder="6 ~ 64 位" />
      </el-form-item>
      <el-form-item label="确认新密码" prop="confirmPassword">
        <el-input v-model="pwdForm.confirmPassword" type="password" show-password placeholder="请再次输入新密码" />
      </el-form-item>
    </el-form>
    <template #footer>
      <el-button @click="passwordDialogVisible = false">取消</el-button>
      <el-button type="primary" :loading="pwdSubmitting" @click="onChangePassword">确定修改</el-button>
    </template>
  </el-dialog>

  <!-- 创建账号：仅管理员可用，岗位角色只提供 1、2、3、4，不含 api_partner -->
  <el-dialog v-model="accountDialogVisible" title="创建账号" width="460px" :close-on-click-modal="false">
    <el-form ref="acctFormRef" :model="acctForm" :rules="acctRules" label-width="96px">
      <el-form-item label="登录账号" prop="userName">
        <el-input v-model="acctForm.userName" placeholder="2 ~ 32 个字符，如 u2001" />
      </el-form-item>
      <el-form-item label="姓名" prop="realName">
        <el-input v-model="acctForm.realName" placeholder="请输入姓名" />
      </el-form-item>
      <el-form-item label="初始密码" prop="password">
        <el-input v-model="acctForm.password" type="password" show-password placeholder="6 ~ 64 位" />
      </el-form-item>
      <el-form-item label="岗位角色" prop="role">
        <el-select v-model="acctForm.role" placeholder="请选择岗位" style="width: 100%">
          <el-option
            v-for="r in assignableRoles"
            :key="r.value"
            :label="`${r.value} - ${r.label}`"
            :value="r.value"
          />
        </el-select>
      </el-form-item>
      <el-form-item label="所属班组" prop="shift">
        <el-input v-model="acctForm.shift" placeholder="可选，如 甲班" />
      </el-form-item>
    </el-form>
    <template #footer>
      <el-button @click="accountDialogVisible = false">取消</el-button>
      <el-button type="primary" :loading="acctSubmitting" @click="onCreateAccount">创建</el-button>
    </template>
  </el-dialog>

  <!-- 管理员账号密码管理：默认选中自己，可切换其他内部账号（不含 api_partner 与第三方账号） -->
  <el-dialog v-model="resetDialogVisible" title="账号密码管理" width="500px" :close-on-click-modal="false">
    <el-alert
      type="info"
      :closable="false"
      show-icon
      title="默认选中当前管理员账号，可在下拉框切换到其他内部账号直接变更密码，无需原密码；api_partner 与第三方账号不可变更。"
      class="reset-tip"
    />
    <el-form ref="resetFormRef" :model="resetForm" :rules="resetRules" label-width="96px">
      <el-form-item label="选择账号" prop="userId">
        <el-select
          v-model="resetForm.userId"
          placeholder="请选择要变更密码的账号"
          filterable
          style="width: 100%"
          :loading="manageableUsersLoading"
        >
          <el-option
            v-for="u in manageableUsers"
            :key="u.id"
            :label="`${u.userName} · ${u.realName}（${u.roleName}）`"
            :value="u.id"
          />
        </el-select>
      </el-form-item>
      <el-form-item label="用户名">
        <el-input :model-value="selectedManageableUser?.userName ?? ''" readonly placeholder="选择账号后自动带出用户名" />
      </el-form-item>
      <el-form-item v-if="selectedManageableUser" label="姓名 / 岗位">
        <span class="reset-user-meta">
          {{ selectedManageableUser.realName }} · {{ selectedManageableUser.roleName }}
          <el-tag v-if="selectedManageableUser.id === userStore.user?.id" size="small" type="success" effect="plain">
            当前账号
          </el-tag>
        </span>
      </el-form-item>
      <el-form-item label="新密码" prop="newPassword">
        <el-input v-model="resetForm.newPassword" type="password" show-password placeholder="6 ~ 64 位" />
      </el-form-item>
      <el-form-item label="确认新密码" prop="confirmPassword">
        <el-input v-model="resetForm.confirmPassword" type="password" show-password placeholder="请再次输入新密码" />
      </el-form-item>
    </el-form>
    <template #footer>
      <el-button @click="resetDialogVisible = false">取消</el-button>
      <el-button type="primary" :loading="resetSubmitting" @click="onAdminResetPassword">确认变更</el-button>
    </template>
  </el-dialog>
</template>

<script setup lang="ts">
/**
 * 默认主布局
 */
import { computed, nextTick, reactive, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useUserStore } from '@/stores/user'
import { useAlertStore } from '@/stores/alert'
import { ElMessageBox } from 'element-plus/es/components/message-box/index'
import { ElMessage } from 'element-plus/es/components/message/index'
import type { FormInstance, FormRules } from 'element-plus'
import { getVisibleGroups } from '@/config/menu'
import { changePassword, createAccount, getManageableUsers, adminResetPassword } from '@/api/auth'
import { ApiError } from '@/api/request'
import { JobRole, type JobRoleValue, type UserInfoDto } from '@/types/auth'
import {
  hasOperatorPermission,
  isSystemAdmin,
  buildPasswordChangeConfirm,
  PASSWORD_CHANGE_CONFIRM_BUTTONS,
  OPERATOR_PERMISSION_NAME
} from '@/utils/auth'

const route = useRoute()
const router = useRouter()
const userStore = useUserStore()
const alertStore = useAlertStore()

/** 菜单折叠状态 */
const collapsed = ref(false)

/** 当前高亮菜单 */
const activeMenu = computed<string>(() => route.path)

/** 菜单分组配置见 src/config/menu.ts；新增页面只改配置，布局代码不动 */
const visibleGroups = computed(() => getVisibleGroups(userStore.roles))

/** 当前页面所属分组，用于面包屑与自动展开 */
const currentGroup = computed(() => {
  const path = route.path
  return visibleGroups.value.find((group) => group.visibleItems.some((item) => item.path === path))?.title ?? ''
})

/** 首次进入（含收藏链接直达）时展开当前分组，watch 只负责后续路由切换 */
const defaultOpeneds = computed(() => {
  const group = visibleGroups.value.find((item) => item.visibleItems.some((menu) => menu.path === route.path))
  return group && group.visibleItems.length > 1 ? [`grp-${group.title}`] : []
})

const menuRef = ref<{ open: (index: string) => void } | null>(null)

/** 路由切换时展开当前分组，避免工人每次都要重新点开 */
watch(
  () => route.path,
  async (path) => {
    await nextTick()
    const group = visibleGroups.value.find((item) => item.visibleItems.some((menu) => menu.path === path))
    if (group && group.visibleItems.length > 1) {
      menuRef.value?.open(`grp-${group.title}`)
    }
  },
  { immediate: true }
)

/** 是否具备默认「操作员」权限（岗位 1~4）：仅用于修改本人密码，与后端 ApiRoles.OperatorPermission 一致 */
const canUseOperatorPermission = computed(() => hasOperatorPermission(userStore.roles))

/** 是否系统管理员（role=9）：可强制重置其他内部用户密码 */
const isAdmin = computed(() => isSystemAdmin(userStore.roles))

/** 创建账号时可选岗位：仅 1、2、3、4 */
const assignableRoles: Array<{ value: JobRoleValue; label: string }> = [
  { value: JobRole.Scheduler, label: '调度员' },
  { value: JobRole.Inventory, label: '库存分析员' },
  { value: JobRole.Operator, label: '标定操作员' },
  { value: JobRole.Reporter, label: '报表员' }
]

/** 修改密码弹窗 */
const passwordDialogVisible = ref(false)
const pwdSubmitting = ref(false)
const pwdFormRef = ref<FormInstance>()
const pwdForm = reactive({ oldPassword: '', newPassword: '', confirmPassword: '' })
const pwdRules: FormRules = {
  oldPassword: [{ required: true, message: '请输入原密码', trigger: 'blur' }],
  newPassword: [
    { required: true, message: '请输入新密码', trigger: 'blur' },
    { min: 6, max: 64, message: '密码长度为 6 ~ 64 个字符', trigger: 'blur' }
  ],
  confirmPassword: [
    { required: true, message: '请再次输入新密码', trigger: 'blur' },
    {
      validator: (_rule, value, callback) => {
        if (value !== pwdForm.newPassword) callback(new Error('两次输入的新密码不一致'))
        else callback()
      },
      trigger: 'blur'
    }
  ]
}

/** 创建账号弹窗 */
const accountDialogVisible = ref(false)
const acctSubmitting = ref(false)
const acctFormRef = ref<FormInstance>()
const acctForm = reactive({
  userName: '',
  realName: '',
  password: '',
  role: JobRole.Scheduler as JobRoleValue,
  shift: ''
})
const acctRules: FormRules = {
  userName: [
    { required: true, message: '请输入登录账号', trigger: 'blur' },
    { min: 2, max: 32, message: '账号长度为 2 ~ 32 个字符', trigger: 'blur' }
  ],
  realName: [{ required: true, message: '请输入姓名', trigger: 'blur' }],
  password: [
    { required: true, message: '请输入初始密码', trigger: 'blur' },
    { min: 6, max: 64, message: '密码长度为 6 ~ 64 个字符', trigger: 'blur' }
  ],
  role: [{ required: true, message: '请选择岗位角色', trigger: 'change' }]
}

/** 打开修改密码弹窗前清空输入 */
function openPasswordDialog(): void {
  pwdForm.oldPassword = ''
  pwdForm.newPassword = ''
  pwdForm.confirmPassword = ''
  passwordDialogVisible.value = true
}

/** 提交修改密码；成功后要求用新密码重新登录 */
async function onChangePassword(): Promise<void> {
  if (!pwdFormRef.value) return
  const valid = await pwdFormRef.value.validate().catch(() => false)
  if (!valid) return

  pwdSubmitting.value = true
  try {
    await changePassword({ oldPassword: pwdForm.oldPassword, newPassword: pwdForm.newPassword })
    passwordDialogVisible.value = false
    userStore.logout()
    alertStore.reset()
    ElMessage.success('密码修改成功，请使用新密码重新登录')
    router.push('/login')
  } catch (e) {
    ElMessage.error(e instanceof ApiError ? e.message : '修改密码失败，请稍后重试')
  } finally {
    pwdSubmitting.value = false
  }
}

/** 打开创建账号弹窗（仅管理员）：默认选中调度员，岗位下拉仅 1~4 */
function openAccountDialog(): void {
  acctForm.userName = ''
  acctForm.realName = ''
  acctForm.password = ''
  acctForm.shift = ''
  const currentRole = userStore.user?.role
  acctForm.role = assignableRoles.some((r) => r.value === currentRole)
    ? (currentRole as JobRoleValue)
    : JobRole.Scheduler
  accountDialogVisible.value = true
}

/** 提交创建账号 */
async function onCreateAccount(): Promise<void> {
  if (!acctFormRef.value) return
  const valid = await acctFormRef.value.validate().catch(() => false)
  if (!valid) return

  acctSubmitting.value = true
  try {
    await createAccount({
      userName: acctForm.userName.trim(),
      realName: acctForm.realName.trim(),
      password: acctForm.password,
      role: acctForm.role,
      shift: acctForm.shift.trim() || null
    })
    ElMessage.success(`账号 ${acctForm.userName.trim()} 创建成功`)
    accountDialogVisible.value = false
  } catch (e) {
    ElMessage.error(e instanceof ApiError ? e.message : '创建账号失败，请稍后重试')
  } finally {
    acctSubmitting.value = false
  }
}

/** 管理员强制重置密码弹窗 */
const resetDialogVisible = ref(false)
const resetSubmitting = ref(false)
const manageableUsersLoading = ref(false)
const manageableUsers = ref<UserInfoDto[]>([])
const resetFormRef = ref<FormInstance>()
const resetForm = reactive({ userId: null as number | null, newPassword: '', confirmPassword: '' })
const resetRules: FormRules = {
  userId: [{ required: true, message: '请选择目标用户', trigger: 'change' }],
  newPassword: [
    { required: true, message: '请输入新密码', trigger: 'blur' },
    { min: 6, max: 64, message: '密码长度为 6 ~ 64 个字符', trigger: 'blur' }
  ],
  confirmPassword: [
    { required: true, message: '请再次输入新密码', trigger: 'blur' },
    {
      validator: (_rule, value, callback) => {
        if (value !== resetForm.newPassword) callback(new Error('两次输入的新密码不一致'))
        else callback()
      },
      trigger: 'blur'
    }
  ]
}

/** 当前下拉选中的账号，用于只读带出用户名与姓名/岗位 */
const selectedManageableUser = computed<UserInfoDto | null>(
  () => manageableUsers.value.find((u) => u.id === resetForm.userId) ?? null
)

/** 打开账号密码管理弹窗：默认选中当前管理员账号，带出自己的用户名 */
async function openResetDialog(): Promise<void> {
  resetForm.userId = userStore.user?.id ?? null
  resetForm.newPassword = ''
  resetForm.confirmPassword = ''
  resetDialogVisible.value = true
  manageableUsersLoading.value = true
  try {
    manageableUsers.value = await getManageableUsers()
    // 后端列表不含第三方账号；若当前账号不在列表则退回第一个内部账号
    if (!manageableUsers.value.some((u) => u.id === resetForm.userId)) {
      resetForm.userId = manageableUsers.value[0]?.id ?? null
    }
  } catch (e) {
    ElMessage.error(e instanceof ApiError ? e.message : '加载用户列表失败')
    manageableUsers.value = []
  } finally {
    manageableUsersLoading.value = false
  }
}

/** 提交管理员密码变更（自己或其他内部账号），提交前必须二次确认 */
async function onAdminResetPassword(): Promise<void> {
  if (!resetFormRef.value || resetForm.userId === null) return
  const valid = await resetFormRef.value.validate().catch(() => false)
  if (!valid) return

  const target = selectedManageableUser.value
  const isSelf = resetForm.userId === userStore.user?.id
  try {
    await ElMessageBox.confirm(
      buildPasswordChangeConfirm(
        target?.userName ?? '',
        target?.realName ?? '',
        target?.roleName ?? '',
        isSelf
      ),
      isSelf ? '确认修改本人密码' : '确认变更他人密码',
      {
        confirmButtonText: PASSWORD_CHANGE_CONFIRM_BUTTONS.confirmText,
        cancelButtonText: PASSWORD_CHANGE_CONFIRM_BUTTONS.cancelText,
        distinguishCancelAndClose: true,
        type: 'warning'
      }
    )
  } catch {
    // 点「撤回」或关闭确认框：不提交、保留输入与账号选择，方便核对后重新提交
    ElMessage.info('已撤回，密码未变更')
    return
  }

  resetSubmitting.value = true
  try {
    await adminResetPassword({ userId: resetForm.userId, newPassword: resetForm.newPassword })
    resetDialogVisible.value = false
    if (isSelf) {
      // 改了自己的密码后要求用新密码重新登录
      userStore.logout()
      alertStore.reset()
      ElMessage.success('密码修改成功，请使用新密码重新登录')
      router.push('/login')
    } else {
      ElMessage.success(`已变更 ${target?.userName ?? '用户'} 的密码`)
    }
  } catch (e) {
    ElMessage.error(e instanceof ApiError ? e.message : '变更密码失败，请稍后重试')
  } finally {
    resetSubmitting.value = false
  }
}

/** 下拉菜单命令处理 */
async function onCommand(command: string): Promise<void> {
  if (command === 'change-password' && !canUseOperatorPermission.value) {
    ElMessage.warning(`仅岗位 1~4 具备「${OPERATOR_PERMISSION_NAME}」权限`)
    return
  }
  if ((command === 'create-account' || command === 'admin-reset-password') && !isAdmin.value) {
    ElMessage.warning('仅系统管理员可创建账号或管理账号密码')
    return
  }
  if (command === 'change-password') {
    openPasswordDialog()
    return
  }
  if (command === 'create-account') {
    openAccountDialog()
    return
  }
  if (command === 'admin-reset-password') {
    await openResetDialog()
    return
  }
  if (command !== 'logout') return
  try {
    await ElMessageBox.confirm('确定要退出登录吗？', '退出确认', {
      confirmButtonText: '退出',
      cancelButtonText: '取消',
      type: 'warning'
    })
  } catch {
    return
  }
  userStore.logout()
  alertStore.reset()
  ElMessage.success('已退出登录')
  router.push('/login')
}
</script>

<style scoped lang="scss">
@use '@/styles/variables' as *;

.sy-layout {
  height: 100vh;

  &__aside {
    background: #1b2a44;
    transition: width 0.2s;
    overflow-x: hidden;
    box-shadow: 2px 0 12px rgba(11, 18, 32, 0.2);
  }

  &__logo {
    height: $sy-header-height;
    display: flex;
    align-items: center;
    justify-content: center;
    gap: 8px;
    color: #fff;
    font-weight: 600;
    letter-spacing: 1px;
    background: #111e33;
    border-bottom: 1px solid #2c4170;
  }

  &__menu {
    border-right: none;
    background-color: #1b2a44;

    // 一级菜单/分组标题：与侧栏同色，左侧 3px 亮蓝条突出层级
    :deep(.el-menu-item),
    :deep(.el-sub-menu__title) {
      height: 44px;
      line-height: 44px;
      color: #e2e8f0;
      font-weight: 500;

      &:hover {
        background-color: #263b5e;
        color: #fff;
      }

      &.is-active {
        color: #fff;
        background-color: #3b82f6;
      }
    }

    // 分组标题（主 tab）：加粗 + 左侧色条
    :deep(.el-sub-menu__title) {
      background-color: #1b2a44;
      color: #dbe6f5;
      font-weight: 600;
      box-shadow: inset 3px 0 0 #5b9bff;
    }

    // 子菜单（子 tab）：比分组标题更深一层，文字更暗，形成主次分层
    :deep(.el-sub-menu .el-menu-item) {
      padding-left: 48px;
      min-height: 42px;
      background-color: #101d33;
      color: #a8b8d0;

      &:hover {
        background-color: #1a2c4a;
        color: #fff;
      }

      &.is-active {
        background-color: #3b82f6;
        color: #fff;
        font-weight: 600;
        box-shadow: inset 3px 0 0 #93c5fd;
      }
    }
  }

  &__header {
    height: $sy-header-height;
    background: #fff;
    border-bottom: 1px solid #e5e7eb;
    display: flex;
    align-items: center;
    justify-content: space-between;
    padding: 0 16px;
  }

  &__header-left {
    display: flex;
    align-items: center;
    gap: 12px;
  }

  &__collapse {
    cursor: pointer;
    font-size: 18px;
  }

  &__header-right {
    display: flex;
    align-items: center;
    gap: 16px;
  }

  &__badge {
    :deep(.el-badge__content) {
      top: 6px;
      right: 10px;
    }
  }

  &__icon-btn {
    font-size: 18px;
    cursor: pointer;
    color: #4b5563;

    &:hover {
      color: $sy-primary;
    }
  }

  &__user {
    display: flex;
    align-items: center;
    gap: 8px;
    cursor: pointer;
    outline: none;
  }

  &__avatar {
    background: $sy-primary;
    color: #fff;
  }

  &__username {
    font-size: 13px;
    color: #303133;
  }

  &__main {
    background: #f0f2f5;
    padding: 0;
    overflow-y: auto;
  }
}

.reset-tip {
  margin-bottom: 16px;
}

.reset-user-meta {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  font-size: 13px;
  color: var(--el-text-color-regular);
}
</style>
