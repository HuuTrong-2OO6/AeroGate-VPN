export const HELPER_BASE = 'http://127.0.0.1:17890';

export const CONTINENT_CODES = ['ALL', 'AS', 'EU', 'NA', 'SA', 'AF', 'OC'];

export const SUPPORTED_COUNTRIES = [
  // Asia (9)
  { code: 'VN', nameEn: 'Vietnam', flag: '🇻🇳', cityHint: 'Hanoi / HCMC', continent: 'AS' },
  { code: 'JP', nameEn: 'Japan', flag: '🇯🇵', cityHint: 'Tokyo', continent: 'AS' },
  { code: 'SG', nameEn: 'Singapore', flag: '🇸🇬', cityHint: 'Singapore', continent: 'AS' },
  { code: 'HK', nameEn: 'Hong Kong', flag: '🇭🇰', cityHint: 'Hong Kong', continent: 'AS' },
  { code: 'KR', nameEn: 'South Korea', flag: '🇰🇷', cityHint: 'Seoul', continent: 'AS' },
  { code: 'TW', nameEn: 'Taiwan', flag: '🇹🇼', cityHint: 'Taipei', continent: 'AS' },
  { code: 'IN', nameEn: 'India', flag: '🇮🇳', cityHint: 'Mumbai', continent: 'AS' },
  { code: 'TH', nameEn: 'Thailand', flag: '🇹🇭', cityHint: 'Bangkok', continent: 'AS' },
  { code: 'AE', nameEn: 'UAE', flag: '🇦🇪', cityHint: 'Dubai', continent: 'AS' },

  // Europe (8)
  { code: 'UA', nameEn: 'Ukraine', flag: '🇺🇦', cityHint: 'Kyiv', continent: 'EU' },
  { code: 'DE', nameEn: 'Germany', flag: '🇩🇪', cityHint: 'Frankfurt', continent: 'EU' },
  { code: 'GB', nameEn: 'United Kingdom', flag: '🇬🇧', cityHint: 'London', continent: 'EU' },
  { code: 'NL', nameEn: 'Netherlands', flag: '🇳🇱', cityHint: 'Amsterdam', continent: 'EU' },
  { code: 'FR', nameEn: 'France', flag: '🇫🇷', cityHint: 'Paris', continent: 'EU' },
  { code: 'CH', nameEn: 'Switzerland', flag: '🇨🇭', cityHint: 'Zurich', continent: 'EU' },
  { code: 'TR', nameEn: 'Turkey', flag: '🇹🇷', cityHint: 'Istanbul', continent: 'EU' },
  { code: 'PL', nameEn: 'Poland', flag: '🇵🇱', cityHint: 'Warsaw', continent: 'EU' },

  // North America (3)
  { code: 'US', nameEn: 'United States', flag: '🇺🇸', cityHint: 'New York / LA', continent: 'NA' },
  { code: 'CA', nameEn: 'Canada', flag: '🇨🇦', cityHint: 'Toronto', continent: 'NA' },
  { code: 'MX', nameEn: 'Mexico', flag: '🇲🇽', cityHint: 'Mexico City', continent: 'NA' },

  // South America (3)
  { code: 'BR', nameEn: 'Brazil', flag: '🇧🇷', cityHint: 'São Paulo', continent: 'SA' },
  { code: 'AR', nameEn: 'Argentina', flag: '🇦🇷', cityHint: 'Buenos Aires', continent: 'SA' },
  { code: 'CO', nameEn: 'Colombia', flag: '🇨🇴', cityHint: 'Bogotá', continent: 'SA' },

  // Africa (3)
  { code: 'ZA', nameEn: 'South Africa', flag: '🇿🇦', cityHint: 'Johannesburg', continent: 'AF' },
  { code: 'EG', nameEn: 'Egypt', flag: '🇪🇬', cityHint: 'Cairo', continent: 'AF' },
  { code: 'NG', nameEn: 'Nigeria', flag: '🇳🇬', cityHint: 'Lagos', continent: 'AF' },

  // Oceania & Pacific (3)
  { code: 'AU', nameEn: 'Australia', flag: '🇦🇺', cityHint: 'Sydney', continent: 'OC' },
  { code: 'NZ', nameEn: 'New Zealand', flag: '🇳🇿', cityHint: 'Auckland', continent: 'OC' },
  { code: 'ID', nameEn: 'Indonesia', flag: '🇮🇩', cityHint: 'Jakarta / Bali', continent: 'OC' }
];

export const COUNTRY_MAP = Object.fromEntries(SUPPORTED_COUNTRIES.map((c) => [c.code, c]));
