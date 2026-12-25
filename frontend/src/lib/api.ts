import axios, { AxiosError } from 'axios';
import type { Lang } from './i18n';

export const api = axios.create({
  baseURL: '/api',
  withCredentials: true,
});

type ApiErrorBody = { error?: { code?: string; message?: string; messageEn?: string } };

export function apiErrorCode(error: unknown): string {
  const axiosError = error as AxiosError<ApiErrorBody>;
  return axiosError.response?.data?.error?.code || '';
}

export function apiErrorMessage(error: unknown, lang: Lang): string {
  const axiosError = error as AxiosError<ApiErrorBody>;
  const payload = axiosError.response?.data?.error;
  if (payload) {
    if (lang === 'en') return payload.messageEn || payload.message || 'Something went wrong';
    return payload.message || payload.messageEn || 'حدث خطأ غير متوقع';
  }
  if (axiosError.code === 'ERR_NETWORK') {
    return lang === 'en' ? 'Cannot reach the server. Is the API running?' : 'تعذر الوصول للخادم. تأكد أن الخادم يعمل.';
  }
  return lang === 'en' ? 'Something went wrong, please try again' : 'حدث خطأ غير متوقع، حاول مرة أخرى';
}
