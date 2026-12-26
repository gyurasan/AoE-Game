import { Maximize2, Minus, Plus } from 'lucide-react'
import { useCallback, useEffect, useImperativeHandle, useMemo, useRef, useState, type Ref } from 'react'
import type { Boden, Einheit, Gebaeude, Uebersicht } from '../daten'
import { gebaeudeBild } from './bilder'
import { maleBoden, maleDing, PUNKTE, type Grund } from './boden'

const JE_KACHEL = 16          // Einheiten stehen in Sechzehnteln
const HOECHSTER_ZOOM = 56     // Bildpunkte je Kachel
const AB_HIER_BILDER = 9      // darunter sind Gebäude einfache Flächen
const ZUG_MS = 1000           // so oft kommt ein neuer Stand

interface Blick { x: number; y: number; zoom: number }     // Mitte in Kacheln
interface Tipp { x: number; y: number; name: string; spieler: string; farbe: string; mehr: string }
export interface KartenGriff { zeige(x: number, y: number): void }

interface Props { boden: Boden; spiel: Uebersicht; betont: number | null; ref?: Ref<KartenGriff> }

export function Karte({ boden, spiel, betont, ref }: Props) {
  const halter = useRef<HTMLDivElement>(null), leinwand = useRef<HTMLCanvasElement>(null), klein = useRef<HTMLCanvasElement>(null)
  const grund = useRef<Grund | null>(null)
  const blick = useRef<Blick | null>(null), ziel = useRef<Blick | null>(null)
  const [fertig, setFertig] = useState(false)
  const [tipp, setTipp] = useState<Tipp | null>(null)

  // Der vorige und der jetzige Stand: Dazwischen gleiten die Einheiten
  const stand = useRef({ spiel, betont, vorher: new Map<number, Einheit>(), seit: 0 })
  useEffect(() => {
    const s = stand.current
    if (s.spiel !== spiel) {
      s.vorher = new Map(s.spiel.world.units.map(u => [u[0], u]))
      s.seit = performance.now()
      s.spiel = spiel
    }
    s.betont = betont
  }, [spiel, betont])

  // Der Boden ist teuer: neu nur, wenn sich eine Kachel geändert hat
  const kacheln = boden.tiles
  useEffect(() => {
    let gilt = true
    void maleBoden(boden).then(c => {
      if (!gilt) return
      grund.current = c
      setFertig(true)
    })
    return () => { gilt = false }
  }, [kacheln])

  const begrenzt = useCallback((b: Blick): Blick => {
    const r = halter.current!.getBoundingClientRect()
    const zoom = Math.min(HOECHSTER_ZOOM, Math.max(Math.min(r.width / boden.width, r.height / boden.height), b.zoom))
    const halb = (platz: number, karte: number, m: number) => {
      const sicht = platz / zoom / 2
      return sicht * 2 >= karte ? karte / 2 : Math.min(karte - sicht, Math.max(sicht, m))
    }
    return { zoom, x: halb(r.width, boden.width, b.x), y: halb(r.height, boden.height, b.y) }
  }, [boden.width, boden.height])

  const zoome = useCallback((faktor: number, px?: number, py?: number) => {
    const r = halter.current!.getBoundingClientRect(), b = blick.current
    if (!b) return
    const dx = (px ?? r.width / 2) - r.width / 2, dy = (py ?? r.height / 2) - r.height / 2
    const zoom = begrenzt({ ...b, zoom: b.zoom * faktor }).zoom
    ziel.current = null
    blick.current = begrenzt({ zoom, x: b.x + dx / b.zoom - dx / zoom, y: b.y + dy / b.zoom - dy / zoom })
  }, [begrenzt])

  const fliege = useCallback((b: Blick) => { ziel.current = begrenzt(b) }, [begrenzt])
  const alles = useCallback(() => fliege({ x: boden.width / 2, y: boden.height / 2, zoom: 0 }), [fliege, boden.width, boden.height])
  useImperativeHandle(ref, () => ({ zeige: (x, y) => fliege({ x, y, zoom: 24 }) }), [fliege])

  useEffect(() => {
    const c = leinwand.current!, g = c.getContext('2d', { alpha: false })!, kleine = klein.current!
    const ruhig = matchMedia('(prefers-reduced-motion: reduce)').matches
    let bild = 0, breite = 0, hoehe = 0, dpr = 1
    const messen = () => {
      const r = halter.current!.getBoundingClientRect()
      const ganz = !blick.current || Math.abs(blick.current.zoom - Math.min(breite / boden.width, hoehe / boden.height)) < 0.01
      dpr = Math.min(2, devicePixelRatio)
      ;[breite, hoehe] = [r.width, r.height]
      c.width = Math.round(breite * dpr)
      c.height = Math.round(hoehe * dpr)
      if (breite > 0 && hoehe > 0) blick.current = begrenzt(ganz ? { x: 0, y: 0, zoom: 0 } : blick.current!)
    }
    const waechter = new ResizeObserver(messen)
    waechter.observe(halter.current!)
    messen()

    const male = (jetzt: number) => {
      bild = requestAnimationFrame(male)
      const b = blick.current, s = stand.current
      if (!b || breite === 0) return
      if (ziel.current) {
        const z = ziel.current, t = ruhig ? 1 : 0.14
        b.x += (z.x - b.x) * t
        b.y += (z.y - b.y) * t
        b.zoom *= (z.zoom / b.zoom) ** t
        if (Math.abs(z.zoom / b.zoom - 1) < 0.002 && Math.hypot(z.x - b.x, z.y - b.y) < 0.02) {
          blick.current = z
          ziel.current = null
        }
      }
      const { zoom } = b, x0 = b.x - breite / zoom / 2, y0 = b.y - hoehe / zoom / 2
      const X = (x: number) => (x - x0) * zoom, Y = (y: number) => (y - y0) * zoom
      const sichtbar = (x: number, y: number, r: number) => X(x + r) > 0 && Y(y + r) > 0 && X(x - r) < breite && Y(y - r) < hoehe
      g.setTransform(dpr, 0, 0, dpr, 0, 0)
      g.fillStyle = '#17110c'
      g.fillRect(0, 0, breite, hoehe)
      const grundbild = grund.current, nah = zoom * dpr > PUNKTE * 0.75
      if (grundbild) {
        g.imageSmoothingQuality = 'high'
        g.drawImage(nah ? grundbild.nah : zoom * dpr > PUNKTE * 0.375 ? grundbild.halb : grundbild.viertel, X(0), Y(0), boden.width * zoom, boden.height * zoom)
        if (nah) for (const d of grundbild.dinge) if (sichtbar(d.x, d.y, d.hoehe)) maleDing(g, d, X(d.x), Y(d.y), zoom)
      }

      const { players, world } = s.spiel
      const farbe = (o: number) => players[o]?.colour ?? '#ffffff'
      const deckt = (o: number) => (s.betont === null || s.betont === o ? 1 : 0.25)

      // Von hinten nach vorn, damit vordere Dächer die hinteren verdecken
      const gebaeude = world.buildings.filter(q => sichtbar(q[3] + q[5] / 2, q[4] + q[5] / 2, q[5] * 1.5)).sort((p, q) => p[4] + p[5] - q[4] - q[5])
      for (const [, o, a, x, y, n, bau, leben] of gebaeude) {
        const feld = world.kinds[a]!.name === 'Farm', mauer = world.kinds[a]!.role === 'wall'
        const px = X(x), py = Y(y), k = n * zoom
        g.globalAlpha = deckt(o)
        if (feld) {
          if (zoom >= AB_HIER_BILDER) {
            g.strokeStyle = farbe(o)
            g.lineWidth = 1.5
            g.strokeRect(px + 1, py + 1, k - 2, k - 2)
          }
          continue
        }
        const haus = zoom >= AB_HIER_BILDER ? gebaeudeBild(world.kinds[a]!.sprite, players[o]?.ageIndex ?? 0, boden.egypt, o) : null
        if (haus) {
          // Grundfläche in der Farbe des Spielers, darauf das Bild
          g.fillStyle = farbe(o)
          g.globalAlpha = deckt(o) * 0.42
          g.beginPath()
          g.roundRect(px, py, k, k, Math.min(6, zoom / 4))
          g.fill()
          g.globalAlpha = deckt(o) * (bau < 100 ? 0.55 : 1)
          const bb = k * (mauer ? 1.05 : 1.22), bh = (bb * haus.height) / haus.width
          g.drawImage(haus, px + k / 2 - bb / 2, py + k * 1.04 - bh, bb, bh)
          g.globalAlpha = deckt(o)
          if (bau < 100 || leben < 100) {
            const bh2 = Math.max(3, zoom / 7)
            g.fillStyle = 'rgb(23 17 12 / 0.85)'
            g.fillRect(px, py + k + 2, k, bh2)
            g.fillStyle = bau < 100 ? '#f5ecdc' : leben > 50 ? '#8fd06b' : '#ff7d55'
            g.fillRect(px, py + k + 2, (k * (bau < 100 ? bau : leben)) / 100, bh2)
          }
        } else {
          const m = Math.max(k, mauer ? 3 : 7)
          g.fillStyle = '#17110c'
          g.fillRect(px + k / 2 - m / 2 - 1.5, py + k / 2 - m / 2 - 1.5, m + 3, m + 3)
          g.fillStyle = farbe(o)
          g.fillRect(px + k / 2 - m / 2, py + k / 2 - m / 2, m, m)
        }
      }

      const t = ruhig ? 1 : Math.min(1, (jetzt - s.seit) / ZUG_MS)
      const r = Math.max(2.2, zoom * 0.24)
      g.strokeStyle = '#17110c'
      g.lineWidth = Math.max(1, Math.min(2, zoom / 10))
      for (const u of world.units) {
        const v = s.vorher.get(u[0]) ?? u
        const x = (v[3] + (u[3] - v[3]) * t) / JE_KACHEL, y = (v[4] + (u[4] - v[4]) * t) / JE_KACHEL
        if (!sichtbar(x, y, 1)) continue
        g.globalAlpha = deckt(u[1])
        g.fillStyle = farbe(u[1])
        zeichen(g, world.kinds[u[2]]!.role, X(x), Y(y), r)
      }
      g.globalAlpha = 1

      // Die kleine Karte zeigt, wo man gerade ist
      const ganz = Math.min(breite / boden.width, hoehe / boden.height)
      kleine.style.opacity = zoom > ganz * 1.25 ? '1' : '0'
      if (zoom > ganz * 1.25 && grundbild) {
        const m = kleine.getContext('2d')!, f = kleine.width / boden.width
        m.drawImage(grundbild.viertel, 0, 0, kleine.width, kleine.height)
        for (const [, o, , x, y, n] of world.buildings) {
          m.fillStyle = farbe(o)
          m.fillRect(x * f, y * f, Math.max(4, n * f), Math.max(4, n * f))
        }
        m.strokeStyle = '#f5ecdc'
        m.lineWidth = 3
        m.strokeRect(x0 * f, y0 * f, (breite / zoom) * f, (hoehe / zoom) * f)
      }
    }
    bild = requestAnimationFrame(male)
    return () => { cancelAnimationFrame(bild); waechter.disconnect() }
  }, [boden.width, boden.height, boden.egypt, begrenzt])

  // Maus, Finger und Rad
  const zeiger = useRef(new Map<number, { x: number; y: number }>())
  const ort = (e: { clientX: number; clientY: number }) => {
    const r = halter.current!.getBoundingClientRect()
    return { x: e.clientX - r.left, y: e.clientY - r.top }
  }
  useEffect(() => {
    const h = halter.current!
    const rad = (e: WheelEvent) => {
      e.preventDefault()
      const p = ort(e)
      zoome(Math.exp(-e.deltaY * (e.ctrlKey ? 0.01 : 0.0016)), p.x, p.y)
    }
    h.addEventListener('wheel', rad, { passive: false })
    return () => h.removeEventListener('wheel', rad)
  }, [zoome])

  const suche = (px: number, py: number): Tipp | null => {
    const b = blick.current, { players, world } = stand.current.spiel
    if (!b) return null
    const r = halter.current!.getBoundingClientRect()
    const x = b.x + (px - r.width / 2) / b.zoom, y = b.y + (py - r.height / 2) / b.zoom
    const nah = Math.max(0.5, 9 / b.zoom)
    let beste: Einheit | null = null, abstand = nah
    for (const u of world.units) {
      const d = Math.hypot(u[3] / JE_KACHEL - x, u[4] / JE_KACHEL - y)
      if (d < abstand) [beste, abstand] = [u, d]
    }
    const haus: Gebaeude | undefined = beste ? undefined : world.buildings.find(q => x >= q[3] && y >= q[4] && x < q[3] + q[5] && y < q[4] + q[5])
    const fund = beste ?? haus
    const spieler = fund && players[fund[1]]
    if (!spieler) return null
    const mehr = !haus ? '' : haus[6] < 100 ? `im Bau, ${haus[6]} %` : haus[7] < 100 ? `${haus[7]} % der Lebenspunkte` : ''
    return { x: px, y: py, name: world.kinds[fund[2]]!.name, spieler: spieler.name, farbe: spieler.colour, mehr }
  }

  const tasten: Record<string, () => void> = {
    '+': () => zoome(1.4), '-': () => zoome(1 / 1.4), '0': alles,
    ArrowLeft: () => schiebe(-80, 0), ArrowRight: () => schiebe(80, 0), ArrowUp: () => schiebe(0, -80), ArrowDown: () => schiebe(0, 80),
  }
  const schiebe = (dx: number, dy: number) => {
    const b = blick.current
    if (b) blick.current = begrenzt({ ...b, x: b.x + dx / b.zoom, y: b.y + dy / b.zoom })
  }
  const kleineGroesse = useMemo(() => ({ width: 400, height: Math.round((400 * boden.height) / boden.width) }), [boden.width, boden.height])

  return (
    <div ref={halter} tabIndex={0} role="application" aria-label="Karte des Spiels. Pfeiltasten verschieben, Plus und Minus zoomen, Null zeigt alles."
      className="relative h-full w-full cursor-grab touch-none overflow-hidden select-none active:cursor-grabbing focus-visible:-outline-offset-2"
      onKeyDown={e => { const t = tasten[e.key]; if (t && !e.ctrlKey && !e.metaKey) { e.preventDefault(); ziel.current = null; t() } }}
      onPointerDown={e => { if ((e.target as Element).closest('button')) return; e.currentTarget.setPointerCapture(e.pointerId); zeiger.current.set(e.pointerId, ort(e)); setTipp(null) }}
      onPointerMove={e => {
        const p = ort(e), alt = zeiger.current.get(e.pointerId)
        if (!alt) { if (e.pointerType === 'mouse') setTipp((e.target as Element).closest('button') ? null : suche(p.x, p.y)); return }
        ziel.current = null
        const andere = [...zeiger.current].find(([id]) => id !== e.pointerId)?.[1]
        if (andere) zoome(Math.hypot(p.x - andere.x, p.y - andere.y) / Math.max(1, Math.hypot(alt.x - andere.x, alt.y - andere.y)), (p.x + andere.x) / 2, (p.y + andere.y) / 2)
        schiebe((alt.x - p.x) / (andere ? 2 : 1), (alt.y - p.y) / (andere ? 2 : 1))
        zeiger.current.set(e.pointerId, p)
      }}
      onPointerUp={e => { zeiger.current.delete(e.pointerId); if (e.pointerType !== 'mouse') { const p = ort(e); setTipp(suche(p.x, p.y)) } }}
      onPointerCancel={e => zeiger.current.delete(e.pointerId)}
      onPointerLeave={e => { if (e.pointerType === 'mouse') setTipp(null) }}>
      <canvas ref={leinwand} className="absolute inset-0 h-full w-full" />
      {!fertig && <p className="absolute inset-0 grid place-items-center text-leise">Karte wird gezeichnet …</p>}
      <canvas ref={klein} {...kleineGroesse} aria-hidden
        className="pointer-events-none absolute bottom-4 left-4 w-40 rounded-md border border-linie opacity-0 shadow-lg shadow-black/50 transition-opacity sm:w-52" />
      <div className="absolute right-4 bottom-4 flex flex-col overflow-hidden rounded-lg border border-linie bg-flaeche/90 shadow-lg shadow-black/40">
        {([['Näher', Plus, () => zoome(1.5)], ['Weiter weg', Minus, () => zoome(1 / 1.5)], ['Ganze Karte', Maximize2, alles]] as const).map(([name, Bild, tu]) => (
          <button key={name} type="button" aria-label={name} title={name} onClick={tu}
            className="grid size-11 place-items-center border-linie not-first:border-t hover:bg-hoch focus-visible:-outline-offset-2"><Bild size={18} /></button>
        ))}
      </div>
      {tipp && (
        <div className="pointer-events-none absolute z-10 max-w-60 rounded-md border border-linie bg-grund/95 px-3 py-2 text-base leading-tight shadow-lg shadow-black/50"
          style={{ left: Math.min(tipp.x + 14, (halter.current?.clientWidth ?? 0) - 200), top: tipp.y > 90 ? tipp.y - 70 : tipp.y + 18 }}>
          <strong className="block">{tipp.name}</strong>
          <span className="flex items-center gap-1.5 text-leise"><i className="size-2.5 rounded-full" style={{ background: tipp.farbe }} />{tipp.spieler}</span>
          {tipp.mehr && <span className="text-leise">{tipp.mehr}</span>}
        </div>
      )}
    </div>
  )
}

/** Dorfbewohner rund, Soldaten als Raute, Mönche als Kreuz, Schiffe als Rumpf: auch ohne Farbe zu unterscheiden. */
function zeichen(g: CanvasRenderingContext2D, rolle: string, x: number, y: number, r: number) {
  g.beginPath()
  if (rolle === 'soldier') {
    const q = r * 1.45
    g.moveTo(x, y - q); g.lineTo(x + q, y); g.lineTo(x, y + q); g.lineTo(x - q, y); g.closePath()
  } else if (rolle === 'ship') {
    const q = r * 2
    g.moveTo(x - q, y - q * 0.4); g.lineTo(x + q, y - q * 0.4); g.lineTo(x + q * 0.55, y + q * 0.5); g.lineTo(x - q * 0.55, y + q * 0.5); g.closePath()
  } else if (rolle === 'monk') {
    const d = r * 0.5, q = r * 1.4
    g.rect(x - d, y - q, 2 * d, 2 * q); g.rect(x - q, y - d, 2 * q, 2 * d)
  } else g.arc(x, y, r, 0, 7)
  g.stroke()
  g.fill()
}
