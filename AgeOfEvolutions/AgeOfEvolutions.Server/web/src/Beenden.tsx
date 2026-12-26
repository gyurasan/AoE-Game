import { useQueryClient } from '@tanstack/react-query'
import { CircleStop } from 'lucide-react'
import { AlertDialog } from 'radix-ui'
import { useState } from 'react'
import { beende } from './daten'

/** Beendet ein Spiel für alle, nach einer Rückfrage. Nur für den Admin. */
export function Beenden({ id, name }: { id: number; name: string }) {
  const [offen, setOffen] = useState(false)
  const [fehler, setFehler] = useState<string | null>(null)
  const [laeuft, setLaeuft] = useState(false)
  const daten = useQueryClient()

  async function los() {
    setLaeuft(true)
    const f = await beende(id)
    setLaeuft(false)
    setFehler(f)
    if (f) return
    setOffen(false)
    void daten.invalidateQueries()
  }

  return (
    <AlertDialog.Root open={offen} onOpenChange={o => { setFehler(null); setOffen(o) }}>
      <AlertDialog.Trigger aria-label={`${name} beenden`} className="flex h-11 items-center gap-2 rounded-lg border border-linie px-4 font-medium hover:bg-hoch"><CircleStop size={18} />Beenden</AlertDialog.Trigger>
      <AlertDialog.Portal>
        <AlertDialog.Overlay className="fixed inset-0 z-40 bg-black/70 backdrop-blur-sm" />
        <AlertDialog.Content className="fixed top-1/2 left-1/2 z-50 w-[min(26rem,calc(100vw-2rem))] -translate-1/2 rounded-xl border border-linie bg-flaeche p-7 shadow-2xl shadow-black">
          <AlertDialog.Title className="text-3xl wrap-anywhere">„{name}“ beenden?</AlertDialog.Title>
          <AlertDialog.Description className="mt-2 text-leise">Das Spiel endet sofort für alle, ohne Sieger. Das lässt sich nicht rückgängig machen.</AlertDialog.Description>
          <p role="alert" className="mt-2 min-h-6 text-warnung">{fehler}</p>
          <div className="mt-2 flex flex-wrap justify-end gap-3">
            <AlertDialog.Cancel className="h-12 rounded-lg px-5 text-lg hover:bg-hoch">Abbrechen</AlertDialog.Cancel>
            <button type="button" onClick={los} disabled={laeuft} className="h-12 rounded-lg bg-warnung px-5 text-lg font-bold text-grund hover:brightness-110 disabled:opacity-60">Spiel beenden</button>
          </div>
        </AlertDialog.Content>
      </AlertDialog.Portal>
    </AlertDialog.Root>
  )
}
