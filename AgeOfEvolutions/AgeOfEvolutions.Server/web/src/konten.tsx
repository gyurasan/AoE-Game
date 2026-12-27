import { QueryClient, QueryClientProvider, useQueryClient } from '@tanstack/react-query'
import { KeyRound, Lock, LockOpen, LogIn, LogOut, Trash2 } from 'lucide-react'
import { StrictMode, useState, type FormEvent } from 'react'
import { createRoot } from 'react-dom/client'
import { Anmeldung } from './Anmeldung'
import { abmelden, Fehler, ichAbfrage, useAngemeldet } from './daten'
import { anzahl } from './format'
import { aendere, datum, kontenAbfrage, useKonten, type Einladung, type Konten, type Konto } from './kontenDaten'
import { Klartext, Rueckfrage } from './Rueckfrage'
import './stil.css'

const SUCHE_AB = 9

function App() {
  const ich = useAngemeldet(), daten = useQueryClient()
  const [will, setWill] = useState(false)
  const konten = useKonten(ich.data === true)
  const abgelaufen = konten.error instanceof Fehler && konten.error.status === 401
  const angemeldet = ich.data === true && !abgelaufen

  async function raus() {
    await abmelden()
    daten.removeQueries({ queryKey: kontenAbfrage.queryKey })
    daten.setQueryData(ichAbfrage.queryKey, false)
  }

  return (
    <div className="mx-auto min-h-dvh max-w-4xl px-5 pb-16">
      <header className="flex flex-wrap items-center justify-between gap-4 pt-8 pb-6">
        <h1 className="text-5xl">Keys und Konten</h1>
        <div className="flex flex-wrap items-center gap-3">
          {konten.data?.games && angemeldet && <a href={konten.data.games} className="flex h-11 items-center rounded-lg px-4 font-medium hover:bg-hoch">Laufende Spiele</a>}
          {!ich.isPending && (
            <button type="button" onClick={angemeldet ? raus : () => setWill(true)} className="flex h-11 items-center gap-2 rounded-lg bg-flaeche px-4 font-medium hover:bg-hoch">
              {angemeldet ? <LogOut size={18} /> : <LogIn size={18} />}{angemeldet ? 'Abmelden' : 'Als Admin anmelden'}
            </button>
          )}
        </div>
      </header>
      <p role="alert" className="min-h-7 text-warnung">
        {ich.isError || (konten.isError && !abgelaufen) ? 'Der Anmeldedienst antwortet nicht. Die Angaben sind vielleicht veraltet, es wird weiter versucht.'
          : angemeldet && konten.data && konten.data.down.length > 0 ? `Nicht erreichbar: Spielserver ${konten.data.down.join(', ')}` : ''}
      </p>
      {ich.data !== undefined && !angemeldet && <p className="max-w-prose py-8 text-xl text-leise">Hier legst du Keys für neue Mitspieler an und sperrst Konten. Dafür brauchst du das Admin-Passwort.</p>}
      {angemeldet && konten.data && <Verwaltung konten={konten.data} />}
      <Anmeldung offen={will} schliesse={() => setWill(false)} text="Admins legen Keys an und verwalten die Konten."
        fertig={() => { setWill(false); void daten.resetQueries({ queryKey: kontenAbfrage.queryKey }) }} />
    </div>
  )
}

function Verwaltung({ konten }: { konten: Konten }) {
  const [suche, setSuche] = useState('')
  const gesucht = suche.trim().toLocaleLowerCase('de')
  const gezeigt = konten.accounts.filter(k => k.name.toLocaleLowerCase('de').includes(gesucht))
  return (
    <main className="grid gap-12">
      <Keys einladungen={konten.invites} />
      <section>
        <div className="flex flex-wrap items-end justify-between gap-4">
          <h2 className="text-3xl">{anzahl(konten.accounts.length, 'Konto', 'Konten')}</h2>
          {konten.accounts.length >= SUCHE_AB && (
            <input type="search" value={suche} onChange={e => setSuche(e.target.value)} placeholder="Name suchen" aria-label="Name suchen" className="h-11 w-full rounded-lg border border-linie bg-flaeche px-3 sm:w-64" />
          )}
        </div>
        {konten.accounts.length === 0 && <p className="mt-3 text-leise">Noch keines. Es entsteht, sobald jemand im Spiel seinen Key einlöst.</p>}
        {konten.accounts.length > 0 && gezeigt.length === 0 && <p className="mt-3 text-leise">Kein Konto passt zur Suche.</p>}
        <ul className="mt-4 grid gap-3">{gezeigt.map(k => <KontoZeile key={k.name} konto={k} />)}</ul>
      </section>
    </main>
  )
}

function Keys({ einladungen }: { einladungen: Einladung[] }) {
  const daten = useQueryClient()
  const [neu, setNeu] = useState<{ fuer: string; key: string } | null>(null)
  const [fehler, setFehler] = useState<string | null>(null)
  const [laeuft, setLaeuft] = useState(false)

  async function anlegen(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    const formular = e.currentTarget, fuer = String(new FormData(formular).get('fuer')).trim()
    setLaeuft(true)
    setFehler(null)
    try {
      setNeu({ fuer, key: (await aendere<{ key: string }>('/invites', { for: fuer })).key })
      formular.reset()
    } catch (f) {
      setFehler((f as Error).message)
    }
    setLaeuft(false)
    void daten.invalidateQueries({ queryKey: kontenAbfrage.queryKey })
  }

  async function zurueckziehen(id: string) {
    try {
      await aendere('/invites/revoke', { id })
    } finally {
      void daten.invalidateQueries({ queryKey: kontenAbfrage.queryKey })
    }
  }

  return (
    <section>
      <h2 className="text-3xl">Neuer Key</h2>
      <p className="mt-1 max-w-prose text-leise">Mit einem Key kann man genau ein Konto anlegen. Er gilt 14 Tage.</p>
      <form onSubmit={anlegen} className="mt-4 flex flex-wrap items-end gap-3">
        <label className="grid flex-1 basis-60 gap-1 font-medium">Für wen?
          <input name="fuer" required maxLength={40} pattern=".*\S.*" autoComplete="off" className="h-12 rounded-lg border border-linie bg-flaeche px-3 text-lg font-normal" />
        </label>
        <button disabled={laeuft} className="flex h-12 items-center gap-2 rounded-lg bg-banner px-5 text-lg font-bold text-white hover:brightness-110 disabled:opacity-60"><KeyRound size={18} />Key anlegen</button>
      </form>
      <p role="alert" className="text-warnung">{fehler}</p>
      {neu && <Klartext key={neu.key} titel={`Key für ${neu.fuer}`} wert={neu.key} hinweis="Schick ihn jetzt weiter: Er wird nur dieses eine Mal angezeigt." fertig={() => setNeu(null)} />}
      {einladungen.length > 0 && (
        <>
          <h3 className="mt-7 text-xl">Noch nicht eingelöst</h3>
          <ul className="mt-3 grid gap-3">
            {einladungen.map(e => (
              <li key={e.id} className="flex flex-wrap items-center justify-between gap-3 rounded-xl bg-flaeche px-5 py-3">
                <span className="min-w-0"><strong className="wrap-anywhere">{e.for}</strong><span className={`ml-3 ${e.expired ? 'text-warnung' : 'text-leise'}`}>{e.expired ? 'abgelaufen' : `gilt bis ${datum(e.expires)}`}</span></span>
                <Rueckfrage knopf={<><Trash2 size={18} />{e.expired ? 'Entfernen' : 'Zurückziehen'}</>} titel={`Key für ${e.for} ${e.expired ? 'entfernen' : 'zurückziehen'}?`}
                  text="Damit lässt sich dann kein Konto mehr anlegen." ja={e.expired ? 'Entfernen' : 'Zurückziehen'} los={() => zurueckziehen(e.id)} />
              </li>
            ))}
          </ul>
        </>
      )}
    </section>
  )
}

function KontoZeile({ konto }: { konto: Konto }) {
  const daten = useQueryClient()
  const [passwort, setPasswort] = useState<string | null>(null)
  const [hinweis, setHinweis] = useState<string | null>(null)
  const neuLaden = () => void daten.invalidateQueries({ queryKey: kontenAbfrage.queryKey })

  async function sperre(locked: boolean) {
    setHinweis(null)
    try {
      const { missed } = await aendere<{ missed: string[] }>('/accounts/lock', { name: konto.name, locked })
      if (missed.length > 0) setHinweis(`Gesperrt. Spielserver ${missed.join(', ')} hat nicht geantwortet: Dort läuft eine offene Verbindung vielleicht noch weiter.`)
    } finally {
      neuLaden()
    }
  }

  return (
    <li className="rounded-xl bg-flaeche px-5 py-3">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <span className="min-w-0"><strong className="text-lg wrap-anywhere">{konto.name}</strong>
          <span className={`ml-3 ${konto.locked ? 'text-warnung' : 'text-leise'}`}>{konto.locked ? 'gesperrt' : `seit ${datum(konto.created)}`}</span></span>
        <span className="flex flex-wrap gap-3">
          <Rueckfrage knopf={<><KeyRound size={18} />Neues Passwort</>} titel={`Neues Passwort für ${konto.name}?`} text="Das alte gilt dann nicht mehr, und an allen Geräten ist eine neue Anmeldung nötig."
            ja="Neu setzen" los={async () => setPasswort((await aendere<{ password: string }>('/accounts/password', { name: konto.name })).password)} />
          {konto.locked
            ? <Rueckfrage knopf={<><LockOpen size={18} />Freigeben</>} titel={`${konto.name} freigeben?`} text="Die Anmeldung mit dem bisherigen Passwort geht dann wieder." ja="Freigeben" los={() => sperre(false)} />
            : <Rueckfrage knopf={<><Lock size={18} />Sperren</>} titel={`${konto.name} sperren?`} text="Ein laufendes Spiel wird sofort getrennt, eine Anmeldung ist nicht mehr möglich." ja="Sperren" los={() => sperre(true)} />}
        </span>
      </div>
      <p role="status" className="text-warnung">{hinweis}</p>
      {passwort && <Klartext titel={`Neues Passwort für ${konto.name}`} wert={passwort} hinweis="Schick es jetzt weiter: Es wird nur dieses eine Mal angezeigt." fertig={() => setPasswort(null)} />}
    </li>
  )
}

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false, refetchOnWindowFocus: false } } })}><App /></QueryClientProvider>
  </StrictMode>,
)