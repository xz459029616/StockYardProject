import { defineConfig } from 'vitest/config'
import vue from '@vitejs/plugin-vue'
import AutoImport from 'unplugin-auto-import/vite'
import Components from 'unplugin-vue-components/vite'
import { ElementPlusResolver } from 'unplugin-vue-components/resolvers'
import { resolve } from 'node:path'

/**
 * Vite / Vitest 配置。
 *
 * <para>测试与生产构建共用一份配置，保证"测的就是跑的"——
 * 独立配置很容易出现测试通过但构建失败的情况。</para>
 *
 * <para><b>Element Plus 按需引入依赖两个插件，缺一不可</b>：
 * <code>unplugin-auto-import</code> 自动导入 ElMessage 等函数式 API，
 * <code>unplugin-vue-components</code> 自动注册 &lt;el-button&gt; 等组件。
 * 少了任何一个，页面会渲染成未解析的自定义标签（&lt;el-form&gt; 而不是 &lt;div class="el-form"&gt;），
 * <b>不报错、构建也通过</b>，但页面是空的——极难排查。</para>
 */
export default defineConfig({
  plugins: [
    vue(),
    // 自动导入 Vue / Vue Router / Pinia 的 API 与 Element Plus 的函数式组件
    AutoImport({
      resolvers: [ElementPlusResolver()],
      imports: ['vue', 'vue-router', 'pinia'],
      dts: 'auto-imports.d.ts',
      eslintrc: { enabled: false }
    }),
    // 自动注册 Element Plus 组件与 src/components 下的自定义组件
    Components({
      resolvers: [ElementPlusResolver()],
      dirs: ['src/components'],
      dts: 'components.d.ts'
    })
  ],

  resolve: {
    alias: {
      '@': resolve(__dirname, 'src')
    }
  },

  server: {
    port: 5173,
    /**
     * 显式绑定 IPv4 回环地址。
     *
     * <para><b>为什么不能省</b>：不写 host 时 Vite 监听 <c>localhost</c>，
     * 在本机解析成 IPv6 的 <c>::1</c>，于是访问 <c>http://127.0.0.1:5173</c> 会
     * <b>直接连不上</b>（而访问 <c>http://localhost:5173</c> 正常）。
     * 现场人员习惯用 127.0.0.1，这里显式绑定 IPv4 消除这个坑。</para>
     *
     * <para>后端（launchSettings.json）同样监听 127.0.0.1:5000，两端保持一致。</para>
     */
    host: '127.0.0.1',
    strictPort: true,
    proxy: {
      // 开发期把接口与 SignalR 转发到后端。
      // 目标用 IP 而非 localhost：避免 Node 的 DNS 解析顺序导致偶发连不上。
      '/api': {
        target: 'http://127.0.0.1:5000',
        changeOrigin: true
      },
      '/hubs': {
        target: 'http://127.0.0.1:5000',
        changeOrigin: true,
        ws: true
      }
    }
  },

  // 缓存目录放在项目内：部分受限环境（如容器/沙箱）不允许写系统临时目录，
  // Vite 的依赖预构建会因此失败。
  cacheDir: './node_modules/.vite',

  build: {
    outDir: 'dist',
    sourcemap: false,
    chunkSizeWarningLimit: 1200,
    rollupOptions: {
      output: {
        // 按依赖分包：Element Plus 与 ECharts 体积大，单独成块利于缓存
        manualChunks: {
          'element-plus': ['element-plus'],
          echarts: ['echarts'],
          vue: ['vue', 'vue-router', 'pinia']
        }
      }
    }
  },

  test: {
    environment: 'jsdom',
    globals: true,
    // 测试环境准备：stub element-plus 的 css 引入、兜底浏览器 API
    setupFiles: ['./src/__tests__/setup.ts'],
    include: ['src/**/__tests__/**/*.spec.ts', 'src/**/*.spec.ts'],

    /**
     * 串行执行测试文件（单 worker）。
     *
     * <para><b>为什么不用并行</b>：vitest 的 worker 之间通过系统临时目录下的
     * socket 文件通信。在受限环境（沙箱 / 容器 / 受限的企业终端）里这些文件
     * 可能写不了，导致 worker 静默启动失败——表现为
     * "Test Files 2 passed" 而不是 4 个，<b>部分测试被跳过却显示通过</b>。</para>
     *
     * <para>本项目测试规模很小（22 条），串行的耗时差异可以忽略，
     * 换来的是结果稳定可信。</para>
     */
    fileParallelism: false,
    pool: 'forks',
    poolOptions: {
      forks: { singleFork: true }
    },
    coverage: {
      provider: 'v8',
      reporter: ['text', 'html'],
      exclude: ['src/main.ts', 'src/**/*.d.ts', 'src/three/**']
    }
  }
})
