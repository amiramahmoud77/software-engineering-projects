import { Router } from 'express';
import bcrypt from 'bcryptjs';
import { z } from 'zod';
import { prisma } from '../prisma';
import { ApiError, asyncHandler, conflict, notFound, unauthorized } from '../lib/errors';
import { parse } from '../lib/validate';
import { authRequired, clearSessionCookie, setSessionCookie, signSession } from '../lib/auth';
import { rateLimit } from '../lib/rateLimit';

const router = Router();

const publicUser = (user: { id: number; name: string; email: string; phone: string; role: string; createdAt: Date }) => ({
  id: user.id,
  name: user.name,
  email: user.email,
  phone: user.phone,
  role: user.role,
  createdAt: user.createdAt,
});

const registerSchema = z.object({
  name: z.string().trim().min(2, 'الاسم يجب أن يكون حرفين على الأقل').max(60, 'الاسم طويل جداً'),
  email: z.string().trim().toLowerCase().email('صيغة البريد الإلكتروني غير صحيحة'),
  phone: z
    .string()
    .trim()
    .min(8, 'رقم الهاتف غير صحيح')
    .max(20, 'رقم الهاتف طويل جداً')
    .regex(/^[0-9+\s-]+$/, 'رقم الهاتف يحتوي على رموز غير مسموحة'),
  password: z.string().min(8, 'كلمة المرور يجب أن تكون 8 أحرف على الأقل').max(72, 'كلمة المرور طويلة جداً'),
});

const loginSchema = z.object({
  email: z.string().trim().toLowerCase().email('صيغة البريد الإلكتروني غير صحيحة'),
  password: z.string().min(1, 'كلمة المرور مطلوبة'),
  adminOnly: z.boolean().optional(),
});

router.post(
  '/register',
  rateLimit(20, 10 * 60 * 1000),
  asyncHandler(async (req, res) => {
    const data = parse(registerSchema, req.body);
    const existing = await prisma.user.findUnique({ where: { email: data.email } });
    if (existing) throw conflict('EMAIL_TAKEN', 'هذا البريد مسجل بالفعل، سجّل الدخول', 'This email is already registered');

    const user = await prisma.user.create({
      data: {
        name: data.name,
        email: data.email,
        phone: data.phone,
        password: await bcrypt.hash(data.password, 10),
        role: 'CUSTOMER',
      },
    });

    setSessionCookie(res, signSession(user));
    res.status(201).json({ user: publicUser(user) });
  })
);

router.post(
  '/login',
  rateLimit(20, 10 * 60 * 1000),
  asyncHandler(async (req, res) => {
    const data = parse(loginSchema, req.body);
    const user = await prisma.user.findUnique({ where: { email: data.email } });
    if (!user) throw unauthorized('البريد الإلكتروني أو كلمة المرور غير صحيحة', 'Wrong email or password');

    const matches = await bcrypt.compare(data.password, user.password);
    if (!matches) throw unauthorized('البريد الإلكتروني أو كلمة المرور غير صحيحة', 'Wrong email or password');

    if (data.adminOnly && user.role !== 'ADMIN') {
      throw new ApiError(403, 'NOT_ADMIN', 'هذا الحساب ليس حساب إدارة', 'This account is not an admin account');
    }

    setSessionCookie(res, signSession(user));
    res.json({ user: publicUser(user) });
  })
);

router.post('/logout', (_req, res) => {
  clearSessionCookie(res);
  res.json({ ok: true });
});

router.get('/me', authRequired, (req, res) => {
  res.json({ user: req.user });
});

router.patch(
  '/profile',
  authRequired,
  asyncHandler(async (req, res) => {
    const schema = z.object({
      name: z.string().trim().min(2, 'الاسم يجب أن يكون حرفين على الأقل').max(60, 'الاسم طويل جداً'),
      phone: z
        .string()
        .trim()
        .min(8, 'رقم الهاتف غير صحيح')
        .max(20, 'رقم الهاتف طويل جداً')
        .regex(/^[0-9+\s-]+$/, 'رقم الهاتف يحتوي على رموز غير مسموحة'),
      email: z.string().trim().toLowerCase().email('صيغة البريد الإلكتروني غير صحيحة'),
    });
    const data = parse(schema, req.body);

    const taken = await prisma.user.findFirst({
      where: { email: data.email, NOT: { id: req.user!.id } },
    });
    if (taken) throw conflict('EMAIL_TAKEN', 'هذا البريد مستخدم بحساب آخر', 'This email belongs to another account');

    const user = await prisma.user.update({
      where: { id: req.user!.id },
      data: { name: data.name, phone: data.phone, email: data.email },
    });
    res.json({ user: publicUser(user) });
  })
);

router.post(
  '/change-password',
  authRequired,
  rateLimit(10, 10 * 60 * 1000),
  asyncHandler(async (req, res) => {
    const schema = z.object({
      currentPassword: z.string().min(1, 'كلمة المرور الحالية مطلوبة'),
      newPassword: z.string().min(8, 'كلمة المرور الجديدة يجب أن تكون 8 أحرف على الأقل').max(72, 'كلمة المرور طويلة جداً'),
    });
    const data = parse(schema, req.body);

    const user = await prisma.user.findUnique({ where: { id: req.user!.id } });
    if (!user) throw notFound('الحساب غير موجود', 'Account not found');

    const matches = await bcrypt.compare(data.currentPassword, user.password);
    if (!matches) throw unauthorized('كلمة المرور الحالية غير صحيحة', 'Current password is incorrect');

    await prisma.user.update({
      where: { id: user.id },
      data: { password: await bcrypt.hash(data.newPassword, 10) },
    });
    res.json({ ok: true });
  })
);

export default router;
