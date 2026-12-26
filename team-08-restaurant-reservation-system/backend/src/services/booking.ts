import { prisma } from '../prisma';
import { ApiError, conflict, notFound } from '../lib/errors';
import { withLock } from '../lib/lock';
import { getSettings, SiteSettings } from './settings';
import { config } from '../config';

export const RESERVATION_STATUS = {
  CONFIRMED: 'CONFIRMED',
  COMPLETED: 'COMPLETED',
  CANCELLED: 'CANCELLED',
} as const;

const BLOCKING_STATUSES = ['CONFIRMED', 'COMPLETED', 'PENDING'];

export const draftInclude = {
  table: { include: { zone: true } },
  timeSlot: true,
} as const;

export const reservationInclude = {
  table: { include: { zone: true } },
  timeSlot: true,
  payment: true,
  user: { select: { id: true, name: true, email: true, phone: true } },
} as const;

export function round2(value: number): number {
  return Math.round(value * 100) / 100;
}

export function slotStart(date: string, startTime: string): Date {
  return new Date(`${date}T${startTime}:00`);
}

export function assertDateInRange(date: string, settings: SiteSettings) {
  const parsed = slotStart(date, '12:00');
  if (Number.isNaN(parsed.getTime())) {
    throw new ApiError(400, 'INVALID_DATE', 'التاريخ غير صحيح', 'Invalid date');
  }

  const today = new Date();
  today.setHours(0, 0, 0, 0);
  if (parsed.getTime() < today.getTime()) {
    throw new ApiError(400, 'PAST_DATE', 'لا يمكن اختيار تاريخ مضى', 'That date has already passed');
  }

  const limit = new Date(today);
  limit.setDate(limit.getDate() + settings.maxAdvanceDays);
  if (parsed.getTime() > limit.getTime()) {
    throw new ApiError(
      400,
      'TOO_FAR',
      `يمكن الحجز حتى ${settings.maxAdvanceDays} يوماً مقدماً فقط`,
      `Bookings open ${settings.maxAdvanceDays} days ahead only`
    );
  }
}

export function assertBookableDate(date: string, startTime: string, settings: SiteSettings) {
  assertDateInRange(date, settings);
  const start = slotStart(date, startTime);
  if (Number.isNaN(start.getTime())) {
    throw new ApiError(400, 'INVALID_DATE', 'التاريخ أو الوقت غير صحيح', 'Invalid date or time');
  }
  if (start.getTime() <= Date.now()) {
    throw new ApiError(400, 'PAST_DATE', 'لا يمكن الحجز في وقت مضى', 'You cannot book a time in the past');
  }
}

export async function expireStaleHolds() {
  return prisma.bookingDraft.updateMany({
    where: { status: 'HELD', expiresAt: { lt: new Date() } },
    data: { status: 'EXPIRED' },
  });
}

export async function resolveVoucher(code: string | undefined, amount: number) {
  const clean = (code || '').trim().toUpperCase();
  if (!clean) return { code: '', discount: 0, discountAmount: 0, finalAmount: round2(amount) };

  const voucher = await prisma.voucher.findUnique({ where: { code: clean } });
  if (!voucher) {
    throw new ApiError(400, 'VOUCHER_INVALID', 'كود الخصم غير صحيح', 'This voucher code is not valid');
  }
  if (!voucher.isActive) {
    throw new ApiError(400, 'VOUCHER_INACTIVE', 'كود الخصم غير مُفعّل', 'This voucher is not active');
  }
  if (voucher.expiryDate.getTime() < Date.now()) {
    throw new ApiError(400, 'VOUCHER_EXPIRED', 'انتهت صلاحية كود الخصم', 'This voucher has expired');
  }

  const discountAmount = round2((amount * voucher.discount) / 100);
  return {
    code: voucher.code,
    discount: voucher.discount,
    discountAmount,
    finalAmount: round2(Math.max(amount - discountAmount, 0)),
  };
}

export function slotBounds(slot: { startTime: string; endTime: string }) {
  const toMinutes = (value: string) => {
    const [hours, minutes] = value.split(':').map(Number);
    return hours * 60 + minutes;
  };
  const start = toMinutes(slot.startTime);
  let end = toMinutes(slot.endTime);
  if (end <= start) end += 24 * 60;
  return { start, end };
}

export function slotsOverlap(a: { startTime: string; endTime: string }, b: { startTime: string; endTime: string }) {
  const first = slotBounds(a);
  const second = slotBounds(b);
  return first.start < second.end && second.start < first.end;
}

export async function conflictingSlotIds(slotId: number) {
  const slots = await prisma.timeSlot.findMany({ select: { id: true, startTime: true, endTime: true } });
  const target = slots.find((slot) => slot.id === slotId);
  if (!target) return [slotId];
  return slots.filter((slot) => slot.id === slotId || slotsOverlap(target, slot)).map((slot) => slot.id);
}

export async function listAvailability(params: {
  date: string;
  timeSlotId?: number;
  guests?: number;
  zoneId?: number;
}) {
  const settings = await getSettings();
  const zones = await prisma.zone.findMany({ where: { status: 'ACTIVE' }, orderBy: { id: 'asc' } });
  const tables = await prisma.table.findMany({
    where: {
      ...(params.zoneId ? { zoneId: params.zoneId } : {}),
      ...(params.guests ? { capacity: { gte: params.guests } } : {}),
    },
    include: { zone: true },
    orderBy: { tableNumber: 'asc' },
  });

  if (!params.date) {
    return { zones, tables, availableTableIds: tables.map((table) => table.id), settings };
  }

  assertDateInRange(params.date, settings);

  const blocked = new Set<number>();
  if (params.timeSlotId) {
    const slotIds = await conflictingSlotIds(params.timeSlotId);
    const [reservations, holds] = await Promise.all([
      prisma.reservation.findMany({
        where: { date: params.date, timeSlotId: { in: slotIds }, status: { in: BLOCKING_STATUSES } },
        select: { tableId: true },
      }),
      prisma.bookingDraft.findMany({
        where: { date: params.date, timeSlotId: { in: slotIds }, status: 'HELD', expiresAt: { gt: new Date() } },
        select: { tableId: true },
      }),
    ]);
    for (const row of reservations) blocked.add(row.tableId);
    for (const row of holds) blocked.add(row.tableId);
  }

  const availableTableIds = tables
    .filter((table) => table.status === 'AVAILABLE' && !blocked.has(table.id))
    .map((table) => table.id);
  return { zones, tables, availableTableIds, settings };
}

export async function createHold(
  userId: number,
  input: { tableId: number; date: string; timeSlotId: number; guests: number; voucherCode?: string }
) {
  const settings = await getSettings();
  const table = await prisma.table.findUnique({ where: { id: input.tableId }, include: { zone: true } });
  if (!table) throw notFound('الترابيزة غير موجودة', 'Table not found');
  if (table.status !== 'AVAILABLE') {
    throw conflict('TABLE_UNAVAILABLE', 'هذه الترابيزة غير متاحة للحجز حالياً', 'This table is not open for booking');
  }

  const slot = await prisma.timeSlot.findUnique({ where: { id: input.timeSlotId } });
  if (!slot || !slot.isActive) throw notFound('الموعد غير متاح', 'This time slot is not available');

  if (input.guests > table.capacity) {
    throw new ApiError(
      400,
      'CAPACITY_EXCEEDED',
      `سعة هذه الترابيزة ${table.capacity} أشخاص`,
      `This table seats up to ${table.capacity} guests`
    );
  }
  if (input.guests < 1) {
    throw new ApiError(400, 'INVALID_GUESTS', 'عدد الأشخاص غير صحيح', 'Invalid number of guests');
  }

  assertBookableDate(input.date, slot.startTime, settings);
  await expireStaleHolds();

  const voucher = await resolveVoucher(input.voucherCode, table.deposit);
  const slotIds = await conflictingSlotIds(input.timeSlotId);
  const key = `table:${input.tableId}:${input.date}:${input.timeSlotId}`;

  return withLock(key, async () => {
    const own = await prisma.bookingDraft.findFirst({
      where: {
        userId,
        tableId: input.tableId,
        date: input.date,
        timeSlotId: input.timeSlotId,
        status: 'HELD',
        expiresAt: { gt: new Date() },
      },
      include: draftInclude,
    });
    if (own) return own;

    const expiresAt = new Date(Date.now() + config.holdTtlMinutes * 60 * 1000);

    for (let attempt = 0; attempt < 4; attempt += 1) {
      try {
        await prisma.bookingDraft.updateMany({
          where: {
            tableId: input.tableId,
            date: input.date,
            timeSlotId: { in: slotIds },
            status: 'HELD',
            expiresAt: { lt: new Date() },
          },
          data: { status: 'EXPIRED' },
        });

        const reservation = await prisma.reservation.findFirst({
          where: {
            tableId: input.tableId,
            date: input.date,
            timeSlotId: { in: slotIds },
            status: { in: BLOCKING_STATUSES },
          },
          select: { id: true },
        });
        if (reservation) {
          throw conflict('TABLE_TAKEN', 'الترابيزة محجوزة في هذا الموعد', 'This table is already booked at that time');
        }

        const held = await prisma.bookingDraft.findFirst({
          where: { tableId: input.tableId, date: input.date, timeSlotId: { in: slotIds }, status: 'HELD' },
          select: { id: true },
        });
        if (held) {
          throw conflict(
            'TABLE_HELD',
            'الترابيزة محجوزة مؤقتاً الآن، اختر موعداً أو ترابيزة أخرى',
            'This table is temporarily held, pick another'
          );
        }

        return await prisma.bookingDraft.create({
          data: {
            userId,
            tableId: input.tableId,
            date: input.date,
            timeSlotId: input.timeSlotId,
            guests: input.guests,
            voucherCode: voucher.code,
            discountAmount: voucher.discountAmount,
            finalAmount: voucher.finalAmount,
            expiresAt,
            status: 'HELD',
          },
          include: draftInclude,
        });
      } catch (error) {
        const code = (error as { code?: string }).code;

        if (code === 'P2002') {
          const blocking = await prisma.bookingDraft.findFirst({
            where: { tableId: input.tableId, date: input.date, timeSlotId: { in: slotIds }, status: 'HELD' },
          });
          if (blocking && blocking.expiresAt.getTime() <= Date.now()) {
            await prisma.bookingDraft.update({ where: { id: blocking.id }, data: { status: 'EXPIRED' } });
            continue;
          }
          throw conflict(
            'TABLE_HELD',
            'الترابيزة محجوزة مؤقتاً الآن، اختر موعداً أو ترابيزة أخرى',
            'This table is temporarily held, pick another'
          );
        }

        if (code === 'P2034' || code === 'P2028' || String(error).includes('database is locked')) {
          await new Promise((resolve) => setTimeout(resolve, 60 * (attempt + 1)));
          continue;
        }

        throw error;
      }
    }

    throw conflict(
      'TABLE_BUSY',
      'الترابيزة مشغولة الآن بطلب آخر، حاول بعد لحظات',
      'This table is busy with another request, please retry in a moment'
    );
  });
}

export async function getHold(userId: number, id: string) {
  const draft = await prisma.bookingDraft.findUnique({ where: { id }, include: draftInclude });
  if (!draft || draft.userId !== userId) throw notFound('الحجز المؤقت غير موجود', 'Hold not found');

  if (draft.status === 'HELD' && draft.expiresAt.getTime() <= Date.now()) {
    await prisma.bookingDraft.update({ where: { id }, data: { status: 'EXPIRED' } });
    throw new ApiError(409, 'HOLD_EXPIRED', 'انتهت مهلة الحجز المؤقت، ابدأ الحجز من جديد', 'This hold expired, please start again');
  }
  return draft;
}

export async function releaseHold(userId: number, id: string) {
  const draft = await prisma.bookingDraft.findUnique({ where: { id } });
  if (!draft || draft.userId !== userId) throw notFound('الحجز المؤقت غير موجود', 'Hold not found');
  if (draft.status === 'HELD') {
    await prisma.bookingDraft.update({ where: { id }, data: { status: 'RELEASED' } });
  }
  return { id, status: 'RELEASED' };
}

export async function cancelReservation(userId: number, reservationId: number, isAdmin: boolean) {
  const reservation = await prisma.reservation.findUnique({
    where: { id: reservationId },
    include: { timeSlot: true, payment: true },
  });
  if (!reservation) throw notFound('الحجز غير موجود', 'Reservation not found');
  if (!isAdmin && reservation.userId !== userId) throw notFound('الحجز غير موجود', 'Reservation not found');

  if (reservation.status === 'CANCELLED') {
    throw conflict('ALREADY_CANCELLED', 'هذا الحجز ملغي بالفعل', 'This reservation is already cancelled');
  }
  if (reservation.status === 'COMPLETED') {
    throw conflict('COMPLETED', 'لا يمكن إلغاء حجز مكتمل', 'A completed reservation cannot be cancelled');
  }

  if (!isAdmin) {
    const settings = await getSettings();
    const start = slotStart(reservation.date, reservation.timeSlot.startTime);
    const limit = start.getTime() - settings.cancellationHours * 60 * 60 * 1000;
    if (Date.now() > limit) {
      throw conflict(
        'CANCELLATION_WINDOW',
        `انتهت مدة الإلغاء المجاني (${settings.cancellationHours} ساعة قبل الموعد). تواصل مع المطعم.`,
        `The free cancellation window (${settings.cancellationHours}h before) has passed. Please contact the restaurant.`
      );
    }
  }

  return prisma.$transaction(async (tx) => {
    await tx.reservation.update({
      where: { id: reservationId },
      data: { status: 'CANCELLED', cancelledAt: new Date() },
    });
    if (reservation.payment && reservation.payment.paymentStatus === 'SUCCESSFUL') {
      await tx.payment.update({
        where: { id: reservation.payment.id },
        data: { paymentStatus: 'REFUNDED' },
      });
    }
    return tx.reservation.findUniqueOrThrow({ where: { id: reservationId }, include: reservationInclude });
  });
}

export async function updateReservationStatus(reservationId: number, status: string) {
  const allowed: Record<string, string[]> = {
    PENDING: ['CONFIRMED', 'CANCELLED'],
    CONFIRMED: ['COMPLETED', 'CANCELLED'],
    COMPLETED: [],
    CANCELLED: [],
  };

  const reservation = await prisma.reservation.findUnique({
    where: { id: reservationId },
    include: { payment: true },
  });
  if (!reservation) throw notFound('الحجز غير موجود', 'Reservation not found');

  const targets = allowed[reservation.status] || [];
  if (!targets.includes(status)) {
    throw conflict(
      'INVALID_TRANSITION',
      `لا يمكن تغيير الحالة من ${reservation.status} إلى ${status}`,
      `Cannot change status from ${reservation.status} to ${status}`
    );
  }

  return prisma.$transaction(async (tx) => {
    const updated = await tx.reservation.update({
      where: { id: reservationId },
      data: {
        status,
        ...(status === 'CANCELLED' ? { cancelledAt: new Date() } : {}),
      },
      include: reservationInclude,
    });
    if (status === 'CANCELLED' && reservation.payment && reservation.payment.paymentStatus === 'SUCCESSFUL') {
      await tx.payment.update({ where: { id: reservation.payment.id }, data: { paymentStatus: 'REFUNDED' } });
    }
    return tx.reservation.findUniqueOrThrow({ where: { id: reservationId }, include: reservationInclude });
  });
}

export function makeBookingReference(date: string) {
  const compact = date.replace(/-/g, '');
  const suffix = Math.random().toString(36).slice(2, 6).toUpperCase();
  return `RSV-${compact}-${suffix}`;
}
