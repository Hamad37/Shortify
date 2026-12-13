import type { CreateLinkRequest, LinkResponse, LinkQuery, LinkPage, LinkPatch } from '../types/links'

async function request<T>(path: string, method = 'GET', body?: object, signal?: AbortSignal): Promise<T> {
  const timeout = AbortSignal.timeout(15000)
  const response = await fetch('/api/links' + path, {
    method,
    headers: body ? { 'Content-Type': 'application/json' } : undefined,
    body: JSON.stringify(body),
    signal: signal ? AbortSignal.any([signal, timeout]) : timeout,
  }).catch(() => {
    throw new Error('Could not reach Shortify. Check your connection and try again.')
  })

  if (response.status === 429) {
    const seconds = Number(response.headers.get('Retry-After'))
    throw new Error(seconds > 0
      ? `Too many requests. Try again in ${seconds} seconds.`
      : 'Too many requests. Wait a minute and try again.')
  }
  if (response.status === 409) throw new Error('That alias is taken. Try a different one.')
  if (response.status === 400) {
    const problem = await response.json().catch(() => null)
    throw new Error(problem?.title || 'Check your link and advanced options.')
  }
  if (response.status === 404) throw new Error('This link is no longer available.')
  if (!response.ok) throw new Error('Shortify could not complete the request. Please try again later.')
  return response.status === 204 ? undefined as T : response.json()
}

export const createLink = (body: CreateLinkRequest) => request<LinkResponse>('', 'POST', body)
export const updateLink = (id: number, patch: LinkPatch) => request<LinkResponse>('/' + id, 'PATCH', patch)
export const deleteLink = (id: number) => request<void>('/' + id, 'DELETE')

export function listLinks(query: Partial<LinkQuery>, signal: AbortSignal) {
  const params = new URLSearchParams()
  for (const [key, value] of Object.entries(query)) {
    if (value !== '') params.set(key, String(value))
  }
  return request<LinkPage>('?' + params, 'GET', undefined, signal)
}
