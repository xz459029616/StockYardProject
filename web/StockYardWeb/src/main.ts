/**
 * 应用入口
 * 初始化 Pinia、Router、Element Plus、权限指令与全局样式
 */
import { createApp } from 'vue'
import { createPinia } from 'pinia'
import App from './App.vue'
import router from './router'

// Element Plus 全局样式（组件按需自动引入，样式也由 resolver 处理，此处保留基础样式兜底）
import 'element-plus/dist/index.css'
// 全局自定义样式
import '@/styles/index.scss'
// 权限指令：按岗位控制元素显示
import { setupPermission } from '@/directives'

const app = createApp(App)

// 注册 Pinia（必须在 router 之前，路由守卫里会用到 store）
app.use(createPinia())
app.use(router)

// 注册全局指令
setupPermission(app)

app.mount('#app')
