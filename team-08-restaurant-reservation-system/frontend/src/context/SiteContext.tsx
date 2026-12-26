import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { api } from '../lib/api';
import type { SiteSettings, Testimonial } from '../lib/types';

const fallbackSettings: SiteSettings = {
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
  bookingPolicy: '',
};

type SiteValue = {
  settings: SiteSettings;
  testimonials: Testimonial[];
  loading: boolean;
  refresh: () => Promise<void>;
};

const SiteContext = createContext<SiteValue | null>(null);

export function SiteProvider({ children }: { children: ReactNode }) {
  const [settings, setSettings] = useState<SiteSettings>(fallbackSettings);
  const [testimonials, setTestimonials] = useState<Testimonial[]>([]);
  const [loading, setLoading] = useState(true);

  const refresh = useCallback(async () => {
    try {
      const [settingsResponse, testimonialsResponse] = await Promise.all([
        api.get('/settings'),
        api.get('/testimonials'),
      ]);
      setSettings({ ...fallbackSettings, ...(settingsResponse.data.settings as SiteSettings) });
      setTestimonials(testimonialsResponse.data.testimonials as Testimonial[]);
    } catch {
      // keep fallback values when the API is unreachable
    }
  }, []);

  useEffect(() => {
    refresh().finally(() => setLoading(false));
  }, [refresh]);

  const value = useMemo<SiteValue>(() => ({ settings, testimonials, loading, refresh }), [settings, testimonials, loading, refresh]);

  return <SiteContext.Provider value={value}>{children}</SiteContext.Provider>;
}

export function useSite(): SiteValue {
  const context = useContext(SiteContext);
  if (!context) throw new Error('useSite must be used inside SiteProvider');
  return context;
}
