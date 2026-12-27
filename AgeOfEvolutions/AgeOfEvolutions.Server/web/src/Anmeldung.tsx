import { useQueryClient } from '@tanstack/react-query'
import { X } from 'lucide-react'
import { Dialog } from 'radix-ui'
import { useState, type FormEvent } from 'react'
import { anmelden, ichAbfrage } from './daten'

export function Anmeldung({ offen, schliesse, fertig, text = 'Admins sehen jedes laufende Spiel ohne Nebel des Krieges.' }: {
  offen: boolean; schliesse: () => void; fertig: () => void; text?: string
}) {
  const [fehler, setFehler] = useState<string | null>(null)
  const [laeuft, setLaeuft] = useState(false)
  const daten = useQueryClient()

  async function sende(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    const feld = e.currentTarget.elements.namedItem('passwort') as HTMLInputElement
    setLaeuft(true)
    const f = await anmelden(feld.value)
    setLaeuft(false)
    setFehler(f)
    if (f) return feld.select()
    daten.setQueryData(ichAbfrage.queryKey, true)
    fertig()
  }

  return (
    <Dialog.Root open={offen} onOpenChange={o => { if (!o) { setFehler(null); schliesse() } }}>
      <Dialog.Portal>
        <Dialog.Overlay className="fixed inset-0 z-40 bg-black/70 backdrop-blur-sm" />
        <Dialog.Content className="fixed top-1/2 left-1/2 z-50 w-[min(26rem,calc(100vw-2rem))] -translate-1/2 rounded-xl border border-linie bg-flaeche p-7 shadow-2xl shadow-black">
          <Dialog.Title className="text-3xl">Als Admin anmelden</Dialog.Title>
          <Dialog.Description className="mt-2 text-leise">{text}</Dialog.Description>
          <form onSubmit={sende} className="mt-6 grid gap-2">
            <label htmlFor="passwort" className="font-medium">Passwort</label>
            <input id="passwort" name="passwort" type="password" autoComplete="current-password" required autoFocus aria-invalid={fehler !== null} aria-describedby="fehler"
              className="h-12 rounded-lg border border-linie bg-grund px-3 text-lg" />
            <p id="fehler" role="alert" className="min-h-6 text-warnung">{fehler}</p>
            <button disabled={laeuft} className="h-12 rounded-lg bg-banner text-lg font-bold text-white hover:brightness-110 disabled:opacity-60">Anmelden</button>
          </form>
          <Dialog.Close aria-label="Schließen" className="absolute top-3 right-3 grid size-11 place-items-center rounded-lg text-leise hover:bg-hoch hover:text-schrift"><X size={20} /></Dialog.Close>
        </Dialog.Content>
      </Dialog.Portal>
    </Dialog.Root>
  )
}
