export interface CreateLinkRequest {
  originalUrl: string
  customAlias?: string
  title?: string
  expiresAt?: string
}

export interface LinkQuery {
  page: number
  pageSize: number
  search: string
  status: LinkResponse['status'] | ''
  sortBy: 'createdAt' | 'clickCount'
  sortOrder: 'asc' | 'desc'
}

export interface LinkPage {
  items: LinkResponse[]
  page: number
  pageSize: number
  totalCount: number
}

export type LinkPatch = Partial<Pick<LinkResponse, 'originalUrl' | 'title' | 'expiresAt' | 'isActive'>>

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
