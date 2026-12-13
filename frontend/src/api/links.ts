import type { CreateLinkRequest, LinkResponse, LinkQuery, LinkPage, LinkPatch } from '../types/links'

export async function request<T>(path: string, method = 'GET', body?: object, signal?: AbortSignal): Promise<T> {
  const headers = new Headers()
  if (body) headers.set('Content-Type', 'application/json')
  if (method !== 'GET') {
    const { token } = await request<{ token: string }>('auth/csrf')
    headers.set('X-CSRF-TOKEN', token)
  }
  const timeout = AbortSignal.timeout(15000)
  const response = await fetch('/api/' + path, {
    method,
    headers,
    credentials: 'same-origin',
    body: JSON.stringify(body),
    signal: signal ? AbortSignal.any([signal, timeout]) : timeout,
  }).catch(() => {
    throw new Error('Could not reach Shortify. Check your connection and try again.')
  })

  if (response.status === 401) {
    if (path === 'auth/me') return null as T
    if (path === 'auth/login') throw new Error('Incorrect email or password. After repeated attempts, wait 15 minutes.')
    window.dispatchEvent(new Event('session-expired'))
    throw new Error('Your session expired. Sign in again.')
  }
  if (response.status === 403) throw new Error('Your session changed. Refresh the page and try again.')
  if (response.status === 429) {
    const seconds = Number(response.headers.get('Retry-After'))
    throw new Error(seconds > 0
      ? `Too many requests. Try again in ${seconds} seconds.`
      : 'Too many requests. Wait a minute and try again.')
  }
  if (response.status === 409) throw new Error('That alias is taken. Try a different one.')
  if (response.status === 400) {
    const problem = await response.json().catch(() => null)
    if (path.startsWith('auth/') && problem?.errors) throw new Error('Check your email and password.')
    throw new Error(problem?.title || 'Check the information you entered.')
  }
  if (response.status === 404) throw new Error('This link is no longer available.')
  if (!response.ok) throw new Error('Shortify could not complete the request. Please try again later.')
  return response.status === 204 ? undefined as T : response.json()
}

export const createLink = (body: CreateLinkRequest) => request<LinkResponse>('links', 'POST', body)
export const updateLink = (id: number, patch: LinkPatch) => request<LinkResponse>('links/' + id, 'PATCH', patch)
export const deleteLink = (id: number) => request<void>('links/' + id, 'DELETE')

export function listLinks(query: Partial<LinkQuery>, signal: AbortSignal) {
  const params = new URLSearchParams()
  for (const [key, value] of Object.entries(query)) {
    if (value !== '') params.set(key, String(value))
  }
  return request<LinkPage>('links?' + params, 'GET', undefined, signal)
}
