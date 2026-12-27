import { Copy } from 'lucide-react'
import { AlertDialog } from 'radix-ui'
import { useRef, useState, type ReactNode } from 'react'

/** Ein Knopf, der vor der Änderung nachfragt. */
export function Rueckfrage({ knopf, titel, text, ja, los }: { knopf: ReactNode; titel: string; text: string; ja: string; los: () => Promise<void> }) {
  const [offen, setOffen] = useState(false)
  const [fehler, setFehler] = useState<string | null>(null)
  const [laeuft, setLaeuft] = useState(false)

  async function bestaetigt() {
    setLaeuft(true)
    setFehler(null)
    try {
      await los()
      setOffen(false)
    } catch (e) {
      setFehler((e as Error).message)
    }
    setLaeuft(false)
  }

  return (
    <AlertDialog.Root open={offen} onOpenChange={o => { setFehler(null); setOffen(o) }}>
      <AlertDialog.Trigger className="flex h-11 items-center gap-2 rounded-lg border border-linie px-4 font-medium hover:bg-hoch">{knopf}</AlertDialog.Trigger>
      <AlertDialog.Portal>
        <AlertDialog.Overlay className="fixed inset-0 z-40 bg-black/70 backdrop-blur-sm" />
        <AlertDialog.Content className="fixed top-1/2 left-1/2 z-50 w-[min(28rem,calc(100vw-2rem))] -translate-1/2 rounded-xl border border-linie bg-flaeche p-7 shadow-2xl shadow-black">
          <AlertDialog.Title className="text-3xl wrap-anywhere">{titel}</AlertDialog.Title>
          <AlertDialog.Description className="mt-2 text-leise">{text}</AlertDialog.Description>
          <p role="alert" className="mt-2 min-h-6 text-warnung">{fehler}</p>
          <div className="mt-2 flex flex-wrap justify-end gap-3">
            <AlertDialog.Cancel className="h-12 rounded-lg px-5 text-lg hover:bg-hoch">Abbrechen</AlertDialog.Cancel>
            <button type="button" onClick={bestaetigt} disabled={laeuft} className="h-12 rounded-lg bg-warnung px-5 text-lg font-bold text-grund hover:brightness-110 disabled:opacity-60">{ja}</button>
          </div>
        </AlertDialog.Content>
      </AlertDialog.Portal>
    </AlertDialog.Root>
  )
}

/** Ein Key oder Passwort, das nur jetzt zu sehen ist. */
export function Klartext({ titel, wert, hinweis, fertig }: { titel: string; wert: string; hinweis: string; fertig: () => void }) {
  const feld = useRef<HTMLInputElement>(null)
  const [kopiert, setKopiert] = useState(false)

  async function kopiere() {
    // Die moderne Zwischenablage gibt es nur über https; im Heimnetz hilft der alte Weg
    if (navigator.clipboard) await navigator.clipboard.writeText(wert)
    else {
      feld.current?.select()
      document.execCommand('copy')
    }
    setKopiert(true)
  }

  return (
    <section role="status" className="mt-5 rounded-xl border border-banner bg-hoch p-5">
      <h3 className="text-xl wrap-anywhere">{titel}</h3>
      <p className="mt-1 text-leise">{hinweis}</p>
      <div className="mt-3 flex flex-wrap gap-3">
        <input ref={feld} readOnly value={wert} aria-label={titel} onFocus={e => e.currentTarget.select()} className="zahlen h-12 min-w-0 flex-1 basis-60 rounded-lg border border-linie bg-grund px-3 text-lg" />
        <button type="button" onClick={kopiere} className="flex h-12 items-center gap-2 rounded-lg bg-banner px-5 font-bold text-white hover:brightness-110"><Copy size={18} />{kopiert ? 'Kopiert' : 'Kopieren'}</button>
        <button type="button" onClick={fertig} className="h-12 rounded-lg px-4 hover:bg-grund">Ausblenden</button>
      </div>
    </section>
  )
}