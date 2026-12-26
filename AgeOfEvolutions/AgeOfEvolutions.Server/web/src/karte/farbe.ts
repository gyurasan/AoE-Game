// Wie Effects/Spielerfarbe.fx: Kräftiges Blau (Farbton 190 bis 260 Grad) bekommt den Farbton des Spielers, alles andere bleibt.
// Farbton in Grad, Faktor der Sättigung, Faktor der Helligkeit - Data/PlayerColours.cs; Rot hat im Spiel eigene Bilder.
const FARBEN: readonly ([number, number, number] | null)[] = [
  null, [4, 0.95, 1], [115, 0.95, 0.85], [50, 0.95, 1.35], [174, 0.9, 1.05], [285, 0.8, 1], [0, 0, 0.7], [32, 1, 1.35],
]

const klemme = (x: number) => Math.min(1, Math.max(0, x))
const stufe = (a: number, b: number, x: number) => { const t = klemme((x - a) / (b - a)); return t * t * (3 - 2 * t) }

/** Die neue Farbe eines Bildpunkts (0 bis 255) oder null, wenn er bleibt. */
export function umgefaerbt(rot: number, gruen: number, blau: number, spieler: number): [number, number, number] | null {
  const farbe = FARBEN[spieler]
  if (!farbe || blau < rot || blau < gruen) return null
  const r = rot / 255, g = gruen / 255, b = blau / 255, chroma = b - Math.min(r, g), satt = chroma / Math.max(b, 0.004)
  const ton = 240 + (60 * (r - g)) / Math.max(chroma, 0.004)
  if (ton < 190 || ton > 260 || b < 0.15) return null
  const anteil = Math.max(stufe(0.5, 0.6, satt), stufe(0.12, 0.2, chroma) * stufe(0.25, 0.35, satt))
  if (anteil <= 0) return null
  const h = ((((farbe[0] + (ton - 225) * 0.4) / 360 + 1) % 1) * 6)
  const s = klemme(satt * farbe[1]), v = klemme(b * farbe[2])
  const rein = [Math.abs(h - 3) - 1, 2 - Math.abs(h - 2), 2 - Math.abs(h - 4)].map(klemme)
  return [r, g, b].map((alt, i) => Math.round(255 * (alt + (v * (1 - s + s * rein[i]!) - alt) * anteil))) as [number, number, number]
}

/** Ein Bild in der Farbe eines Spielers. */
export function faerbe(bild: ImageBitmap, spieler: number): CanvasImageSource {
  if (!FARBEN[spieler]) return bild
  const c = new OffscreenCanvas(bild.width, bild.height), g = c.getContext('2d')!
  g.drawImage(bild, 0, 0)
  const daten = g.getImageData(0, 0, c.width, c.height), d = daten.data
  for (let i = 0; i < d.length; i += 4) {
    if (d[i + 3] === 0) continue
    const neu = umgefaerbt(d[i]!, d[i + 1]!, d[i + 2]!, spieler)
    if (neu) [d[i], d[i + 1], d[i + 2]] = neu
  }
  g.putImageData(daten, 0, 0)
  return c
}
