import { Router } from 'express';
import { z } from 'zod';
import { prisma } from '../prisma';
import { asyncHandler, notFound } from '../lib/errors';
import { authRequired } from '../lib/auth';
import { parse } from '../lib/validate';
import {
  cancelReservation,
  createHold,
  expireStaleHolds,
  getHold,
  releaseHold,
  reservationInclude,
} from '../services/booking';

const router = Router();

router.use(authRequired);

const holdSchema = z.object({
  tableId: z.coerce.number().int().positive('اختر ترابيزة'),
  date: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'صيغة التاريخ غير صحيحة'),
  timeSlotId: z.coerce.number().int().positive('اختر موعداً'),
  guests: z.coerce.number().int().min(1, 'عدد الأشخاص غير صحيح').max(30, 'عدد الأشخاص كبير جداً'),
  voucherCode: z.string().trim().max(30).optional(),
});

router.post(
  '/hold',
  asyncHandler(async (req, res) => {
    const data = parse(holdSchema, req.body);
    const draft = await createHold(req.user!.id, data);
    res.status(201).json({ draft });
  })
);

router.get(
  '/hold/:id',
  asyncHandler(async (req, res) => {
    const draft = await getHold(req.user!.id, req.params.id);
    res.json({ draft });
  })
);

router.delete(
  '/hold/:id',
  asyncHandler(async (req, res) => {
    const result = await releaseHold(req.user!.id, req.params.id);
    res.json(result);
  })
);

router.get(
  '/reservations',
  asyncHandler(async (req, res) => {
    await expireStaleHolds();
    const reservations = await prisma.reservation.findMany({
      where: { userId: req.user!.id },
      include: reservationInclude,
      orderBy: [{ date: 'desc' }, { id: 'desc' }],
    });
    res.json({ reservations });
  })
);

router.get(
  '/reservations/:id',
  asyncHandler(async (req, res) => {
    const id = Number(req.params.id);
    if (!Number.isInteger(id)) throw notFound('الحجز غير موجود', 'Reservation not found');
    const reservation = await prisma.reservation.findUnique({ where: { id }, include: reservationInclude });
    if (!reservation || (reservation.userId !== req.user!.id && req.user!.role !== 'ADMIN')) {
      throw notFound('الحجز غير موجود', 'Reservation not found');
    }
    res.json({ reservation });
  })
);

router.post(
  '/reservations/:id/cancel',
  asyncHandler(async (req, res) => {
    const reservation = await cancelReservation(req.user!.id, Number(req.params.id), req.user!.role === 'ADMIN');
    res.json({ reservation });
  })
);

export default router;
