import { fromUtcIso, isPast, toUtcIso } from './date.config';

describe('toUtcIso', () => {
  it('formdaki saati Türkiye saati kabul edip UTC\'ye çevirir (3 saat geri)', () => {
    expect(toUtcIso('2026-12-12', '20:00')).toBe('2026-12-12T17:00:00.000Z');
  });

  it('gece yarısını geçen dönüşümde günü de doğru değiştirir', () => {
    // Türkiye'de 13 Aralık 01:30 = UTC'de hâlâ 12 Aralık 22:30
    expect(toUtcIso('2026-12-13', '01:30')).toBe('2026-12-12T22:30:00.000Z');
  });
});

describe('fromUtcIso', () => {
  it('UTC tarihi Türkiye tarih ve saatine böler', () => {
    expect(fromUtcIso('2026-12-12T17:00:00Z')).toEqual({ date: '2026-12-12', time: '20:00' });
  });

  it('gece yarısını geçince gün de ilerler', () => {
    expect(fromUtcIso('2026-12-12T22:30:00Z')).toEqual({ date: '2026-12-13', time: '01:30' });
  });
});

describe('isPast', () => {
  const now = new Date('2026-12-04T12:00:00.000Z');

  it('şu andan önceki tarih geçmiştir', () => {
    expect(isPast('2026-12-04T11:59:00.000Z', now)).toBe(true);
  });

  it('şu andan sonraki tarih geçmiş değildir', () => {
    expect(isPast('2026-12-04T12:01:00.000Z', now)).toBe(false);
  });
});
