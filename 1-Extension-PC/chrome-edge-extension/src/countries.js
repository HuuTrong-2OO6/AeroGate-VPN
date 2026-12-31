export const HELPER_BASE = 'http://127.0.0.1:17890';

export const SUPPORTED_COUNTRIES = [
  { code: 'UA', nameVi: 'Ukraine', flag: '🇺🇦', cityHint: 'Kyiv' },
  { code: 'JP', nameVi: 'Nhật Bản', flag: '🇯🇵', cityHint: 'Tokyo' },
  { code: 'US', nameVi: 'Hoa Kỳ', flag: '🇺🇸', cityHint: 'New York / LA' },
  { code: 'BR', nameVi: 'Brazil', flag: '🇧🇷', cityHint: 'São Paulo' },
  { code: 'HK', nameVi: 'Hồng Kông', flag: '🇭🇰', cityHint: 'Hong Kong' },
  { code: 'KR', nameVi: 'Hàn Quốc', flag: '🇰🇷', cityHint: 'Seoul' },
  { code: 'SG', nameVi: 'Singapore', flag: '🇸🇬', cityHint: 'Singapore' }
];

export const COUNTRY_MAP = Object.fromEntries(SUPPORTED_COUNTRIES.map((c) => [c.code, c]));
