import { vi } from 'vitest'

/**
 * 测试环境准备。
 *
 * <para><b>为什么要 stub CSS</b>：<c>api/request.ts</c> 为了让 ElMessage 等组件
 * 在按需引入模式下有样式，直接 import 了 element-plus 的 css 文件。
 * 这些 import 在浏览器里没问题，但在 vitest 的 node 环境里会被当成模块加载并报
 * "Unknown file extension .css"。</para>
 *
 * <para><b>为什么不在生产代码里删掉</b>：删了会导致开发/生产环境样式缺失，
 * 属于"为了测试改坏产品"。这里只在测试期把 css 请求变成空模块，
 * 生产构建完全不受影响。</para>
 */
vi.mock('element-plus/es/components/message/style/css', () => ({}))
vi.mock('element-plus/es/components/message-box/style/css', () => ({}))
vi.mock('element-plus/es/components/notification/style/css', () => ({}))
vi.mock('element-plus/dist/index.css', () => ({}))

// 浏览器 API 兜底：jsdom 未实现 matchMedia，Element Plus 的响应式依赖它
if (typeof window !== 'undefined' && !window.matchMedia) {
  Object.defineProperty(window, 'matchMedia', {
    writable: true,
    value: (query: string) => ({
      matches: false,
      media: query,
      onchange: null,
      addListener: () => {},
      removeListener: () => {},
      addEventListener: () => {},
      removeEventListener: () => {},
      dispatchEvent: () => false
    })
  })
}

// localStorage 在部分环境下不可写，给一个内存实现兜底
if (typeof window !== 'undefined' && !window.localStorage) {
  const store = new Map<string, string>()
  Object.defineProperty(window, 'localStorage', {
    writable: true,
    value: {
      getItem: (k: string) => store.get(k) ?? null,
      setItem: (k: string, v: string) => void store.set(k, v),
      removeItem: (k: string) => void store.delete(k),
      clear: () => store.clear()
    }
  })
}
