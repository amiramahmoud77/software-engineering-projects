import { prisma } from '../prisma';
import { ApiError, conflict, notFound } from '../lib/errors';
import { withLock } from '../lib/lock';
import { draftInclude, makeBookingReference, reservationInclude } from './booking';

export type PaymentOutcome = 'SUCCESS' | 'FAILURE';

export type PaymentInput = {
  outcome: PaymentOutcome;
};

export async function payForHold(userId: number, draftId: string, input: PaymentInput) {
  const draft = await prisma.bookingDraft.findUnique({ where: { id: draftId }, include: draftInclude });
  if (!draft || draft.userId !== userId) throw notFound('الحجز المؤقت غير موجود', 'Hold not found');
  if (draft.status !== 'HELD') {
    throw conflict('HOLD_NOT_ACTIVE', 'هذا الحجز لم يعد صالحاً للدفع', 'This hold is no longer open for payment');
  }
  if (draft.expiresAt.getTime() <= Date.now()) {
    await prisma.bookingDraft.update({ where: { id: draftId }, data: { status: 'EXPIRED' } });
    throw new ApiError(409, 'HOLD_EXPIRED', 'انتهت مهلة الحجز المؤقت، ابدأ الحجز من جديد', 'This hold expired, please start again');
  }

  if (input.outcome === 'FAILURE') {
    await prisma.bookingDraft.update({ where: { id: draftId }, data: { status: 'RELEASED' } });
    throw new ApiError(
      402,
      'PAYMENT_FAILED',
      'الدفع التجريبي فشل، وأُفرج عن الترابيزة. يمكنك المحاولة مرة أخرى.',
      'The simulated payment failed and the table was released. You can try again.'
    );
  }

  const key = `table:${draft.tableId}:${draft.date}:${draft.timeSlotId}`;
  return withLock(key, async () => {
    const fresh = await prisma.bookingDraft.findUnique({ where: { id: draftId } });
    if (!fresh || fresh.status !== 'HELD') {
      throw conflict('HOLD_NOT_ACTIVE', 'هذا الحجز لم يعد صالحاً للدفع', 'This hold is no longer open for payment');
    }

    for (let attempt = 0; attempt < 5; attempt += 1) {
      const reference = makeBookingReference(draft.date);
      try {
        const result = await prisma.$transaction(async (tx) => {
          const reservation = await tx.reservation.create({
            data: {
              bookingReference: reference,
              userId,
              tableId: draft.tableId,
              date: draft.date,
              timeSlotId: draft.timeSlotId,
              guests: draft.guests,
              totalAmount: draft.table.deposit,
              depositAmount: draft.table.deposit,
              discountAmount: draft.discountAmount,
              finalAmount: draft.finalAmount,
              voucherCode: draft.voucherCode,
              status: 'CONFIRMED',
            },
          });

          const payment = await tx.payment.create({
            data: {
              reservationId: reservation.id,
              amount: draft.finalAmount,
              paymentMethod: 'SIMULATED',
              paymentStatus: 'SUCCESSFUL',
              transactionReference: `SIM-${Date.now().toString(36).toUpperCase()}-${Math.random()
                .toString(36)
                .slice(2, 6)
                .toUpperCase()}`,
            },
          });

          await tx.bookingDraft.update({ where: { id: draftId }, data: { status: 'CONVERTED' } });
          return { reservationId: reservation.id, paymentId: payment.id };
        });

        const reservation = await prisma.reservation.findUniqueOrThrow({
          where: { id: result.reservationId },
          include: reservationInclude,
        });
        const payment = await prisma.payment.findUniqueOrThrow({ where: { id: result.paymentId } });
        return { reservation, payment };
      } catch (error) {
        const code = (error as { code?: string }).code;
        if (code === 'P2002') {
          await prisma.bookingDraft.update({ where: { id: draftId }, data: { status: 'RELEASED' } });
          throw conflict(
            'TABLE_TAKEN',
            'تم حجز هذه الترابيزة في نفس الموعد من حساب آخر، أُفرج عن حجزك المؤقت',
            'This table was just taken by another booking, your hold was released'
          );
        }
        throw error;
      }
    }

    throw new ApiError(500, 'REFERENCE_FAILED', 'تعذر إنشاء رقم الحجز، حاول مرة أخرى', 'Could not create a booking reference');
  });
}
