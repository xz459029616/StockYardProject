/**
 * 作业参数预设模板 API（S2.6）。
 * 对应后端 ParamTemplateController：/api/paramtemplate。
 *
 * 模板只存储作业参数，不含下发动作；调用模板后仍需人工确认才能执行。
 */
import { get, post, put, del } from './request'
import type { PagedResult } from '@/types/api'
import type {
  ParamTemplateDto,
  ParamTemplateRequestDto,
  ListParamTemplateParams
} from '@/types/paramTemplate'

const BASE = '/paramtemplate'

/** 分页查询模板（GET /api/paramtemplate） */
export function listParamTemplates(
  params: ListParamTemplateParams = {}
): Promise<PagedResult<ParamTemplateDto>> {
  return get<PagedResult<ParamTemplateDto>>(
    BASE,
    params as Record<string, unknown>,
    { silent: true }
  )
}

/** 按 id 查询模板（GET /api/paramtemplate/{id}） */
export function getParamTemplate(id: number): Promise<ParamTemplateDto> {
  return get<ParamTemplateDto>(`${BASE}/${id}`, undefined, { silent: true })
}

/** 新增模板（POST /api/paramtemplate） */
export function createParamTemplate(
  payload: ParamTemplateRequestDto
): Promise<ParamTemplateDto> {
  return post<ParamTemplateDto>(BASE, payload, { silent: true })
}

/** 修改模板（PUT /api/paramtemplate/{id}） */
export function updateParamTemplate(
  id: number,
  payload: ParamTemplateRequestDto
): Promise<ParamTemplateDto> {
  return put<ParamTemplateDto>(`${BASE}/${id}`, payload, { silent: true })
}

/** 删除模板（DELETE /api/paramtemplate/{id}） */
export function deleteParamTemplate(id: number): Promise<boolean> {
  return del<boolean>(`${BASE}/${id}`, undefined, { silent: true })
}
