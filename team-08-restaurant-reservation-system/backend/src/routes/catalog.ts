import { Router } from 'express';
import { z } from 'zod';
import { prisma } from '../prisma';
import { asyncHandler } from '../lib/errors';
import { parse } from '../lib/validate';
import { expireStaleHolds, listAvailability, resolveVoucher } from '../services/booking';
import { getSettings } from '../services/settings';

const router = Router();

router.get(
  '/zones',
  asyncHandler(async (_req, res) => {
    const zones = await prisma.zone.findMany({
      where: { status: 'ACTIVE' },
      orderBy: { id: 'asc' },
      include: { _count: { select: { tables: true } } },
    });
    res.json({
      zones: zones.map((zone) => ({
        id: zone.id,
        name: zone.name,
        nameEn: zone.nameEn,
        description: zone.description,
        descriptionEn: zone.descriptionEn,
        image: zone.image,
        status: zone.status,
        tablesCount: zone._count.tables,
      })),
    });
  })
);

router.get(
  '/tables',
  asyncHandler(async (req, res) => {
    const query = parse(
      z.object({
        zoneId: z.coerce.number().int().positive().optional(),
        guests: z.coerce.number().int().positive().optional(),
      }),
      req.query
    );
    const tables = await prisma.table.findMany({
      where: {
        ...(query.zoneId ? { zoneId: query.zoneId } : {}),
        ...(query.guests ? { capacity: { gte: query.guests } } : {}),
      },
      include: { zone: true },
      orderBy: { tableNumber: 'asc' },
    });
    res.json({
      tables: tables.map((table) => ({
        id: table.id,
        tableNumber: table.tableNumber,
        capacity: table.capacity,
        deposit: table.deposit,
        status: table.status,
        image: table.image,
        note: table.note,
        zone: { id: table.zone.id, name: table.zone.name, nameEn: table.zone.nameEn, image: table.zone.image },
      })),
    });
  })
);

router.get(
  '/timeslots',
  asyncHandler(async (_req, res) => {
    const slots = await prisma.timeSlot.findMany({ where: { isActive: true }, orderBy: { startTime: 'asc' } });
    res.json({ slots });
  })
);

router.get(
  '/availability',
  asyncHandler(async (req, res) => {
    const query = parse(
      z.object({
        date: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'صيغة التاريخ غير صحيحة'),
        timeSlotId: z.coerce.number().int().positive().optional(),
        guests: z.coerce.number().int().positive().optional(),
        zoneId: z.coerce.number().int().positive().optional(),
      }),
      req.query
    );

    await expireStaleHolds();
    const result = await listAvailability(query);
    res.json({
      tables: result.tables.map((table) => ({
        id: table.id,
        tableNumber: table.tableNumber,
        capacity: table.capacity,
        deposit: table.deposit,
        status: table.status,
        image: table.image,
        note: table.note,
        zone: { id: table.zone.id, name: table.zone.name, nameEn: table.zone.nameEn },
        available: result.availableTableIds.includes(table.id),
      })),
      availableTableIds: result.availableTableIds,
    });
  })
);

router.post(
  '/vouchers/validate',
  asyncHandler(async (req, res) => {
    const data = parse(
      z.object({
        code: z.string().trim().min(1, 'أدخل كود الخصم'),
        amount: z.coerce.number().nonnegative('المبلغ غير صحيح'),
      }),
      req.body
    );
    const voucher = await resolveVoucher(data.code, data.amount);
    res.json({ voucher });
  })
);

router.get(
  '/testimonials',
  asyncHandler(async (_req, res) => {
    const testimonials = await prisma.testimonial.findMany({
      where: { isActive: true },
      orderBy: [{ sortOrder: 'asc' }, { id: 'asc' }],
    });
    res.json({ testimonials });
  })
);

router.get(
  '/stats',
  asyncHandler(async (_req, res) => {
    const [zones, tables, reservations, guests] = await Promise.all([
      prisma.zone.count({ where: { status: 'ACTIVE' } }),
      prisma.table.count(),
      prisma.reservation.count(),
      prisma.reservation.aggregate({ _sum: { guests: true } }),
    ]);
    res.json({ zones, tables, reservations, guests: guests._sum.guests || 0 });
  })
);

router.get(
  '/settings',
  asyncHandler(async (_req, res) => {
    const settings = await getSettings();
    res.json({ settings });
  })
);

export default router;
