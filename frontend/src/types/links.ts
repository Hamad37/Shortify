export interface CreateLinkRequest {
  originalUrl: string
  customAlias?: string
  title?: string
  expiresAt?: string
}

export interface LinkResponse {
  id: number
  originalUrl: string
  shortCode: string
  shortUrl: string
  createdAt: string
  expiresAt: string | null
  title: string | null
  isActive: boolean
  status: 'active' | 'disabled' | 'expired'
  clickCount: number
  updatedAt: string | null
}
