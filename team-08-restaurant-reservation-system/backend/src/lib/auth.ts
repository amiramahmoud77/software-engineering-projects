import { NextFunction, Request, Response } from 'express';
import jwt from 'jsonwebtoken';
import { config } from '../config';
import { prisma } from '../prisma';
import { forbidden, unauthorized } from './errors';

export const SESSION_COOKIE = 'rrs_session';

export type SessionUser = {
  id: number;
  name: string;
  email: string;
  phone: string;
  role: string;
};

declare global {
  // eslint-disable-next-line @typescript-eslint/no-namespace
  namespace Express {
    interface Request {
      user?: SessionUser;
    }
  }
}

export function signSession(user: { id: number; role: string }) {
  return jwt.sign({ sub: String(user.id), role: user.role }, config.jwtSecret, {
    expiresIn: `${config.sessionDays}d`,
  });
}

export function setSessionCookie(res: Response, token: string) {
  res.cookie(SESSION_COOKIE, token, {
    httpOnly: true,
    sameSite: 'lax',
    secure: config.isProduction,
    path: '/',
    maxAge: config.sessionDays * 24 * 60 * 60 * 1000,
  });
}

export function clearSessionCookie(res: Response) {
  res.clearCookie(SESSION_COOKIE, { path: '/' });
}

function readToken(req: Request): string | null {
  const fromCookie = req.cookies?.[SESSION_COOKIE];
  if (typeof fromCookie === 'string' && fromCookie) return fromCookie;
  const header = req.headers.authorization;
  if (header && header.startsWith('Bearer ')) return header.slice(7);
  return null;
}

export async function loadSessionUser(req: Request): Promise<SessionUser | null> {
  const token = readToken(req);
  if (!token) return null;
  try {
    const payload = jwt.verify(token, config.jwtSecret) as { sub?: string };
    const id = Number(payload.sub);
    if (!Number.isInteger(id)) return null;
    const user = await prisma.user.findUnique({
      where: { id },
      select: { id: true, name: true, email: true, phone: true, role: true },
    });
    return user;
  } catch {
    return null;
  }
}

export const optionalAuth = (req: Request, _res: Response, next: NextFunction) => {
  loadSessionUser(req)
    .then((user) => {
      if (user) req.user = user;
      next();
    })
    .catch(next);
};

export const authRequired = (req: Request, _res: Response, next: NextFunction) => {
  loadSessionUser(req)
    .then((user) => {
      if (!user) {
        next(unauthorized('يجب تسجيل الدخول أولاً', 'Please sign in first'));
        return;
      }
      req.user = user;
      next();
    })
    .catch(next);
};

export const adminRequired = (req: Request, res: Response, next: NextFunction) => {
  authRequired(req, res, (error?: unknown) => {
    if (error) {
      next(error);
      return;
    }
    if (req.user?.role !== 'ADMIN') {
      next(forbidden('هذه الصفحة متاحة لإدارة المطعم فقط', 'This area is for restaurant admins only'));
      return;
    }
    next();
  });
};
