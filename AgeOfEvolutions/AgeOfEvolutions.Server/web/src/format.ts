const zahl = new Intl.NumberFormat('de-DE')
const eineStelle = new Intl.NumberFormat('de-DE', { minimumFractionDigits: 1, maximumFractionDigits: 1 })
const zwei = (n: number) => String(Math.floor(n)).padStart(2, '0')

export const ganz = (n: number) => zahl.format(n)
export const ms = (n: number) => eineStelle.format(n) + ' ms'

/** Spielzeit: 07:05, ab einer Stunde 1:07:05 */
export function spielzeit(sekunden: number): string {
  const s = Math.max(0, Math.floor(sekunden))
  const rest = `${zwei((s % 3600) / 60)}:${zwei(s % 60)}`
  return s >= 3600 ? `${Math.floor(s / 3600)}:${rest}` : rest
}

/** Laufzeit in Worten: „3 Tage 4 Std.“, „12 Min.“ */
export function dauer(sekunden: number): string {
  const min = Math.floor(sekunden / 60), std = Math.floor(min / 60), tage = Math.floor(std / 24)
  if (tage > 0) return `${tage} ${tage === 1 ? 'Tag' : 'Tage'} ${std % 24} Std.`
  if (std > 0) return `${std} Std. ${min % 60} Min.`
  return min > 0 ? `${min} Min.` : 'weniger als 1 Min.'
}

export const anzahl = (n: number, eins: string, viele: string) => `${ganz(n)} ${n === 1 ? eins : viele}`

const STUFEN = ['Defense', 'Normal', 'This is Sparta']
export const art = (stufe: number | null) => (stufe === null ? 'Mensch' : (STUFEN[stufe] ?? `Stufe ${stufe}`))

/** Glatte Werte für eine Achse von 0 bis mindestens max, höchstens fünf Schritte */
export function achse(max: number): number[] {
  const roh = Math.max(1, max) / 4
  const zehner = 10 ** Math.floor(Math.log10(roh))
  const schritt = Math.max(1, ([1, 2, 2.5, 5, 10].find(f => f * zehner >= roh) ?? 10) * zehner)
  const ganzer = Math.ceil(schritt)
  return Array.from({ length: Math.ceil(Math.max(1, max) / ganzer) + 1 }, (_, i) => i * ganzer)
}
