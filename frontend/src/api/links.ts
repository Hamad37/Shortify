import type { CreateLinkRequest, LinkResponse } from '../types/links'

export async function createLink(request: CreateLinkRequest): Promise<LinkResponse> {
  const response = await fetch('/api/links', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(request),
    signal: AbortSignal.timeout(15000),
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
  if (!response.ok) throw new Error('Shortify could not create this link. Please try again later.')
  return response.json()
}
