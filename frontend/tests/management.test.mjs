import { test } from 'node:test'
import assert from 'node:assert/strict'
import { buildPatch, localDateTime } from '../src/utils/management.ts'

const link = { title: 'Guide', originalUrl: 'https://example.org/', expiresAt: '2027-02-03T11:30:23+03:00' }

test('unchanged inputs omit all fields including seconds lost in the date input', () => {
  assert.deepEqual(buildPatch(link, link.originalUrl, link.title, localDateTime(link.expiresAt)), {})
})

test('clearing optional fields sends explicit nulls', () => {
  assert.deepEqual(buildPatch(link, link.originalUrl, '', ''), { title: null, expiresAt: null })
})

test('editing a destination leaves an expired timestamp untouched', () => {
  const expired = { ...link, expiresAt: '2020-01-01T00:00:00Z' }
  assert.deepEqual(buildPatch(expired, 'https://example.org/new', link.title, localDateTime(expired.expiresAt)),
    { originalUrl: 'https://example.org/new' })
})

test('new local expiration is sent as UTC and round trips', () => {
  const local = '2031-03-01T08:30'
  const patch = buildPatch(link, link.originalUrl, link.title, local)
  assert.equal(patch.expiresAt, new Date(local).toISOString())
  assert.equal(localDateTime(patch.expiresAt), local)
})
