import assert from 'node:assert/strict'
import { execFileSync, spawn } from 'node:child_process'
import { once } from 'node:events'
import { chromium } from 'playwright-core'
import { preview } from 'vite'

const api = 'http://127.0.0.1:5088'
const site = 'http://127.0.0.1:5178'
const alias = 'QA-' + crypto.randomUUID().slice(0, 12)
const destination = site + '/?test=' + alias
const server = spawn('dotnet', ['Shortify.API.dll', '--urls', api, '--PublicBaseUrl', api,
  '--ConnectionStrings:Shortify', 'Server=localhost;Database=Shortify_Tests;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'],
{ cwd: '../backend/src/Shortify.API/bin/Debug/net10.0', windowsHide: true })
let browser, web
try {
  // Require this process to own the port before sending any test data.
  server.stderr.pipe(process.stderr)
  await new Promise((resolve, reject) => {
    const timer = setTimeout(() => reject(Error('API startup timed out')), 15000)
    server.once('error', reject)
    server.once('exit', () => reject(Error('API exited during startup')))
    server.stdout.on('data', chunk => {
      if (chunk.toString().includes('Now listening on: ' + api)) {
        clearTimeout(timer)
        resolve()
      }
    })
  })
  web = await preview({ configFile: false, preview: {
    host: '127.0.0.1', port: 5178, strictPort: true, proxy: { '/api': api, '/health': api },
  } })
  browser = await chromium.launch({ channel: process.env.BROWSER_CHANNEL || 'msedge' })
  const page = await browser.newPage({ colorScheme: 'light', permissions: ['clipboard-read', 'clipboard-write'] })
  page.setDefaultTimeout(7000)
  const errors = []
  page.on('pageerror', error => errors.push(error.message))
  const button = name => page.getByRole('button', { name, exact: true })
  const see = text => page.getByText(text, { exact: true }).first().waitFor()
  const choose = (label, value) => page.getByLabel(label).selectOption(value)

  async function themes(name) {
    for (const mode of ['dark', 'light']) {
      await button('Switch to ' + mode + ' mode').click()
      await button('Switch to ' + (mode === 'dark' ? 'light' : 'dark') + ' mode').waitFor()
      for (const width of [320, 768, 1280]) {
        await page.setViewportSize({ width, height: 840 })
        await page.evaluate(() => document.fonts.ready.then(() => true))
        await page.waitForFunction(() => document.documentElement.scrollWidth === innerWidth)
        if (process.env.QA_SHOTS && width !== 768)
          await page.screenshot({ path: 'test-results/' + [name, mode, width].join('-') + '.png',
            fullPage: true, animations: 'disabled' })
      }
    }
    console.log(name, 'passed both themes and three widths')
  }

  await page.goto(site)
  await themes('home')
  await button('Shorten URL').click()
  await see('Enter a URL to shorten.')
  await page.getByLabel('Destination URL').fill(destination)
  await button('Advanced options').press('Enter')
  await page.getByLabel('Custom alias').fill(alias)
  await page.getByLabel('Title').fill('QA title')
  await page.getByLabel('Expiration').fill('2099-01-01T10:30')
  await button('Shorten URL').click()
  await button('Copy link').click()
  assert.equal(await page.evaluate(() => navigator.clipboard.readText()), api + '/' + alias)
  const popup = page.waitForEvent('popup')
  await page.getByRole('link', { name: api + '/' + alias }).click()
  const redirected = await popup
  await redirected.waitForURL(destination)
  await redirected.close()
  await button('Shorten URL').click()
  await see('That alias is taken. Try a different one.')

  const overview = '**/api/analytics/overview?days=7'
  await page.route(overview, async route => {
    await see('Loading analytics')
    await route.abort()
  }, { times: 1 })
  await page.getByRole('link', { name: 'Dashboard' }).press('Enter')
  await see('Could not reach Shortify. Check your connection and try again.')
  await button('Retry').click()
  await button('Edit ' + alias).waitFor()
  await page.locator('.recharts-surface').first().waitFor()
  await themes('dashboard')
  await choose('Analytics date range', '30')
  await page.getByRole('link', { name: 'Analytics for ' + alias + ', 1 clicks' }).click()
  await see('Lifetime clicks')
  assert.equal(await page.getByLabel('Analytics date range').inputValue(), '30')
  await choose('Analytics date range', '90')
  await see('Lifetime clicks')
  await button('Refresh analytics').click()
  await themes('details')
  await page.getByText('Back to dashboard').click()
  await button('New link').press('Enter')
  await page.getByRole('dialog').waitFor()
  await page.keyboard.press('Escape')
  await page.getByRole('dialog').waitFor({ state: 'hidden' })
  assert.ok(await button('New link').evaluate(el => el === document.activeElement))
  await button('Edit ' + alias).click()
  await page.getByLabel('Title').fill('Edited QA')
  await button('Clear expiration').click()
  await button('Save changes').click()
  await see('Changes saved')
  await see('Edited QA')
  await button('Disable ' + alias).click()
  await button('Enable ' + alias).waitFor()
  assert.equal((await page.request.get(api + '/' + alias)).status(), 404)
  await page.getByRole('button', { name: /^Disabled/ }).click()
  await button('Enable ' + alias).click()
  await see('No matching links')
  await button('Clear filters').click()
  await page.getByLabel('Search links').fill('missing-' + alias)
  await see('No matching links')
  await button('Clear filters').click()
  await choose('Sort links', 'clickCount-desc')
  await button('Delete ' + alias).click()
  await button('Delete link').click()
  await see('Link deleted')
  await see('No links yet')
  await see('No clicks in this period')
  assert.equal((await page.request.get(api + '/' + alias)).status(), 404)

  for (let i = 0; i < 5; i++) {
    const seed = await page.request.post(api + '/api/links', { data: { originalUrl: destination, title: 'Row ' + i } })
    assert.equal(seed.status(), 201)
  }
  await button('New link').click()
  await page.getByLabel('Destination URL').fill(destination)
  await button('Shorten URL').click()
  await see('Your short link is ready')
  await button('Close').click()
  await choose('Rows per page', '5')
  await button('Next page').click()
  await see('Row 0')
  await button('Previous page').click()
  await see('Row 4')
  await choose('Sort links', 'createdAt-asc')
  await see('Row 0')

  await page.goto(site + '/missing')
  await see('Page not found')
  await themes('missing')
  await button('Switch to dark mode').click()
  await page.reload()
  await button('Switch to light mode').waitFor()
  await page.addInitScript(() => Object.defineProperty(window, 'localStorage', {
    get() { throw new DOMException('Blocked', 'SecurityError') },
  }))
  await page.goto(site + '/dashboard/links/999999999')
  await see('This link is no longer available.')
  await button('Switch to dark mode').click()
  await button('Switch to light mode').waitFor()
  assert.deepEqual(errors, [])
  console.log('Browser workflow passed')
} finally {
  await browser?.close()
  await web?.close()
  if (server.kill()) await once(server, 'exit')
  if (browser) execFileSync('sqlcmd', ['-S', 'localhost', '-E', '-C', '-b', '-d', 'Shortify_Tests', '-Q',
    `SET XACT_ABORT ON
     BEGIN TRANSACTION
     DELETE FROM ClickEvents WHERE ShortLinkId IN (SELECT Id FROM ShortLinks WHERE OriginalUrl = '${destination}')
     DELETE FROM ShortLinks WHERE OriginalUrl = '${destination}'
     COMMIT`])
}
