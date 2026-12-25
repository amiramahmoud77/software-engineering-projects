import { after, before, test } from 'node:test';
import assert from 'node:assert/strict';
import { spawn, execFileSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { PrismaClient } from '@prisma/client';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const dbPath = path.join(root, 'database', 'test.db');
const port = 4310;
const base = `http://127.0.0.1:${port}/api`;

process.env.DATABASE_URL = 'file:../database/test.db';
const prisma = new PrismaClient();

const env = {
  ...process.env,
  DATABASE_URL: 'file:../database/test.db',
  PORT: String(port),
  NODE_ENV: 'test',
  JWT_SECRET: 'test-secret',
  TZ: 'Africa/Cairo',
  CLIENT_ORIGIN: 'http://localhost:5173',
};

let server;
let secondServer;
const secondBase = `http://127.0.0.1:${port + 1}/api`;

function isoOffset(days) {
  const date = new Date();
  date.setDate(date.getDate() + days);
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}

function cookieFrom(response) {
  const list = response.headers.getSetCookie ? response.headers.getSetCookie() : [];
  const session = list.find((value) => value.startsWith('rrs_session='));
  return session ? session.split(';')[0] : '';
}

async function api(method, endpoint, options = {}) {
  const response = await fetch((options.base || base) + endpoint, {
    method,
    headers: {
      'content-type': 'application/json',
      ...(options.cookie ? { cookie: options.cookie } : {}),
    },
    body: options.body === undefined ? undefined : JSON.stringify(options.body),
  });
  const text = await response.text();
  let data = null;
  try {
    data = text ? JSON.parse(text) : null;
  } catch {
    data = text;
  }
  return { status: response.status, data, cookie: cookieFrom(response) };
}

async function waitForServer(target = base) {
  for (let attempt = 0; attempt < 80; attempt += 1) {
    try {
      const response = await fetch(`${target}/health`);
      if (response.ok) return;
    } catch {
      /* server not ready yet */
    }
    await new Promise((resolve) => setTimeout(resolve, 250));
  }
  throw new Error('API did not start');
}

before(async () => {
  if (fs.existsSync(dbPath)) fs.rmSync(dbPath);
  execFileSync('npx', ['prisma', 'migrate', 'deploy'], { cwd: root, env, stdio: 'ignore' });
  execFileSync('npx', ['tsx', 'prisma/seed.ts', '--force'], { cwd: root, env, stdio: 'ignore' });

  server = spawn('npx', ['tsx', 'backend/src/server.ts'], { cwd: root, env, stdio: 'ignore', detached: true });
  secondServer = spawn('npx', ['tsx', 'backend/src/server.ts'], {
    cwd: root,
    env: { ...env, PORT: String(port + 1) },
    stdio: 'ignore',
    detached: true,
  });
  await waitForServer();
  await waitForServer(secondBase);
});

after(async () => {
  for (const child of [server, secondServer]) {
    if (!child || !child.pid) continue;
    try {
      process.kill(-child.pid, 'SIGTERM');
    } catch {
      child.kill('SIGTERM');
    }
  }
  await prisma.$disconnect();
  if (fs.existsSync(dbPath)) fs.rmSync(dbPath);
});

const state = { customerCookie: '', adminCookie: '', tableId: 0, slotId: 0, reservationId: 0 };

test('health endpoint responds', async () => {
  const response = await api('GET', '/health');
  assert.equal(response.status, 200);
  assert.equal(response.data.status, 'ok');
});

test('customer can register and receives a session', async () => {
  const response = await api('POST', '/auth/register', {
    body: { name: 'يوسف تجربة', email: 'yousef@example.test', phone: '01011112222', password: 'Passw0rd!' },
  });
  assert.equal(response.status, 201);
  assert.equal(response.data.user.role, 'CUSTOMER');
  assert.ok(response.cookie.startsWith('rrs_session='));
  state.customerCookie = response.cookie;
});

test('duplicate registration is rejected', async () => {
  const response = await api('POST', '/auth/register', {
    body: { name: 'يوسف تجربة', email: 'yousef@example.test', phone: '01011112222', password: 'Passw0rd!' },
  });
  assert.equal(response.status, 409);
  assert.equal(response.data.error.code, 'EMAIL_TAKEN');
});

test('login rejects a wrong password', async () => {
  const response = await api('POST', '/auth/login', { body: { email: 'yousef@example.test', password: 'wrong-pass' } });
  assert.equal(response.status, 401);
});

test('session returns the signed-in user', async () => {
  const response = await api('GET', '/auth/me', { cookie: state.customerCookie });
  assert.equal(response.status, 200);
  assert.equal(response.data.user.email, 'yousef@example.test');
});

test('protected endpoint requires a session', async () => {
  const response = await api('GET', '/bookings/reservations');
  assert.equal(response.status, 401);
});

test('catalog exposes zones and time slots', async () => {
  const zones = await api('GET', '/zones');
  const slots = await api('GET', '/timeslots');
  assert.equal(zones.status, 200);
  assert.equal(zones.data.zones.length, 4);
  assert.equal(slots.data.slots.length, 6);
  state.slotId = slots.data.slots[3].id;
});

test('availability lists tables for a future date', async () => {
  const response = await api('GET', `/availability?date=${isoOffset(3)}&timeSlotId=${state.slotId}`);
  assert.equal(response.status, 200);
  assert.equal(response.data.tables.length, 16);
  const available = response.data.tables.filter((table) => table.available);
  assert.equal(available.length, 15);
  state.tableId = available[0].id;
});

test('rejects a booking in the past', async () => {
  const response = await api('POST', '/bookings/hold', {
    cookie: state.customerCookie,
    body: { tableId: state.tableId, date: isoOffset(-1), timeSlotId: state.slotId, guests: 2 },
  });
  assert.equal(response.status, 400);
  assert.equal(response.data.error.code, 'PAST_DATE');
});

test('rejects more guests than the table capacity', async () => {
  const response = await api('POST', '/bookings/hold', {
    cookie: state.customerCookie,
    body: { tableId: state.tableId, date: isoOffset(3), timeSlotId: state.slotId, guests: 20 },
  });
  assert.equal(response.status, 400);
  assert.equal(response.data.error.code, 'CAPACITY_EXCEEDED');
});

test('voucher validation rejects unknown and expired codes', async () => {
  const unknown = await api('POST', '/vouchers/validate', { body: { code: 'NOPE404', amount: 200 } });
  const expired = await api('POST', '/vouchers/validate', { body: { code: 'EID15', amount: 200 } });
  const paused = await api('POST', '/vouchers/validate', { body: { code: 'PAUSED5', amount: 200 } });
  assert.equal(unknown.status, 400);
  assert.equal(unknown.data.error.code, 'VOUCHER_INVALID');
  assert.equal(expired.data.error.code, 'VOUCHER_EXPIRED');
  assert.equal(paused.data.error.code, 'VOUCHER_INACTIVE');
});

test('voucher validation computes the discount', async () => {
  const response = await api('POST', '/vouchers/validate', { body: { code: 'WELCOME10', amount: 200 } });
  assert.equal(response.status, 200);
  assert.equal(response.data.voucher.discountAmount, 20);
  assert.equal(response.data.voucher.finalAmount, 180);
});

test('a hold reserves the table with the voucher discount', async () => {
  const response = await api('POST', '/bookings/hold', {
    cookie: state.customerCookie,
    body: { tableId: state.tableId, date: isoOffset(3), timeSlotId: state.slotId, guests: 2, voucherCode: 'WELCOME10' },
  });
  assert.equal(response.status, 201);
  assert.equal(response.data.draft.status, 'HELD');
  assert.equal(response.data.draft.voucherCode, 'WELCOME10');
  assert.equal(response.data.draft.discountAmount, response.data.draft.table.deposit * 0.1);
  state.draftId = response.data.draft.id;
});

test('a second user cannot hold the same table and slot', async () => {
  const other = await api('POST', '/auth/register', {
    body: { name: 'عميل ثانٍ', email: 'second@example.test', phone: '01011113333', password: 'Passw0rd!' },
  });
  const response = await api('POST', '/bookings/hold', {
    cookie: other.cookie,
    body: { tableId: state.tableId, date: isoOffset(3), timeSlotId: state.slotId, guests: 2 },
  });
  assert.equal(response.status, 409);
  assert.ok(['TABLE_TAKEN', 'TABLE_HELD'].includes(response.data.error.code));
});

test('concurrent holds on one table produce exactly one winner', async () => {
  const availability = await api('GET', `/availability?date=${isoOffset(4)}&timeSlotId=${state.slotId}`);
  const target = availability.data.tables.filter((table) => table.available)[1];

  const cookies = [];
  for (let index = 0; index < 6; index += 1) {
    const registered = await api('POST', '/auth/register', {
      body: { name: `متسابق ${index}`, email: `race${index}@example.test`, phone: `0102222000${index}`, password: 'Passw0rd!' },
    });
    cookies.push(registered.cookie);
  }

  const attempts = await Promise.all(
    cookies.map((cookie) =>
      api('POST', '/bookings/hold', {
        cookie,
        body: { tableId: target.id, date: isoOffset(4), timeSlotId: state.slotId, guests: 2 },
      })
    )
  );

  const winners = attempts.filter((attempt) => attempt.status === 201);
  const conflicts = attempts.filter((attempt) => attempt.status === 409);
  assert.equal(winners.length, 1);
  assert.equal(conflicts.length, 5);
});

test('a failed payment releases the hold', async () => {
  const availability = await api('GET', `/availability?date=${isoOffset(5)}&timeSlotId=${state.slotId}`);
  const target = availability.data.tables.filter((table) => table.available)[2];

  const hold = await api('POST', '/bookings/hold', {
    cookie: state.customerCookie,
    body: { tableId: target.id, date: isoOffset(5), timeSlotId: state.slotId, guests: 2 },
  });
  assert.equal(hold.status, 201);

  const payment = await api('POST', '/payments', {
    cookie: state.customerCookie,
    body: {
      draftId: hold.data.draft.id,
      outcome: 'FAILURE',
    },
  });
  assert.equal(payment.status, 402);
  assert.equal(payment.data.error.code, 'PAYMENT_FAILED');

  const after = await api('GET', `/availability?date=${isoOffset(5)}&timeSlotId=${state.slotId}`);
  const table = after.data.tables.find((item) => item.id === target.id);
  assert.equal(table.available, true);
});

test('a successful payment creates a confirmed reservation', async () => {
  const payment = await api('POST', '/payments', {
    cookie: state.customerCookie,
    body: {
      draftId: state.draftId,
      outcome: 'SUCCESS',
    },
  });
  assert.equal(payment.status, 201);
  assert.equal(payment.data.reservation.status, 'CONFIRMED');
  assert.equal(payment.data.payment.paymentStatus, 'SUCCESSFUL');
  assert.match(payment.data.reservation.bookingReference, /^RSV-\d{8}-[A-Z0-9]{4}$/);
  state.reservationId = payment.data.reservation.id;
});

test('a paid reservation blocks the slot for everyone else', async () => {
  const response = await api('POST', '/bookings/hold', {
    cookie: state.customerCookie,
    body: { tableId: state.tableId, date: isoOffset(3), timeSlotId: state.slotId, guests: 2 },
  });
  assert.equal(response.status, 409);
  assert.equal(response.data.error.code, 'TABLE_TAKEN');
});

test('the reservation appears in the customer list', async () => {
  const response = await api('GET', '/bookings/reservations', { cookie: state.customerCookie });
  assert.equal(response.status, 200);
  assert.ok(response.data.reservations.some((item) => item.id === state.reservationId));
});

test('the customer can cancel and the deposit is refunded', async () => {
  const response = await api('POST', `/bookings/reservations/${state.reservationId}/cancel`, { cookie: state.customerCookie });
  assert.equal(response.status, 200);
  assert.equal(response.data.reservation.status, 'CANCELLED');
  assert.equal(response.data.reservation.payment.paymentStatus, 'REFUNDED');
});

test('a cancelled reservation cannot be cancelled twice', async () => {
  const response = await api('POST', `/bookings/reservations/${state.reservationId}/cancel`, { cookie: state.customerCookie });
  assert.equal(response.status, 409);
  assert.equal(response.data.error.code, 'ALREADY_CANCELLED');
});

test('admin signs in and a customer is blocked from admin routes', async () => {
  const admin = await api('POST', '/auth/login', { body: { email: 'admin@restaurant.test', password: 'Admin@12345', adminOnly: true } });
  assert.equal(admin.status, 200);
  assert.equal(admin.data.user.role, 'ADMIN');
  state.adminCookie = admin.cookie;

  const blocked = await api('GET', '/admin/overview', { cookie: state.customerCookie });
  assert.equal(blocked.status, 403);

  const anonymous = await api('GET', '/admin/overview');
  assert.equal(anonymous.status, 401);
});

test('overview returns live statistics', async () => {
  const response = await api('GET', '/admin/overview', { cookie: state.adminCookie });
  assert.equal(response.status, 200);
  assert.equal(response.data.stats.totalTables, 16);
  assert.ok(response.data.stats.totalReservations >= 8);
  assert.ok(response.data.charts.daily.length === 7);
});

test('admin can create, edit and delete zones and tables', async () => {
  const zone = await api('POST', '/admin/zones', {
    cookie: state.adminCookie,
    body: { name: 'منطقة اختبار', nameEn: 'Test Zone', description: 'وصف', image: '/images/zone-indoor.jpg' },
  });
  assert.equal(zone.status, 201);
  const zoneId = zone.data.zone.id;

  const table = await api('POST', '/admin/tables', {
    cookie: state.adminCookie,
    body: { tableNumber: 99, capacity: 4, deposit: 200, zoneId, status: 'AVAILABLE' },
  });
  assert.equal(table.status, 201);
  const tableId = table.data.table.id;

  const edited = await api('PATCH', `/admin/tables/${tableId}`, { cookie: state.adminCookie, body: { capacity: 6 } });
  assert.equal(edited.data.table.capacity, 6);

  const blocked = await api('DELETE', `/admin/zones/${zoneId}`, { cookie: state.adminCookie });
  assert.equal(blocked.status, 409);
  assert.equal(blocked.data.error.code, 'ZONE_HAS_TABLES');

  const removedTable = await api('DELETE', `/admin/tables/${tableId}`, { cookie: state.adminCookie });
  assert.equal(removedTable.status, 200);
  const removedZone = await api('DELETE', `/admin/zones/${zoneId}`, { cookie: state.adminCookie });
  assert.equal(removedZone.status, 200);
});

test('admin voucher lifecycle works', async () => {
  const created = await api('POST', '/admin/vouchers', {
    cookie: state.adminCookie,
    body: { code: 'TEST50', discount: 50, expiryDate: new Date(Date.now() + 5 * 86400000).toISOString(), isActive: true },
  });
  assert.equal(created.status, 201);
  const voucherId = created.data.voucher.id;

  const valid = await api('POST', '/vouchers/validate', { body: { code: 'TEST50', amount: 200 } });
  assert.equal(valid.data.voucher.discountAmount, 100);

  await api('PATCH', `/admin/vouchers/${voucherId}`, { cookie: state.adminCookie, body: { isActive: false } });
  const paused = await api('POST', '/vouchers/validate', { body: { code: 'TEST50', amount: 200 } });
  assert.equal(paused.data.error.code, 'VOUCHER_INACTIVE');

  const removed = await api('DELETE', `/admin/vouchers/${voucherId}`, { cookie: state.adminCookie });
  assert.equal(removed.status, 200);
});

test('admin can move a reservation to completed, and that state is final', async () => {
  const availability = await api('GET', `/availability?date=${isoOffset(6)}&timeSlotId=${state.slotId}`);
  const target = availability.data.tables.filter((table) => table.available)[3];

  const hold = await api('POST', '/bookings/hold', {
    cookie: state.customerCookie,
    body: { tableId: target.id, date: isoOffset(6), timeSlotId: state.slotId, guests: 2 },
  });
  const payment = await api('POST', '/payments', {
    cookie: state.customerCookie,
    body: {
      draftId: hold.data.draft.id,
      outcome: 'SUCCESS',
    },
  });
  assert.equal(payment.status, 201);
  const reservationId = payment.data.reservation.id;

  const completed = await api('PATCH', `/admin/reservations/${reservationId}/status`, {
    cookie: state.adminCookie,
    body: { status: 'COMPLETED' },
  });
  assert.equal(completed.status, 200);
  assert.equal(completed.data.reservation.status, 'COMPLETED');

  const invalid = await api('PATCH', `/admin/reservations/${reservationId}/status`, {
    cookie: state.adminCookie,
    body: { status: 'CANCELLED' },
  });
  assert.equal(invalid.status, 409);
  assert.equal(invalid.data.error.code, 'INVALID_TRANSITION');
});

test('an expired hold frees the table again', async () => {
  const availability = await api('GET', `/availability?date=${isoOffset(7)}&timeSlotId=${state.slotId}`);
  const target = availability.data.tables.filter((table) => table.available)[4];

  const hold = await api('POST', '/bookings/hold', {
    cookie: state.customerCookie,
    body: { tableId: target.id, date: isoOffset(7), timeSlotId: state.slotId, guests: 2 },
  });
  assert.equal(hold.status, 201);

  await prisma.bookingDraft.update({
    where: { id: hold.data.draft.id },
    data: { expiresAt: new Date(Date.now() - 60000) },
  });

  const expired = await api('GET', `/bookings/hold/${hold.data.draft.id}`, { cookie: state.customerCookie });
  assert.equal(expired.status, 409);
  assert.equal(expired.data.error.code, 'HOLD_EXPIRED');

  const after = await api('GET', `/availability?date=${isoOffset(7)}&timeSlotId=${state.slotId}`);
  assert.equal(after.data.tables.find((table) => table.id === target.id).available, true);

  const draft = await prisma.bookingDraft.findUnique({ where: { id: hold.data.draft.id } });
  assert.equal(draft.status, 'EXPIRED');
});

test('customers list and history are available to admin', async () => {
  const customers = await api('GET', '/admin/customers', { cookie: state.adminCookie });
  assert.equal(customers.status, 200);
  assert.ok(customers.data.customers.some((customer) => customer.email === 'yousef@example.test'));

  const target = customers.data.customers.find((customer) => customer.email === 'yousef@example.test');
  const detail = await api('GET', `/admin/customers/${target.id}`, { cookie: state.adminCookie });
  assert.equal(detail.status, 200);
  assert.ok(detail.data.customer.reservations.length >= 2);
});

test('admin settings update and reach the public endpoint', async () => {
  const current = await api('GET', '/admin/settings', { cookie: state.adminCookie });
  const updated = await api('PUT', '/admin/settings', {
    cookie: state.adminCookie,
    body: { ...current.data.settings, cancellationHours: 12 },
  });
  assert.equal(updated.status, 200);
  assert.equal(updated.data.settings.cancellationHours, 12);

  const publicSettings = await api('GET', '/settings');
  assert.equal(publicSettings.data.settings.cancellationHours, 12);
});

test('profile update and password change work', async () => {
  const updated = await api('PATCH', '/auth/profile', {
    cookie: state.customerCookie,
    body: { name: 'يوسف أمشه', email: 'yousef@example.test', phone: '01099998888' },
  });
  assert.equal(updated.status, 200);
  assert.equal(updated.data.user.phone, '01099998888');

  const changed = await api('POST', '/auth/change-password', {
    cookie: state.customerCookie,
    body: { currentPassword: 'Passw0rd!', newPassword: 'NewPassw0rd!' },
  });
  assert.equal(changed.status, 200);

  const login = await api('POST', '/auth/login', { body: { email: 'yousef@example.test', password: 'NewPassw0rd!' } });
  assert.equal(login.status, 200);
});

test('logout clears the session', async () => {
  const response = await api('POST', '/auth/logout', { cookie: state.customerCookie });
  assert.equal(response.status, 200);
});

test('two server processes cannot double book the same table', async () => {
  const date = isoOffset(8);
  const availability = await api('GET', `/availability?date=${date}&timeSlotId=${state.slotId}`);
  const target = availability.data.tables.filter((table) => table.available)[5];

  const cookies = [];
  for (let index = 0; index < 6; index += 1) {
    const registered = await api('POST', '/auth/register', {
      body: { name: `مثيل ${index}`, email: `multi${index}@example.test`, phone: `0103333000${index}`, password: 'Passw0rd!' },
    });
    cookies.push(registered.cookie);
  }

  const attempts = await Promise.all(
    cookies.map((cookie, index) =>
      api('POST', '/bookings/hold', {
        cookie,
        base: index % 2 === 0 ? base : secondBase,
        body: { tableId: target.id, date, timeSlotId: state.slotId, guests: 2 },
      })
    )
  );

  const winners = attempts.filter((attempt) => attempt.status === 201);
  assert.equal(winners.length, 1);

  const liveHolds = await prisma.bookingDraft.count({
    where: { tableId: target.id, date, timeSlotId: state.slotId, status: 'HELD' },
  });
  assert.equal(liveHolds, 1);

  const winnerIndex = attempts.findIndex((attempt) => attempt.status === 201);
  const paid = await api('POST', '/payments', {
    cookie: cookies[winnerIndex],
    base: winnerIndex % 2 === 0 ? base : secondBase,
    body: { draftId: winners[0].data.draft.id, outcome: 'SUCCESS' },
  });
  assert.equal(paid.status, 201);
});

test('the database itself rejects a second active reservation for one slot', async () => {
  const existing = await prisma.reservation.findFirst({
    where: { status: 'CONFIRMED' },
    orderBy: { id: 'desc' },
  });
  assert.ok(existing);

  await assert.rejects(
    () =>
      prisma.reservation.create({
        data: {
          bookingReference: 'RSV-DUPLICATE-0001',
          userId: existing.userId,
          tableId: existing.tableId,
          date: existing.date,
          timeSlotId: existing.timeSlotId,
          guests: 2,
          totalAmount: 100,
          depositAmount: 100,
          finalAmount: 100,
          status: 'CONFIRMED',
        },
      }),
    /Unique constraint/i
  );
});

test('an overlapping time slot cannot be booked for the same table', async () => {
  const overlapping = await prisma.timeSlot.create({
    data: { startTime: '19:00', endTime: '21:00', duration: 120 },
  });

  try {
    const date = isoOffset(9);
    const availability = await api('GET', `/availability?date=${date}&timeSlotId=${state.slotId}`);
    const target = availability.data.tables.filter((table) => table.available)[6];

    const relogin = await api('POST', '/auth/login', { body: { email: 'yousef@example.test', password: 'NewPassw0rd!' } });
    assert.equal(relogin.status, 200);

    const hold = await api('POST', '/bookings/hold', {
      cookie: relogin.cookie,
      body: { tableId: target.id, date, timeSlotId: state.slotId, guests: 2 },
    });
    assert.equal(hold.status, 201);

    const conflicting = await api('POST', '/bookings/hold', {
      cookie: relogin.cookie,
      body: { tableId: target.id, date, timeSlotId: overlapping.id, guests: 2 },
    });
    assert.equal(conflicting.status, 409);
    assert.equal(conflicting.data.error.code, 'TABLE_HELD');
  } finally {
    await prisma.bookingDraft.deleteMany({ where: { timeSlotId: overlapping.id } });
    await prisma.timeSlot.delete({ where: { id: overlapping.id } });
  }
});
