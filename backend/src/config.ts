import path from 'node:path';
import dotenv from 'dotenv';

dotenv.config({ path: path.resolve(__dirname, '../../.env') });

const isProduction = process.env.NODE_ENV === 'production';
const defaultSecret = 'development-only-secret-change-me';
const jwtSecret = process.env.JWT_SECRET || defaultSecret;

if (isProduction && jwtSecret === defaultSecret) {
  throw new Error('JWT_SECRET must be set in production');
}

export const config = {
  port: Number(process.env.PORT || 4000),
  isProduction,
  clientOrigin: process.env.CLIENT_ORIGIN || 'http://localhost:5173',
  jwtSecret,
  sessionDays: 7,
  holdTtlMinutes: Number(process.env.HOLD_TTL_MINUTES || 10),
};
