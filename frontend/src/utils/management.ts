import type { LinkPatch, LinkResponse } from '../types/links'

export function localDateTime(timestamp: string | null) {
  if (!timestamp) return ''
  const date = new Date(timestamp)
  return new Date(date.getTime() - date.getTimezoneOffset() * 60000).toISOString().slice(0, 16)
}

export function buildPatch(link: Pick<LinkResponse, 'originalUrl' | 'title' | 'expiresAt'>,
  originalUrl: string, title: string, localExpiry: string): LinkPatch {
  const patch: LinkPatch = {}
  if (originalUrl !== link.originalUrl) patch.originalUrl = originalUrl
  if (title !== (link.title ?? '')) patch.title = title || null
  // Preserve the original seconds and offset when the minute-precision field is untouched.
  if (localExpiry !== localDateTime(link.expiresAt))
    patch.expiresAt = localExpiry ? new Date(localExpiry).toISOString() : null
  return patch
}
