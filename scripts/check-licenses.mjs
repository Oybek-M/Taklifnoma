import { execSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { resolve, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = dirname(fileURLToPath(import.meta.url));
const repoRoot = resolve(__dirname, '..');
const configPath = resolve(repoRoot, '.github/license-allowlist.json');

const config = JSON.parse(readFileSync(configPath, 'utf8'));
const allowedLicenses = new Set(config.allowed ?? []);
const exceptions = config.exceptions ?? {};

function parseSpdx(expression, allowList) {
  const tokens = expression.match(/\(|\)|\bAND\b|\bOR\b|[^\s()]+/g) ?? [];
  let pos = 0;

  function peek() {
    return tokens[pos];
  }

  function consume(expected) {
    const tok = tokens[pos];
    if (expected && tok !== expected) {
      throw new Error(`Expected token '${expected}' but got '${tok}' in '${expression}'`);
    }
    pos++;
    return tok;
  }

  function parsePrimary() {
    const tok = peek();
    if (!tok) {
      return false;
    }
    if (tok === '(') {
      consume('(');
      const res = parseOr();
      consume(')');
      return res;
    }
    pos++;
    return allowList.has(tok);
  }

  function parseAnd() {
    let result = parsePrimary();
    while (peek() === 'AND') {
      consume('AND');
      const right = parsePrimary();
      result = result && right;
    }
    return result;
  }

  function parseOr() {
    let result = parseAnd();
    while (peek() === 'OR') {
      consume('OR');
      const right = parseAnd();
      result = result || right;
    }
    return result;
  }

  try {
    const result = parseOr();
    if (pos < tokens.length) {
      return false;
    }
    return result;
  } catch {
    return false;
  }
}

function matchException(pkgName) {
  for (const [key, details] of Object.entries(exceptions)) {
    if (key.endsWith('*')) {
      const prefix = key.slice(0, -1);
      if (pkgName.startsWith(prefix)) {
        return { key, details };
      }
    } else if (key === pkgName) {
      return { key, details };
    }
  }
  return null;
}

console.log('Running pnpm -r licenses list --prod --json ...');
const pnpmOutput = execSync('pnpm -r licenses list --prod --json', {
  cwd: repoRoot,
  encoding: 'utf8',
  maxBuffer: 50 * 1024 * 1024
});

const data = JSON.parse(pnpmOutput);
const usedExceptions = new Set();
const errors = [];
let totalPackages = 0;

for (const [licenseGroup, packages] of Object.entries(data)) {
  if (!Array.isArray(packages)) continue;

  for (const pkg of packages) {
    totalPackages++;
    const pkgName = pkg.name;
    const pkgVersion = Array.isArray(pkg.versions) ? pkg.versions.join(', ') : pkg.version ?? '';
    const pkgLicense = pkg.license ?? licenseGroup;

    const matched = matchException(pkgName);
    if (matched) {
      usedExceptions.add(matched.key);
      if (matched.details.license === pkgLicense) {
        // Exception matched and license matches
        continue;
      } else {
        errors.push(
          `Package '${pkgName}@${pkgVersion}' matches exception '${matched.key}', but license '${pkgLicense}' does not match expected exception license '${matched.details.license}'`
        );
        continue;
      }
    }

    if (!pkgLicense || pkgLicense === 'Unknown') {
      errors.push(`Package '${pkgName}@${pkgVersion}' has unknown or missing license`);
      continue;
    }

    const isAllowed = parseSpdx(pkgLicense, allowedLicenses);
    if (!isAllowed) {
      errors.push(`Package '${pkgName}@${pkgVersion}' has disallowed license '${pkgLicense}'`);
    }
  }
}

// Check for unused exceptions
for (const key of Object.keys(exceptions)) {
  if (!usedExceptions.has(key)) {
    console.warn(`WARNING: License exception '${key}' matched nothing.`);
  }
}

if (errors.length > 0) {
  console.error(`\nFound ${errors.length} license issue(s):`);
  for (const err of errors) {
    console.error(`  - ${err}`);
  }
  process.exit(1);
}

console.log(`License check passed: ${totalPackages} packages verified across all allowed licenses and exceptions.`);
