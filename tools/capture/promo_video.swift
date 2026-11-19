// 紹介動画をまとめる(tools/capture/capture.sh video から呼ぶ)。
// PromoVideo が書き出したコマ(f00000.png〜)と events.txt から、
// ・長い走りの途中を切り詰め、タップした場所に鉛筆の輪を描き、最後に「unityroom で遊べる」画面を付けた映像
// ・効果音(tools/audio/out の WAV)と BGM を、録画中に鳴った瞬間に合わせて重ねた音
// を作り、H.264 + AAC の MP4 にする。
//   使い方: swift promo_video.swift <コマのフォルダ> <プロジェクト> <出力.mp4>
import AVFoundation
import AppKit
import CoreText

let args = CommandLine.arguments
let framesDir = URL(fileURLWithPath: args[1])
let project = URL(fileURLWithPath: args[2])
let output = URL(fileURLWithPath: args[3])

let width = 1080, height = 1920, fps = 30
let sampleRate = 44100.0
let ink = CGColor(red: 0x3A / 255.0, green: 0x3A / 255.0, blue: 0x44 / 255.0, alpha: 1)

// ---------- 出来事を読む ----------

struct Event { let kind: String; let frame: Int; let value: String }
let events: [Event] = try! String(contentsOf: framesDir.appendingPathComponent("events.txt"), encoding: .utf8)
    .split(separator: "\n").compactMap { line in
        let p = line.split(separator: " ").map(String.init)
        guard p.count >= 2, let f = Int(p[1]) else { return nil }
        return Event(kind: p[0], frame: f, value: p.count > 2 ? p[2] : "")
    }
let totalFrames = events.first { $0.kind == "end" }!.frame
let runStart = events.first { $0.kind == "phase" && $0.value == "Run" }?.frame ?? 0
let firstSkip = events.first { $0.kind == "sfx" && $0.value == "Skip" }?.frame

// 走り始めて 6.5 秒たったら、AD 壁の警告が出る少し前(スキップの 3 秒前)まで切り詰める
var cutFrom = totalFrames, cutTo = totalFrames
if let skip = firstSkip {
    let a = runStart + fps * 13 / 2, b = skip - fps * 3
    if b > a + fps { cutFrom = a; cutTo = b }
}
func outFrame(_ f: Int) -> Int? {
    if f < cutFrom { return f }
    if f < cutTo { return nil }
    return f - (cutTo - cutFrom)
}
let gameFrames = totalFrames - (cutTo - cutFrom)
let endCardFrames = fps * 3
let outFrames = gameFrames + endCardFrames
setvbuf(stdout, nil, _IONBF, 0)
print("録画 \(totalFrames) コマ → 動画 \(outFrames) コマ(\(Double(outFrames) / Double(fps)) 秒)、切り詰め \(cutFrom)〜\(cutTo)")

// ---------- 映像 ----------

let tmpVideo = FileManager.default.temporaryDirectory.appendingPathComponent("promo_video.mp4")
let tmpAudio = FileManager.default.temporaryDirectory.appendingPathComponent("promo_audio.m4a")
try? FileManager.default.removeItem(at: tmpVideo)
try? FileManager.default.removeItem(at: tmpAudio)
try? FileManager.default.removeItem(at: output)

let writer = try! AVAssetWriter(outputURL: tmpVideo, fileType: .mp4)
let videoInput = AVAssetWriterInput(mediaType: .video, outputSettings: [
    AVVideoCodecKey: AVVideoCodecType.h264,
    AVVideoWidthKey: width, AVVideoHeightKey: height,
    AVVideoCompressionPropertiesKey: [AVVideoAverageBitRateKey: 10_000_000, AVVideoProfileLevelKey: AVVideoProfileLevelH264HighAutoLevel],
])
let adaptor = AVAssetWriterInputPixelBufferAdaptor(assetWriterInput: videoInput, sourcePixelBufferAttributes: [
    kCVPixelBufferPixelFormatTypeKey as String: kCVPixelFormatType_32ARGB,
    kCVPixelBufferWidthKey as String: width, kCVPixelBufferHeightKey as String: height,
])
writer.add(videoInput)
writer.startWriting()
writer.startSession(atSourceTime: .zero)

// タップの印:録画のコマ番号 → 種類
let taps = events.filter { $0.kind == "tap" }

func loadImage(_ url: URL) -> CGImage? {
    guard let src = CGImageSourceCreateWithURL(url as CFURL, nil) else { return nil }
    return CGImageSourceCreateImageAtIndex(src, 0, nil)
}

// 鉛筆の輪:広がりながら消える。ダブルタップは少し遅れてもう1つ
func drawTap(_ ctx: CGContext, kind: String, age: Double) {
    let pos: CGPoint
    switch kind {
    case "right2": pos = CGPoint(x: 0.75, y: 0.45)
    case "left2": pos = CGPoint(x: 0.25, y: 0.45)
    case "start": pos = CGPoint(x: 0.5, y: 0.35)
    default: pos = CGPoint(x: 0.68, y: 0.30)
    }
    let center = CGPoint(x: pos.x * Double(width), y: pos.y * Double(height))
    let rings = kind.hasSuffix("2") ? [0.0, 0.12] : [0.0]
    for delay in rings {
        let t = (age - delay) / 0.4
        guard t >= 0, t <= 1 else { continue }
        let r = 45 + 70 * t
        ctx.setStrokeColor(ink.copy(alpha: 0.85 * (1 - t))!)
        ctx.setLineWidth(9)
        ctx.strokeEllipse(in: CGRect(x: center.x - r, y: center.y - r, width: 2 * r, height: 2 * r))
    }
    if age < 0.25 {
        ctx.setFillColor(ink.copy(alpha: 0.8 * (1 - age / 0.25))!)
        ctx.fillEllipse(in: CGRect(x: center.x - 16, y: center.y - 16, width: 32, height: 32))
    }
}

// 最後の画面:サムネイルに、遊べる場所を Klee One で書く
CTFontManagerRegisterFontsForURL(project.appendingPathComponent("tools/fonts/source/KleeOne-SemiBold.ttf") as CFURL, .process, nil)
func drawText(_ ctx: CGContext, _ text: String, size: CGFloat, centerY: CGFloat, color: CGColor) {
    let font = CTFontCreateWithName("KleeOne-SemiBold" as CFString, size, nil)
    let attr = NSAttributedString(string: text, attributes: [.font: font, .foregroundColor: color])
    let line = CTLineCreateWithAttributedString(attr)
    let bounds = CTLineGetBoundsWithOptions(line, .useOpticalBounds)
    ctx.textPosition = CGPoint(x: (CGFloat(width) - bounds.width) / 2 - bounds.minX, y: centerY - bounds.height / 2 - bounds.minY)
    CTLineDraw(line, ctx)
}
let thumbnail = loadImage(project.appendingPathComponent("docs/art/store/thumbnail_720x1280.png"))!

func renderFrame(_ index: Int, into buffer: CVPixelBuffer) {
    CVPixelBufferLockBaseAddress(buffer, [])
    defer { CVPixelBufferUnlockBaseAddress(buffer, []) }
    let ctx = CGContext(data: CVPixelBufferGetBaseAddress(buffer), width: width, height: height, bitsPerComponent: 8,
                        bytesPerRow: CVPixelBufferGetBytesPerRow(buffer), space: CGColorSpaceCreateDeviceRGB(),
                        bitmapInfo: CGImageAlphaInfo.noneSkipFirst.rawValue)!
    let full = CGRect(x: 0, y: 0, width: width, height: height)
    if index < gameFrames {
        let recorded = index < cutFrom ? index : index + (cutTo - cutFrom)
        if let image = loadImage(framesDir.appendingPathComponent(String(format: "f%05d.png", recorded))) { ctx.draw(image, in: full) }
        for tap in taps {
            guard let f = outFrame(tap.frame) else { continue }
            let age = Double(index - f) / Double(fps)
            if age >= 0 && age < 0.6 { drawTap(ctx, kind: tap.value, age: age) }
        }
    } else {
        ctx.draw(thumbnail, in: full)
        let t = Double(index - gameFrames) / Double(fps)
        let alpha = min(1, t / 0.4)
        drawText(ctx, "unityroom で無料で遊べます", size: 62, centerY: 1920 - 640, color: ink.copy(alpha: alpha)!)
        drawText(ctx, "ブラウザ・スマホ対応", size: 48, centerY: 1920 - 740, color: ink.copy(alpha: alpha * 0.8)!)
    }
}

for index in 0..<outFrames {
    while !videoInput.isReadyForMoreMediaData { Thread.sleep(forTimeInterval: 0.005) }
    var buffer: CVPixelBuffer?
    CVPixelBufferPoolCreatePixelBuffer(nil, adaptor.pixelBufferPool!, &buffer)
    renderFrame(index, into: buffer!)
    adaptor.append(buffer!, withPresentationTime: CMTime(value: CMTimeValue(index), timescale: CMTimeScale(fps)))
}
videoInput.markAsFinished()
let videoDone = DispatchSemaphore(value: 0)
writer.finishWriting { videoDone.signal() }
videoDone.wait()

// ---------- 音 ----------

func readMono(_ url: URL) -> (samples: [Float], rate: Double) {
    let file = try! AVAudioFile(forReading: url)
    let format = file.processingFormat
    let buffer = AVAudioPCMBuffer(pcmFormat: format, frameCapacity: AVAudioFrameCount(file.length))!
    try! file.read(into: buffer)
    let n = Int(buffer.frameLength), channels = Int(format.channelCount)
    var mono = [Float](repeating: 0, count: n)
    for c in 0..<channels {
        let data = buffer.floatChannelData![c]
        for i in 0..<n { mono[i] += data[i] / Float(channels) }
    }
    return (mono, format.sampleRate)
}

let totalSamples = Int(Double(outFrames) / Double(fps) * sampleRate)
var mix = [Float](repeating: 0, count: totalSamples)

// 効果音:録画中に鳴った瞬間に置く(音量 0.8、AudioView と同じ)。コインは続けて取ると半音ずつ高く(SOUND-04)
var sfxCache: [String: (samples: [Float], rate: Double)] = [:]
func sfx(_ name: String) -> (samples: [Float], rate: Double) {
    if let s = sfxCache[name] { return s }
    let s = readMono(project.appendingPathComponent("tools/audio/out/\(name).wav"))
    sfxCache[name] = s
    return s
}
func place(_ name: String, at f: Int, pitch: Double = 1, volume: Float = 0.8) {
    guard let of = outFrame(f) else { return }
    let (samples, rate) = sfx(name)
    let start = Int(Double(of) / Double(fps) * sampleRate)
    let step = rate / sampleRate * pitch
    var pos = 0.0
    var i = start
    while Int(pos) < samples.count - 1 && i < totalSamples {
        let k = Int(pos), frac = Float(pos - Double(k))
        mix[i] += volume * (samples[k] * (1 - frac) + samples[k + 1] * frac)
        pos += step
        i += 1
    }
}
var coinStep = 0, lastCoin = -99.0
for e in events {
    switch e.kind {
    case "sfx": place(e.value, at: e.frame)
    case "coin":
        let t = Double(e.frame) / Double(fps)
        coinStep = t - lastCoin <= 0.6 ? min(coinStep + 1, 7) : 0
        lastCoin = t
        place("Coin", at: e.frame, pitch: pow(2, Double(coinStep) / 12))
    default: break
    }
}

// BGM:ゲームが始まった瞬間から、切り詰めた所もつなげて鳴らし続ける。ミス・結果画面では半分、最後の画面で消えていく
if let bgmEvent = events.first(where: { $0.kind == "bgm" }), let bgmOut = outFrame(bgmEvent.frame) {
    let (bgm, rate) = readMono(project.appendingPathComponent("Assets/_Project/Resources/Audio/bgm.mp3"))
    let ducks = events.filter { $0.kind == "duck" }.map { (frame: outFrame($0.frame) ?? (cutFrom), on: $0.value == "1") }
    let start = Int(Double(bgmOut) / Double(fps) * sampleRate)
    let fadeStart = Double(gameFrames) / Double(fps) + 0.5, fadeEnd = Double(outFrames) / Double(fps)
    var pos = 0.0
    for i in start..<totalSamples {
        let t = Double(i) / sampleRate
        let frameNow = Int(t * Double(fps))
        let ducked = ducks.last(where: { $0.frame <= frameNow })?.on ?? false
        var gain: Float = 0.35 * (ducked ? 0.5 : 1)
        if t > fadeStart { gain *= Float(max(0, 1 - (t - fadeStart) / (fadeEnd - fadeStart))) }
        let k = Int(pos) % (bgm.count - 1)
        mix[i] += gain * bgm[k]
        pos += rate / sampleRate
    }
}
for i in 0..<totalSamples { mix[i] = max(-0.98, min(0.98, mix[i])) }

// 関数の中で書き、抜けるときにファイルを閉じる(閉じないと、次に読むときに音のトラックが空になる)
func writeAudio() {
    let audioFormat = AVAudioFormat(standardFormatWithSampleRate: sampleRate, channels: 2)!
    let audioFile = try! AVAudioFile(forWriting: tmpAudio, settings: [
        AVFormatIDKey: kAudioFormatMPEG4AAC, AVSampleRateKey: sampleRate, AVNumberOfChannelsKey: 2, AVEncoderBitRateKey: 192_000,
    ], commonFormat: .pcmFormatFloat32, interleaved: false)
    let pcm = AVAudioPCMBuffer(pcmFormat: audioFormat, frameCapacity: AVAudioFrameCount(totalSamples))!
    pcm.frameLength = AVAudioFrameCount(totalSamples)
    for c in 0..<2 { for i in 0..<totalSamples { pcm.floatChannelData![c][i] = mix[i] } }
    try! audioFile.write(from: pcm)
}
writeAudio()

// ---------- 映像と音を1つの MP4 にする ----------

let composition = AVMutableComposition()
let videoAsset = AVURLAsset(url: tmpVideo), audioAsset = AVURLAsset(url: tmpAudio)
let duration = CMTime(value: CMTimeValue(outFrames), timescale: CMTimeScale(fps))
let vTrack = composition.addMutableTrack(withMediaType: .video, preferredTrackID: kCMPersistentTrackID_Invalid)!
try! vTrack.insertTimeRange(CMTimeRange(start: .zero, duration: duration), of: videoAsset.tracks(withMediaType: .video)[0], at: .zero)
let aTrack = composition.addMutableTrack(withMediaType: .audio, preferredTrackID: kCMPersistentTrackID_Invalid)!
let audioDuration = min(duration, audioAsset.duration)
try! aTrack.insertTimeRange(CMTimeRange(start: .zero, duration: audioDuration), of: audioAsset.tracks(withMediaType: .audio)[0], at: .zero)
let export = AVAssetExportSession(asset: composition, presetName: AVAssetExportPresetPassthrough)!
export.outputURL = output
export.outputFileType = .mp4
let exportDone = DispatchSemaphore(value: 0)
export.exportAsynchronously { exportDone.signal() }
exportDone.wait()
if export.status != .completed { print("書き出しに失敗:", export.error ?? "不明"); exit(1) }
print("できた:", output.path)
