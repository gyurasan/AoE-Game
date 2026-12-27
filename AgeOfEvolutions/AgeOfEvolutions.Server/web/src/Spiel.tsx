import { ArrowLeft, Crown, Hourglass, Landmark, Skull } from 'lucide-react'
import { ToggleGroup } from 'radix-ui'
import { useMemo, useRef, useState } from 'react'
import { Beenden } from './Beenden'
import { Fehler, useBoden, useUebersicht, useVerlauf, type Ereignis, type Messgroesse, type Spieler, type Uebersicht } from './daten'
import { art, ganz, spielzeit } from './format'
import { Karte, type KartenGriff } from './karte/Karte'
import { Verlaufskurve } from './Verlaufskurve'

const JAHRESZEIT = {
  Spring: ['Frühling', 'jahreszeit_fruehling'], Summer: ['Sommer', 'jahreszeit_sommer'], Autumn: ['Herbst', 'jahreszeit_herbst'], Winter: ['Winter', 'jahreszeit_winter'],
} as const
const GROESSEN: [Messgroesse, string][] = [['population', 'Bevölkerung'], ['soldiers', 'Soldaten'], ['buildings', 'Gebäude'], ['resources', 'Vorräte']]

const Icon = ({ name, text }: { name: string; text: string }) => <img src={`/bild/icon/${name}.webp`} alt={text} title={text} className="size-6 rounded-sm object-contain" />

export function Spiel({ id, zurueck, abgemeldet }: { id: number; zurueck: () => void; abgemeldet: () => void }) {
  const stand = useUebersicht(id), boden = useBoden(id), verlauf = useVerlauf(id)
  const [betont, setBetont] = useState<number | null>(null)
  const [groesse, setGroesse] = useState<Messgroesse>('population')
  const karte = useRef<KartenGriff>(null)
  const status = stand.error instanceof Fehler ? stand.error.status : null
  const spiel = stand.data

  // Reihenfolge der Rangliste: wer noch spielt, dann Bevölkerung
  const rang = useMemo(() => [...(spiel?.players ?? [])].sort((a, b) => Number(a.defeated) - Number(b.defeated) || b.population - a.population), [spiel])

  function waehle(p: Spieler) {
    if (betont === p.owner) return setBetont(null)
    setBetont(p.owner)
    const seine = spiel!.world.buildings.filter(b => b[1] === p.owner)
    const zentrum = seine.find(b => spiel!.world.kinds[b[2]]!.sprite === 'stadtzentrum') ?? seine[0]
    if (zentrum) karte.current?.zeige(zentrum[3] + zentrum[5] / 2, zentrum[4] + zentrum[5] / 2)
  }

  if (status === 401) return <Hinweis titel="Du bist nicht mehr angemeldet" text="Melde dich neu an, um weiter zuzusehen." knopf="Anmelden" tu={abgemeldet} />
  if (status === 404 && !spiel?.ended) return <Hinweis titel="Dieses Spiel gibt es nicht mehr" text="Beendete Spiele bleiben noch eine Minute stehen." knopf="Zur Übersicht" tu={zurueck} />
  if (!spiel) return <p role="status" className="grid min-h-dvh place-items-center text-xl text-leise">{stand.error ? 'Der Server antwortet nicht, es wird weiter versucht …' : 'Spiel wird geladen …'}</p>

  return (
    <div className="min-h-dvh">
      <div className="flex flex-col lg:h-dvh">
        <Kopf spiel={spiel} zurueck={zurueck} veraltet={stand.isError} />
        <div className="grid min-h-0 flex-1 lg:grid-cols-[minmax(0,1fr)_25rem]">
          <div className="h-[48dvh] min-h-0 lg:h-auto">
            {boden.data ? <Karte ref={karte} boden={boden.data} spiel={spiel} betont={betont} /> : <p className="grid h-full place-items-center text-leise">Karte wird geladen …</p>}
          </div>
          <aside aria-label="Rangliste" className="min-h-0 overflow-y-auto bg-flaeche">
            <ol>
              {rang.map((p, i) => <li key={p.owner} className="border-b border-linie"><SpielerZeile p={p} platz={i + 1} betont={betont === p.owner} waehle={() => waehle(p)} sieger={spiel.ended && spiel.winner === p.name} /></li>)}
            </ol>
          </aside>
        </div>
      </div>

      <div className="mx-auto grid max-w-7xl gap-x-12 gap-y-10 px-5 py-12 lg:grid-cols-[minmax(0,1fr)_20rem]">
        <section className="min-w-0">
          <div className="flex flex-wrap items-center justify-between gap-4">
            <h2 className="text-3xl">Verlauf</h2>
            <ToggleGroup.Root type="single" value={groesse} onValueChange={v => v && setGroesse(v as Messgroesse)} aria-label="Messgröße" className="flex flex-wrap rounded-lg bg-flaeche p-1">
              {GROESSEN.map(([wert, name]) => (
                <ToggleGroup.Item key={wert} value={wert} className="h-10 rounded-md px-2 text-base text-leise sm:px-3.5 sm:text-lg hover:text-schrift data-[state=on]:bg-hoch data-[state=on]:font-bold data-[state=on]:text-schrift">{name}</ToggleGroup.Item>
              ))}
            </ToggleGroup.Root>
          </div>
          <ul aria-label="Spieler hervorheben" className="mt-4 mb-2 flex flex-wrap gap-x-1 gap-y-1">
            {spiel.players.map(p => (
              <li key={p.owner}>
                <button type="button" aria-pressed={betont === p.owner} onClick={() => setBetont(betont === p.owner ? null : p.owner)}
                  className={`flex h-9 items-center gap-2 rounded-md px-2.5 hover:bg-hoch ${betont === p.owner ? 'bg-hoch' : ''} ${betont !== null && betont !== p.owner ? 'text-leise' : ''}`}>
                  <i className="h-0.75 w-4 rounded-full" style={{ background: p.colour }} />{p.name}
                </button>
              </li>
            ))}
          </ul>
          {verlauf.data && verlauf.data.seconds.length > 1
            ? <Verlaufskurve verlauf={verlauf.data} groesse={groesse} titel={GROESSEN.find(g => g[0] === groesse)![1]} spieler={spiel.players} betont={betont} />
            : <p className="py-20 text-center text-leise">Der Verlauf beginnt nach den ersten Sekunden.</p>}
        </section>
        <section className="min-w-0">
          <h2 className="text-3xl">Chronik</h2>
          <Chronik eintraege={verlauf.data?.chronicle ?? []} spieler={spiel.players} />
        </section>
        <section className="min-w-0 lg:col-span-2">
          <h2 className="mb-4 text-3xl">Alle Zahlen</h2>
          <Tabelle spieler={rang} />
        </section>
      </div>
    </div>
  )
}

function Kopf({ spiel, zurueck, veraltet }: { spiel: Uebersicht; zurueck: () => void; veraltet: boolean }) {
  const zeit = spiel.season && JAHRESZEIT[spiel.season]
  return (
    <header className="flex flex-wrap items-center gap-x-2 gap-y-1 border-b sm:gap-x-5 border-linie px-3 py-2">
      <button type="button" onClick={zurueck} aria-label="Zur Übersicht" title="Zur Übersicht" className="grid size-11 place-items-center rounded-lg hover:bg-hoch"><ArrowLeft size={20} /></button>
      <div className="min-w-0 flex-1">
        <h1 className="truncate text-2xl">{spiel.name}</h1>
        <p className="truncate leading-tight text-leise">{spiel.map}, {spiel.size}{veraltet && <span role="status" className="ml-3 text-warnung">Verbindung unterbrochen</span>}</p>
      </div>
      {spiel.ended && <p className="flex items-center gap-2 text-lg font-bold"><Crown size={20} />{spiel.winner ? `${spiel.winner} hat gewonnen` : 'Beendet'}</p>}
      {zeit && <p className="flex items-center gap-2 text-leise"><img src={`/bild/icon/${zeit[1]}.webp`} alt="" className="size-8 object-contain" /><span className="max-sm:sr-only">{zeit[0]}, Jahr {spiel.year}</span></p>}
      {!spiel.ended && <Beenden id={spiel.room} name={spiel.name} />}
      <p className="zahlen pr-3 font-titel text-3xl" aria-label="Spielzeit">{spielzeit(spiel.gameSeconds)}</p>
    </header>
  )
}

function SpielerZeile({ p, platz, betont, waehle, sieger }: { p: Spieler; platz: number; betont: boolean; waehle: () => void; sieger: boolean }) {
  const wert = (icon: string, text: string, n: number) => <span className="flex items-center gap-1.5"><Icon name={icon} text={text} />{ganz(n)}</span>
  return (
    <button type="button" onClick={waehle} aria-pressed={betont} title={betont ? 'Auswahl aufheben' : 'Auf der Karte zeigen'}
      className={`zahlen block w-full px-5 py-3 text-left focus-visible:-outline-offset-2 ${betont ? 'bg-hoch' : 'hover:bg-hoch/60'} ${p.defeated ? 'opacity-50' : ''}`}>
      <span className="flex items-center gap-3">
        <span className="grid size-7 shrink-0 place-items-center rounded-full font-bold text-grund" style={{ background: p.colour }}>{platz}</span>
        <span className="min-w-0 flex-1 truncate"><strong className="text-lg">{p.name}</strong>{p.aiLevel !== null && <span className="ml-2 text-leise">{art(p.aiLevel)}</span>}</span>
        {sieger && <Crown size={18} aria-label="Sieger" />}
        <span className="text-leise">{p.defeated ? 'Ausgeschieden' : p.age}</span>
      </span>
      {!p.defeated && (
        <>
          <span className="mt-2 flex items-center gap-3">
            <span className="h-1.5 flex-1 overflow-hidden rounded-full bg-grund"><i className="block h-full rounded-full transition-[width] duration-700" style={{ background: p.colour, width: `${Math.min(100, (100 * p.population) / Math.max(1, p.populationLimit))}%` }} /></span>
            <span title="Bevölkerung und Grenze"><strong>{p.population}</strong><span className="text-leise">/{p.populationLimit}</span></span>
          </span>
          <span className="mt-2 grid grid-cols-4 gap-x-2 gap-y-1">
            {wert('dorfbewohner', 'Dorfbewohner', p.villagers)}{wert('schwertkaempfer', 'Soldaten', p.soldiers)}{wert('haus', 'Gebäude', p.buildings)}{p.ships > 0 ? wert('kriegsschiff', 'Schiffe', p.ships) : wert('moench', 'Mönche', p.monks)}
            {wert('rohstoff_nahrung', 'Nahrung', p.food)}{wert('rohstoff_holz', 'Holz', p.wood)}{wert('rohstoff_gold', 'Gold', p.gold)}{wert('rohstoff_stein', 'Stein', p.stone)}
          </span>
        </>
      )}
    </button>
  )
}

const ZEICHEN = { Age: Hourglass, Landmark: Landmark, Defeat: Skull }
function Chronik({ eintraege, spieler }: { eintraege: Ereignis[]; spieler: Spieler[] }) {
  if (eintraege.length === 0) return <p className="mt-4 text-leise">Hier stehen neue Zeitalter, Burgen, Wunder und Niederlagen, sobald es sie gibt.</p>
  return (
    <ol tabIndex={0} aria-label="Ereignisse, neueste zuerst" className="mt-4 grid max-h-96 gap-3 overflow-y-auto pr-2">
      {eintraege.map((e, i) => ({ e, i })).reverse().map(({ e, i }) => {
        const Bild = ZEICHEN[e.kind], p = spieler[e.owner]
        return (
          <li key={i} className="grid grid-cols-[1.5rem_minmax(0,1fr)_auto] items-start gap-x-2.5 leading-snug">
            <Bild size={18} className="mt-0.5 text-leise" aria-hidden />
            <span><i className="mr-1.5 inline-block size-2.5 rounded-full" style={{ background: p?.colour }} /><strong>{p?.name}</strong> {e.kind === 'Age' ? `erreicht: ${e.text}` : e.kind === 'Landmark' ? `baut: ${e.text}` : 'ist ausgeschieden'}</span>
            <span className="zahlen text-leise">{spielzeit(e.seconds)}</span>
          </li>
        )
      })}
    </ol>
  )
}

const SPALTEN: [string, (p: Spieler) => string | number][] = [
  ['Bevölkerung', p => `${p.population}/${p.populationLimit}`], ['Dorfbewohner', p => p.villagers], ['Soldaten', p => p.soldiers], ['Mönche', p => p.monks], ['Schiffe', p => p.ships],
  ['Gebäude', p => p.buildings], ['Nahrung', p => p.food], ['Holz', p => p.wood], ['Gold', p => p.gold], ['Stein', p => p.stone],
  ['Ping', p => (p.aiLevel !== null ? '–' : p.connected ? `${p.pingMs} ms` : 'getrennt')],
]
function Tabelle({ spieler }: { spieler: Spieler[] }) {
  return (
    <div className="overflow-x-auto" tabIndex={0} role="region" aria-label="Tabelle aller Zahlen">
      <table className="zahlen w-full border-collapse whitespace-nowrap">
        <thead><tr className="text-left text-leise">{['Spieler', 'Art', 'Zeitalter'].map(s => <th key={s} className="pr-5 pb-2 font-medium">{s}</th>)}{SPALTEN.map(([s]) => <th key={s} className="pb-2 pl-5 text-right font-medium">{s}</th>)}</tr></thead>
        <tbody>
          {spieler.map(p => (
            <tr key={p.owner} className={`border-t border-linie ${p.defeated ? 'text-leise' : ''}`}>
              <th scope="row" className="py-2.5 pr-5 text-left"><i className="mr-2.5 inline-block size-2.5 rounded-full" style={{ background: p.colour }} />{p.name}</th>
              <td className="pr-5">{art(p.aiLevel)}</td><td className="pr-5">{p.defeated ? 'Ausgeschieden' : p.age}</td>
              {SPALTEN.map(([s, w]) => { const n = w(p); return <td key={s} className="pl-5 text-right">{typeof n === 'number' ? ganz(n) : n}</td> })}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

function Hinweis({ titel, text, knopf, tu }: { titel: string; text: string; knopf: string; tu: () => void }) {
  return (
    <main className="grid min-h-dvh place-content-center justify-items-center gap-3 px-5 text-center">
      <h1 className="text-4xl">{titel}</h1><p className="text-lg text-leise">{text}</p>
      <button type="button" onClick={tu} className="mt-3 h-12 rounded-lg bg-banner px-6 text-lg font-bold text-white hover:brightness-110">{knopf}</button>
    </main>
  )
}
