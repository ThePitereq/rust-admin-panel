import { existsSync, writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const defaults = {
  'terms.txt': 'Replace this file (web/public/terms.txt) with your own text.\n',
  'privacy.txt': 'Replace this file (web/public/privacy.txt) with your own text.\n',
  'config.json': JSON.stringify({ title: 'Rust Server Map' }, null, 2) + '\n',
}

for (const [name, content] of Object.entries(defaults)) {
  const file = fileURLToPath(new URL(`../public/${name}`, import.meta.url))
  if (!existsSync(file)) writeFileSync(file, content)
}
