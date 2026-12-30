//
//  CopyFormat.swift
//  LogClock
//

import Foundation

/// Puts the user's own text around the copied time, for example
/// "#time {time} #comment". The other apps have the same rules in CopyFormat.cs.
enum CopyFormat {

    static let placeholder = "{time}"
    static let settingsKey = "copyFormat"
    static let isOnSettingsKey = "useCopyFormat"

    static func apply(_ format: String, to time: String) -> String {
        guard !format.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty else {
            return time
        }

        guard format.range(of: placeholder, options: .caseInsensitive) != nil else {
            // Never leave the time out.
            let end = format.lastIndex { !$0.isWhitespace }!
            return "\(format[...end]) \(time)"
        }

        return format.replacingOccurrences(of: placeholder, with: time, options: .caseInsensitive)
    }
}
