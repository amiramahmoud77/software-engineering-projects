import { NextFunction, Request, Response } from 'express';
import { ZodError } from 'zod';

export class ApiError extends Error {
  status: number;
  code: string;
  messageEn: string;

  constructor(status: number, code: string, messageAr: string, messageEn: string) {
    super(messageAr);
    this.status = status;
    this.code = code;
    this.messageEn = messageEn;
  }
}

export const notFound = (ar: string, en: string) => new ApiError(404, 'NOT_FOUND', ar, en);
export const conflict = (code: string, ar: string, en: string) => new ApiError(409, code, ar, en);
export const forbidden = (ar: string, en: string) => new ApiError(403, 'FORBIDDEN', ar, en);
export const unauthorized = (ar: string, en: string) => new ApiError(401, 'UNAUTHORIZED', ar, en);

type AsyncHandler = (req: Request, res: Response, next: NextFunction) => Promise<unknown>;

export const asyncHandler = (handler: AsyncHandler) => (req: Request, res: Response, next: NextFunction) => {
  handler(req, res, next).catch(next);
};

export function errorHandler(error: unknown, _req: Request, res: Response, _next: NextFunction) {
  if (error instanceof ApiError) {
    res.status(error.status).json({
      error: { code: error.code, message: error.message, messageEn: error.messageEn },
    });
    return;
  }

  if (error instanceof ZodError) {
    const issue = error.issues[0];
    res.status(400).json({
      error: {
        code: 'VALIDATION_ERROR',
        message: issue?.message || 'بيانات غير صحيحة',
        messageEn: 'Please check the entered values',
      },
    });
    return;
  }

  const prismaCode = (error as { code?: string })?.code;
  if (prismaCode === 'P2002') {
    res.status(409).json({
      error: { code: 'DUPLICATE', message: 'هذه القيمة مسجلة بالفعل', messageEn: 'This value already exists' },
    });
    return;
  }
  if (prismaCode === 'P2025') {
    res.status(404).json({
      error: { code: 'NOT_FOUND', message: 'العنصر غير موجود', messageEn: 'Item not found' },
    });
    return;
  }

  console.error(error);
  res.status(500).json({
    error: { code: 'SERVER_ERROR', message: 'حدث خطأ غير متوقع، حاول مرة أخرى', messageEn: 'Something went wrong, please try again' },
  });
}
