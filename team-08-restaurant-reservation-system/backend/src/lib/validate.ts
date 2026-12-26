import { ZodTypeAny, z } from 'zod';
import { ApiError } from './errors';

export function parse<T extends ZodTypeAny>(schema: T, data: unknown): z.infer<T> {
  const result = schema.safeParse(data ?? {});
  if (!result.success) {
    const issue = result.error.issues[0];
    throw new ApiError(400, 'VALIDATION_ERROR', issue?.message || 'بيانات غير صحيحة', 'Please check the entered values');
  }
  return result.data;
}

export const idParam = z.object({
  id: z.coerce.number().int().positive('معرّف غير صحيح'),
});

export const dateString = z
  .string()
  .regex(/^\d{4}-\d{2}-\d{2}$/, 'صيغة التاريخ غير صحيحة');
