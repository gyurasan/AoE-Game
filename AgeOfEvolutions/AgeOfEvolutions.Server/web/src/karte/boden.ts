import type { Boden } from '../daten'
import { lade } from './bilder'

/** Bildpunkte je Kachel im vorgezeichneten Boden; die größte Karte bleibt damit unter den Grenzen von iPad und iPhone. */
export const PUNKTE = 16

/** Ein Baum oder ein Vorkommen: Fußpunkt und Höhe in Kacheln */
export interface Ding { bild: ImageBitmap; x: number; y: number; hoehe: number }
export interface Grund { nah: HTMLCanvasElement; halb: HTMLCanvasElement; viertel: HTMLCanvasElement; dinge: Ding[] }

const mische = (x: number, y: number, n: number) => {
  let h = (x * 374761393 + y * 668265263 + n * 2147483647) | 0
  h = Math.imul(h ^ (h >>> 13), 1274126177)
  return ((h ^ (h >>> 16)) >>> 0) / 4294967296
}

function leinwand(b: number, h: number) {
  const c = document.createElement('canvas')
  c.width = b
  c.height = h
  return [c, c.getContext('2d')!] as const
}

/**
 * Zeichnet den ganzen Boden: Flächen mit weichen Rändern aus den Bodenbildern des Spiels, darauf Bäume und Vorkommen.
 * Die kleineren Fassungen flimmern weit herausgezoomt nicht; nah heran kommen Bäume und Vorkommen scharf einzeln dazu.
 */
export async function maleBoden(boden: Boden): Promise<Grund> {
  const { width: w, height: h, tiles, egypt } = boden
  const baeume = egypt ? ['palme', 'palme_dum', 'palme_gruppe'] : ['laubbaum', 'buche', 'nadelbaum', 'birke', 'kiefer', 'nadelbaum']
  const [gras, dunkel, sand, wasser, fels, weg, feld] = await Promise.all(
    ['gras', 'gras_dunkel', 'sand', 'wasser', 'fels', 'weg_feudal', egypt ? 'weizen_aegypten' : 'weizen'].map(n => lade('boden/' + n)))
  const baumBilder = await Promise.all(baeume.map(n => lade('baum/' + n)))
  const [gold, gold2, stein, stein2] = await Promise.all(['gold', 'gold2', 'stein', 'stein2'].map(n => lade('rohstoff/' + n)))

  const [ziel, g] = leinwand(w * PUNKTE, h * PUNKTE)
  const [ebene, e] = leinwand(ziel.width, ziel.height)
  const [klein, k] = leinwand(w, h)
  g.imageSmoothingQuality = e.imageSmoothingQuality = 'high'

  const muster = (c: CanvasRenderingContext2D, bild: ImageBitmap | null, ersatz: string, kacheln: number) => {
    const m = bild && c.createPattern(bild, 'repeat')
    if (!m) return ersatz
    m.setTransform(new DOMMatrix().scale((kacheln * PUNKTE) / bild.width))
    return m
  }
  // Eine Fläche nach einer Maske mit einem Punkt je Kachel; beim Vergrößern wird ihr Rand von selbst weich
  const flaeche = (deckt: (x: number, y: number) => number, bild: ImageBitmap | null, ersatz: string, kacheln: number) => {
    const maske = k.createImageData(w, h)
    for (let i = 0; i < w * h; i++) maske.data[i * 4 + 3] = 255 * deckt(i % w, (i / w) | 0)
    k.putImageData(maske, 0, 0)
    e.globalCompositeOperation = 'copy'
    e.drawImage(klein, 0, 0, ebene.width, ebene.height)
    e.globalCompositeOperation = 'source-in'
    e.fillStyle = muster(e, bild, ersatz, kacheln)
    e.fillRect(0, 0, ebene.width, ebene.height)
    g.drawImage(ebene, 0, 0)
  }
  const ist = (x: number, y: number, arten: string) => {
    const xx = Math.min(w - 1, Math.max(0, x)), yy = Math.min(h - 1, Math.max(0, y))
    return arten.includes(tiles[yy * w + xx]!)
  }

  g.fillStyle = muster(g, gras!, '#6b8f45', 12)
  g.fillRect(0, 0, ziel.width, ziel.height)
  // Dasselbe Bild gröber und gedreht darüber: So fällt nicht auf, dass es sich wiederholt
  const quer = muster(g, gras!, '#6b8f45', 12)
  if (typeof quer !== 'string') {
    quer.setTransform(new DOMMatrix().rotate(37).scale((31 * PUNKTE) / gras!.width))
    g.globalAlpha = 0.55
    g.fillStyle = quer
    g.fillRect(0, 0, ziel.width, ziel.height)
    g.globalAlpha = 1
  }
  // Große, sanfte Flecken gegen die Eintönigkeit
  const rausch = (x: number, y: number) => {
    const a = x / 11, b = y / 11, xi = Math.floor(a), yi = Math.floor(b), u = a - xi, v = b - yi
    const oben = mische(xi, yi, 1) * (1 - u) + mische(xi + 1, yi, 1) * u, unten = mische(xi, yi + 1, 1) * (1 - u) + mische(xi + 1, yi + 1, 1) * u
    return oben * (1 - v) + unten * v
  }
  flaeche((x, y) => Math.max(0, rausch(x, y) - 0.35) * 0.9, dunkel!, '#55793a', 10)
  flaeche((x, y) => (ist(x, y, '2') ? 0.7 : 0), dunkel!, '#3e5e2c', 8)
  // Auch rund ums Wasser: das Ufer
  flaeche((x, y) => (ist(x, y, '51') ? 1 : ist(x - 1, y, '1') || ist(x + 1, y, '1') || ist(x, y - 1, '1') || ist(x, y + 1, '1') ? 0.8 : 0), sand!, '#c9b27c', 12)
  flaeche((x, y) => (ist(x, y, 'w9') ? 0.85 : 0), weg!, '#9a8157', 8)
  flaeche((x, y) => (ist(x, y, 'f') ? 1 : 0), feld!, '#c6a243', 5)
  flaeche((x, y) => (ist(x, y, '78') ? 1 : 0), fels!, '#85817a', 8)
  flaeche((x, y) => (ist(x, y, '6') ? 1 : 0), null, '#e8edf2', 8)
  flaeche((x, y) => (ist(x, y, '1') ? 1 : 0), wasser!, '#3f7fa6', 14)
  // Weiter draußen ist das Wasser tiefer
  flaeche((x, y) => {
    if (!ist(x, y, '1')) return 0
    let rand = 4
    for (let d = 1; d < 4 && rand === 4; d++)
      if (!ist(x - d, y, '1') || !ist(x + d, y, '1') || !ist(x, y - d, '1') || !ist(x, y + d, '1')) rand = d
    return (rand - 1) * 0.13
  }, null, '#0d3352', 8)

  // Bäume und Vorkommen, von hinten nach vorn
  const dinge: Ding[] = []
  for (let y = 0; y < h; y++)
    for (let x = 0; x < w; x++) {
      const t = tiles[y * w + x], z = mische(x, y, 2)
      const bild = t === '2' ? baumBilder[(mische(x, y, 4) * baumBilder.length) | 0] : t === '4' ? (z < 0.5 ? gold : gold2) : t === '3' ? (z < 0.5 ? stein : stein2) : null
      if (bild) dinge.push(t === '2' ? { bild, x: x + 0.5 + (mische(x, y, 3) - 0.5) * 0.5, y: y + 0.95, hoehe: 1.7 + z * 0.7 } : { bild, x: x + 0.5, y: y + 0.95, hoehe: 1.05 })
    }

  e.globalCompositeOperation = 'copy'
  e.drawImage(ziel, 0, 0)
  e.globalCompositeOperation = 'source-over'
  for (const d of dinge) maleDing(e, d, d.x * PUNKTE, d.y * PUNKTE, PUNKTE)
  const verkleinert: HTMLCanvasElement[] = []
  for (let von = ebene; verkleinert.length < 2; von = verkleinert.at(-1)!) {
    const [halb, m] = leinwand(von.width / 2, von.height / 2)
    m.imageSmoothingQuality = 'high'
    m.drawImage(von, 0, 0, halb.width, halb.height)
    verkleinert.push(halb)
  }
  ebene.width = klein.width = 0   // gibt den Speicher gleich frei
  return { nah: ziel, halb: verkleinert[0]!, viertel: verkleinert[1]!, dinge }
}

/** Zeichnet einen Baum oder ein Vorkommen mit Schatten; x und y ist der Fußpunkt, zoom die Größe einer Kachel. */
export function maleDing(g: CanvasRenderingContext2D, d: Ding, x: number, y: number, zoom: number) {
  const hoehe = d.hoehe * zoom, breite = (hoehe * d.bild.width) / d.bild.height
  g.fillStyle = 'rgb(12 18 8 / 0.28)'
  g.beginPath()
  g.ellipse(x + breite * 0.12, y - zoom / 16, breite * 0.42, breite * 0.16, 0, 0, 7)
  g.fill()
  g.drawImage(d.bild, x - breite / 2, y - hoehe, breite, hoehe)
}
