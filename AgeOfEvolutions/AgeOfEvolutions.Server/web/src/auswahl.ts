import type { Raum, Zustand } from './daten'

export type Filter = 'alle' | Zustand

const RANG: Record<Zustand, number> = { Running: 0, Open: 1, Ended: 2 }

/** Die passenden Spiele: gesucht wird in den Namen von Spiel, Land und Spielern; laufende stehen oben. */
export function auswahl(raeume: Raum[], suche: string, filter: Filter): Raum[] {
  const text = suche.trim().toLocaleLowerCase('de')
  return raeume
    .filter(r => (filter === 'alle' || r.state === filter) && [r.name, r.map, ...r.players.map(p => p.name)].some(n => n.toLocaleLowerCase('de').includes(text)))
    .sort((a, b) => RANG[a.state] - RANG[b.state])
}