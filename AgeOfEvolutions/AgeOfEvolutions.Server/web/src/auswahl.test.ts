import { expect, test } from 'vitest'
import { auswahl } from './auswahl'
import type { Raum, Zustand } from './daten'

const raum = (id: number, state: Zustand, spieler: string) => ({ id, name: `Spiel ${id}`, state, map: 'Europa', players: [{ name: spieler }] }) as Raum
const hundert = Array.from({ length: 100 }, (_, i) => raum(i, i % 2 ? 'Running' : 'Open', `Spieler ${i}`))

test('laufende zuerst, sonst in der alten Reihenfolge', () => {
  const alle = auswahl(hundert, '', 'alle')
  expect(alle).toHaveLength(100)
  expect(alle.slice(0, 2).map(r => r.id)).toEqual([1, 3])
  expect(alle[50]!.id).toBe(0)
})

test('sucht in Spiel und Spielern ohne Groß- und Kleinschreibung', () => {
  expect(auswahl(hundert, ' SPIELER 42 ', 'alle').map(r => r.id)).toEqual([42])
  expect(auswahl(hundert, 'spiel 7', 'Running').map(r => r.id)).toEqual([7, 71, 73, 75, 77, 79])
  expect(auswahl(hundert, 'gibt es nicht', 'alle')).toEqual([])
})