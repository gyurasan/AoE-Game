import { queryOptions, useQuery } from '@tanstack/react-query'
import { Fehler } from './daten'

export interface Konto { name: string; email: string; logins: string[]; created: string; locked: boolean }
export interface Einladung { id: string; for: string; expires: string; expired: boolean }
export interface Konten { accounts: Konto[]; invites: Einladung[]; down: string[] }

export const kontenAbfrage = queryOptions({
  queryKey: ['konten'],
  queryFn: async ({ signal }) => {
    const antwort = await fetch('/api/admin/accounts', { cache: 'no-store', signal })
    if (!antwort.ok) throw new Fehler(antwort.status)
    return (await antwort.json()) as Konten
  },
  refetchInterval: 5000,
})
export const useKonten = () => useQuery(kontenAbfrage)

/** Schickt eine Änderung. Wirft einen Satz für den Nutzer, wenn sie nicht ankommt. */
export async function aendere<T>(pfad: string, inhalt: object): Promise<T> {
  let antwort: Response
  try {
    antwort = await fetch(`/api/admin${pfad}`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(inhalt) })
  } catch {
    throw new Error('Der Anmeldedienst ist nicht erreichbar.')
  }
  if (antwort.status === 401) throw new Error('Du bist nicht mehr angemeldet. Lade die Seite neu.')
  if (antwort.status === 404) throw new Error('Das gibt es nicht mehr. Die Liste wird gleich aktualisiert.')
  if (antwort.status === 502) throw new Error('Der Anmeldedienst antwortet nicht.')
  if (!antwort.ok) throw new Error('Das hat nicht geklappt.')
  return (antwort.status === 204 ? undefined : await antwort.json()) as T
}

export const datum = (iso: string) => new Date(iso).toLocaleDateString('de-CH', { day: 'numeric', month: 'long', year: 'numeric' })