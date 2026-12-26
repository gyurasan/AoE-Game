import { describe, expect, it } from 'vitest'
import { achse, anzahl, art, dauer, spielzeit } from './format'
import { umgefaerbt } from './karte/farbe'

describe('Zeiten', () => {
  it('zeigt Stunden erst, wenn es welche gibt', () => {
    expect(spielzeit(0)).toBe('00:00')
    expect(spielzeit(425.9)).toBe('07:05')
    expect(spielzeit(4025)).toBe('1:07:05')
  })
  it('nennt die Laufzeit in Worten', () => {
    expect(dauer(30)).toBe('weniger als 1 Min.')
    expect(dauer(3700)).toBe('1 Std. 1 Min.')
    expect(dauer(90_000)).toBe('1 Tag 1 Std.')
  })
})

it('zählt mit der richtigen Form', () => {
  expect([anzahl(1, 'Spiel', 'Spiele'), anzahl(0, 'Spiel', 'Spiele')]).toEqual(['1 Spiel', '0 Spiele'])
  expect([art(null), art(2)]).toEqual(['Mensch', 'This is Sparta'])
})

it('die Achse reicht über den größten Wert, mit wenigen ganzen Schritten', () => {
  for (const max of [0, 1, 3, 7, 13, 96, 200, 1234, 48_000]) {
    const a = achse(max)
    expect(a[0]).toBe(0)
    expect(a.at(-1)).toBeGreaterThanOrEqual(max)
    expect(a.length).toBeLessThanOrEqual(6)
    expect(a.every(Number.isInteger)).toBe(true)
  }
})

it('färbt nur das kräftige Blau um, wie der Shader des Spiels', () => {
  const gruen = umgefaerbt(40, 90, 220, 2)!
  expect(gruen[1]).toBeGreaterThan(Math.max(gruen[0], gruen[2]))
  expect(umgefaerbt(150, 110, 70, 2)).toBeNull()    // Holz
  expect(umgefaerbt(120, 124, 130, 2)).toBeNull()   // Stein
  expect(umgefaerbt(40, 90, 220, 0)).toBeNull()     // Spieler 1 ist blau
})
