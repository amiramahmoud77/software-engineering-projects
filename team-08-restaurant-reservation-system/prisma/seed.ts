import path from 'node:path';
import dotenv from 'dotenv';
import { PrismaClient } from '@prisma/client';
import bcrypt from 'bcryptjs';

dotenv.config({ path: path.resolve(process.cwd(), '.env') });

const prisma = new PrismaClient();

const DEMO_PASSWORD_ADMIN = 'Admin@12345';
const DEMO_PASSWORD_CUSTOMER = 'Customer@12345';

function isoDate(offsetDays: number): string {
  const d = new Date();
  d.setDate(d.getDate() + offsetDays);
  const month = String(d.getMonth() + 1).padStart(2, '0');
  const day = String(d.getDate()).padStart(2, '0');
  return `${d.getFullYear()}-${month}-${day}`;
}

function reference(date: string, index: number): string {
  return `RSV-${date.replace(/-/g, '')}-${String(1000 + index)}`;
}

function toMinutes(value: string): number {
  const [hours, minutes] = value.split(':').map(Number);
  return hours * 60 + minutes;
}

function assertNoOverlap(times: string[][]): void {
  const bounds = times.map(([start, end]) => {
    const from = toMinutes(start);
    let to = toMinutes(end);
    if (to <= from) to += 24 * 60;
    return { from, to };
  });

  for (let first = 0; first < bounds.length; first += 1) {
    for (let second = first + 1; second < bounds.length; second += 1) {
      if (bounds[first].from < bounds[second].to && bounds[second].from < bounds[first].to) {
        throw new Error(`Time slots overlap: ${times[first].join('-')} and ${times[second].join('-')}`);
      }
    }
  }
}

async function main() {
  if (process.env.NODE_ENV === 'production' && process.env.ALLOW_DEMO_SEED !== '1') {
    console.error(
      'Demo seed is disabled in production because it creates sample accounts with published passwords.\n' +
        'Run the migrations only (npx prisma migrate deploy) and create your own admin, or set ALLOW_DEMO_SEED=1 for a deliberate demo deployment.'
    );
    process.exit(1);
  }

  const force = process.argv.includes('--force');
  const existing = await prisma.user.count();

  if (existing > 0 && !force) {
    console.log('Demo data already present. Use "npm run db:seed -- --force" to rebuild it.');
    return;
  }

  await prisma.payment.deleteMany();
  await prisma.reservation.deleteMany();
  await prisma.bookingDraft.deleteMany();
  await prisma.table.deleteMany();
  await prisma.zone.deleteMany();
  await prisma.timeSlot.deleteMany();
  await prisma.voucher.deleteMany();
  await prisma.testimonial.deleteMany();
  await prisma.user.deleteMany();

  const [adminHash, customerHash] = await Promise.all([
    bcrypt.hash(DEMO_PASSWORD_ADMIN, 10),
    bcrypt.hash(DEMO_PASSWORD_CUSTOMER, 10),
  ]);

  const admin = await prisma.user.create({
    data: {
      name: 'مدير المطعم',
      email: 'admin@restaurant.test',
      phone: '01000000001',
      password: adminHash,
      role: 'ADMIN',
    },
  });

  const customers = await Promise.all([
    prisma.user.create({
      data: {
        name: 'سارة عبد الرحمن',
        email: 'sara@example.test',
        phone: '01000000002',
        password: customerHash,
      },
    }),
    prisma.user.create({
      data: {
        name: 'أحمد فتحي',
        email: 'ahmed@example.test',
        phone: '01000000003',
        password: customerHash,
      },
    }),
    prisma.user.create({
      data: {
        name: 'منى خالد',
        email: 'mona@example.test',
        phone: '01000000004',
        password: customerHash,
      },
    }),
  ]);

  const zones = await Promise.all([
    prisma.zone.create({
      data: {
        name: 'الصالة الداخلية',
        nameEn: 'Indoor Area',
        description: 'صالة مكيفة بإضاءة هادئة وإطلالة على الحديقة الداخلية، مناسبة للعشاء اليومي والمناسبات الصغيرة.',
        descriptionEn: 'An air-conditioned hall with soft lighting and a view of the inner garden.',
        image: '/images/zone-indoor.jpg',
      },
    }),
    prisma.zone.create({
      data: {
        name: 'التراس الخارجي',
        nameEn: 'Outdoor Area',
        description: 'تراس مفتوح على النيل مع جلسات مسائية وهواء طلق، الأفضل لغروب الشمس.',
        descriptionEn: 'An open terrace overlooking the Nile, best at sunset.',
        image: '/images/zone-outdoor.jpg',
      },
    }),
    prisma.zone.create({
      data: {
        name: 'غرفة VIP',
        nameEn: 'VIP Area',
        description: 'غرفة خاصة بمدخل منفصل وخدمة مخصصة، تتسع لثمانية أشخاص وتناسب المناسبات الخاصة.',
        descriptionEn: 'A private room with a separate entrance and dedicated service for up to eight guests.',
        image: '/images/zone-vip.jpg',
      },
    }),
    prisma.zone.create({
      data: {
        name: 'قسم العائلات',
        nameEn: 'Family Area',
        description: 'مساحة واسعة بعيدة عن مكبرات الصوت مع ترابيزات كبيرة تناسب العائلات والأطفال.',
        descriptionEn: 'A spacious area away from the speakers with large tables for families.',
        image: '/images/zone-family.jpg',
      },
    }),
  ]);

  const slotTimes = [
    ['12:00', '14:00'],
    ['14:00', '16:00'],
    ['16:00', '18:00'],
    ['18:00', '20:00'],
    ['20:00', '22:00'],
    ['22:00', '00:00'],
  ];
  const slots = [];
  assertNoOverlap(slotTimes);
  for (const [startTime, endTime] of slotTimes) {
    slots.push(
      await prisma.timeSlot.create({ data: { startTime, endTime, duration: 120 } })
    );
  }

  const tableImages = [
    '/images/table-1.jpg',
    '/images/table-2.jpg',
    '/images/table-3.jpg',
    '/images/table-4.jpg',
    '/images/table-5.jpg',
    '/images/table-6.jpg',
  ];

  const tablePlan = [
    { zone: 0, capacity: 2, deposit: 100 },
    { zone: 0, capacity: 2, deposit: 100 },
    { zone: 0, capacity: 4, deposit: 150 },
    { zone: 0, capacity: 4, deposit: 150 },
    { zone: 0, capacity: 6, deposit: 200 },
    { zone: 0, capacity: 6, deposit: 200 },
    { zone: 1, capacity: 2, deposit: 100 },
    { zone: 1, capacity: 4, deposit: 150 },
    { zone: 1, capacity: 4, deposit: 150 },
    { zone: 1, capacity: 6, deposit: 200 },
    { zone: 2, capacity: 6, deposit: 400 },
    { zone: 2, capacity: 8, deposit: 500 },
    { zone: 3, capacity: 4, deposit: 150 },
    { zone: 3, capacity: 6, deposit: 200 },
    { zone: 3, capacity: 8, deposit: 250 },
    { zone: 3, capacity: 10, deposit: 300 },
  ];

  const tables = [];
  for (let i = 0; i < tablePlan.length; i += 1) {
    const plan = tablePlan[i];
    tables.push(
      await prisma.table.create({
        data: {
          tableNumber: i + 1,
          capacity: plan.capacity,
          deposit: plan.deposit,
          zoneId: zones[plan.zone].id,
          image: tableImages[i % tableImages.length],
          note: '',
        },
      })
    );
  }

  await prisma.table.update({
    where: { id: tables[8].id },
    data: { status: 'MAINTENANCE', note: 'صيانة دورية' },
  });

  await prisma.voucher.createMany({
    data: [
      { code: 'WELCOME10', discount: 10, expiryDate: new Date(Date.now() + 60 * 86400000) },
      { code: 'NILE20', discount: 20, expiryDate: new Date(Date.now() + 30 * 86400000) },
      {
        code: 'EID15',
        discount: 15,
        expiryDate: new Date(Date.now() - 10 * 86400000),
        isActive: true,
      },
      { code: 'PAUSED5', discount: 5, expiryDate: new Date(Date.now() + 45 * 86400000), isActive: false },
    ],
  });

  const demoReservations = [
    { user: 0, table: 2, date: isoDate(-12), slot: 4, guests: 2, status: 'COMPLETED', paid: true },
    { user: 1, table: 6, date: isoDate(-6), slot: 3, guests: 4, status: 'COMPLETED', paid: true },
    { user: 2, table: 14, date: isoDate(-3), slot: 5, guests: 6, status: 'CANCELLED', paid: true },
    { user: 0, table: 11, date: isoDate(1), slot: 4, guests: 6, status: 'CONFIRMED', paid: true },
    { user: 1, table: 4, date: isoDate(2), slot: 2, guests: 3, status: 'CONFIRMED', paid: true },
    { user: 2, table: 7, date: isoDate(3), slot: 5, guests: 2, status: 'CONFIRMED', paid: true },
    { user: 1, table: 15, date: isoDate(4), slot: 4, guests: 7, status: 'CONFIRMED', paid: true },
    { user: 0, table: 9, date: isoDate(5), slot: 3, guests: 4, status: 'CONFIRMED', paid: false },
  ];

  let counter = 1;
  for (const item of demoReservations) {
    const table = tables[item.table];
    const total = table.deposit;
    const reservation = await prisma.reservation.create({
      data: {
        bookingReference: reference(item.date, counter),
        userId: customers[item.user].id,
        tableId: table.id,
        date: item.date,
        timeSlotId: slots[item.slot].id,
        guests: item.guests,
        totalAmount: total,
        depositAmount: total,
        discountAmount: 0,
        finalAmount: total,
        status: item.status,
        cancelledAt: item.status === 'CANCELLED' ? new Date() : null,
      },
    });
    if (item.paid) {
      await prisma.payment.create({
        data: {
          reservationId: reservation.id,
          amount: total,
          paymentMethod: 'CARD',
          paymentStatus: item.status === 'CANCELLED' ? 'REFUNDED' : 'SUCCESSFUL',
          transactionReference: `SIM-${item.date.replace(/-/g, '')}-${counter}${Math.floor(Math.random() * 900 + 100)}`,
        },
      });
    }
    counter += 1;
  }

  await prisma.testimonial.createMany({
    data: [
      {
        name: 'سارة عبد الرحمن',
        context: 'عشاء عائلي',
        message: 'الحجز أخذ مني دقيقة، والترابيزة كانت جاهزة بالضبط في الموعد. الجلسة على النيل تستحق الزيارة.',
        messageEn: 'Booking took a minute and the table was ready on time. The Nile view is worth the visit.',
        rating: 5,
        sortOrder: 1,
      },
      {
        name: 'أحمد فتحي',
        context: 'مناسبة عمل',
        message: 'غرفة VIP مناسبة جداً لاجتماع عمل هادئ، والخدمة سريعة بدون أي تأخير.',
        messageEn: 'The VIP room worked well for a quiet work dinner, and service was quick.',
        rating: 5,
        sortOrder: 2,
      },
      {
        name: 'منى خالد',
        context: 'عيد ميلاد',
        message: 'قسم العائلات واسع والأطفال ارتاحوا فيه. تأكيد العربون أونلاين وفّر عليّ مكالمات كثيرة.',
        messageEn: 'The family area is spacious and the online deposit confirmation saved me a lot of phone calls.',
        rating: 4,
        sortOrder: 3,
      },
    ],
  });

  const settings: Record<string, string> = {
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
    depositDefault: '150',
    cancellationHours: '24',
    maxAdvanceDays: '60',
    bookingPolicy:
      'يُحجز العربون عند إتمام الحجز ويُخصم من الفاتورة. يمكن إلغاء الحجز مجاناً قبل الموعد بـ ٢٤ ساعة على الأقل، وبعدها يُحتسب العربون.',
  };
  for (const [key, value] of Object.entries(settings)) {
    await prisma.setting.upsert({ where: { key }, update: { value }, create: { key, value } });
  }

  console.log('Demo data ready.');
  console.log(`Admin:    admin@restaurant.test / ${DEMO_PASSWORD_ADMIN}`);
  console.log(`Customer: sara@example.test / ${DEMO_PASSWORD_CUSTOMER}`);
  console.log(`Zones: ${zones.length}  Tables: ${tables.length}  Slots: ${slots.length}  Admin id: ${admin.id}`);
}

main()
  .catch((error) => {
    console.error(error);
    process.exit(1);
  })
  .finally(async () => {
    await prisma.$disconnect();
  });
