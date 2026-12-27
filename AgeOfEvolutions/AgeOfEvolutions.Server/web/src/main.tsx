import { QueryClient, QueryClientProvider, useQueryClient } from '@tanstack/react-query'
import { StrictMode, useEffect, useState, useSyncExternalStore } from 'react'
import { createRoot } from 'react-dom/client'
import { Anmeldung } from './Anmeldung'
import { abmelden, ichAbfrage, useAngemeldet, useStatus } from './daten'
import { KontenSeite } from './KontenSeite'
import { Spiel } from './Spiel'
import { kontenAbfrage } from './kontenDaten'
import { Start } from './Start'
import './stil.css'

const beiHash = (f: () => void) => { addEventListener('hashchange', f); return () => removeEventListener('hashchange', f) }
type Ansicht = number | 'konten' | null   // ein Spiel, Keys und Konten oder die Übersicht
const gewaehlt = (): Ansicht => { const m = /^#spiel=(\d+)$/.exec(location.hash); return m ? Number(m[1]) : location.hash === '#konten' ? 'konten' : null }
const zurStartseite = () => { location.hash = '' }

function App() {
  const id = useSyncExternalStore(beiHash, gewaehlt)
  const status = useStatus(), ich = useAngemeldet(), daten = useQueryClient()
  const admin = ich.data === true
  const [wunsch, setWunsch] = useState<Ansicht | 'nur'>(location.pathname === '/admin' && id === null ? 'nur' : null)

  useEffect(() => {
    const spiel = status.data?.rooms.find(r => r.id === id)
    document.title = `${(id === 'konten' ? 'Keys und Konten' : spiel?.name) || (status.data?.server ?? 'Server')} – Age of Evolutions`
    if (id !== null) scrollTo(0, 0)
  }, [id, status.data?.server])

  const oeffne = (raum: number) => { if (admin) location.hash = `spiel=${raum}`; else setWunsch(raum) }
  const abgemeldet = () => { daten.removeQueries({ queryKey: kontenAbfrage.queryKey }); daten.setQueryData(ichAbfrage.queryKey, false) }
  const will = admin ? null : (wunsch ?? (id !== null && ich.data === false ? id : null))

  return (
    <>
      {id === 'konten' && admin ? <KontenSeite zurueck={zurStartseite} abgemeldet={abgemeldet} />
        : id !== null && id !== 'konten' && admin
        ? <Spiel key={id} id={id} zurueck={zurStartseite} abgemeldet={() => { daten.setQueryData(ichAbfrage.queryKey, false); setWunsch(id) }} />
        : <Start status={status.data} veraltet={status.isError} admin={admin} oeffne={oeffne} anmelden={() => setWunsch('nur')}
            abmelden={async () => { await abmelden(); daten.removeQueries({ queryKey: ['spiel'] }); abgemeldet() }} />}
      <Anmeldung offen={will !== null} schliesse={() => { setWunsch(null); if (id !== null) zurStartseite() }}
        fertig={() => { if (typeof will === 'number') location.hash = `spiel=${will}`; setWunsch(null) }} />
    </>
  )
}

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false, refetchOnWindowFocus: false } } })}><App /></QueryClientProvider>
  </StrictMode>,
)
