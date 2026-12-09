// Copies the brand assets from the repository's assets/ folder (the single source of truth for logos, icons and colours)
// into web/brand/, where the Angular build can reach them. Run after changing anything in assets/:
//   node scripts/sync-brand.mjs
// NestSlate.ArchitectureTests fails when web/brand/ differs from assets/.
import { cpSync, mkdirSync, readdirSync, rmSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const web = join(dirname(fileURLToPath(import.meta.url)), '..');
const assets = join(web, '..', 'assets');
const brand = join(web, 'brand');

/** Folders copied from assets/ and the file types taken from each. */
const folders = [
  { from: 'svg', pattern: /\.svg$/ },
  { from: 'ico', pattern: /\.(ico|png|webmanifest)$/ },
  { from: 'colors', pattern: /^palette\.json$/ },
];

rmSync(brand, { recursive: true, force: true });
for (const { from, pattern } of folders) {
  mkdirSync(join(brand, from), { recursive: true });
  for (const file of readdirSync(join(assets, from)).filter((f) => pattern.test(f))) {
    cpSync(join(assets, from, file), join(brand, from, file));
  }
}
console.log(`Brand assets synced to ${brand}`);
