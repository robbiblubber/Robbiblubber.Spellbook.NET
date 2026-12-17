// Dumps the accessibility tree of a process: axdump <pid> [max depth]
import ApplicationServices
import Foundation

let args = CommandLine.arguments
guard args.count > 1, let pid = Int32(args[1]) else { print("usage: axdump <pid> [depth]"); exit(1) }
let maxDepth = (args.count > 2) ? (Int(args[2]) ?? 14) : 14
print("trusted: \(AXIsProcessTrusted())")

var count = 0

func attr(_ e: AXUIElement, _ name: String) -> String? {
	var v: CFTypeRef?
	guard AXUIElementCopyAttributeValue(e, name as CFString, &v) == .success, let value = v else { return nil }
	if let s = value as? String { return s.isEmpty ? nil : s }
	if let n = value as? NSNumber { return n.stringValue }
	return nil
}

func dump(_ e: AXUIElement, _ depth: Int) {
	count += 1
	if count > 1500 { return }
	var parts: [String] = []
	for name in ["AXRole", "AXSubrole", "AXTitle", "AXDescription", "AXValue", "AXHelp", "AXEnabled", "AXFocused", "AXSelected", "AXExpanded", "AXDisclosureLevel"] {
		if let v = attr(e, name) { parts.append("\(name.dropFirst(2))=\(v.prefix(60))") }
	}
	var actions: CFArray?
	if AXUIElementCopyActionNames(e, &actions) == .success, let a = actions as? [String], !a.isEmpty { parts.append("actions=\(a.joined(separator: ","))") }
	print(String(repeating: "  ", count: depth) + parts.joined(separator: " "))
	if depth >= maxDepth { return }
	var children: CFTypeRef?
	if AXUIElementCopyAttributeValue(e, "AXChildren" as CFString, &children) == .success, let list = children as? [AXUIElement] {
		for c in list { dump(c, depth + 1) }
	}
}

let app = AXUIElementCreateApplication(pid)
var windows: CFTypeRef?
let r = AXUIElementCopyAttributeValue(app, "AXWindows" as CFString, &windows)
print("windows: \(r.rawValue)")
if let list = windows as? [AXUIElement] { for w in list { dump(w, 0) } }
