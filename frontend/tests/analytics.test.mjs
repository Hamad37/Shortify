import { test } from 'node:test'
import assert from 'node:assert/strict'
import { analyticsPath, selectedRange, chartDomain, formatDay } from '../src/utils/analytics.ts'

test('date selector defaults to a week and rejects unsupported URL inputs', () => {
  for (const value of [null, '', '0', '14', '30days', '90&days=7']) assert.equal(selectedRange(value), 7)
})

test('overview and individual views use the same selected period', () => {
  for (const days of [7, 30, 90]) {
    assert.equal(selectedRange(String(days)), days)
    assert.equal(analyticsPath(days), 'analytics/overview?days=' + days)
    assert.equal(analyticsPath(days, '42'), 'links/42/analytics?days=' + days)
  }
})

test('calendar labels keep the UTC date even in a negative offset time zone', () => {
  assert.equal(formatDay('2028-02-29'), 'Feb 29')
  assert.equal(formatDay('2030-01-01'), 'Jan 1')
})

test('the scale starts at zero and leaves room above peak clicks', () => {
  assert.deepEqual(chartDomain(0), [0, 1])
  assert.deepEqual(chartDomain(1), [0, 2])
  assert.ok(chartDomain(100)[1] > 100)
})
