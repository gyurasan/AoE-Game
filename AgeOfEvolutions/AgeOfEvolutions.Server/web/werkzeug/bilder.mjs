// Verkleinert Bilder des Spiels für die Weboberfläche nach public/bild. Nur nötig, wenn sich die Bilder des Spiels ändern:
//   npm run bilder
// Die Ergebnisse liegen in Git, damit der Docker-Bau den großen Content-Ordner nicht braucht.
import { existsSync, mkdirSync, readdirSync, rmSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import sharp from 'sharp'

const quelle = join(import.meta.dirname, '../../../AgeOfEvolutions.Core/Content')
const ziel = join(import.meta.dirname, '../public/bild')
rmSync(ziel, { recursive: true, force: true })
let bytes = 0
async function bild(von, nach, groesse, quality = 80) {
  const datei = join(ziel, nach + '.webp')
  mkdirSync(dirname(datei), { recursive: true })
  bytes += (await sharp(join(quelle, von + '.png')).resize({ ...groesse, fit: 'inside', withoutEnlargement: true }).webp({ quality, alphaQuality: 90 }).toFile(datei)).size
}

await bild('Backgrounds/menu', 'dorf', { width: 1664 }, 76)
await bild('Backgrounds/sieg', 'sieg', { width: 1200 }, 74)
for (const b of ['gras', 'gras_dunkel', 'sand', 'wasser', 'fels', 'weg_feudal']) await bild('Boden/' + b, 'boden/' + b, { width: 384 })
for (const b of ['weizen', 'weizen_aegypten']) await bild('Felder/' + b, 'boden/' + b, { width: 384 })
for (const b of ['laubbaum', 'buche', 'birke', 'nadelbaum', 'kiefer', 'palme', 'palme_dum', 'palme_gruppe']) await bild('Baeume/' + b, 'baum/' + b, { height: 128 })
for (const b of ['gold', 'gold2', 'stein', 'stein2']) await bild('Rohstoffe/' + b, 'rohstoff/' + b, { width: 96 })
for (const b of ['rohstoff_nahrung', 'rohstoff_holz', 'rohstoff_gold', 'rohstoff_stein', 'dorfbewohner', 'schwertkaempfer', 'moench', 'kriegsschiff', 'haus',
  'jahreszeit_fruehling', 'jahreszeit_sommer', 'jahreszeit_herbst', 'jahreszeit_winter', 'zeitalter', 'burg', 'alarm']) await bild('Icons/' + b, 'icon/' + b, { width: 80 })

// Gebäude je Zeitalter, die blaue Fassung: Die Karte färbt sie um wie das Spiel. Ohne Zeitalter: Ausweichbild
const gebaeude = []
for (const ordner of ['', 'dunkel', 'feudal', 'ritter', 'imperial'].flatMap(z => [z, 'aegypten/' + z]).filter(o => o !== 'aegypten/')) {
  const pfad = join(quelle, 'Gebaeude', ordner)
  if (!existsSync(pfad)) continue
  for (const datei of readdirSync(pfad).filter(d => d.endsWith('_blau.png') && !d.startsWith('muehle_ohne'))) {
    const name = join(ordner, datei.replace('_blau.png', ''))
    gebaeude.push(name)
    await bild('Gebaeude/' + name + '_blau', 'gebaeude/' + name, { width: 192 })
  }
}
writeFileSync(join(import.meta.dirname, '../src/karte/gebaeude.json'), JSON.stringify(gebaeude.sort(), null, 1) + '\n')
console.log(`${gebaeude.length} Gebäude, zusammen ${(bytes / 1024 / 1024).toFixed(1)} MB`)
