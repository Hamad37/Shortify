import type { CreateLinkRequest } from '../types/links'

const reserved = new Set([
  'api', 'health', 'openapi', 'swagger', 'dashboard', 'links', 'analytics',
  'assets', 'login', 'logout', 'register', 'admin', 'expired', 'auth',
])

export function validateLink({ originalUrl, customAlias, title, expiresAt }: CreateLinkRequest) {
  const errors: Partial<Record<keyof CreateLinkRequest, string>> = {}
  const url = URL.parse(originalUrl)
  if (!originalUrl) errors.originalUrl = 'Enter a URL to shorten.'
  else if (!/^https?:\/\/[^/]/i.test(originalUrl) || !url?.hostname ||
    url.username || url.password || /[\s\\]|%(?![a-f0-9]{2})/i.test(originalUrl)) {
    errors.originalUrl = 'Enter a full URL starting with http:// or https://, without spaces or credentials.'
  } else if (originalUrl.length > 2048) errors.originalUrl = 'Use a URL of up to 2,048 characters.'

  if (customAlias && !/^[a-zA-Z0-9_-]{3,30}$/.test(customAlias))
    errors.customAlias = 'Use 3–30 letters, numbers, hyphens or underscores.'
  else if (customAlias && reserved.has(customAlias.toLowerCase()))
    errors.customAlias = 'This alias is reserved. Choose a different one.'
  if (title && title.length > 150) errors.title = 'Use at most 150 characters.'
  if (expiresAt && !(Date.parse(expiresAt) > Date.now())) errors.expiresAt = 'Choose a future date and time.'
  return errors
}
