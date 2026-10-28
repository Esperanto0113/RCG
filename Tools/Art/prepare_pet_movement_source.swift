// Match the separately generated shield-turtle sheet to the pixel density of the
// other movement sheets. Uniform nearest-neighbor sampling, never pose deformation.
import AppKit
let root = URL(fileURLWithPath: FileManager.default.currentDirectoryPath)
let folder = root.appendingPathComponent("Docs/Design/pets/animation-movement-source")
let src = NSBitmapImageRep(data: try Data(contentsOf: folder.appendingPathComponent("sponge-9-original.png")))!
precondition(src.bitsPerPixel == 32 && src.samplesPerPixel == 4 && !src.isPlanar)
let w = src.pixelsWide / 2, h = src.pixelsHigh / 2
let dst = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide:w, pixelsHigh:h, bitsPerSample:8, samplesPerPixel:4, hasAlpha:true, isPlanar:false, colorSpaceName:.deviceRGB, bitmapFormat:src.bitmapFormat, bytesPerRow:w*4, bitsPerPixel:32)!
for y in 0..<h { for x in 0..<w {
 memcpy(dst.bitmapData!+y*dst.bytesPerRow+x*4, src.bitmapData!+(y*2)*src.bytesPerRow+(x*2)*4, 4)
} }
try dst.representation(using:.png,properties:[:])!.write(to:folder.appendingPathComponent("sponge-9.png"))
