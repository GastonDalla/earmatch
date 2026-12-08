import Foundation

public struct WindowRenderShot: Equatable, Sendable {
    public static let scale: CGFloat = 2

    public static let all = [
        WindowRenderShot(fileName: "live.png", pane: .live, deckCount: 2),
        WindowRenderShot(fileName: "overlay.png", pane: .overlay, deckCount: 2),
        WindowRenderShot(fileName: "practice.png", pane: .practice, deckCount: 2),
        WindowRenderShot(fileName: "setup.png", pane: .setup, deckCount: 2),
        WindowRenderShot(fileName: "live-4deck.png", pane: .live, deckCount: 4),
        WindowRenderShot(fileName: "practice-random-tempo.png", pane: .practice, deckCount: 2, showsRandomTempo: true),
    ]

    public var fileName: String
    public var pane: MainWindowPane
    public var deckCount: Int
    public var showsRandomTempo: Bool

    public init(fileName: String, pane: MainWindowPane, deckCount: Int, showsRandomTempo: Bool = false) {
        self.fileName = fileName
        self.pane = pane
        self.deckCount = deckCount
        self.showsRandomTempo = showsRandomTempo
    }

    public var settings: OverlaySettings {
        var settings = WindowRenderSample.settings
        if showsRandomTempo {
            settings.isRandomTempoEnabled = true
            settings.progressPeriod = .weeks
        }
        return settings
    }
}
