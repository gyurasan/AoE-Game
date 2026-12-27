import { Eye, LogIn, LogOut } from 'lucide-react'
import { useState } from 'react'
import { Beenden } from './Beenden'
import { useLinks, type Raum, type Status } from './daten'
import { anzahl, art, dauer, ganz, ms, spielzeit } from './format'
import { auswahl, type Filter } from './auswahl'

const ZUSTAND = { Open: 'Wartet auf Spieler', Running: 'Läuft', Ended: 'Beendet' } as const
const FILTER: [Filter, string][] = [['alle', 'Alle'], ['Running', 'Laufend'], ['Open', 'Wartend']]
const SUCHE_AB = 9, SEITE = 20

export function Start({ status, veraltet, admin, oeffne, anmelden, abmelden }: {
  status: Status | undefined; veraltet: boolean; admin: boolean; oeffne: (id: number) => void; anmelden: () => void; abmelden: () => void
}) {
  const raeume = status?.rooms ?? [], laufend = raeume.filter(r => r.state === 'Running').length
  const [suche, setSuche] = useState(''), [filter, setFilter] = useState<Filter>('alle'), [bis, setBis] = useState(SEITE)
  const viele = raeume.length >= SUCHE_AB, passend = viele ? auswahl(raeume, suche, filter) : raeume
  const konten = useLinks(admin).data?.accounts
  return (
    <div className="min-h-dvh">
      <header className="relative isolate flex min-h-[min(34rem,62dvh)] flex-col justify-between overflow-hidden">
        <img src="/bild/dorf.webp" alt="" className="absolute inset-0 -z-10 h-full w-full object-cover object-[50%_30%]" />
        <div className="absolute inset-0 -z-10 bg-linear-to-b from-grund/45 via-transparent via-35% to-grund" />
        <div className="mx-auto flex w-full max-w-6xl justify-end px-5 pt-5">
          {admin && konten && <a href="#konten" className="mr-3 flex h-11 items-center rounded-lg bg-grund/75 px-4 font-medium backdrop-blur-sm hover:bg-grund">Keys und Konten</a>}
          <button type="button" onClick={admin ? abmelden : anmelden}
            className="flex h-11 items-center gap-2 rounded-lg bg-grund/75 px-4 font-medium backdrop-blur-sm hover:bg-grund">
            {admin ? <LogOut size={18} /> : <LogIn size={18} />}{admin ? 'Abmelden' : 'Als Admin anmelden'}
          </button>
        </div>
        <div className="mx-auto w-full max-w-6xl px-5 pb-6 [text-shadow:0_2px_16px_rgb(0_0_0/0.9)]">
          <h1 className="text-5xl wrap-anywhere sm:text-6xl">{status?.server ?? 'Age of Evolutions'}</h1>
          {status && (
            <p className="mt-3 text-xl">
              {laufend === 0 ? 'Zurzeit läuft kein Spiel' : laufend === 1 ? 'Ein Spiel läuft' : `${laufend} Spiele laufen`}
              {`, ${anzahl(status.connections, 'Verbindung', 'Verbindungen')}`}
            </p>
          )}
        </div>
      </header>

      <main className="mx-auto max-w-6xl px-5 pb-16">
        <p role="status" className="min-h-7 text-warnung">{veraltet && 'Der Server antwortet nicht. Die Angaben sind vielleicht veraltet, es wird weiter versucht.'}</p>
        {status && raeume.length === 0 && (
          <p className="max-w-prose py-8 text-xl text-leise">Sobald jemand ein Spiel anlegt, erscheint es hier mit Karte, Spielern und Stand.</p>
        )}
        {viele && (
          <div className="mb-6 flex flex-wrap items-center gap-3">
            <input type="search" value={suche} onChange={e => { setSuche(e.target.value); setBis(SEITE) }} placeholder="Spiel oder Spieler suchen" aria-label="Spiel oder Spieler suchen"
              className="h-11 min-w-0 flex-1 basis-60 rounded-lg border border-linie bg-flaeche px-3" />
            <div role="group" aria-label="Anzeigen" className="flex rounded-lg bg-flaeche">
              {FILTER.map(([wert, name]) => (
                <button key={wert} type="button" aria-pressed={filter === wert} onClick={() => { setFilter(wert); setBis(SEITE) }}
                  className="h-11 rounded-lg px-4 font-medium text-leise hover:text-schrift aria-pressed:bg-hoch aria-pressed:text-schrift">{name}</button>
              ))}
            </div>
            <span role="status" className="zahlen text-leise">{anzahl(passend.length, 'Spiel', 'Spiele')}</span>
          </div>
        )}
        <ul className="grid gap-6">
          {passend.slice(0, viele ? bis : undefined).map(r => <li key={r.id}><Spielkarte raum={r} admin={admin} oeffne={() => oeffne(r.id)} /></li>)}
        </ul>
        {viele && passend.length > bis && (
          <button type="button" onClick={() => setBis(bis + SEITE)} className="mt-6 h-12 w-full rounded-lg bg-flaeche font-medium hover:bg-hoch">{anzahl(passend.length - bis, 'weiteres Spiel', 'weitere Spiele')} anzeigen</button>
        )}
        {status && (
          <footer className="zahlen mt-12 flex flex-wrap gap-x-8 gap-y-1 border-t border-linie pt-5 text-leise">
            <span>Version {status.version}</span><span>Läuft seit {dauer(status.uptimeSeconds)}</span>
            <span>{status.rooms.length} von {status.maxRooms} Räumen belegt</span>
          </footer>
        )}
      </main>
    </div>
  )
}

function Spielkarte({ raum, admin, oeffne }: { raum: Raum; admin: boolean; oeffne: () => void }) {
  const groesste = Math.max(1, ...raum.players.map(p => p.population ?? 0))
  const spieler = [...raum.players].sort((a, b) => (b.population ?? 0) - (a.population ?? 0))
  return (
    <article className="grid gap-x-10 gap-y-6 rounded-xl bg-flaeche p-6 md:grid-cols-[15rem_minmax(0,1fr)]">
      <div className="flex flex-col items-start gap-1">
        <h2 className="text-3xl wrap-anywhere">{raum.name}</h2>
        <p className="text-leise">{raum.map}, {raum.size}</p>
        {raum.gameSeconds === null ? <p className="mt-3 text-xl">{ZUSTAND[raum.state]}</p> : (
          <p className="mt-3"><span className="zahlen font-titel text-4xl">{spielzeit(raum.gameSeconds)}</span><span className="ml-2 text-leise">{ZUSTAND[raum.state]}</span></p>
        )}
        <p className="text-leise">{anzahl(raum.spectators, 'Zuschauer', 'Zuschauer')}</p>
        {raum.tickMsAverage !== null && raum.tickMsP95 !== null && (
          <p className="zahlen text-leise" title="So lange rechnet der Server an einem Spielschritt. Ab 50 ms stockt das Spiel.">Rechenzeit {ms(raum.tickMsAverage)}, Spitzen {ms(raum.tickMsP95)}</p>
        )}
        <div className="mt-auto flex flex-wrap gap-2 pt-2">
        {raum.state !== 'Open' && (
          <button type="button" onClick={oeffne} className="flex h-11 items-center gap-2 rounded-lg bg-banner px-5 font-bold text-white hover:brightness-110">
            <Eye size={18} />{admin ? 'Zusehen' : 'Als Admin zusehen'}
          </button>
        )}
        {admin && raum.state !== 'Ended' && <Beenden id={raum.id} name={raum.name} />}
        </div>
      </div>
      <ul className="grid content-start gap-2.5">
        {spieler.map(p => (
          <li key={p.owner} className={`grid grid-cols-[minmax(0,1fr)_auto] items-baseline gap-x-4 ${p.defeated ? 'opacity-50' : ''}`}>
            <span className="truncate"><strong>{p.name}</strong><span className="ml-2 text-leise">{art(p.aiLevel)}{p.aiLevel === null && (p.connected ? `, ${p.pingMs} ms` : ', getrennt')}</span></span>
            <span className="zahlen text-leise">{p.defeated ? 'Ausgeschieden' : p.population === null ? '' : <>{p.age} <strong className="ml-2 inline-block w-8 text-right text-schrift">{ganz(p.population)}</strong></>}</span>
            <span className="col-span-2 h-1.5 overflow-hidden rounded-full bg-hoch">
              <i className="block h-full rounded-full transition-[width] duration-700" style={{ background: p.colour, width: raum.state === 'Open' ? '100%' : `${(100 * (p.population ?? 0)) / groesste}%` }} />
            </span>
          </li>
        ))}
        {raum.state !== 'Open' && <li className="text-leise">Balken und Zahl: Bevölkerung</li>}
      </ul>
    </article>
  )
}
