//
//  SevenSegmentText.swift
//  LogClock
//

import SwiftUI

/// Draws digits and colons like an LCD, including the faint unlit segments.
/// The Windows app has the same geometry in SevenSegment.cs.
struct SevenSegmentText: View {

    let text: String
    var ink: Color

    var body: some View {
        Canvas { context, size in
            let bounds = Self.size(of: text)
            let scale = min(size.width / bounds.width, size.height / bounds.height)

            context.translateBy(
                x: (size.width - bounds.width * scale) / 2,
                y: (size.height - bounds.height * scale) / 2
            )
            context.scaleBy(x: scale, y: scale)

            for character in text {
                for segment in Self.segments(of: character) {
                    context.fill(
                        segment.path,
                        with: .color(segment.isLit ? ink : ink.opacity(0.06))
                    )
                }
                context.translateBy(x: Self.width(of: character) + Self.gap, y: 0)
            }
        }
    }

    // MARK: - Geometry

    private static let height: CGFloat = 18
    private static let gap: CGFloat = 2.4

    private struct Segment {
        let path: Path
        let isLit: Bool
    }

    /// Lit segments of 0-9, in the order of `bars`.
    private static let digits: [Character: String] = [
        "0": "abcdef", "1": "bc", "2": "abdeg", "3": "abcdg", "4": "bcfg",
        "5": "acdfg", "6": "acdefg", "7": "abc", "8": "abcdefg", "9": "abcdfg",
    ]

    /// Center lines of the segments in a 10 x 18 digit.
    private static let bars: [(name: Character, from: CGPoint, to: CGPoint)] = [
        ("a", CGPoint(x: 1, y: 1), CGPoint(x: 9, y: 1)),
        ("b", CGPoint(x: 9, y: 1), CGPoint(x: 9, y: 9)),
        ("c", CGPoint(x: 9, y: 9), CGPoint(x: 9, y: 17)),
        ("d", CGPoint(x: 1, y: 17), CGPoint(x: 9, y: 17)),
        ("e", CGPoint(x: 1, y: 9), CGPoint(x: 1, y: 17)),
        ("f", CGPoint(x: 1, y: 1), CGPoint(x: 1, y: 9)),
        ("g", CGPoint(x: 1, y: 9), CGPoint(x: 9, y: 9)),
    ]

    private static func width(of character: Character) -> CGFloat {
        character == ":" ? 2 : 10
    }

    private static func size(of text: String) -> CGSize {
        let width = text.reduce(-gap) { $0 + Self.width(of: $1) + gap }
        return CGSize(width: max(width, 1), height: height)
    }

    private static func segments(of character: Character) -> [Segment] {
        if character == ":" {
            return [5.0, 11.0].map {
                Segment(path: Path(CGRect(x: 0, y: $0, width: 2, height: 2)), isLit: true)
            }
        }

        let lit = digits[character] ?? ""
        return bars.map { Segment(path: bar(from: $0.from, to: $0.to), isLit: lit.contains($0.name)) }
    }

    /// A bar with pointed ends, slightly shorter than its center line.
    private static func bar(from: CGPoint, to: CGPoint) -> Path {
        let inset: CGFloat = 0.25
        let half: CGFloat = 1
        let isHorizontal = from.y == to.y

        func point(_ along: CGFloat, _ across: CGFloat) -> CGPoint {
            isHorizontal
                ? CGPoint(x: from.x + along, y: from.y + across)
                : CGPoint(x: from.x + across, y: from.y + along)
        }

        let length = isHorizontal ? to.x - from.x : to.y - from.y

        var path = Path()
        path.addLines([
            point(inset, 0),
            point(inset + half, -half),
            point(length - inset - half, -half),
            point(length - inset, 0),
            point(length - inset - half, half),
            point(inset + half, half),
        ])
        path.closeSubpath()
        return path
    }
}
