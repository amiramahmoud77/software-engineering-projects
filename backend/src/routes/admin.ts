import { Router } from 'express';
import { z } from 'zod';
import { prisma } from '../prisma';
import { asyncHandler, notFound } from '../lib/errors';
import { adminRequired } from '../lib/auth';
import { parse } from '../lib/validate';
import { getSettings, saveSettings } from '../services/settings';
import { expireStaleHolds, reservationInclude, updateReservationStatus } from '../services/booking';

const router = Router();
router.use(adminRequired);

const isoDate = (offsetDays: number) => {
  const date = new Date();
  date.setDate(date.getDate() + offsetDays);
  return date.toISOString().slice(0, 10);
};

router.get(
  '/overview',
  asyncHandler(async (_req, res) => {
    await expireStaleHolds();
    const now = new Date();

    const [
      totalReservations,
      totalCustomers,
      totalTables,
      availableTables,
      confirmed,
      completed,
      cancelled,
      activeHolds,
      deposits,
      upcoming,
      recent,
      lastSevenDays,
      byZone,
      byStatus,
    ] = await Promise.all([
      prisma.reservation.count(),
      prisma.user.count({ where: { role: 'CUSTOMER' } }),
      prisma.table.count(),
      prisma.table.count({ where: { status: 'AVAILABLE' } }),
      prisma.reservation.count({ where: { status: 'CONFIRMED' } }),
      prisma.reservation.count({ where: { status: 'COMPLETED' } }),
      prisma.reservation.count({ where: { status: 'CANCELLED' } }),
      prisma.bookingDraft.count({ where: { status: 'HELD', expiresAt: { gt: now } } }),
      prisma.payment.aggregate({ _sum: { amount: true }, where: { paymentStatus: 'SUCCESSFUL' } }),
      prisma.reservation.count({ where: { date: { gte: isoDate(0) }, status: 'CONFIRMED' } }),
      prisma.reservation.findMany({
        include: reservationInclude,
        orderBy: [{ createdAt: 'desc' }],
        take: 6,
      }),
      prisma.reservation.groupBy({
        by: ['date'],
        where: { date: { gte: isoDate(-6) } },
        _count: { _all: true },
        orderBy: { date: 'asc' },
      }),
      prisma.reservation.findMany({
        where: { date: { gte: isoDate(-29) } },
        select: { table: { select: { zone: { select: { id: true, name: true, nameEn: true } } } } },
      }),
      prisma.reservation.groupBy({ by: ['status'], _count: { _all: true } }),
    ]);

    const zoneCounts = new Map<number, { id: number; name: string; nameEn: string; count: number }>();
    for (const row of byZone) {
      const zone = row.table.zone;
      const current = zoneCounts.get(zone.id) || { ...zone, count: 0 };
      current.count += 1;
      zoneCounts.set(zone.id, current);
    }

    const daily = [] as { date: string; count: number }[];
    for (let i = 6; i >= 0; i -= 1) {
      const day = isoDate(-i);
      const match = lastSevenDays.find((row) => row.date === day);
      daily.push({ date: day, count: match ? match._count._all : 0 });
    }

    res.json({
      stats: {
        totalReservations,
        totalCustomers,
        totalTables,
        availableTables,
        confirmed,
        completed,
        cancelled,
        activeHolds,
        upcoming,
        totalDeposits: Math.round((deposits._sum.amount || 0) * 100) / 100,
      },
      charts: {
        daily,
        byZone: Array.from(zoneCounts.values()).sort((a, b) => b.count - a.count),
        byStatus: byStatus.map((row) => ({ status: row.status, count: row._count._all })),
      },
      recent,
    });
  })
);

const zoneSchema = z.object({
  name: z.string().trim().min(2, 'اسم المنطقة مطلوب').max(60),
  nameEn: z.string().trim().max(60).optional(),
  description: z.string().trim().max(400).optional(),
  descriptionEn: z.string().trim().max(400).optional(),
  image: z.string().trim().max(300).optional(),
  status: z.enum(['ACTIVE', 'INACTIVE']).optional(),
});

router.get(
  '/zones',
  asyncHandler(async (_req, res) => {
    const zones = await prisma.zone.findMany({
      orderBy: { id: 'asc' },
      include: { _count: { select: { tables: true } } },
    });
    res.json({ zones: zones.map((zone) => ({ ...zone, tablesCount: zone._count.tables })) });
  })
);

router.post(
  '/zones',
  asyncHandler(async (req, res) => {
    const data = parse(zoneSchema, req.body);
    const zone = await prisma.zone.create({
      data: {
        name: data.name,
        nameEn: data.nameEn || '',
        description: data.description || '',
        descriptionEn: data.descriptionEn || '',
        image: data.image || '',
        status: data.status || 'ACTIVE',
      },
    });
    res.status(201).json({ zone });
  })
);

router.patch(
  '/zones/:id',
  asyncHandler(async (req, res) => {
    const id = Number(req.params.id);
    const data = parse(zoneSchema.partial(), req.body);
    const zone = await prisma.zone.update({ where: { id }, data });
    res.json({ zone });
  })
);

router.delete(
  '/zones/:id',
  asyncHandler(async (req, res) => {
    const id = Number(req.params.id);
    const tables = await prisma.table.count({ where: { zoneId: id } });
    if (tables > 0) {
      res.status(409).json({
        error: {
          code: 'ZONE_HAS_TABLES',
          message: 'لا يمكن حذف منطقة بها ترابيزات. انقل الترابيزات أو احذفها أولاً.',
          messageEn: 'This zone still has tables. Move or delete them first.',
        },
      });
      return;
    }
    await prisma.zone.delete({ where: { id } });
    res.json({ ok: true });
  })
);

const tableSchema = z.object({
  tableNumber: z.coerce.number().int().positive('رقم الترابيزة مطلوب'),
  capacity: z.coerce.number().int().min(1, 'السعة غير صحيحة').max(30, 'السعة كبيرة جداً'),
  deposit: z.coerce.number().min(0, 'العربون غير صحيح').max(100000),
  zoneId: z.coerce.number().int().positive('اختر منطقة'),
  status: z.enum(['AVAILABLE', 'MAINTENANCE', 'INACTIVE']).optional(),
  image: z.string().trim().max(300).optional(),
  note: z.string().trim().max(200).optional(),
});

router.get(
  '/tables',
  asyncHandler(async (_req, res) => {
    const tables = await prisma.table.findMany({ include: { zone: true }, orderBy: { tableNumber: 'asc' } });
    res.json({ tables });
  })
);

router.post(
  '/tables',
  asyncHandler(async (req, res) => {
    const data = parse(tableSchema, req.body);
    const table = await prisma.table.create({
      data: {
        tableNumber: data.tableNumber,
        capacity: data.capacity,
        deposit: data.deposit,
        zoneId: data.zoneId,
        status: data.status || 'AVAILABLE',
        image: data.image || '',
        note: data.note || '',
      },
      include: { zone: true },
    });
    res.status(201).json({ table });
  })
);

router.patch(
  '/tables/:id',
  asyncHandler(async (req, res) => {
    const id = Number(req.params.id);
    const data = parse(tableSchema.partial(), req.body);
    const table = await prisma.table.update({ where: { id }, data, include: { zone: true } });
    res.json({ table });
  })
);

router.delete(
  '/tables/:id',
  asyncHandler(async (req, res) => {
    const id = Number(req.params.id);
    const upcoming = await prisma.reservation.count({
      where: { tableId: id, date: { gte: isoDate(0) }, status: { in: ['CONFIRMED', 'PENDING'] } },
    });
    if (upcoming > 0) {
      res.status(409).json({
        error: {
          code: 'TABLE_HAS_RESERVATIONS',
          message: 'هذه الترابيزة عليها حجوزات قادمة. أغلقها من حالة الترابيزة بدلاً من حذفها.',
          messageEn: 'This table has upcoming reservations. Set it to inactive instead of deleting it.',
        },
      });
      return;
    }
    await prisma.table.delete({ where: { id } });
    res.json({ ok: true });
  })
);

router.get(
  '/reservations',
  asyncHandler(async (req, res) => {
    await expireStaleHolds();
    const query = parse(
      z.object({
        status: z.string().optional(),
        date: z.string().optional(),
        q: z.string().trim().optional(),
        page: z.coerce.number().int().min(1).optional(),
        pageSize: z.coerce.number().int().min(5).max(100).optional(),
      }),
      req.query
    );

    const page = query.page || 1;
    const pageSize = query.pageSize || 12;
    const where = {
      ...(query.status && query.status !== 'ALL' ? { status: query.status } : {}),
      ...(query.date ? { date: query.date } : {}),
      ...(query.q
        ? {
            OR: [
              { bookingReference: { contains: query.q } },
              { user: { name: { contains: query.q } } },
              { user: { phone: { contains: query.q } } },
              { user: { email: { contains: query.q } } },
            ],
          }
        : {}),
    };

    const [total, reservations] = await Promise.all([
      prisma.reservation.count({ where }),
      prisma.reservation.findMany({
        where,
        include: reservationInclude,
        orderBy: [{ date: 'desc' }, { id: 'desc' }],
        skip: (page - 1) * pageSize,
        take: pageSize,
      }),
    ]);

    res.json({ reservations, total, page, pageSize, pages: Math.max(Math.ceil(total / pageSize), 1) });
  })
);

router.get(
  '/reservations/:id',
  asyncHandler(async (req, res) => {
    const id = Number(req.params.id);
    const reservation = await prisma.reservation.findUnique({ where: { id }, include: reservationInclude });
    if (!reservation) throw notFound('الحجز غير موجود', 'Reservation not found');
    res.json({ reservation });
  })
);

router.patch(
  '/reservations/:id/status',
  asyncHandler(async (req, res) => {
    const data = parse(z.object({ status: z.enum(['CONFIRMED', 'COMPLETED', 'CANCELLED']) }), req.body);
    const reservation = await updateReservationStatus(Number(req.params.id), data.status);
    res.json({ reservation });
  })
);

router.get(
  '/customers',
  asyncHandler(async (req, res) => {
    const query = parse(z.object({ q: z.string().trim().optional() }), req.query);
    const customers = await prisma.user.findMany({
      where: {
        role: 'CUSTOMER',
        ...(query.q
          ? {
              OR: [
                { name: { contains: query.q } },
                { email: { contains: query.q } },
                { phone: { contains: query.q } },
              ],
            }
          : {}),
      },
      include: { _count: { select: { reservations: true } } },
      orderBy: { createdAt: 'desc' },
    });
    res.json({
      customers: customers.map((customer) => ({
        id: customer.id,
        name: customer.name,
        email: customer.email,
        phone: customer.phone,
        createdAt: customer.createdAt,
        reservationsCount: customer._count.reservations,
      })),
    });
  })
);

router.get(
  '/customers/:id',
  asyncHandler(async (req, res) => {
    const id = Number(req.params.id);
    const customer = await prisma.user.findUnique({
      where: { id },
      include: {
        reservations: { include: reservationInclude, orderBy: [{ date: 'desc' }] },
      },
    });
    if (!customer || customer.role !== 'CUSTOMER') throw notFound('العميل غير موجود', 'Customer not found');
    res.json({
      customer: {
        id: customer.id,
        name: customer.name,
        email: customer.email,
        phone: customer.phone,
        createdAt: customer.createdAt,
        reservations: customer.reservations,
      },
    });
  })
);

const voucherSchema = z.object({
  code: z
    .string()
    .trim()
    .min(3, 'كود الخصم قصير جداً')
    .max(20, 'كود الخصم طويل جداً')
    .regex(/^[A-Za-z0-9]+$/, 'الكود يقبل حروفاً وأرقاماً فقط'),
  discount: z.coerce.number().min(1, 'نسبة الخصم غير صحيحة').max(90, 'أقصى خصم 90%'),
  expiryDate: z.string().min(4, 'تاريخ الانتهاء مطلوب'),
  isActive: z.boolean().optional(),
});

router.get(
  '/vouchers',
  asyncHandler(async (_req, res) => {
    const vouchers = await prisma.voucher.findMany({ orderBy: { createdAt: 'desc' } });
    res.json({ vouchers });
  })
);

router.post(
  '/vouchers',
  asyncHandler(async (req, res) => {
    const data = parse(voucherSchema, req.body);
    const voucher = await prisma.voucher.create({
      data: {
        code: data.code.toUpperCase(),
        discount: data.discount,
        expiryDate: new Date(data.expiryDate),
        isActive: data.isActive !== false,
      },
    });
    res.status(201).json({ voucher });
  })
);

router.patch(
  '/vouchers/:id',
  asyncHandler(async (req, res) => {
    const id = Number(req.params.id);
    const data = parse(voucherSchema.partial(), req.body);
    const voucher = await prisma.voucher.update({
      where: { id },
      data: {
        ...(data.code ? { code: data.code.toUpperCase() } : {}),
        ...(data.discount !== undefined ? { discount: data.discount } : {}),
        ...(data.expiryDate ? { expiryDate: new Date(data.expiryDate) } : {}),
        ...(data.isActive !== undefined ? { isActive: data.isActive } : {}),
      },
    });
    res.json({ voucher });
  })
);

router.delete(
  '/vouchers/:id',
  asyncHandler(async (req, res) => {
    await prisma.voucher.delete({ where: { id: Number(req.params.id) } });
    res.json({ ok: true });
  })
);

router.get(
  '/testimonials',
  asyncHandler(async (_req, res) => {
    const testimonials = await prisma.testimonial.findMany({ orderBy: [{ sortOrder: 'asc' }, { id: 'asc' }] });
    res.json({ testimonials });
  })
);

const testimonialSchema = z.object({
  name: z.string().trim().min(2, 'الاسم مطلوب').max(60),
  context: z.string().trim().max(60).optional(),
  message: z.string().trim().min(5, 'نص الرأي قصير جداً').max(400),
  messageEn: z.string().trim().max(400).optional(),
  rating: z.coerce.number().int().min(1).max(5).optional(),
  isActive: z.boolean().optional(),
  sortOrder: z.coerce.number().int().min(0).max(999).optional(),
});

router.post(
  '/testimonials',
  asyncHandler(async (req, res) => {
    const data = parse(testimonialSchema, req.body);
    const testimonial = await prisma.testimonial.create({
      data: {
        name: data.name,
        context: data.context || '',
        message: data.message,
        messageEn: data.messageEn || '',
        rating: data.rating || 5,
        isActive: data.isActive !== false,
        sortOrder: data.sortOrder || 0,
      },
    });
    res.status(201).json({ testimonial });
  })
);

router.patch(
  '/testimonials/:id',
  asyncHandler(async (req, res) => {
    const data = parse(testimonialSchema.partial(), req.body);
    const testimonial = await prisma.testimonial.update({ where: { id: Number(req.params.id) }, data });
    res.json({ testimonial });
  })
);

router.delete(
  '/testimonials/:id',
  asyncHandler(async (req, res) => {
    await prisma.testimonial.delete({ where: { id: Number(req.params.id) } });
    res.json({ ok: true });
  })
);

router.get(
  '/settings',
  asyncHandler(async (_req, res) => {
    res.json({ settings: await getSettings() });
  })
);

router.put(
  '/settings',
  asyncHandler(async (req, res) => {
    const data = parse(
      z.object({
        restaurantName: z.string().trim().min(2, 'اسم المطعم مطلوب').max(80),
        restaurantNameEn: z.string().trim().max(80).optional(),
        tagline: z.string().trim().max(140).optional(),
        taglineEn: z.string().trim().max(140).optional(),
        phone: z.string().trim().max(30).optional(),
        email: z.string().trim().max(80).optional(),
        address: z.string().trim().max(160).optional(),
        addressEn: z.string().trim().max(160).optional(),
        workingHours: z.string().trim().max(120).optional(),
        workingHoursEn: z.string().trim().max(120).optional(),
        depositDefault: z.coerce.number().min(0).max(100000).optional(),
        cancellationHours: z.coerce.number().int().min(0).max(168).optional(),
        maxAdvanceDays: z.coerce.number().int().min(1).max(365).optional(),
        bookingPolicy: z.string().trim().max(600).optional(),
      }),
      req.body
    );
    res.json({ settings: await saveSettings(data) });
  })
);

export default router;
