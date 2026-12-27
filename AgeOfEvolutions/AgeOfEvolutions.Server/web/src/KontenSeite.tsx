import { useQueryClient } from '@tanstack/react-query'
import { ArrowLeft, KeyRound, Lock, LockOpen, Trash2 } from 'lucide-react'
import { useEffect, useState, type FormEvent } from 'react'
import { Fehler } from './daten'
import { anzahl } from './format'
import { aendere, datum, kontenAbfrage, useKonten, type Einladung, type Konten, type Konto } from './kontenDaten'
import { Klartext, Rueckfrage } from './Rueckfrage'

const SUCHE_AB = 9

export function KontenSeite({ zurueck, abgemeldet }: { zurueck: () => void; abgemeldet: () => void }) {
  const konten = useKonten()
  const status = konten.error instanceof Fehler ? konten.error.status : null
  useEffect(() => { if (status === 401) abgemeldet() }, [status])

  return (
    <div className="mx-auto min-h-dvh max-w-4xl px-5 pb-16">
      <header className="flex items-center gap-3 pt-8 pb-6">
        <button type="button" onClick={zurueck} aria-label="Zur Übersicht" title="Zur Übersicht" className="grid size-11 shrink-0 place-items-center rounded-lg hover:bg-hoch"><ArrowLeft size={20} /></button>
        <h1 className="text-4xl sm:text-5xl">Keys und Konten</h1>
      </header>
      <p role="alert" className="min-h-7 text-warnung">
        {status === 404 ? 'An diesem Server ist kein Anmeldedienst eingerichtet (ACCOUNTS_URL fehlt).'
          : konten.isError ? 'Der Anmeldedienst antwortet nicht. Es wird weiter versucht.'
          : konten.data && konten.data.down.length > 0 ? `Nicht erreichbar: Spielserver ${konten.data.down.join(', ')}` : ''}
      </p>
      {konten.data && <Verwaltung konten={konten.data} />}
    </div>
  )
}

const WEGE: Record<string, string> = { password: 'Passwort', google: 'Google', microsoft: 'Microsoft' }

function Verwaltung({ konten }: { konten: Konten }) {
  const [suche, setSuche] = useState('')
  const [hinweis, setHinweis] = useState<string | null>(null)
  const gesucht = suche.trim().toLocaleLowerCase('de')
  const gezeigt = konten.accounts.filter(k => `${k.name} ${k.email}`.toLocaleLowerCase('de').includes(gesucht))
  return (
    <main className="grid gap-12">
      <Keys einladungen={konten.invites} />
      <section>
        <div className="flex flex-wrap items-end justify-between gap-4">
          <h2 className="text-3xl">{anzahl(konten.accounts.length, 'Konto', 'Konten')}</h2>
          {konten.accounts.length >= SUCHE_AB && (
            <input type="search" value={suche} onChange={e => setSuche(e.target.value)} placeholder="Name oder E-Mail suchen" aria-label="Name oder E-Mail suchen" className="h-11 w-full rounded-lg border border-linie bg-flaeche px-3 sm:w-64" />
          )}
        </div>
        <p role="status" className="text-warnung">{hinweis}</p>
        {konten.accounts.length === 0 && <p className="mt-3 text-leise">Noch keines. Es entsteht, sobald jemand im Spiel seinen Key einlöst.</p>}
        {konten.accounts.length > 0 && gezeigt.length === 0 && <p className="mt-3 text-leise">Kein Konto passt zur Suche.</p>}
        <ul className="mt-4 grid gap-3">{gezeigt.map(k => <KontoZeile key={k.name} konto={k} melde={setHinweis} />)}</ul>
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
      <p className="mt-1 max-w-prose text-leise">Mit einem Key kann man genau ein Konto anlegen. Er gilt 14 Tage. Du schickst ihn selbst weiter, von hier geht keine Nachricht hinaus. Steht hier die Adresse eines Google-Kontos, genügt „Mit Google anmelden“ auch ohne Key.</p>
      <form onSubmit={anlegen} className="mt-4 flex flex-wrap items-end gap-3">
        <label className="grid flex-1 basis-60 gap-1 font-medium">Name oder E-Mail-Adresse, damit du weißt, für wen er ist
          <input name="fuer" required maxLength={100} pattern=".*\S.*" autoComplete="off" className="h-12 rounded-lg border border-linie bg-flaeche px-3 text-lg font-normal" />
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

/** @param melde Für einen Hinweis, der stehen bleiben soll, wenn die Zeile verschwindet */
function KontoZeile({ konto, melde }: { konto: Konto; melde: (hinweis: string | null) => void }) {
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

  async function loesche() {
    melde(null)
    try {
      const { missed } = await aendere<{ missed: string[] }>('/accounts/delete', { name: konto.name })
      if (missed.length > 0) melde(`${konto.name} ist gelöscht. Spielserver ${missed.join(', ')} hat nicht geantwortet: Dort läuft eine offene Verbindung vielleicht noch weiter.`)
    } finally {
      neuLaden()
    }
  }

  return (
    <li className="rounded-xl bg-flaeche px-5 py-3">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <span className="min-w-0"><strong className="text-lg wrap-anywhere">{konto.name}</strong>
          <span className={`ml-3 ${konto.locked ? 'text-warnung' : 'text-leise'}`}>{konto.locked ? 'gesperrt' : `seit ${datum(konto.created)}`}</span>
          <span className="block text-leise wrap-anywhere">{[konto.email, konto.logins.map(l => WEGE[l] ?? l).join(', ')].filter(Boolean).join(' · ')}</span></span>
        <span className="flex flex-wrap gap-3">
          <Rueckfrage knopf={<><KeyRound size={18} />Neues Passwort</>} titel={`Neues Passwort für ${konto.name}?`} text="Das alte gilt dann nicht mehr, und an allen Geräten ist eine neue Anmeldung nötig."
            ja="Neu setzen" los={async () => setPasswort((await aendere<{ password: string }>('/accounts/password', { name: konto.name })).password)} />
          {konto.locked
            ? <Rueckfrage knopf={<><LockOpen size={18} />Freigeben</>} titel={`${konto.name} freigeben?`} text="Die Anmeldung mit dem bisherigen Passwort geht dann wieder." ja="Freigeben" los={() => sperre(false)} />
            : <Rueckfrage knopf={<><Lock size={18} />Sperren</>} titel={`${konto.name} sperren?`} text="Ein laufendes Spiel wird sofort getrennt, eine Anmeldung ist nicht mehr möglich." ja="Sperren" los={() => sperre(true)} />}
          <Rueckfrage knopf={<><Trash2 size={18} />Löschen</>} titel={`${konto.name} löschen?`} text="Das lässt sich nicht rückgängig machen. Ein laufendes Spiel wird sofort getrennt. Für ein neues Konto braucht es einen neuen Key."
            ja="Löschen" los={loesche} />
        </span>
      </div>
      <p role="status" className="text-warnung">{hinweis}</p>
      {passwort && <Klartext titel={`Neues Passwort für ${konto.name}`} wert={passwort} hinweis="Schick es jetzt weiter: Es wird nur dieses eine Mal angezeigt." fertig={() => setPasswort(null)} />}
    </li>
  )
}

