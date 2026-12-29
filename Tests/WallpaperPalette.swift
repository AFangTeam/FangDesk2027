import AppKit

// Offline fixture only. Same blue as the Windows review placeholder.
@MainActor func checkWallpaperPalette(_ dest: URL) throws {
  let scene = DesktopScene()
  let prior = DeskTheme.current
  let priorLook = Looks.current
  defer { scene.stop(); DeskTheme.current = prior; Looks.current = priorLook }
  Looks.current = Looks()
  let folder = dest.appendingPathComponent("Palette", isDirectory: true)
  try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
  let impostor = folder.appendingPathComponent(FocusArt.landscape)
  try snapshot(impostor, size: CGSize(width: 384, height: 216)) {
    NSColor(srgbRed: 36.0 / 255, green: 48.0 / 255, blue: 68.0 / 255, alpha: 1).setFill()
    NSRect(x: 0, y: 0, width: 384, height: 216).fill()
  }
  let duplicate = folder.appendingPathComponent("renamed.jpg")
  try FileManager.default.copyItem(
    at: resource("simon-berger-twukN12EN7c-unsplash", "jpg"), to: duplicate)
  assertDesk("verify actual landscape across filenames",
    !FocusArt.isLandscape(impostor) && FocusArt.isLandscape(duplicate))
  func coolPaper() -> Bool {
    let wash = DeskTheme.current.paper[1]
    return (wash & 255) > ((wash >> 16) & 255)
  }
  for version in [1, 2] {
    let plan = DeskPlan(version: version, mode: .create, wallpaper: .keep)
    scene.sampleWallpaper = impostor
    let composition = scene.refresh(plan, obstacles: [])
    assertDesk("v\(version) create + keep samples blue regardless of name",
      scene.widgetPaletteSource == "wallpaper" && composition?.analyzed == true
        && coolPaper() && [Item.months, .hour, .progress, .wishes].allSatisfy { Looks.style($0) != nil })
    scene.sampleWallpaper = folder.appendingPathComponent("missing.jpg")
    _ = scene.refresh(plan, obstacles: [])
    assertDesk("v\(version) unreadable wallpaper is an explicit fallback",
      scene.widgetPaletteSource == "fallback" && coolPaper())
  }
  for changed in [false, true] {
    var plan = DeskPlan(version: 2, mode: .classic, wallpaper: .mountain, minutes: 25)
    var state = NativeState()
    state.retainPicture(&plan, changed: changed)
    assertDesk("retain native picture without claiming an applied mountain",
      plan.wallpaper == .keep && state.retainedMountainRequest && !state.wallpaperOK
        && state.wallpaper == (changed ? "changed" : "preserved"))
    for image in [impostor, folder.appendingPathComponent("missing.jpg")] {
      scene.sampleWallpaper = image
      let recovered = scene.refresh(plan, obstacles: [], recoverSun: state.retainedMountainRequest)
      assertDesk("recover a sun over a quiet or unavailable wallpaper",
        recovered?.motif == .sun && recovered?.ridge == false && plan.minutes == 25
          && scene.widgetPaletteSource == "classic" && DeskTheme.current == .original)
    }
    plan.motif = .glint
    let custom = scene.refresh(plan, obstacles: [], recoverSun: true)
    assertDesk("do not override an explicit mark", custom?.motif == .glint)
    plan.motif = nil
    let ordinary = scene.refresh(plan, obstacles: [])
    assertDesk("explicit keep has no mountain request", ordinary?.motif == .glint)
    let wall = Box(x: 0, y: 0, width: 1440, height: 900)
    let blocked = Composition.build(size: wall.size, plan: plan, original: false,
      sample: nil, obstacles: [wall], recoverSun: true)
    assertDesk("no forced sun through obstructions", blocked.motif != .sun)
    plan.wallpaper = .image
    state.retainPicture(&plan, changed: false)
    assertDesk("failed custom wallpaper stays independent", !state.retainedMountainRequest)
  }
  let reference = DeskPlan(version: 2, mode: .classic, wallpaper: .keep)
  let size = CGSize(width: 960, height: 540)
  var quiet = SkySample(impostor, canvas: size)!
  let ordinary = Composition.build(size: size, plan: reference, original: false, sample: quiet)
  let sun = Composition.build(size: size, plan: reference, original: false, sample: quiet, recoverSun: true)
  assertDesk("same quiet surface accepts a recovered sun", sun.motif == .sun && ordinary.motif != .sun)
  try paintSky(folder.appendingPathComponent("kept.jpg"), impostor, size, reference, ordinary)
  try paintSky(folder.appendingPathComponent("recovered.jpg"), impostor, size, reference, sun)
  quiet.faces = [Box(x: 0.42, y: 0.15, width: 0.16, height: 0.48)]
  let protected = Composition.build(size: size, plan: reference, original: false, sample: quiet, recoverSun: true)
  assertDesk("keep faces clear during recovery", protected.motif == .glint)
  quiet.faces = []
  quiet.hasBrightSource = true
  let lit = Composition.build(size: size, plan: reference, original: false, sample: quiet, recoverSun: true)
  assertDesk("avoid a duplicate bright sun", lit.motif != .sun)
  _ = scene.refresh(DeskPlan(version: 2, mode: .classic, wallpaper: .mountain), obstacles: [])
  assertDesk("classic mountains remain original",
    scene.widgetPaletteSource == "mountain" && DeskTheme.current == .original)
}
