export const HELPER_BASE = 'http://127.0.0.1:17890';

export const CONTINENT_CODES = ['ALL', 'AS', 'EU', 'NA', 'SA', 'AF', 'OC'];

export const SUPPORTED_COUNTRIES = [
  // Asia (18) — 4-round live verified across 5 auto-updating GitHub repos
  { code: 'VN', nameEn: 'Vietnam', flag: '🇻🇳', cityHint: 'Hanoi / HCMC', continent: 'AS' },
  { code: 'JP', nameEn: 'Japan', flag: '🇯🇵', cityHint: 'Tokyo', continent: 'AS' },
  { code: 'SG', nameEn: 'Singapore', flag: '🇸🇬', cityHint: 'Singapore', continent: 'AS' },
  { code: 'HK', nameEn: 'Hong Kong', flag: '🇭🇰', cityHint: 'Hong Kong', continent: 'AS' },
  { code: 'KR', nameEn: 'South Korea', flag: '🇰🇷', cityHint: 'Seoul', continent: 'AS' },
  { code: 'TW', nameEn: 'Taiwan', flag: '🇹🇼', cityHint: 'Taipei', continent: 'AS' },
  { code: 'IN', nameEn: 'India', flag: '🇮🇳', cityHint: 'Mumbai', continent: 'AS' },
  { code: 'TH', nameEn: 'Thailand', flag: '🇹🇭', cityHint: 'Bangkok', continent: 'AS' },
  { code: 'AE', nameEn: 'UAE', flag: '🇦🇪', cityHint: 'Dubai', continent: 'AS' },
  { code: 'ID', nameEn: 'Indonesia', flag: '🇮🇩', cityHint: 'Jakarta', continent: 'AS' },
  { code: 'MY', nameEn: 'Malaysia', flag: '🇲🇾', cityHint: 'Kuala Lumpur', continent: 'AS' },
  { code: 'PH', nameEn: 'Philippines', flag: '🇵🇭', cityHint: 'Manila', continent: 'AS' },
  { code: 'IL', nameEn: 'Israel', flag: '🇮🇱', cityHint: 'Tel Aviv', continent: 'AS' },
  { code: 'SA', nameEn: 'Saudi Arabia', flag: '🇸🇦', cityHint: 'Riyadh', continent: 'AS' },
  { code: 'KZ', nameEn: 'Kazakhstan', flag: '🇰🇿', cityHint: 'Almaty', continent: 'AS' },
  { code: 'KH', nameEn: 'Cambodia', flag: '🇰🇭', cityHint: 'Phnom Penh', continent: 'AS' },
  { code: 'LK', nameEn: 'Sri Lanka', flag: '🇱🇰', cityHint: 'Colombo', continent: 'AS' },
  { code: 'AM', nameEn: 'Armenia', flag: '🇦🇲', cityHint: 'Yerevan', continent: 'AS' },

  // Europe (35)
  { code: 'UA', nameEn: 'Ukraine', flag: '🇺🇦', cityHint: 'Kyiv', continent: 'EU' },
  { code: 'DE', nameEn: 'Germany', flag: '🇩🇪', cityHint: 'Frankfurt', continent: 'EU' },
  { code: 'GB', nameEn: 'United Kingdom', flag: '🇬🇧', cityHint: 'London', continent: 'EU' },
  { code: 'NL', nameEn: 'Netherlands', flag: '🇳🇱', cityHint: 'Amsterdam', continent: 'EU' },
  { code: 'FR', nameEn: 'France', flag: '🇫🇷', cityHint: 'Paris', continent: 'EU' },
  { code: 'CH', nameEn: 'Switzerland', flag: '🇨🇭', cityHint: 'Zurich', continent: 'EU' },
  { code: 'TR', nameEn: 'Turkey', flag: '🇹🇷', cityHint: 'Istanbul', continent: 'EU' },
  { code: 'PL', nameEn: 'Poland', flag: '🇵🇱', cityHint: 'Warsaw', continent: 'EU' },
  { code: 'IT', nameEn: 'Italy', flag: '🇮🇹', cityHint: 'Milan', continent: 'EU' },
  { code: 'ES', nameEn: 'Spain', flag: '🇪🇸', cityHint: 'Madrid', continent: 'EU' },
  { code: 'SE', nameEn: 'Sweden', flag: '🇸🇪', cityHint: 'Stockholm', continent: 'EU' },
  { code: 'NO', nameEn: 'Norway', flag: '🇳🇴', cityHint: 'Oslo', continent: 'EU' },
  { code: 'FI', nameEn: 'Finland', flag: '🇫🇮', cityHint: 'Helsinki', continent: 'EU' },
  { code: 'DK', nameEn: 'Denmark', flag: '🇩🇰', cityHint: 'Copenhagen', continent: 'EU' },
  { code: 'AT', nameEn: 'Austria', flag: '🇦🇹', cityHint: 'Vienna', continent: 'EU' },
  { code: 'BE', nameEn: 'Belgium', flag: '🇧🇪', cityHint: 'Brussels', continent: 'EU' },
  { code: 'CZ', nameEn: 'Czechia', flag: '🇨🇿', cityHint: 'Prague', continent: 'EU' },
  { code: 'IE', nameEn: 'Ireland', flag: '🇮🇪', cityHint: 'Dublin', continent: 'EU' },
  { code: 'PT', nameEn: 'Portugal', flag: '🇵🇹', cityHint: 'Lisbon', continent: 'EU' },
  { code: 'RO', nameEn: 'Romania', flag: '🇷🇴', cityHint: 'Bucharest', continent: 'EU' },
  { code: 'HU', nameEn: 'Hungary', flag: '🇭🇺', cityHint: 'Budapest', continent: 'EU' },
  { code: 'BG', nameEn: 'Bulgaria', flag: '🇧🇬', cityHint: 'Sofia', continent: 'EU' },
  { code: 'GR', nameEn: 'Greece', flag: '🇬🇷', cityHint: 'Athens', continent: 'EU' },
  { code: 'LT', nameEn: 'Lithuania', flag: '🇱🇹', cityHint: 'Vilnius', continent: 'EU' },
  { code: 'LV', nameEn: 'Latvia', flag: '🇱🇻', cityHint: 'Riga', continent: 'EU' },
  { code: 'EE', nameEn: 'Estonia', flag: '🇪🇪', cityHint: 'Tallinn', continent: 'EU' },
  { code: 'HR', nameEn: 'Croatia', flag: '🇭🇷', cityHint: 'Zagreb', continent: 'EU' },
  { code: 'SK', nameEn: 'Slovakia', flag: '🇸🇰', cityHint: 'Bratislava', continent: 'EU' },
  { code: 'SI', nameEn: 'Slovenia', flag: '🇸🇮', cityHint: 'Ljubljana', continent: 'EU' },
  { code: 'LU', nameEn: 'Luxembourg', flag: '🇱🇺', cityHint: 'Luxembourg', continent: 'EU' },
  { code: 'RS', nameEn: 'Serbia', flag: '🇷🇸', cityHint: 'Belgrade', continent: 'EU' },
  { code: 'MD', nameEn: 'Moldova', flag: '🇲🇩', cityHint: 'Chisinau', continent: 'EU' },
  { code: 'IS', nameEn: 'Iceland', flag: '🇮🇸', cityHint: 'Reykjavik', continent: 'EU' },
  { code: 'AL', nameEn: 'Albania', flag: '🇦🇱', cityHint: 'Tirana', continent: 'EU' },
  { code: 'RU', nameEn: 'Russia', flag: '🇷🇺', cityHint: 'Moscow', continent: 'EU' },

  // North America (3)
  { code: 'US', nameEn: 'United States', flag: '🇺🇸', cityHint: 'New York / LA', continent: 'NA' },
  { code: 'CA', nameEn: 'Canada', flag: '🇨🇦', cityHint: 'Toronto', continent: 'NA' },
  { code: 'MX', nameEn: 'Mexico', flag: '🇲🇽', cityHint: 'Mexico City', continent: 'NA' },

  // South America (5)
  { code: 'BR', nameEn: 'Brazil', flag: '🇧🇷', cityHint: 'São Paulo', continent: 'SA' },
  { code: 'AR', nameEn: 'Argentina', flag: '🇦🇷', cityHint: 'Buenos Aires', continent: 'SA' },
  { code: 'CO', nameEn: 'Colombia', flag: '🇨🇴', cityHint: 'Bogotá', continent: 'SA' },
  { code: 'CL', nameEn: 'Chile', flag: '🇨🇱', cityHint: 'Santiago', continent: 'SA' },
  { code: 'PE', nameEn: 'Peru', flag: '🇵🇪', cityHint: 'Lima', continent: 'SA' },

  // Africa (3)
  { code: 'ZA', nameEn: 'South Africa', flag: '🇿🇦', cityHint: 'Johannesburg', continent: 'AF' },
  { code: 'EG', nameEn: 'Egypt', flag: '🇪🇬', cityHint: 'Cairo', continent: 'AF' },
  { code: 'NG', nameEn: 'Nigeria', flag: '🇳🇬', cityHint: 'Lagos', continent: 'AF' },

  // Oceania (2)
  { code: 'AU', nameEn: 'Australia', flag: '🇦🇺', cityHint: 'Sydney', continent: 'OC' },
  { code: 'NZ', nameEn: 'New Zealand', flag: '🇳🇿', cityHint: 'Auckland', continent: 'OC' }
];

export const COUNTRY_MAP = Object.fromEntries(SUPPORTED_COUNTRIES.map((c) => [c.code, c]));
