import AppKit
// 使い方: swift sheet.swift 出力.png 列数 縮小率 画像...
let a = CommandLine.arguments
let out = a[1], cols = Int(a[2])!, scale = Double(a[3])!
let imgs = a[4...].compactMap { NSImage(contentsOfFile: $0) }
let w = imgs[0].size.width * scale, h = imgs[0].size.height * scale
let rows = (imgs.count + cols - 1) / cols
let sheet = NSImage(size: NSSize(width: w * Double(cols) + 4 * Double(cols), height: h * Double(rows) + 4 * Double(rows)))
sheet.lockFocus()
NSColor.darkGray.setFill(); NSRect(origin: .zero, size: sheet.size).fill()
for (i, img) in imgs.enumerated() {
    let c = i % cols, r = rows - 1 - i / cols
    img.draw(in: NSRect(x: Double(c) * (w + 4), y: Double(r) * (h + 4), width: w, height: h))
}
sheet.unlockFocus()
let rep = NSBitmapImageRep(data: sheet.tiffRepresentation!)!
try! rep.representation(using: .png, properties: [:])!.write(to: URL(fileURLWithPath: out))
