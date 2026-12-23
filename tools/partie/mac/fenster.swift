// Fensternummer und Lage des Spielfensters, für screencapture -l (Skill play-aoe, tools/partie/mac/foto.sh).
// Aufruf: fenster <pid>
// Übersetzen: swiftc -O tools/partie/mac/fenster.swift -o tools/partie/lauf/fenster
//
// VERTRAG:
// - Genau ein Argument, die Prozessnummer (Int32). Fehlt es oder ist es keine Zahl: "keins" ausgeben, exit(1).
// - CGWindowListCopyWindowInfo([.optionAll], kCGNullWindowID) als [[String: Any]] lesen (das braucht keine
//   Bedienungshilfen-Rechte).
// - Unter den Einträgen mit kCGWindowOwnerPID == pid und kCGWindowLayer == 0 den mit der größten Fläche nehmen
//   (Breite mal Höhe aus kCGWindowBounds, umgewandelt mit CGRect(dictionaryRepresentation:)).
// - Gefunden: genau eine Zeile "<kCGWindowNumber> <x> <y> <breite> <höhe>" ausgeben, alles ganze Zahlen
//   (Int(...) der CGRect-Werte minX, minY, width, height), durch je ein Leerzeichen getrennt; exit 0.
// - Kein passendes Fenster: "keins" ausgeben, exit(1).
import CoreGraphics
import Foundation

let arguments = CommandLine.arguments
guard arguments.count == 2, let pid = Int32(arguments[1]) else {
    print("keins")
    exit(1)
}

guard let windows = CGWindowListCopyWindowInfo([.optionAll], kCGNullWindowID) as? [[String: Any]] else {
    print("keins")
    exit(1)
}

var bestWindow: (number: Int, frame: CGRect)?

for window in windows {
    guard let ownerPID = window[kCGWindowOwnerPID as String] as? Int32,
          ownerPID == pid,
          let layer = window[kCGWindowLayer as String] as? Int,
          layer == 0,
          let number = window[kCGWindowNumber as String] as? Int,
          let bounds = window[kCGWindowBounds as String] as? [String: Any],
          let frame = CGRect(dictionaryRepresentation: bounds as CFDictionary) else {
        continue
    }

    let area = frame.width * frame.height
    if let current = bestWindow, area <= current.frame.width * current.frame.height {
        continue
    }
    bestWindow = (number, frame)
}

guard let best = bestWindow else {
    print("keins")
    exit(1)
}

print("\(best.number) \(Int(best.frame.minX)) \(Int(best.frame.minY)) \(Int(best.frame.width)) \(Int(best.frame.height))")
exit(0)
