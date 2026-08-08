import { createI18n } from 'vue-i18n'

const messages = {
  en: { nav: { dashboard: 'Overview', accounts: 'Accounts', transfer: 'Move money', cards: 'Cards', loans: 'Loans', statements: 'Statements', settings: 'Settings' }, welcome: 'Good afternoon', available: 'Available balance' },
  fa: { nav: { dashboard: 'نمای کلی', accounts: 'حساب‌ها', transfer: 'انتقال وجه', cards: 'کارت‌ها', loans: 'وام‌ها', statements: 'صورت‌حساب‌ها', settings: 'تنظیمات' }, welcome: 'عصر بخیر', available: 'موجودی قابل برداشت' },
}
export const i18n = createI18n({ legacy: false, locale: localStorage.getItem('locale') || 'en', fallbackLocale: 'en', messages })
