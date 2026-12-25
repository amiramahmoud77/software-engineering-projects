import fs from 'node:fs';
import path from 'node:path';

const root = path.resolve(import.meta.dirname, '..');
const example = path.join(root, '.env.example');
const target = path.join(root, '.env');

if (fs.existsSync(target)) {
  console.log('.env already exists, keeping it.');
} else if (!fs.existsSync(example)) {
  console.error('.env.example is missing.');
  process.exit(1);
} else {
  fs.copyFileSync(example, target);
  console.log('Created .env from .env.example.');
}
