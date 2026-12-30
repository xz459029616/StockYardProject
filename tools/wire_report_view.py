#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""日报页改为使用后端日报接口（A12）"""
import io

P = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src\views\report\DailyReportView.vue'
s = io.open(P, encoding='utf-8').read()

# ============ 1) 表格：改为日报行结构 ============
old_tbl = """      <el-table v-else :data="rows" border stripe v-loading="loading">
        <el-table-column prop="orderNo" label="单号" min-width="140" />
        <el-table-column prop="workType" label="作业类型" min-width="100" />
        <el-table-column prop="pileNo" label="堆号" min-width="120" />
        <el-table-column prop="pileType" label="物料" min-width="110" />
        <el-table-column label="计划量（t）" min-width="120" align="right">
          <template #default="{ row }">{{ formatNumber(row.planTonnage, 1) }}</template>
        </el-table-column>
        <el-table-column label="实际量（t）" min-width="120" align="right">
          <template #default="{ row }">{{ formatNumber(row.actualTonnage, 1) }}</template>
        </el-table-column>
        <el-table-column label="完成率" min-width="110" align="right">
          <template #default="{ row }">{{ calcRate(row.planTonnage, row.actualTonnage) }}%</template>
        </el-table-column>
        <el-table-column prop="equipment" label="设备" min-width="110" />
        <el-table-column prop="team" label="班组" min-width="90" />
        <el-table-column label="状态" width="100" align="center">
          <template #default="{ row }">
            <el-tag size="small" :type="row.status === 'Completed' ? 'success' : 'warning'">
              {{ row.status === 'Completed' ? '已完成' : '进行中' }}
            </el-tag>
          </template>
        </el-table-column>
      </el-table>"""

new_tbl = """      <el-table v-else :data="rows" border stripe v-loading="loading" row-key="pileNo">
        <el-table-column prop="pileNo" label="堆号" min-width="110" fixed="left" />
        <el-table-column prop="pileType" label="物料" min-width="100" />
        <el-table-column label="体积（m³）" min-width="110" align="right">
          <template #default="{ row }">{{ formatNumber(row.volume, 1) }}</template>
        </el-table-column>
        <el-table-column label="吨位（t）" min-width="110" align="right">
          <template #default="{ row }">{{ formatNumber(row.tonnage, 1) }}</template>
        </el-table-column>
        <el-table-column label="标定版本" min-width="130">
          <template #default="{ row }">
            <el-tag size="small" effect="plain">{{ row.calibVer || '—' }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="作业单" min-width="90" align="right">
          <template #default="{ row }">{{ row.workOrderCount }} 条</template>
        </el-table-column>
        <el-table-column label="计划量（t）" min-width="110" align="right">
          <template #default="{ row }">{{ formatNumber(row.planQty, 1) }}</template>
        </el-table-column>
        <el-table-column label="实际量（t）" min-width="110" align="right">
          <template #default="{ row }">{{ formatNumber(row.actualQty, 1) }}</template>
        </el-table-column>
        <el-table-column label="完成率" min-width="100" align="right">
          <template #default="{ row }">{{ calcRate(row.planQty, row.actualQty) }}%</template>
        </el-table-column>
        <el-table-column label="偏差率" min-width="100" align="right">
          <template #default="{ row }">
            <span v-if="row.diffRate !== null && row.diffRate !== undefined"
                  :class="row.isDeviation ? 'sy-text-danger sy-text-strong' : ''">
              {{ formatNumber(row.diffRate, 2) }}%
            </span>
            <span v-else class="sy-text-muted">—</span>
          </template>
        </el-table-column>
        <el-table-column label="关联指令" min-width="150">
          <template #default="{ row }">
            <span v-if="row.relatedOrderNos" class="sy-text-muted">{{ row.relatedOrderNos }}</span>
            <span v-else class="sy-text-muted">—</span>
          </template>
        </el-table-column>
      </el-table>

      <!-- 偏差清单（需求 A12-02：偏差项标红并给可能原因） -->
      <div v-if="deviations.length > 0" class="report__deviations">
        <h3 class="report__deviations-title">偏差清单</h3>
        <el-table :data="deviations" border stripe size="small">
          <el-table-column prop="pileNo" label="堆号" min-width="100" />
          <el-table-column label="级别" width="90" align="center">
            <template #default="{ row }">
              <el-tag size="small" :type="row.level === 2 ? 'danger' : 'warning'">{{ row.levelText }}</el-tag>
            </template>
          </el-table-column>
          <el-table-column label="扫描库（t）" min-width="110" align="right">
            <template #default="{ row }">{{ formatNumber(row.scanQty, 2) }}</template>
          </el-table-column>
          <el-table-column label="计量库（t）" min-width="110" align="right">
            <template #default="{ row }">{{ formatNumber(row.meterQty, 2) }}</template>
          </el-table-column>
          <el-table-column label="偏差率" min-width="100" align="right">
            <template #default="{ row }">{{ formatNumber(row.diffRate, 2) }}%</template>
          </el-table-column>
          <el-table-column label="可能原因" min-width="260">
            <template #default="{ row }">
              <span v-if="row.causeNote">{{ row.causeNote }}</span>
              <span v-else class="sy-text-muted">{{ row.possibleCause || '待归因' }}</span>
            </template>
          </el-table-column>
          <el-table-column prop="handledBy" label="处理人" min-width="90" />
        </el-table>
      </div>"""
assert old_tbl in s
s = s.replace(old_tbl, new_tbl)

io.open(P, 'w', encoding='utf-8').write(s)
print('✓ 日报表格已改为日报行结构 + 偏差清单')
