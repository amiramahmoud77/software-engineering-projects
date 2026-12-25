import { Router } from 'express';
import { z } from 'zod';
import { asyncHandler } from '../lib/errors';
import { authRequired } from '../lib/auth';
import { parse } from '../lib/validate';
import { payForHold } from '../services/payment';

const router = Router();

const paymentSchema = z.object({
  draftId: z.string().min(1, 'الحجز المؤقت غير موجود'),
  outcome: z.enum(['SUCCESS', 'FAILURE'], { errorMap: () => ({ message: 'اختر نتيجة الدفع التجريبي' }) }),
});

router.post(
  '/',
  authRequired,
  asyncHandler(async (req, res) => {
    const data = parse(paymentSchema, req.body);
    const result = await payForHold(req.user!.id, data.draftId, { outcome: data.outcome });
    res.status(201).json(result);
  })
);

export default router;
