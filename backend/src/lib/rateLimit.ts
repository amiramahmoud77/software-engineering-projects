import { NextFunction, Request, Response } from 'express';
import { ApiError } from './errors';

type Bucket = { count: number; resetAt: number };

const buckets = new Map<string, Bucket>();

export function rateLimit(limit: number, windowMs: number) {
  return (req: Request, _res: Response, next: NextFunction) => {
    const key = `${req.ip}:${req.path}`;
    const now = Date.now();
    const bucket = buckets.get(key);

    if (!bucket || bucket.resetAt <= now) {
      buckets.set(key, { count: 1, resetAt: now + windowMs });
      next();
      return;
    }

    bucket.count += 1;
    if (bucket.count > limit) {
      next(new ApiError(429, 'TOO_MANY_REQUESTS', 'محاولات كثيرة، انتظر قليلاً ثم حاول مرة أخرى', 'Too many attempts, please wait and try again'));
      return;
    }
    next();
  };
}
