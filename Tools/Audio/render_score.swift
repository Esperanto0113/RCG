// macOS native offline MIDI-instrument renderer; the system sound bank is never copied.
import AVFoundation
import Foundation
struct Lane: Decodable { let name: String; let program: Int; let gain: Float; let pan: Float; let percussion: Bool }
struct Event: Decodable { let beat: Double; let duration: Double; let lane: Int; let note: Int; let velocity: Int }
struct Score: Decodable { let bpm: Double; let beats: Double; let reverb: Float; let lanes: [Lane]; let events: [Event] }
struct Action { let frame: Int64; let lane: Int; let note: UInt8; let velocity: UInt8; let on: Bool }
let args = CommandLine.arguments
if args.count != 3 { fatalError("Usage: render_score score.json output.wav") }
let score = try JSONDecoder().decode(Score.self, from: Data(contentsOf: URL(fileURLWithPath: args[1])))
let bank = URL(fileURLWithPath: "/System/Library/Components/CoreAudio.component/Contents/Resources/gs_instruments.dls")
let engine = AVAudioEngine()
let format = AVAudioFormat(standardFormatWithSampleRate: 44100, channels: 2)!
let reverb = AVAudioUnitReverb()
engine.attach(reverb)
reverb.loadFactoryPreset(.largeHall)
reverb.wetDryMix = score.reverb
let bus = AVAudioMixerNode()
engine.attach(bus)
engine.connect(bus, to: reverb, format: format)
engine.connect(reverb, to: engine.mainMixerNode, format: format)
var samplers: [AVAudioUnitSampler] = []
for (i,lane) in score.lanes.enumerated() {
    let sampler = AVAudioUnitSampler()
    engine.attach(sampler)
    let msb = lane.percussion ? kAUSampler_DefaultPercussionBankMSB : kAUSampler_DefaultMelodicBankMSB
    try sampler.loadSoundBankInstrument(at: bank, program: UInt8(lane.program), bankMSB: UInt8(msb), bankLSB: 0)
    sampler.masterGain = lane.gain
    sampler.stereoPan = lane.pan
    // Disable the bank's effects; one shared room gives each scene a coherent space.
    sampler.sendController(91, withValue: 0, onChannel: 0)
    sampler.sendController(93, withValue: 0, onChannel: 0)
    engine.connect(sampler, to: bus, fromBus: 0, toBus: AVAudioNodeBus(i), format: format)
    samplers.append(sampler)
}
let framesPerBeat = 44100.0 * 60 / score.bpm
let loopFrames = Int64((score.beats * framesPerBeat).rounded())
// Render a complete second cycle. Capturing that cycle carries natural releases and room tails across the boundary.
var actions: [Action] = []
for cycle in 0..<2 {
    for e in score.events {
        let start = Int64((e.beat * framesPerBeat).rounded()) + Int64(cycle) * loopFrames
        let end = Int64(((e.beat + e.duration) * framesPerBeat).rounded()) + Int64(cycle) * loopFrames
        actions.append(Action(frame: start, lane: e.lane, note: UInt8(e.note), velocity: UInt8(e.velocity), on: true))
        actions.append(Action(frame: end, lane: e.lane, note: UInt8(e.note), velocity: 0, on: false))
    }
}
actions.sort { $0.frame == $1.frame ? (!$0.on && $1.on) : $0.frame < $1.frame }
try engine.enableManualRenderingMode(.offline, format: format, maximumFrameCount: 2048)
try engine.start()
var settings = format.settings
settings.removeValue(forKey: AVLinearPCMIsNonInterleaved)
var file: AVAudioFile? = try AVAudioFile(forWriting: URL(fileURLWithPath: args[2]), settings: settings)
let buffer = AVAudioPCMBuffer(pcmFormat: format, frameCapacity: 2048)!
var position: Int64 = 0
var index = 0
var retries = 0
while position < loopFrames * 2 {
    while index < actions.count && actions[index].frame <= position {
        let a = actions[index]
        if a.on { samplers[a.lane].startNote(a.note, withVelocity: a.velocity, onChannel: 0) }
        else { samplers[a.lane].stopNote(a.note, onChannel: 0) }
        index += 1
    }
    let next = index < actions.count ? actions[index].frame : loopFrames * 2
    let boundary = position < loopFrames ? loopFrames : loopFrames * 2
    let frames = AVAudioFrameCount(min(2048, next - position, boundary - position))
    if frames == 0 { continue }
    let status = try engine.renderOffline(frames, to: buffer)
    if status == .success {
        if position >= loopFrames { try file!.write(from: buffer) }
        position += Int64(frames)
        retries = 0
    } else {
        retries += 1
        if retries > 100 { fatalError("Offline renderer stalled: \(status.rawValue)") }
    }
}
engine.stop()
let writtenFrames = file!.length
file = nil // Finalize the WAV header before process exit.
print("\(args[2]): \(writtenFrames) frames")
