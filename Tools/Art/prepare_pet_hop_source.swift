// A single uniform nearest-neighbor density conversion for each authored hop sheet.
// The frame packer copies these pixels intact; runtime never deforms the character.
import AppKit
let root = URL(fileURLWithPath: FileManager.default.currentDirectoryPath)
let folder = root.appendingPathComponent("Docs/Design/pets/animation-hop-source")
for tier in 0..<10 {
 let src = NSBitmapImageRep(data: try Data(contentsOf: folder.appendingPathComponent("tier-\(tier)-original.png")))!
 precondition(src.bitsPerPixel == 32 && src.samplesPerPixel == 4 && !src.isPlanar)
 let w = src.pixelsWide * 3 / 4, h = src.pixelsHigh * 3 / 4
 let dst = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide:w, pixelsHigh:h, bitsPerSample:8, samplesPerPixel:4, hasAlpha:true, isPlanar:false, colorSpaceName:.deviceRGB, bitmapFormat:src.bitmapFormat, bytesPerRow:w*4, bitsPerPixel:32)!
 for y in 0..<h { for x in 0..<w {
  memcpy(dst.bitmapData!+y*dst.bytesPerRow+x*4, src.bitmapData!+(y*src.pixelsHigh/h)*src.bytesPerRow+(x*src.pixelsWide/w)*4, 4)
 } }
 try dst.representation(using:.png,properties:[:])!.write(to:folder.appendingPathComponent("tier-\(tier).png"))
 print("Prepared hop tier \(tier)")
}
