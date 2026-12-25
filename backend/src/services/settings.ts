import { prisma } from '../prisma';

export type SiteSettings = {
  restaurantName: string;
  restaurantNameEn: string;
  tagline: string;
  taglineEn: string;
  phone: string;
  email: string;
  address: string;
  addressEn: string;
  workingHours: string;
  workingHoursEn: string;
  depositDefault: number;
  cancellationHours: number;
  maxAdvanceDays: number;
  bookingPolicy: string;
};

export const defaultSettings: SiteSettings = {
  restaurantName: 'مطعم النخيل',
  restaurantNameEn: 'Al Nakheel',
  tagline: 'مطبخ مصري معاصر على ضفاف النيل',
  taglineEn: 'Contemporary Egyptian kitchen on the Nile',
  phone: '+20 100 000 0000',
  email: 'hello@alnakheel.example',
  address: '١٢ كورنيش النيل، الزمالك، القاهرة',
  addressEn: '12 Nile Corniche, Zamalek, Cairo',
  workingHours: 'يومياً من ١٢ ظهراً حتى ١٢ منتصف الليل',
  workingHoursEn: 'Daily from 12:00 until 00:00',
  depositDefault: 150,
  cancellationHours: 24,
  maxAdvanceDays: 60,
  bookingPolicy:
    'يُحجز العربون عند إتمام الحجز ويُخصم من الفاتورة. يمكن إلغاء الحجز مجاناً قبل الموعد بـ ٢٤ ساعة على الأقل، وبعدها يُحتسب العربون.',
};

const numericKeys: (keyof SiteSettings)[] = ['depositDefault', 'cancellationHours', 'maxAdvanceDays'];

export async function getSettings(): Promise<SiteSettings> {
  const rows = await prisma.setting.findMany();
  const stored: Record<string, string> = {};
  for (const row of rows) stored[row.key] = row.value;

  const merged = { ...defaultSettings } as SiteSettings;
  for (const key of Object.keys(defaultSettings) as (keyof SiteSettings)[]) {
    const value = stored[key];
    if (value === undefined) continue;
    if (numericKeys.includes(key)) {
      const parsed = Number(value);
      if (Number.isFinite(parsed)) (merged[key] as number) = parsed;
    } else {
      (merged[key] as string) = value;
    }
  }
  return merged;
}

export async function saveSettings(input: Partial<Record<keyof SiteSettings, string | number>>) {
  const entries = Object.entries(input).filter(([, value]) => value !== undefined && value !== null);
  for (const [key, value] of entries) {
    await prisma.setting.upsert({
      where: { key },
      update: { value: String(value) },
      create: { key, value: String(value) },
    });
  }
  return getSettings();
}
