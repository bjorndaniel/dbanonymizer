// Runs the test project under coverlet and leaves its Cobertura report at a fixed name.
// Usage: node .config/coverage-cobertura.mjs <outdir>
import { spawnSync } from 'node:child_process';
import { readdirSync, rmSync, renameSync, statSync, mkdirSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const [outArg] = process.argv.slice(2);
if (!outArg) {
  console.error('usage: node .config/coverage-cobertura.mjs <outdir>');
  process.exit(2);
}
const out = resolve(outArg);
mkdirSync(out, { recursive: true });

// coverlet stamps its file name with a time; keep only this run's report.
const stamped = /^coverage\.cobertura\..+\.xml$/;
for (const name of readdirSync(out)) if (stamped.test(name)) rmSync(join(out, name));

const run = spawnSync(
  'dotnet',
  ['test', '--project', 'tests/DBAnonymizer.Tests', '--coverlet', '--coverlet-output-format', 'cobertura', '--results-directory', out],
  { cwd: root, stdio: 'inherit' },
);
if (run.status !== 0) process.exit(run.status ?? 1);

const produced = readdirSync(out)
  .filter((name) => stamped.test(name))
  .sort((a, b) => statSync(join(out, b)).mtimeMs - statSync(join(out, a)).mtimeMs);
if (produced.length === 0) {
  console.error(`no Cobertura report written to ${out}`);
  process.exit(1);
}
renameSync(join(out, produced[0]), join(out, 'coverage.cobertura.xml'));
