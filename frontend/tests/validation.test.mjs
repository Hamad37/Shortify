import { test } from 'node:test'
import assert from 'node:assert/strict'
import { validateLink } from '../src/utils/validation.ts'

const originalUrl = 'https://example.org/docs?q=react#start'

test('valid links with and without optional fields', () => {
  assert.deepEqual(validateLink({ originalUrl }), {})
  assert.deepEqual(validateLink({ originalUrl, customAlias: 'A_b-9', title: 'Docs',
    expiresAt: '2099-01-01T00:00:00Z' }), {})
})

test('invalid destinations', () => {
  for (const url of ['', '/a', 'https://', 'https:///x', 'ftp://example.org', 'https://a b.co',
    'https://a@b.co', 'https://example.org/%zz', 'https://a.co/' + 'x'.repeat(2048)]) {
    assert.ok(validateLink({ originalUrl: url }).originalUrl)
  }
})

test('alias constraints and reserved names', () => {
  for (const customAlias of ['a', 'a b', 'API', 'DaShBoArD', 'abc!', 'x'.repeat(31)]) {
    assert.ok(validateLink({ originalUrl, customAlias }).customAlias)
  }
})

test('invalid expiration and long title', () => {
  const errors = validateLink({ originalUrl, expiresAt: '2000-01-01', title: 'x'.repeat(151) })
  assert.ok(errors.title)
  assert.ok(errors.expiresAt)
})
