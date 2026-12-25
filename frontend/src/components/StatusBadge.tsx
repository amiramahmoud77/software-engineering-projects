import { CheckCircle2, Clock3, XCircle } from 'lucide-react';
import { useI18n } from '../lib/i18n';
import { Badge } from './ui';

export function ReservationStatusBadge({ status }: { status: string }) {
  const { t } = useI18n();
  const key = `reservations.status.${status}` as const;
  const label = t(key as never) || status;

  if (status === 'CONFIRMED') {
    return (
      <Badge tone="success">
        <CheckCircle2 size={12} />
        {label}
      </Badge>
    );
  }
  if (status === 'COMPLETED') {
    return (
      <Badge tone="info">
        <CheckCircle2 size={12} />
        {label}
      </Badge>
    );
  }
  if (status === 'CANCELLED') {
    return (
      <Badge tone="danger">
        <XCircle size={12} />
        {label}
      </Badge>
    );
  }
  return (
    <Badge tone="warning">
      <Clock3 size={12} />
      {label}
    </Badge>
  );
}

export function PaymentStatusBadge({ status }: { status?: string }) {
  const { t } = useI18n();
  if (!status) {
    return <Badge tone="neutral">{t('reservations.payment.PENDING')}</Badge>;
  }
  if (status === 'SUCCESSFUL') return <Badge tone="success">{t('reservations.payment.SUCCESSFUL')}</Badge>;
  if (status === 'REFUNDED') return <Badge tone="info">{t('reservations.payment.REFUNDED')}</Badge>;
  return <Badge tone="warning">{t('reservations.payment.PENDING')}</Badge>;
}
