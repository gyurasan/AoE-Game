import { faerbe } from './farbe'
import vorhanden from './gebaeude.json'

const speicher = new Map<string, ImageBitmap | null>()
const unterwegs = new Map<string, Promise<ImageBitmap | null>>()

export function lade(name: string): Promise<ImageBitmap | null> {
  let p = unterwegs.get(name)
  if (!p) {
    p = fetch(`/bild/${name}.webp`)
      .then(async a => (a.ok ? await createImageBitmap(await a.blob()) : null))
      .catch(() => null)
      .then(b => { speicher.set(name, b); return b })
    unterwegs.set(name, p)
  }
  return p
}

const gebaeude = new Set(vorhanden)
const ZEITALTER = ['dunkel', 'feudal', 'ritter', 'imperial']
const gefaerbt = new Map<string, CanvasImageSource & { width: number; height: number }>()

/** Das Bild eines Gebäudes wie im Spiel: das des Zeitalters, sonst das des Zeitalters davor. In Ägypten geht der ägyptische Satz vor. */
export function gebaeudeName(sprite: string, zeitalter: number, aegypten: boolean): string | null {
  for (const satz of aegypten ? ['aegypten/', ''] : [''])
    for (let z = Math.min(zeitalter, 3); z >= 0; z--)
      if (gebaeude.has(`${satz}${ZEITALTER[z]}/${sprite}`)) return `${satz}${ZEITALTER[z]}/${sprite}`
  return gebaeude.has(sprite) ? sprite : null
}

/** Fertig gefärbt, oder null: Es lädt noch oder es gibt keins. */
export function gebaeudeBild(sprite: string, zeitalter: number, aegypten: boolean, spieler: number) {
  const name = gebaeudeName(sprite, zeitalter, aegypten)
  if (!name) return null
  const schluessel = `${name}:${spieler}`
  let bild = gefaerbt.get(schluessel)
  if (!bild) {
    const roh = speicher.get('gebaeude/' + name)
    if (roh === undefined) void lade('gebaeude/' + name)
    if (!roh) return null
    bild = faerbe(roh, spieler) as CanvasImageSource & { width: number; height: number }
    gefaerbt.set(schluessel, bild)
  }
  return bild
}
