import type { Server } from 'node:http';
import { createApp } from './app';
import { config } from './config';
import { prisma } from './prisma';
import { expireStaleHolds } from './services/booking';

const app = createApp();
let server: Server | undefined;

async function prepareDatabase() {
  try {
    await prisma.$queryRawUnsafe('PRAGMA journal_mode=WAL');
    await prisma.$queryRawUnsafe('PRAGMA busy_timeout=5000');
  } catch (error) {
    console.error('Could not set SQLite pragmas', error);
  }
}

async function shutdown() {
  clearInterval(sweeper);
  await new Promise<void>((resolve) => {
    if (!server) {
      resolve();
      return;
    }
    server.close(() => resolve());
  });
  await prisma.$disconnect();
  process.exit(0);
}

const sweeper = setInterval(() => {
  expireStaleHolds().catch((error) => console.error('Hold cleanup failed', error));
}, 60 * 1000);
sweeper.unref();

process.on('SIGINT', shutdown);
process.on('SIGTERM', shutdown);

prepareDatabase().finally(() => {
  server = app.listen(config.port, () => {
    console.log(`API ready on http://localhost:${config.port}`);
  });
});
