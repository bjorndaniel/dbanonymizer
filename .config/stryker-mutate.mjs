// Runs Stryker.NET on the test project, mutating the given production files.
// Usage: node .config/stryker-mutate.mjs <outdir> <file>...   (repo-relative paths)
import { spawnSync } from 'node:child_process';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const testDir = resolve(root, 'tests', 'DBAnonymizer.Tests');
const [outArg, ...files] = process.argv.slice(2);
if (!outArg || files.length === 0) {
  console.error('usage: node .config/stryker-mutate.mjs <outdir> <file>...');
  process.exit(2);
}

// A local tool runs only after restore, and a fresh scratch copy has never been restored.
const restore = spawnSync('dotnet', ['tool', 'restore'], { cwd: root, stdio: 'inherit' });
if (restore.status !== 0) process.exit(restore.status ?? 1);

// Stryker finds the project to mutate from the test project's references, so it runs there.
const args = ['stryker', '--test-runner', 'mtp', '--output', resolve(outArg), '--reporter', 'json', '--reporter', 'cleartext'];
for (const file of files) args.push('-m', `**/${file.replace(/\\/g, '/')}`);

const run = spawnSync('dotnet', args, { cwd: testDir, stdio: 'inherit' });
process.exit(run.status ?? 1);
