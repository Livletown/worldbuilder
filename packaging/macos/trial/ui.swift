// TEMPORARY: finds things in the app's window by their name, and plays the mouse and keys.
import Cocoa
let args = Array(CommandLine.arguments.dropFirst())
let src = CGEventSource(stateID: .hidSystemState)
func nap(_ s: Double) { Thread.sleep(forTimeInterval: s) }
func attr(_ e: AXUIElement, _ n: String) -> AnyObject? { var v: AnyObject?; AXUIElementCopyAttributeValue(e, n as CFString, &v); return v }
func frame(_ e: AXUIElement) -> CGRect {
  var p = CGPoint.zero, s = CGSize.zero
  if let v = attr(e, "AXPosition") { AXValueGetValue(v as! AXValue, .cgPoint, &p) }
  if let v = attr(e, "AXSize") { AXValueGetValue(v as! AXValue, .cgSize, &s) }
  return CGRect(origin: p, size: s)
}
func label(_ e: AXUIElement) -> String {
  ["AXTitle", "AXDescription", "AXValue"].compactMap { attr(e, $0) as? String }.filter { !$0.isEmpty }.first ?? "" }
func walk(_ e: AXUIElement, _ d: Int, _ f: (AXUIElement, Int) -> Void) {
  if d > 40 { return }; f(e, d)
  for c in (attr(e, "AXChildren") as? [AXUIElement]) ?? [] { walk(c, d + 1, f) } }
func windows() -> [AXUIElement] {
  guard let a = NSWorkspace.shared.runningApplications.first(where: { $0.localizedName == "Worldbuilder" }) else { print("NO APP"); exit(1) }
  return (attr(AXUIElementCreateApplication(a.processIdentifier), "AXWindows") as? [AXUIElement]) ?? [] }
func flags(_ s: String) -> CGEventFlags {
  var f: CGEventFlags = []
  if s.contains("cmd") { f.insert(.maskCommand) }; if s.contains("ctrl") { f.insert(.maskControl) }; if s.contains("shift") { f.insert(.maskShift) }
  return f }
func mouse(_ t: CGEventType, _ p: CGPoint, _ b: CGMouseButton = .left, _ f: CGEventFlags = [], _ n: Int64 = 1) {
  let e = CGEvent(mouseEventSource: src, mouseType: t, mouseCursorPosition: p, mouseButton: b)!
  e.flags = f; e.setIntegerValueField(.mouseEventClickState, value: n); e.post(tap: .cghidEventTap); nap(0.06) }
func pt(_ i: Int) -> CGPoint { CGPoint(x: Double(args[i])!, y: Double(args[i + 1])!) }
switch args[0] {
case "dump":
  for w in windows() { walk(w, 0) { e, d in let r = frame(e); let l = label(e)
    if !l.isEmpty { print("UI \(String(repeating: " ", count: d))\((attr(e, "AXRole") as? String) ?? "?") [\(l.prefix(70))] \(Int(r.midX)),\(Int(r.midY)) \(Int(r.width))x\(Int(r.height))") } } }
case "find":   // find <name> [which]
  var hits: [CGRect] = []
  for w in windows() { walk(w, 0) { e, _ in if label(e) == args[1] { let r = frame(e); if r.width > 0 { hits.append(r) } } } }
  let k = args.count > 2 ? Int(args[2])! : 0
  if k < hits.count { print("\(Int(hits[k].midX)) \(Int(hits[k].midY))") } else { FileHandle.standardError.write("NOT FOUND \(args[1])\n".data(using: .utf8)!); exit(1) }
case "click":  // click x y [keys]
  let p = pt(1), f = args.count > 3 ? flags(args[3]) : []
  mouse(.mouseMoved, p, .left, f); mouse(.leftMouseDown, p, .left, f); mouse(.leftMouseUp, p, .left, f)
case "right":
  let p = pt(1), f = args.count > 3 ? flags(args[3]) : []
  mouse(.mouseMoved, p, .left, f); mouse(.rightMouseDown, p, .right, f); mouse(.rightMouseUp, p, .right, f)
case "drag":   // drag x1 y1 x2 y2
  let a = pt(1), b = pt(3)
  mouse(.mouseMoved, a); mouse(.leftMouseDown, a); nap(0.15)
  for i in 1...20 { let t = Double(i) / 20; mouse(.leftMouseDragged, CGPoint(x: a.x + (b.x - a.x) * t, y: a.y + (b.y - a.y) * t)) }
  nap(0.3); mouse(.leftMouseUp, b)
case "wheel":  // wheel x y lines
  mouse(.mouseMoved, pt(1))
  for _ in 0..<4 { CGEvent(scrollWheelEvent2Source: src, units: .line, wheelCount: 1, wheel1: Int32(args[3])!, wheel2: 0, wheel3: 0)!.post(tap: .cghidEventTap); nap(0.1) }
case "key":    // key code [keys]
  for down in [true, false] { let e = CGEvent(keyboardEventSource: src, virtualKey: CGKeyCode(args[1])!, keyDown: down)!
    e.flags = args.count > 2 ? flags(args[2]) : []; e.post(tap: .cghidEventTap); nap(0.06) }
case "wins":   // every window on the screen, also those without a title bar
  let l = CGWindowListCopyWindowInfo([.optionOnScreenOnly], kCGNullWindowID) as! [[String: Any]]
  print(l.filter { ($0["kCGWindowOwnerName"] as? String) == "Worldbuilder" }.map { w -> String in let b = w["kCGWindowBounds"] as! [String: Any]; return "\(b["Width"]!)x\(b["Height"]!)" }.joined(separator: " "))
case "front":  // x y width height of the front window
  if let w = windows().first { let r = frame(w); print("\(Int(r.minX)) \(Int(r.minY)) \(Int(r.width)) \(Int(r.height))") }
case "close":  // the red button of the front window
  if let w = windows().first, let b = attr(w, "AXCloseButton") { AXUIElementPerformAction(b as! AXUIElement, "AXPress" as CFString) }
default: print("?")
}
