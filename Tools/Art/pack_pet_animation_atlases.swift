// Packs the indexed source pixels into padded cells. It never resizes/redraws a pose.
// Run the Python indexer first. Requires macOS AppKit; invoke from repository root.
import AppKit
struct Frame: Decodable { let tier, frame, row, dx, dy: Int; let source: String; let spans: [[Int]] }
struct Packing: Decodable { let frames: [Frame] }
let root = URL(fileURLWithPath: FileManager.default.currentDirectoryPath)
let packing = try JSONDecoder().decode(Packing.self, from: Data(contentsOf: root.appendingPathComponent("output/validation/pets/packing.json")))
for tier in 0..<10 {
 var sources: [String: NSBitmapImageRep] = [:]
 for path in Set(packing.frames.filter { $0.tier == tier }.map { $0.source }) {
  let src = NSBitmapImageRep(data: try Data(contentsOf: root.appendingPathComponent(path)))!
  precondition(src.bitsPerPixel == 32 && src.samplesPerPixel == 4 && !src.isPlanar)
  sources[path] = src
 }
 let dst = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide:3840, pixelsHigh:960, bitsPerSample:8, samplesPerPixel:4, hasAlpha:true, isPlanar:false, colorSpaceName:.deviceRGB, bitmapFormat:sources.values.first!.bitmapFormat, bytesPerRow:3840*4, bitsPerPixel:32)!
 memset(dst.bitmapData!, 0, dst.bytesPerRow*960)
 for f in packing.frames where f.tier == tier {
  let src = sources[f.source]!
  precondition(src.bitmapFormat == dst.bitmapFormat)
  for span in f.spans {
   let x=span[0], y=span[1], n=span[2], tx=x+f.dx, ty=y+f.dy
   precondition(tx >= f.frame*192 && tx+n <= (f.frame+1)*192 && ty >= f.row*192 && ty < (f.row+1)*192, "Pose exceeds padded cell")
   memcpy(dst.bitmapData!+ty*dst.bytesPerRow+tx*4, src.bitmapData!+y*src.bytesPerRow+x*4, n*4)
  }
 }
 let output=root.appendingPathComponent("Assets/_Project/Resources/Pets/Animation/tier-\(tier).png")
 try dst.representation(using:.png,properties:[:])!.write(to:output)
 print("Packed tier \(tier): 100 isolated poses")
}
