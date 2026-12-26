import { useEffect, useRef, useState } from 'react'
import type { Messgroesse, Spieler, Verlauf } from './daten'
import { achse, ganz, spielzeit } from './format'

const HOEHE = 300, LINKS = 52, RECHTS = 26, OBEN = 12, UNTEN = 30

/** Eine Linie je Spieler. Der Zeiger liest alle Werte zu einem Zeitpunkt ab; ein betonter Spieler tritt hervor. */
export function Verlaufskurve({ verlauf, groesse, titel, spieler, betont }: {
  verlauf: Verlauf; groesse: Messgroesse; titel: string; spieler: Spieler[]; betont: number | null
}) {
  const halter = useRef<HTMLDivElement>(null)
  const [breite, setBreite] = useState(0)
  const [stelle, setStelle] = useState<number | null>(null)
  useEffect(() => {
    const w = new ResizeObserver(e => setBreite(e[0]!.contentRect.width))
    w.observe(halter.current!)
    return () => w.disconnect()
  }, [])

  const zeiten = verlauf.seconds, letzte = zeiten.length - 1
  const stufen = achse(Math.max(...verlauf.players.flatMap(p => p[groesse]), 0)), oben = stufen.at(-1)!
  const ende = Math.max(60, zeiten[letzte] ?? 0)
  const X = (s: number) => LINKS + (s / ende) * (breite - LINKS - RECHTS)
  const Y = (n: number) => HOEHE - UNTEN - (n / oben) * (HOEHE - UNTEN - OBEN)
  const minuten = achse(ende / 60).filter(m => m * 60 <= ende)
  const i = stelle === null ? null : Math.min(stelle, letzte)
  const gewaehlt = i === null ? [] : verlauf.players.map(p => ({ p: spieler[p.owner]!, wert: p[groesse][i]! })).sort((a, b) => b.wert - a.wert)

  const lies = (px: number) => {
    const s = ((px - LINKS) / (breite - LINKS - RECHTS)) * ende
    let naechste = 0
    zeiten.forEach((z, n) => { if (Math.abs(z - s) < Math.abs(zeiten[naechste]! - s)) naechste = n })
    setStelle(naechste)
  }

  return (
    <div ref={halter} className="relative min-w-0">
      {breite > 0 && (
        <svg width={breite} height={HOEHE} role="img" tabIndex={0} aria-label={`${titel} je Spieler im Verlauf. Pfeiltasten lesen Werte ab.`}
          className="block touch-pan-y"
          onPointerMove={e => lies(e.clientX - e.currentTarget.getBoundingClientRect().left)}
          onPointerLeave={() => setStelle(null)} onBlur={() => setStelle(null)}
          onKeyDown={e => {
            const d = e.key === 'ArrowLeft' ? -1 : e.key === 'ArrowRight' ? 1 : 0
            if (d) { e.preventDefault(); setStelle(Math.max(0, Math.min(letzte, (i ?? letzte) + d))) }
          }}>
          {stufen.map(n => (
            <g key={n}>
              <line x1={LINKS} x2={breite - RECHTS} y1={Y(n)} y2={Y(n)} stroke="var(--color-linie)" />
              <text x={LINKS - 10} y={Y(n) + 5} textAnchor="end" className="zahlen fill-leise text-[15px]">{ganz(n)}</text>
            </g>
          ))}
          {minuten.map(m => <text key={m} x={X(m * 60)} y={HOEHE - 6} textAnchor="middle" className="zahlen fill-leise text-[15px]">{m === 0 ? 'Start' : `${m} min`}</text>)}
          {i !== null && <line x1={X(zeiten[i]!)} x2={X(zeiten[i]!)} y1={OBEN} y2={HOEHE - UNTEN} stroke="var(--color-leise)" />}
          {[...verlauf.players].sort((a, b) => Number(a.owner === betont) - Number(b.owner === betont)).map(p => (
            <g key={p.owner} opacity={betont === null || betont === p.owner ? 1 : 0.22} className="transition-opacity">
              <path fill="none" stroke={spieler[p.owner]!.colour} strokeWidth={betont === p.owner ? 3 : 2} strokeLinejoin="round" strokeLinecap="round"
                d={p[groesse].map((n, k) => `${k ? 'L' : 'M'}${X(zeiten[k]!).toFixed(1)} ${Y(n).toFixed(1)}`).join('')} />
              {letzte >= 0 && <circle cx={X(zeiten[i ?? letzte]!)} cy={Y(p[groesse][i ?? letzte]!)} r={4} fill={spieler[p.owner]!.colour} stroke="var(--color-flaeche)" strokeWidth={2} />}
            </g>
          ))}
        </svg>
      )}
      {i !== null && (
        <div className="pointer-events-none absolute top-2 z-10 w-52 rounded-md border border-linie bg-grund/95 px-3 py-2 text-base shadow-lg shadow-black/50"
          style={{ left: X(zeiten[i]!) > breite / 2 ? X(zeiten[i]!) - 222 : X(zeiten[i]!) + 14 }}>
          <p className="zahlen mb-1 text-leise">{spielzeit(zeiten[i]!)}</p>
          {gewaehlt.map(({ p, wert }) => (
            <p key={p.owner} className="flex items-center gap-2 leading-snug">
              <i className="h-0.5 w-3.5 shrink-0" style={{ background: p.colour }} />
              <strong className="zahlen">{ganz(wert)}</strong><span className="truncate text-leise">{p.name}</span>
            </p>
          ))}
        </div>
      )}
    </div>
  )
}
