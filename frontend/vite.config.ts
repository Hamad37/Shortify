import { execFileSync } from 'node:child_process'
import { mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { Agent } from 'node:https'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'

function localHttps() {
  const directory = mkdtempSync(join(tmpdir(), 'shortify-'))
  const file = join(directory, 'localhost.pem')
  const passphrase = crypto.randomUUID()
  try {
    execFileSync('dotnet', ['dev-certs', 'https', '--format', 'PEM', '--export-path', file, '--password', passphrase],
      { windowsHide: true })
    return { cert: readFileSync(file), key: readFileSync(join(directory, 'localhost.key')), passphrase }
  } finally {
    rmSync(directory, { recursive: true, force: true })
  }
}

export function localServer(port: number, target: string) {
  const https = localHttps()
  const agent = new Agent({ ca: https.cert })
  return {
    host: 'localhost',
    port,
    strictPort: true,
    https,
    proxy: { '/health': { target, agent }, '/api': { target, agent } },
  }
}

export default defineConfig(({ command }) => ({
  plugins: [react(), tailwindcss()],
  server: command === 'serve' ? localServer(5173, 'https://localhost:7080') : undefined,
}))
