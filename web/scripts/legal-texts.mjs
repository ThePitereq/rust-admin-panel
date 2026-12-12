import { existsSync, writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

for (const name of ['terms', 'privacy']) {
  const file = fileURLToPath(new URL(`../public/${name}.txt`, import.meta.url))
  if (!existsSync(file)) writeFileSync(file, `Replace this file (web/public/${name}.txt) with your own text.\n`)
}
