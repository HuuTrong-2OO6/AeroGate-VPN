import net from 'node:net';
import tls from 'node:tls';
import http from 'node:http';
import { URL } from 'node:url';

export const SUPPORTED_COUNTRIES = [
  // Asia (18) — All 4-round verified live across 5 auto-updating GitHub repos
  { code: 'VN', nameVi: 'Việt Nam', nameEn: 'Vietnam', flag: '🇻🇳', cityHint: 'Hanoi / HCMC', soliSpiritFile: 'Vietnam.txt', radikalFile: 'Vietnam.txt', f0rc3File: 'Vietnam.txt', continent: 'AS' },
  { code: 'JP', nameVi: 'Nhật Bản', nameEn: 'Japan', flag: '🇯🇵', cityHint: 'Tokyo', soliSpiritFile: 'Japan.txt', radikalFile: 'Japan.txt', f0rc3File: 'Japan.txt', continent: 'AS' },
  { code: 'SG', nameVi: 'Singapore', nameEn: 'Singapore', flag: '🇸🇬', cityHint: 'Singapore', soliSpiritFile: 'Singapore.txt', radikalFile: 'Singapore.txt', f0rc3File: 'Singapore.txt', continent: 'AS' },
  { code: 'HK', nameVi: 'Hồng Kông', nameEn: 'Hong Kong', flag: '🇭🇰', cityHint: 'Hong Kong', soliSpiritFile: 'Hong_Kong.txt', radikalFile: 'Hong_Kong.txt', f0rc3File: 'Hong_Kong.txt', continent: 'AS' },
  { code: 'KR', nameVi: 'Hàn Quốc', nameEn: 'South Korea', flag: '🇰🇷', cityHint: 'Seoul', soliSpiritFile: 'South_Korea.txt', radikalFile: 'South_Korea.txt', f0rc3File: 'South_Korea.txt', continent: 'AS' },
  { code: 'TW', nameVi: 'Đài Loan', nameEn: 'Taiwan', flag: '🇹🇼', cityHint: 'Taipei', soliSpiritFile: 'Taiwan.txt', radikalFile: 'Taiwan.txt', f0rc3File: 'Taiwan.txt', continent: 'AS' },
  { code: 'IN', nameVi: 'Ấn Độ', nameEn: 'India', flag: '🇮🇳', cityHint: 'Mumbai', soliSpiritFile: 'India.txt', radikalFile: 'India.txt', f0rc3File: 'India.txt', continent: 'AS' },
  { code: 'TH', nameVi: 'Thái Lan', nameEn: 'Thailand', flag: '🇹🇭', cityHint: 'Bangkok', soliSpiritFile: 'Thailand.txt', radikalFile: 'Thailand.txt', f0rc3File: 'Thailand.txt', continent: 'AS' },
  { code: 'AE', nameVi: 'UAE (Dubai)', nameEn: 'UAE', flag: '🇦🇪', cityHint: 'Dubai', soliSpiritFile: 'United_Arab_Emirates.txt', radikalFile: 'United_Arab_Emirates.txt', f0rc3File: 'United_Arab_Emirates.txt', continent: 'AS' },
  { code: 'ID', nameVi: 'Indonesia', nameEn: 'Indonesia', flag: '🇮🇩', cityHint: 'Jakarta', soliSpiritFile: 'Indonesia.txt', radikalFile: 'Indonesia.txt', f0rc3File: 'Indonesia.txt', continent: 'AS' },
  { code: 'MY', nameVi: 'Malaysia', nameEn: 'Malaysia', flag: '🇲🇾', cityHint: 'Kuala Lumpur', soliSpiritFile: 'Malaysia.txt', radikalFile: 'Malaysia.txt', f0rc3File: 'Malaysia.txt', continent: 'AS' },
  { code: 'PH', nameVi: 'Philippines', nameEn: 'Philippines', flag: '🇵🇭', cityHint: 'Manila', soliSpiritFile: 'Philippines.txt', radikalFile: 'Philippines.txt', f0rc3File: 'Philippines.txt', continent: 'AS' },
  { code: 'IL', nameVi: 'Israel', nameEn: 'Israel', flag: '🇮🇱', cityHint: 'Tel Aviv', soliSpiritFile: 'Israel.txt', radikalFile: 'Israel.txt', f0rc3File: 'Israel.txt', continent: 'AS' },
  { code: 'SA', nameVi: 'Ả Rập Xê Út', nameEn: 'Saudi Arabia', flag: '🇸🇦', cityHint: 'Riyadh', soliSpiritFile: 'Saudi_Arabia.txt', radikalFile: 'Saudi_Arabia.txt', f0rc3File: 'Saudi_Arabia.txt', continent: 'AS' },
  { code: 'KZ', nameVi: 'Kazakhstan', nameEn: 'Kazakhstan', flag: '🇰🇿', cityHint: 'Almaty', soliSpiritFile: 'Kazakhstan.txt', radikalFile: 'Kazakhstan.txt', f0rc3File: 'Kazakhstan.txt', continent: 'AS' },
  { code: 'KH', nameVi: 'Campuchia', nameEn: 'Cambodia', flag: '🇰🇭', cityHint: 'Phnom Penh', soliSpiritFile: 'Cambodia.txt', radikalFile: 'Cambodia.txt', f0rc3File: 'Cambodia.txt', continent: 'AS' },
  { code: 'LK', nameVi: 'Sri Lanka', nameEn: 'Sri Lanka', flag: '🇱🇰', cityHint: 'Colombo', soliSpiritFile: 'Sri_Lanka.txt', radikalFile: 'Sri_Lanka.txt', f0rc3File: 'Sri_Lanka.txt', continent: 'AS' },
  { code: 'AM', nameVi: 'Armenia', nameEn: 'Armenia', flag: '🇦🇲', cityHint: 'Yerevan', soliSpiritFile: 'Armenia.txt', radikalFile: 'Armenia.txt', f0rc3File: 'Armenia.txt', continent: 'AS' },

  // Europe (35)
  { code: 'UA', nameVi: 'Ukraine', nameEn: 'Ukraine', flag: '🇺🇦', cityHint: 'Kyiv', soliSpiritFile: 'Ukraine.txt', radikalFile: 'Ukraine.txt', f0rc3File: 'Ukraine.txt', continent: 'EU' },
  { code: 'DE', nameVi: 'Đức', nameEn: 'Germany', flag: '🇩🇪', cityHint: 'Frankfurt', soliSpiritFile: 'Germany.txt', radikalFile: 'Germany.txt', f0rc3File: 'Germany.txt', continent: 'EU' },
  { code: 'GB', nameVi: 'Anh Quốc', nameEn: 'United Kingdom', flag: '🇬🇧', cityHint: 'London', soliSpiritFile: 'United_Kingdom.txt', radikalFile: 'United_Kingdom.txt', f0rc3File: 'United_Kingdom.txt', continent: 'EU' },
  { code: 'NL', nameVi: 'Hà Lan', nameEn: 'Netherlands', flag: '🇳🇱', cityHint: 'Amsterdam', soliSpiritFile: 'The_Netherlands.txt', radikalFile: 'The_Netherlands.txt', f0rc3File: 'Netherlands.txt', continent: 'EU' },
  { code: 'FR', nameVi: 'Pháp', nameEn: 'France', flag: '🇫🇷', cityHint: 'Paris', soliSpiritFile: 'France.txt', radikalFile: 'France.txt', f0rc3File: 'France.txt', continent: 'EU' },
  { code: 'CH', nameVi: 'Thụy Sĩ', nameEn: 'Switzerland', flag: '🇨🇭', cityHint: 'Zurich', soliSpiritFile: 'Switzerland.txt', radikalFile: 'Switzerland.txt', f0rc3File: 'Switzerland.txt', continent: 'EU' },
  { code: 'TR', nameVi: 'Thổ Nhĩ Kỳ', nameEn: 'Turkey', flag: '🇹🇷', cityHint: 'Istanbul', soliSpiritFile: 'T%C3%BCrkiye.txt', radikalFile: 'Turkey.txt', f0rc3File: 'Turkey.txt', continent: 'EU' },
  { code: 'PL', nameVi: 'Ba Lan', nameEn: 'Poland', flag: '🇵🇱', cityHint: 'Warsaw', soliSpiritFile: 'Poland.txt', radikalFile: 'Poland.txt', f0rc3File: 'Poland.txt', continent: 'EU' },
  { code: 'IT', nameVi: 'Ý', nameEn: 'Italy', flag: '🇮🇹', cityHint: 'Milan', soliSpiritFile: 'Italy.txt', radikalFile: 'Italy.txt', f0rc3File: 'Italy.txt', continent: 'EU' },
  { code: 'ES', nameVi: 'Tây Ban Nha', nameEn: 'Spain', flag: '🇪🇸', cityHint: 'Madrid', soliSpiritFile: 'Spain.txt', radikalFile: 'Spain.txt', f0rc3File: 'Spain.txt', continent: 'EU' },
  { code: 'SE', nameVi: 'Thụy Điển', nameEn: 'Sweden', flag: '🇸🇪', cityHint: 'Stockholm', soliSpiritFile: 'Sweden.txt', radikalFile: 'Sweden.txt', f0rc3File: 'Sweden.txt', continent: 'EU' },
  { code: 'NO', nameVi: 'Na Uy', nameEn: 'Norway', flag: '🇳🇴', cityHint: 'Oslo', soliSpiritFile: 'Norway.txt', radikalFile: 'Norway.txt', f0rc3File: 'Norway.txt', continent: 'EU' },
  { code: 'FI', nameVi: 'Phần Lan', nameEn: 'Finland', flag: '🇫🇮', cityHint: 'Helsinki', soliSpiritFile: 'Finland.txt', radikalFile: 'Finland.txt', f0rc3File: 'Finland.txt', continent: 'EU' },
  { code: 'DK', nameVi: 'Đan Mạch', nameEn: 'Denmark', flag: '🇩🇰', cityHint: 'Copenhagen', soliSpiritFile: 'Denmark.txt', radikalFile: 'Denmark.txt', f0rc3File: 'Denmark.txt', continent: 'EU' },
  { code: 'AT', nameVi: 'Áo', nameEn: 'Austria', flag: '🇦🇹', cityHint: 'Vienna', soliSpiritFile: 'Austria.txt', radikalFile: 'Austria.txt', f0rc3File: 'Austria.txt', continent: 'EU' },
  { code: 'BE', nameVi: 'Bỉ', nameEn: 'Belgium', flag: '🇧🇪', cityHint: 'Brussels', soliSpiritFile: 'Belgium.txt', radikalFile: 'Belgium.txt', f0rc3File: 'Belgium.txt', continent: 'EU' },
  { code: 'CZ', nameVi: 'Séc', nameEn: 'Czechia', flag: '🇨🇿', cityHint: 'Prague', soliSpiritFile: 'Czechia.txt', radikalFile: 'Czechia.txt', f0rc3File: 'Czechia.txt', continent: 'EU' },
  { code: 'IE', nameVi: 'Ireland', nameEn: 'Ireland', flag: '🇮🇪', cityHint: 'Dublin', soliSpiritFile: 'Ireland.txt', radikalFile: 'Ireland.txt', f0rc3File: 'Ireland.txt', continent: 'EU' },
  { code: 'PT', nameVi: 'Bồ Đào Nha', nameEn: 'Portugal', flag: '🇵🇹', cityHint: 'Lisbon', soliSpiritFile: 'Portugal.txt', radikalFile: 'Portugal.txt', f0rc3File: 'Portugal.txt', continent: 'EU' },
  { code: 'RO', nameVi: 'Romania', nameEn: 'Romania', flag: '🇷🇴', cityHint: 'Bucharest', soliSpiritFile: 'Romania.txt', radikalFile: 'Romania.txt', f0rc3File: 'Romania.txt', continent: 'EU' },
  { code: 'HU', nameVi: 'Hungary', nameEn: 'Hungary', flag: '🇭🇺', cityHint: 'Budapest', soliSpiritFile: 'Hungary.txt', radikalFile: 'Hungary.txt', f0rc3File: 'Hungary.txt', continent: 'EU' },
  { code: 'BG', nameVi: 'Bulgaria', nameEn: 'Bulgaria', flag: '🇧🇬', cityHint: 'Sofia', soliSpiritFile: 'Bulgaria.txt', radikalFile: 'Bulgaria.txt', f0rc3File: 'Bulgaria.txt', continent: 'EU' },
  { code: 'GR', nameVi: 'Hy Lạp', nameEn: 'Greece', flag: '🇬🇷', cityHint: 'Athens', soliSpiritFile: 'Greece.txt', radikalFile: 'Greece.txt', f0rc3File: 'Greece.txt', continent: 'EU' },
  { code: 'LT', nameVi: 'Litva', nameEn: 'Lithuania', flag: '🇱🇹', cityHint: 'Vilnius', soliSpiritFile: 'Lithuania.txt', radikalFile: 'Lithuania.txt', f0rc3File: 'Lithuania.txt', continent: 'EU' },
  { code: 'LV', nameVi: 'Latvia', nameEn: 'Latvia', flag: '🇱🇻', cityHint: 'Riga', soliSpiritFile: 'Latvia.txt', radikalFile: 'Latvia.txt', f0rc3File: 'Latvia.txt', continent: 'EU' },
  { code: 'EE', nameVi: 'Estonia', nameEn: 'Estonia', flag: '🇪🇪', cityHint: 'Tallinn', soliSpiritFile: 'Estonia.txt', radikalFile: 'Estonia.txt', f0rc3File: 'Estonia.txt', continent: 'EU' },
  { code: 'HR', nameVi: 'Croatia', nameEn: 'Croatia', flag: '🇭🇷', cityHint: 'Zagreb', soliSpiritFile: 'Croatia.txt', radikalFile: 'Croatia.txt', f0rc3File: 'Croatia.txt', continent: 'EU' },
  { code: 'SK', nameVi: 'Slovakia', nameEn: 'Slovakia', flag: '🇸🇰', cityHint: 'Bratislava', soliSpiritFile: 'Slovakia.txt', radikalFile: 'Slovakia.txt', f0rc3File: 'Slovakia.txt', continent: 'EU' },
  { code: 'SI', nameVi: 'Slovenia', nameEn: 'Slovenia', flag: '🇸🇮', cityHint: 'Ljubljana', soliSpiritFile: 'Slovenia.txt', radikalFile: 'Slovenia.txt', f0rc3File: 'Slovenia.txt', continent: 'EU' },
  { code: 'LU', nameVi: 'Luxembourg', nameEn: 'Luxembourg', flag: '🇱🇺', cityHint: 'Luxembourg', soliSpiritFile: 'Luxembourg.txt', radikalFile: 'Luxembourg.txt', f0rc3File: 'Luxembourg.txt', continent: 'EU' },
  { code: 'RS', nameVi: 'Serbia', nameEn: 'Serbia', flag: '🇷🇸', cityHint: 'Belgrade', soliSpiritFile: 'Serbia.txt', radikalFile: 'Serbia.txt', f0rc3File: 'Serbia.txt', continent: 'EU' },
  { code: 'MD', nameVi: 'Moldova', nameEn: 'Moldova', flag: '🇲🇩', cityHint: 'Chisinau', soliSpiritFile: 'Moldova.txt', radikalFile: 'Moldova.txt', f0rc3File: 'Moldova.txt', continent: 'EU' },
  { code: 'IS', nameVi: 'Iceland', nameEn: 'Iceland', flag: '🇮🇸', cityHint: 'Reykjavik', soliSpiritFile: 'Iceland.txt', radikalFile: 'Iceland.txt', f0rc3File: 'Iceland.txt', continent: 'EU' },
  { code: 'AL', nameVi: 'Albania', nameEn: 'Albania', flag: '🇦🇱', cityHint: 'Tirana', soliSpiritFile: 'Albania.txt', radikalFile: 'Albania.txt', f0rc3File: 'Albania.txt', continent: 'EU' },
  { code: 'RU', nameVi: 'Nga', nameEn: 'Russia', flag: '🇷🇺', cityHint: 'Moscow', soliSpiritFile: 'Russia.txt', radikalFile: 'Russia.txt', f0rc3File: 'Russia.txt', continent: 'EU' },

  // North America (3)
  { code: 'US', nameVi: 'Hoa Kỳ', nameEn: 'United States', flag: '🇺🇸', cityHint: 'New York / LA', soliSpiritFile: 'United_States.txt', radikalFile: 'United_States.txt', f0rc3File: 'United_States.txt', continent: 'NA' },
  { code: 'CA', nameVi: 'Canada', nameEn: 'Canada', flag: '🇨🇦', cityHint: 'Toronto', soliSpiritFile: 'Canada.txt', radikalFile: 'Canada.txt', f0rc3File: 'Canada.txt', continent: 'NA' },
  { code: 'MX', nameVi: 'Mexico', nameEn: 'Mexico', flag: '🇲🇽', cityHint: 'Mexico City', soliSpiritFile: 'Mexico.txt', radikalFile: 'Mexico.txt', f0rc3File: 'Mexico.txt', continent: 'NA' },

  // South America (5)
  { code: 'BR', nameVi: 'Brazil', nameEn: 'Brazil', flag: '🇧🇷', cityHint: 'São Paulo', soliSpiritFile: 'Brazil.txt', radikalFile: 'Brazil.txt', f0rc3File: 'Brazil.txt', continent: 'SA' },
  { code: 'AR', nameVi: 'Argentina', nameEn: 'Argentina', flag: '🇦🇷', cityHint: 'Buenos Aires', soliSpiritFile: 'Argentina.txt', radikalFile: 'Argentina.txt', f0rc3File: 'Argentina.txt', continent: 'SA' },
  { code: 'CO', nameVi: 'Colombia', nameEn: 'Colombia', flag: '🇨🇴', cityHint: 'Bogotá', soliSpiritFile: 'Colombia.txt', radikalFile: 'Colombia.txt', f0rc3File: 'Colombia.txt', continent: 'SA' },
  { code: 'CL', nameVi: 'Chile', nameEn: 'Chile', flag: '🇨🇱', cityHint: 'Santiago', soliSpiritFile: 'Chile.txt', radikalFile: 'Chile.txt', f0rc3File: 'Chile.txt', continent: 'SA' },
  { code: 'PE', nameVi: 'Peru', nameEn: 'Peru', flag: '🇵🇪', cityHint: 'Lima', soliSpiritFile: 'Peru.txt', radikalFile: 'Peru.txt', f0rc3File: 'Peru.txt', continent: 'SA' },

  // Africa (3)
  { code: 'ZA', nameVi: 'Nam Phi', nameEn: 'South Africa', flag: '🇿🇦', cityHint: 'Johannesburg', soliSpiritFile: 'South_Africa.txt', radikalFile: 'South_Africa.txt', f0rc3File: 'South_Africa.txt', continent: 'AF' },
  { code: 'EG', nameVi: 'Ai Cập', nameEn: 'Egypt', flag: '🇪🇬', cityHint: 'Cairo', soliSpiritFile: 'Egypt.txt', radikalFile: 'Egypt.txt', f0rc3File: 'Egypt.txt', continent: 'AF' },
  { code: 'NG', nameVi: 'Nigeria', nameEn: 'Nigeria', flag: '🇳🇬', cityHint: 'Lagos', soliSpiritFile: 'Nigeria.txt', radikalFile: 'Nigeria.txt', f0rc3File: 'Nigeria.txt', continent: 'AF' },

  // Oceania (2)
  { code: 'AU', nameVi: 'Úc', nameEn: 'Australia', flag: '🇦🇺', cityHint: 'Sydney', soliSpiritFile: 'Australia.txt', radikalFile: 'Australia.txt', f0rc3File: 'Australia.txt', continent: 'OC' },
  { code: 'NZ', nameVi: 'New Zealand', nameEn: 'New Zealand', flag: '🇳🇿', cityHint: 'Auckland', soliSpiritFile: 'New_Zealand.txt', radikalFile: 'New_Zealand.txt', f0rc3File: 'New_Zealand.txt', continent: 'OC' }
];

export const COUNTRY_MAP = Object.fromEntries(SUPPORTED_COUNTRIES.map((c) => [c.code, c]));

const ALLOWED_SS_METHODS = new Set([
  'aes-128-gcm', 'aes-256-gcm', 'chacha20-ietf-poly1305', 'chacha20-poly1305',
  'xchacha20-ietf-poly1305', '2022-blake3-aes-128-gcm', '2022-blake3-aes-256-gcm',
  '2022-blake3-chacha20-poly1305', 'none', 'plain'
]);

export function safeDecode(str) {
  try {
    return decodeURIComponent(str);
  } catch {
    return str;
  }
}

export function decodeBase64Flexible(input) {
  const cleaned = String(input || '').trim().replace(/-/g, '+').replace(/_/g, '/').replace(/\s+/g, '');
  const pad = cleaned.length % 4;
  const padded = pad === 2 ? `${cleaned}==` : pad === 3 ? `${cleaned}=` : cleaned;
  return Buffer.from(padded, 'base64').toString('utf8');
}

export function decodeSubscriptionLines(rawText) {
  const trimmed = String(rawText || '').trim();
  if (!trimmed) return [];
  const hasScheme = /(?:vless|trojan|vmess|ss|socks5?|https?):\/\//i.test(trimmed);
  const content = hasScheme ? trimmed : (() => {
    try {
      return decodeBase64Flexible(trimmed);
    } catch {
      return trimmed;
    }
  })();
  return content
    .split(/\r?\n/)
    .map((l) => l.trim())
    .filter((l) => l.length > 0 && !l.startsWith('#'));
}

function hashCode(str) {
  let h = 0;
  for (let i = 0; i < str.length; i++) {
    h = ((h << 5) - h + str.charCodeAt(i)) | 0;
  }
  return Math.abs(h).toString(36);
}

function splitHostPort(authority) {
  const s = String(authority || '').trim();
  if (s.startsWith('[')) {
    const close = s.indexOf(']');
    if (close < 0) return null;
    const host = s.slice(1, close);
    const port = Number(s.slice(close + 1).replace(/^:/, ''));
    return host && port >= 1 && port <= 65535 ? { host, port } : null;
  }
  const idx = s.lastIndexOf(':');
  if (idx <= 0) return null;
  const host = s.slice(0, idx);
  const port = Number(s.slice(idx + 1));
  return host && port >= 1 && port <= 65535 ? { host, port } : null;
}

function parseShadowsocksParts(rawUri) {
  const noScheme = rawUri.slice(5);
  const hashIdx = noScheme.indexOf('#');
  const label = hashIdx >= 0 ? safeDecode(noScheme.slice(hashIdx + 1)).trim() : '';
  const main = (hashIdx >= 0 ? noScheme.slice(0, hashIdx) : noScheme).split('?')[0].trim();

  if (main.includes('@')) {
    const at = main.lastIndexOf('@');
    const userPart = main.slice(0, at);
    const hostPort = main.slice(at + 1);
    const decodedUser = userPart.includes(':') ? safeDecode(userPart) : decodeBase64Flexible(userPart);
    const colon = decodedUser.indexOf(':');
    if (colon <= 0) return null;
    const hp = splitHostPort(hostPort);
    if (!hp) return null;
    return {
      method: decodedUser.slice(0, colon).trim(),
      password: decodedUser.slice(colon + 1),
      host: hp.host,
      port: hp.port,
      label
    };
  }
  const decoded = decodeBase64Flexible(main);
  const at = decoded.lastIndexOf('@');
  if (at <= 0) return null;
  const creds = decoded.slice(0, at);
  const hostPort = decoded.slice(at + 1);
  const colon = creds.indexOf(':');
  if (colon <= 0) return null;
  const hp = splitHostPort(hostPort);
  if (!hp) return null;
  return {
    method: creds.slice(0, colon).trim(),
    password: creds.slice(colon + 1),
    host: hp.host,
    port: hp.port,
    label
  };
}

export function isValidRemoteHost(host) {
  const h = String(host || '').toLowerCase().trim();
  if (!h || h === 'localhost' || h === '127.0.0.1' || h === '0.0.0.0' || h === '::1') return false;
  if (h.startsWith('192.168.') || h.startsWith('10.')) return false;
  return true;
}

export function parseShareUri(rawLine, countryCode, source = 'github', isCustom = false) {
  const trimmed = String(rawLine || '').trim().replace(/&amp;/g, '&');
  if (!trimmed || trimmed.startsWith('#')) return null;
  const schemeMatch = trimmed.match(/^([a-z0-9+.-]+):\/\//i);
  if (!schemeMatch) return null;
  const scheme = schemeMatch[1].toLowerCase();

  let protocol = null;
  if (scheme === 'vless') protocol = 'VLESS';
  else if (scheme === 'trojan') protocol = 'TROJAN';
  else if (scheme === 'vmess') protocol = 'VMESS';
  else if (scheme === 'ss' || scheme === 'shadowsocks') protocol = 'SHADOWSOCKS';
  else if (scheme === 'socks' || scheme === 'socks5' || scheme === 'socks5h') protocol = 'SOCKS5';
  else if (scheme === 'http' || scheme === 'https') protocol = 'HTTP';
  else return null;

  try {
    if (protocol === 'VMESS') {
      const b64 = trimmed.slice(8).split('#')[0].trim();
      const obj = JSON.parse(decodeBase64Flexible(b64));
      const host = String(obj.add || '').trim();
      const port = Number(obj.port);
      const uuid = String(obj.id || '').trim();
      if (!isValidRemoteHost(host) || !(port >= 1 && port <= 65535) || !uuid) return null;
      const label = String(obj.ps || '').trim() || `${countryCode} VMESS (${host})`;
      return {
        id: `${isCustom ? 'custom-' : ''}${countryCode.toLowerCase()}-vmess-${host.toLowerCase()}:${port}-${hashCode(trimmed)}`,
        country: countryCode,
        protocol,
        host,
        port,
        rawUri: trimmed,
        label,
        latencyMs: 9999,
        source,
        isCustom,
        verified: false,
        steamOk: false
      };
    }

    if (protocol === 'SHADOWSOCKS') {
      const p = parseShadowsocksParts(trimmed);
      if (!p || !isValidRemoteHost(p.host)) return null;
      if (!ALLOWED_SS_METHODS.has(p.method.toLowerCase())) return null;
      return {
        id: `${isCustom ? 'custom-' : ''}${countryCode.toLowerCase()}-ss-${p.host.toLowerCase()}:${p.port}-${hashCode(trimmed)}`,
        country: countryCode,
        protocol,
        host: p.host,
        port: p.port,
        rawUri: trimmed,
        label: p.label || `${countryCode} SS (${p.host})`,
        latencyMs: 9999,
        source,
        isCustom,
        verified: false,
        steamOk: false
      };
    }

    const u = new URL(trimmed.replace(/\s+/g, '%20'));
    const host = u.hostname.replace(/^\[|\]$/g, '');
    const port = Number(u.port) || (scheme === 'http' ? 80 : 443);
    if (!isValidRemoteHost(host) || !(port >= 1 && port <= 65535)) return null;
    const label = u.hash ? safeDecode(u.hash.slice(1)).trim() : `${countryCode} ${protocol} (${host})`;
    return {
      id: `${isCustom ? 'custom-' : ''}${countryCode.toLowerCase()}-${protocol.toLowerCase()}-${host.toLowerCase()}:${port}-${hashCode(trimmed)}`,
      country: countryCode,
      protocol,
      host,
      port,
      rawUri: trimmed,
      label,
      latencyMs: 9999,
      source,
      isCustom,
      verified: false,
      steamOk: false
    };
  } catch {
    return null;
  }
}

function buildStreamSettings({
  network,
  security,
  sni,
  fp,
  alpn,
  pbk,
  sid,
  spx,
  wsHost,
  path,
  serviceName,
  headerType,
  mode
}) {
  const netRaw = String(network || 'tcp').toLowerCase();
  let netNorm = null;
  if (netRaw === 'ws' || netRaw === 'websocket') netNorm = 'ws';
  else if (netRaw === 'grpc') netNorm = 'grpc';
  else if (netRaw === 'httpupgrade') netNorm = 'httpupgrade';
  else if (netRaw === 'xhttp' || netRaw === 'splithttp') netNorm = 'xhttp';
  else if (netRaw === 'tcp' || netRaw === 'raw' || netRaw === '') netNorm = 'tcp';
  else return null;

  const secRaw = String(security || 'none').toLowerCase();
  const secNorm = secRaw === 'reality' ? 'reality' : (secRaw === 'tls' || secRaw === 'xtls') ? 'tls' : 'none';

  const stream = { network: netNorm, security: secNorm };

  if (secNorm === 'tls') {
    const tlsSettings = {};
    if (sni) tlsSettings.serverName = sni;
    if (fp) tlsSettings.fingerprint = fp;
    if (alpn) {
      const list = String(alpn).split(',').map((s) => s.trim()).filter(Boolean);
      if (list.length > 0) tlsSettings.alpn = list;
    }
    stream.tlsSettings = tlsSettings;
  } else if (secNorm === 'reality') {
    const cleanPbk = String(pbk || '').trim();
    if (cleanPbk.length < 40) return null;
    const cleanSid = String(sid || '').trim();
    if (cleanSid && (!/^[0-9a-fA-F]+$/.test(cleanSid) || cleanSid.length > 16)) return null;
    stream.realitySettings = {
      serverName: sni || '',
      fingerprint: fp || 'chrome',
      publicKey: cleanPbk,
      shortId: cleanSid,
      spiderX: spx || '/'
    };
  }

  if (netNorm === 'ws') {
    stream.wsSettings = { path: path || '/' };
    if (wsHost) stream.wsSettings.host = wsHost;
  } else if (netNorm === 'grpc') {
    stream.grpcSettings = {
      serviceName: serviceName || '',
      multiMode: String(mode || '').toLowerCase() === 'multi'
    };
  } else if (netNorm === 'httpupgrade') {
    stream.httpupgradeSettings = { path: path || '/' };
    if (wsHost) stream.httpupgradeSettings.host = wsHost;
  } else if (netNorm === 'xhttp') {
    stream.xhttpSettings = { path: path || '/' };
    if (wsHost) stream.xhttpSettings.host = wsHost;
  } else if (netNorm === 'tcp' && String(headerType || '').toLowerCase() === 'http') {
    const request = { path: [path || '/'] };
    if (wsHost) request.headers = { Host: [wsHost] };
    stream.tcpSettings = { header: { type: 'http', request } };
  }

  return stream;
}

export function buildOutboundObject(node, tag = 'proxy') {
  try {
    const raw = node.rawUri.replace(/&amp;/g, '&');
    if (node.protocol === 'VLESS') {
      const u = new URL(raw.replace(/\s+/g, '%20'));
      const uuid = safeDecode(u.username).trim();
      const host = u.hostname.replace(/^\[|\]$/g, '');
      const port = Number(u.port) || 443;
      if (!uuid || !host) return null;
      const q = u.searchParams;
      const settings = {
        address: host,
        port,
        id: uuid,
        encryption: q.get('encryption') || 'none'
      };
      if (q.get('flow')) settings.flow = q.get('flow');
      const stream = buildStreamSettings({
        network: q.get('type') || 'tcp',
        security: q.get('security') || 'none',
        sni: q.get('sni') || q.get('peer') || q.get('host') || host,
        fp: q.get('fp') || 'chrome',
        alpn: q.get('alpn'),
        pbk: q.get('pbk'),
        sid: q.get('sid'),
        spx: q.get('spx'),
        wsHost: q.get('host') || '',
        path: q.get('path') || '/',
        serviceName: q.get('serviceName') || '',
        headerType: q.get('headerType') || '',
        mode: q.get('mode') || ''
      });
      if (!stream) return null;
      return {
        tag,
        protocol: 'vless',
        settings,
        streamSettings: stream
      };
    }

    if (node.protocol === 'TROJAN') {
      const u = new URL(raw.replace(/\s+/g, '%20'));
      const password = safeDecode(u.username).trim();
      const host = u.hostname.replace(/^\[|\]$/g, '');
      const port = Number(u.port) || 443;
      if (!password || !host) return null;
      const q = u.searchParams;
      const stream = buildStreamSettings({
        network: q.get('type') || 'tcp',
        security: q.get('security') || 'tls',
        sni: q.get('sni') || q.get('peer') || q.get('host') || host,
        fp: q.get('fp') || 'chrome',
        alpn: q.get('alpn'),
        pbk: q.get('pbk'),
        sid: q.get('sid'),
        spx: q.get('spx'),
        wsHost: q.get('host') || '',
        path: q.get('path') || '/',
        serviceName: q.get('serviceName') || '',
        headerType: q.get('headerType') || '',
        mode: q.get('mode') || ''
      });
      if (!stream) return null;
      return {
        tag,
        protocol: 'trojan',
        settings: { address: host, port, password },
        streamSettings: stream
      };
    }

    if (node.protocol === 'VMESS') {
      const b64 = raw.slice(8).split('#')[0].trim();
      const obj = JSON.parse(decodeBase64Flexible(b64));
      const host = String(obj.add || '').trim();
      const port = Number(obj.port);
      const uuid = String(obj.id || '').trim();
      if (!host || !(port >= 1 && port <= 65535) || !uuid) return null;
      const tlsRaw = String(obj.tls || '').toLowerCase();
      const security = (tlsRaw === 'tls' || tlsRaw === '1' || tlsRaw === 'true') ? 'tls' : 'none';
      const wsHost = String(obj.host || '');
      const stream = buildStreamSettings({
        network: obj.net || 'tcp',
        security,
        sni: obj.sni || wsHost || host,
        fp: obj.fp || 'chrome',
        alpn: obj.alpn || null,
        wsHost,
        path: obj.path || '/',
        serviceName: obj.path || '',
        headerType: obj.type || '',
        mode: ''
      });
      if (!stream) return null;
      return {
        tag,
        protocol: 'vmess',
        settings: {
          address: host,
          port,
          id: uuid,
          security: obj.scy || 'auto'
        },
        streamSettings: stream
      };
    }

    if (node.protocol === 'SHADOWSOCKS') {
      const p = parseShadowsocksParts(raw);
      if (!p) return null;
      const methodLower = p.method.toLowerCase();
      if (!ALLOWED_SS_METHODS.has(methodLower)) return null;
      if (methodLower.startsWith('2022-blake3-')) {
        const expectedLen = methodLower.includes('128') ? 16 : 32;
        const buf = Buffer.from(p.password.trim(), 'base64');
        if (buf.length !== expectedLen) return null;
      }
      return {
        tag,
        protocol: 'shadowsocks',
        settings: {
          address: p.host,
          port: p.port,
          method: methodLower,
          password: p.password
        }
      };
    }

    if (node.protocol === 'SOCKS5') {
      const u = new URL(raw.replace(/\s+/g, '%20'));
      const settings = { address: u.hostname.replace(/^\[|\]$/g, ''), port: Number(u.port) || 1080 };
      if (u.username) {
        settings.user = safeDecode(u.username);
        settings.pass = safeDecode(u.password);
      }
      return { tag, protocol: 'socks', settings };
    }

    if (node.protocol === 'HTTP') {
      const u = new URL(raw.replace(/\s+/g, '%20'));
      const host = u.hostname.replace(/^\[|\]$/g, '');
      const settings = { address: host, port: Number(u.port) || (raw.startsWith('https://') ? 443 : 8080) };
      if (u.username) {
        settings.user = safeDecode(u.username);
        settings.pass = safeDecode(u.password);
      }
      const out = { tag, protocol: 'http', settings };
      if (raw.startsWith('https://')) {
        out.streamSettings = { security: 'tls', tlsSettings: { serverName: host } };
      }
      return out;
    }
    return null;
  } catch {
    return null;
  }
}

export function buildMainXrayConfig(node, { socksPort = 10808, httpPort = 10809, dnsServer = '1.1.1.1' } = {}) {
  const outbound = buildOutboundObject(node, 'proxy');
  if (!outbound) return null;
  const cleanDns = /^\d{1,3}(\.\d{1,3}){3}$/.test(String(dnsServer || '').trim())
    ? String(dnsServer).trim()
    : '1.1.1.1';
  const dnsServers = cleanDns === '1.1.1.1' ? ['1.1.1.1', '8.8.8.8'] : [cleanDns, '1.1.1.1'];
  return {
    log: { loglevel: 'warning' },
    dns: {
      servers: dnsServers,
      queryStrategy: 'UseIP'
    },
    inbounds: [
      {
        tag: 'socks-in',
        listen: '127.0.0.1',
        port: socksPort,
        protocol: 'socks',
        settings: { auth: 'noauth', udp: true },
        sniffing: { enabled: true, destOverride: ['http', 'tls'], routeOnly: true }
      },
      {
        tag: 'http-in',
        listen: '127.0.0.1',
        port: httpPort,
        protocol: 'http',
        settings: {},
        sniffing: { enabled: true, destOverride: ['http', 'tls'], routeOnly: true }
      }
    ],
    outbounds: [
      outbound,
      { tag: 'direct', protocol: 'freedom' },
      { tag: 'block', protocol: 'blackhole' }
    ],
    routing: {
      domainStrategy: 'AsIs',
      rules: [
        { type: 'field', network: 'udp', port: '443', outboundTag: 'block' },
        { type: 'field', ip: ['127.0.0.0/8', '::1/128'], outboundTag: 'direct' }
      ]
    }
  };
}

/**
 * Builds a single multi-outbound Xray config so one ephemeral xray.exe process
 * can race N candidate nodes simultaneously on dedicated local HTTP proxy ports.
 */
export function buildMultiProbeXrayConfig(candidates, basePort) {
  const inbounds = [];
  const outbounds = [];
  const rules = [];
  const mapping = [];

  for (let i = 0; i < candidates.length; i++) {
    const node = candidates[i];
    const inTag = `in-${i}`;
    const outTag = `out-${i}`;
    const outObj = buildOutboundObject(node, outTag);
    if (!outObj) continue;
    const port = basePort + i;
    inbounds.push({
      tag: inTag,
      listen: '127.0.0.1',
      port,
      protocol: 'http',
      settings: {}
    });
    outbounds.push(outObj);
    rules.push({
      type: 'field',
      inboundTag: [inTag],
      outboundTag: outTag
    });
    mapping.push({ node, port });
  }

  if (mapping.length === 0) return null;
  outbounds.push({ tag: 'block', protocol: 'blackhole' });

  return {
    config: {
      log: { loglevel: 'none' },
      inbounds,
      outbounds,
      routing: { domainStrategy: 'AsIs', rules }
    },
    mapping
  };
}

export function measureTcpLatency(host, port, timeoutMs = 1100) {
  return new Promise((resolve) => {
    const start = Date.now();
    const sock = new net.Socket();
    let settled = false;
    const done = (ms) => {
      if (settled) return;
      settled = true;
      try { sock.destroy(); } catch {}
      resolve(ms);
    };
    sock.setTimeout(timeoutMs);
    sock.once('connect', () => done(Math.max(1, Date.now() - start)));
    sock.once('timeout', () => done(9999));
    sock.once('error', () => done(9999));
    try {
      sock.connect(port, host);
    } catch {
      done(9999);
    }
  });
}

/**
 * Probes an HTTPS target (e.g. store.steampowered.com/favicon.ico) through a local HTTP proxy port
 * using CONNECT + TLS + HTTP/1.1 GET. Returns { ok, statusCode, latencyMs, body }.
 */
export function probeHttpsViaHttpProxy(proxyPort, targetUrl, timeoutMs = 4200, readBody = false) {
  return new Promise((resolve) => {
    const start = Date.now();
    const u = new URL(targetUrl);
    const targetHost = u.hostname;
    const targetPort = Number(u.port) || 443;
    const reqPath = `${u.pathname || '/'}${u.search || ''}`;

    let settled = false;
    let proxyReq = null;
    let tlsSock = null;

    const finish = (result) => {
      if (settled) return;
      settled = true;
      clearTimeout(timer);
      try { proxyReq?.destroy(); } catch {}
      try { tlsSock?.destroy(); } catch {}
      resolve(result);
    };

    const timer = setTimeout(() => finish({ ok: false, error: 'timeout', latencyMs: 9999 }), timeoutMs);

    proxyReq = http.request({
      host: '127.0.0.1',
      port: proxyPort,
      method: 'CONNECT',
      path: `${targetHost}:${targetPort}`,
      headers: { Host: `${targetHost}:${targetPort}` }
    });

    proxyReq.on('connect', (res, socket) => {
      if (res.statusCode !== 200) {
        socket.destroy();
        finish({ ok: false, statusCode: res.statusCode, latencyMs: 9999 });
        return;
      }

      tlsSock = tls.connect({
        socket,
        servername: targetHost,
        rejectUnauthorized: false
      }, () => {
        const httpReq =
          `GET ${reqPath} HTTP/1.1\r\n` +
          `Host: ${targetHost}\r\n` +
          `User-Agent: Mozilla/5.0 (Windows NT 10.0; Win64; x64) AeroGateVPN/2.0\r\n` +
          `Accept: */*\r\n` +
          `Connection: close\r\n\r\n`;
        tlsSock.write(httpReq);
      });

      const chunks = [];
      let totalLen = 0;

      tlsSock.on('data', (chunk) => {
        chunks.push(chunk);
        totalLen += chunk.length;
        if (!readBody && totalLen >= 16) {
          const head = Buffer.concat(chunks).toString('utf8', 0, Math.min(totalLen, 128));
          const m = head.match(/^HTTP\/\d\.\d\s+(\d{3})/);
          if (m) {
            const code = Number(m[1]);
            finish({ ok: code >= 200 && code < 400, statusCode: code, latencyMs: Math.max(1, Date.now() - start) });
          }
        }
        if (readBody && totalLen > 65536) {
          tlsSock.end();
        }
      });

      tlsSock.on('end', () => {
        const raw = Buffer.concat(chunks).toString('utf8');
        const splitIdx = raw.indexOf('\r\n\r\n');
        const head = splitIdx >= 0 ? raw.slice(0, splitIdx) : raw;
        const body = splitIdx >= 0 ? raw.slice(splitIdx + 4) : '';
        const m = head.match(/^HTTP\/\d\.\d\s+(\d{3})/);
        const code = m ? Number(m[1]) : 0;
        finish({
          ok: code >= 200 && code < 400,
          statusCode: code,
          latencyMs: Math.max(1, Date.now() - start),
          body
        });
      });

      tlsSock.on('error', (err) => finish({ ok: false, error: err.message, latencyMs: 9999 }));
    });

    proxyReq.on('error', (err) => finish({ ok: false, error: err.message, latencyMs: 9999 }));
    proxyReq.end();
  });
}
