export type Role = 'CUSTOMER' | 'ADMIN';

export type User = {
  id: number;
  name: string;
  email: string;
  phone: string;
  role: Role;
  createdAt?: string;
};

export type Zone = {
  id: number;
  name: string;
  nameEn: string;
  description: string;
  descriptionEn: string;
  image: string;
  status: string;
  tablesCount?: number;
};

export type TableZone = { id: number; name: string; nameEn: string; image?: string };

export type RestaurantTable = {
  id: number;
  tableNumber: number;
  capacity: number;
  deposit: number;
  status: string;
  image: string;
  note: string;
  zone: TableZone;
  available?: boolean;
};

export type TimeSlot = {
  id: number;
  startTime: string;
  endTime: string;
  duration: number;
  isActive: boolean;
};

export type Payment = {
  id: number;
  amount: number;
  paymentMethod: string;
  paymentStatus: string;
  transactionReference: string;
  createdAt: string;
};

export type Reservation = {
  id: number;
  bookingReference: string;
  userId: number;
  tableId: number;
  date: string;
  timeSlotId: number;
  guests: number;
  totalAmount: number;
  depositAmount: number;
  discountAmount: number;
  finalAmount: number;
  voucherCode: string;
  status: string;
  note: string;
  createdAt: string;
  cancelledAt: string | null;
  table: RestaurantTable;
  timeSlot: TimeSlot;
  payment?: Payment | null;
  user?: { id: number; name: string; email: string; phone: string };
};

export type BookingDraft = {
  id: string;
  userId: number;
  tableId: number;
  date: string;
  timeSlotId: number;
  guests: number;
  voucherCode: string;
  discountAmount: number;
  finalAmount: number;
  status: string;
  expiresAt: string;
  table: RestaurantTable;
  timeSlot: TimeSlot;
};

export type Voucher = {
  id: number;
  code: string;
  discount: number;
  expiryDate: string;
  isActive: boolean;
  createdAt: string;
};

export type Testimonial = {
  id: number;
  name: string;
  context: string;
  message: string;
  messageEn: string;
  rating: number;
  isActive: boolean;
  sortOrder: number;
};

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

export type AdminOverview = {
  stats: {
    totalReservations: number;
    totalCustomers: number;
    totalTables: number;
    availableTables: number;
    confirmed: number;
    completed: number;
    cancelled: number;
    activeHolds: number;
    upcoming: number;
    totalDeposits: number;
  };
  charts: {
    daily: { date: string; count: number }[];
    byZone: { id: number; name: string; nameEn: string; count: number }[];
    byStatus: { status: string; count: number }[];
  };
  recent: Reservation[];
};
