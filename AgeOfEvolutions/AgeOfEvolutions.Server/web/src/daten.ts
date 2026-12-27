import { queryOptions, useQuery } from '@tanstack/react-query'

export type Zustand = 'Open' | 'Running' | 'Ended'
export interface SpielerStatus {
  owner: number; name: string; colour: string; aiLevel: number | null; connected: boolean; pingMs: number
  age: string | null; population: number | null; defeated: boolean
}
export interface Raum {
  id: number; name: string; state: Zustand; map: string; size: string; gameSeconds: number | null
  tickMsAverage: number | null; tickMsP95: number | null; tickMsMax: number | null; spectators: number; players: SpielerStatus[]
}
export interface Status {
  server: string; version: string; protocol: number; uptimeSeconds: number; connections: number; maxRooms: number; rooms: Raum[]
}

export interface Spieler {
  owner: number; name: string; colour: string; aiLevel: number | null; connected: boolean; pingMs: number; defeated: boolean
  age: string; ageIndex: number; population: number; populationLimit: number
  villagers: number; soldiers: number; monks: number; ships: number; buildings: number
  food: number; wood: number; gold: number; stone: number
}
export type Rolle = 'villager' | 'soldier' | 'monk' | 'ship' | 'building' | 'wall'
export interface Art { name: string; sprite: string; role: Rolle }
/** Nummer, Spieler, Art, x, y, Kantenlänge, Fortschritt in %, Lebenspunkte in % */
export type Gebaeude = [number, number, number, number, number, number, number, number]
/** Nummer, Spieler, Art, x, y in Sechzehntel-Kacheln */
export type Einheit = [number, number, number, number, number]
export interface Welt { kinds: Art[]; buildings: Gebaeude[]; units: Einheit[] }
export interface Uebersicht {
  room: number; name: string; map: string; size: string; gameSeconds: number; ended: boolean; winner: string | null
  season: 'Spring' | 'Summer' | 'Autumn' | 'Winter' | null; year: number; players: Spieler[]; world: Welt
}
export interface Boden { width: number; height: number; egypt: boolean; tiles: string }
export type Messgroesse = 'population' | 'soldiers' | 'buildings' | 'resources'
export type VerlaufSpieler = { owner: number } & Record<Messgroesse, number[]>
export interface Ereignis { seconds: number; owner: number; kind: 'Age' | 'Landmark' | 'Defeat'; text: string }
export interface Verlauf { seconds: number[]; players: VerlaufSpieler[]; chronicle: Ereignis[] }

export class Fehler extends Error {
  constructor(readonly status: number) { super(`Antwort ${status}`) }
}

async function hole<T>(adresse: string, signal: AbortSignal): Promise<T> {
  const antwort = await fetch(adresse, { cache: 'no-store', signal })
  if (!antwort.ok) throw new Fehler(antwort.status)
  return antwort.status === 204 ? (true as T) : await antwort.json()
}

export const statusAbfrage = queryOptions({
  queryKey: ['status'],
  queryFn: ({ signal }) => hole<Status>('/api/status', signal),
  refetchInterval: 2000,
})

export const ichAbfrage = queryOptions({
  queryKey: ['ich'],
  queryFn: async ({ signal }) => {
    try {
      return await hole<boolean>('/api/admin/me', signal)
    } catch (e) {
      if (e instanceof Fehler && e.status === 401) return false
      throw e
    }
  },
  staleTime: Infinity,
})

const nurSolangeEsGeht = (fehler: unknown) => !(fehler instanceof Fehler && (fehler.status === 401 || fehler.status === 404))

function spielAbfrage<T>(id: number, teil: string, alle: number) {
  return queryOptions({
    queryKey: ['spiel', id, teil],
    queryFn: ({ signal }) => hole<T>(`/api/admin/games/${id}${teil}`, signal),
    refetchInterval: q => (nurSolangeEsGeht(q.state.error) ? alle : false),
    retry: false,
  })
}

/** Weitere Seiten für den Admin; null, wenn der Server keine kennt */
export const useLinks = (admin: boolean) => useQuery({
  queryKey: ['links'], queryFn: ({ signal }) => hole<{ accounts: string | null }>('/api/admin/links', signal), enabled: admin, staleTime: Infinity,
})
export const useStatus = () => useQuery(statusAbfrage)
export const useAngemeldet = () => useQuery(ichAbfrage)
export const useUebersicht = (id: number) => useQuery(spielAbfrage<Uebersicht>(id, '', 1000))
export const useBoden = (id: number) => useQuery(spielAbfrage<Boden>(id, '/terrain', 10_000))
export const useVerlauf = (id: number) => useQuery(spielAbfrage<Verlauf>(id, '/history', 5000))

export async function anmelden(passwort: string): Promise<string | null> {
  let antwort: Response
  try {
    antwort = await fetch('/api/admin/login', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ password: passwort }) })
  } catch {
    return 'Der Server ist nicht erreichbar.'
  }
  switch (antwort.status) {
    case 204: return null
    case 401: return 'Das Passwort stimmt nicht.'
    case 429: return 'Zu viele Versuche. Bitte warte einen Moment.'
    case 404: return 'Auf diesem Server ist kein Admin eingerichtet (ADMIN_PASSWORD fehlt).'
    default: return 'Die Anmeldung ist fehlgeschlagen.'
  }
}

export async function beende(id: number): Promise<string | null> {
  try {
    const { status } = await fetch(`/api/admin/games/${id}/end`, { method: 'POST' })
    return status === 204 || status === 404 ? null : status === 401 ? 'Du bist nicht mehr angemeldet.' : 'Das Spiel ließ sich nicht beenden.'
  } catch {
    return 'Der Server ist nicht erreichbar.'
  }
}

export const abmelden = () => fetch('/api/admin/logout', { method: 'POST' })
