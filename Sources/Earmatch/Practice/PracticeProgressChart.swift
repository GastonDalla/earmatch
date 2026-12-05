import EarmatchCore
import SwiftUI

struct PracticeProgressChart: View {
    let overview: PracticeOverview
    @Binding var period: PracticeProgressPeriod
    var chartHeight: CGFloat = 52

    var body: some View {
        let periods = overview.progress(period)
        VStack(alignment: .leading, spacing: Spacing.small) {
            HStack(alignment: .center, spacing: Spacing.small) {
                PracticeLabel(text: PracticeStrings.progress)
                Spacer(minLength: Spacing.small)
                OptionPicker(title: PracticeStrings.progressPeriod,
                             options: PracticeProgressPeriod.allCases.map { (PracticeStrings.period($0), $0) },
                             explanation: PracticeStrings.periodExplanation,
                             selection: $period)
                    .frame(width: 176)
            }
            VStack(spacing: 10) {
                ProgressRow(title: PracticeStrings.phaseErrorAxis,
                            values: periods.map(\.medianPhaseErrorMilliseconds),
                            trend: PracticeStrings.trend,
                            drawing: .phaseError,
                            chartHeight: chartHeight)
                    .accessibilityElement(children: .ignore)
                    .accessibilityLabel(PracticeStrings.progressAccessibility(
                        periods.map { (label($0.day), $0.medianPhaseErrorMilliseconds) }, period: period))
                ProgressRow(title: PracticeStrings.timeToMatch,
                            values: periods.map(\.medianSecondsToMatch),
                            trend: PracticeStrings.durationTrend,
                            drawing: .timeToMatch,
                            chartHeight: chartHeight)
                    .accessibilityElement(children: .ignore)
                    .accessibilityLabel(PracticeStrings.matchProgressAccessibility(
                        periods.map { (label($0.day), $0.medianSecondsToMatch) }, period: period))
                HStack {
                    Text(periods.first.map { label($0.day) } ?? "")
                    Spacer()
                    Text(PracticeStrings.footer(period))
                    Spacer()
                    Text(periods.last.map { label($0.day) } ?? "")
                }
                .font(.system(size: 10.5))
                .foregroundStyle(WindowTheme.sectionText)
                .lineLimit(1)
                .minimumScaleFactor(0.8)
                .accessibilityHidden(true)
            }
            .padding(12)
            .surface(cornerRadius: 10, fill: WindowTheme.well, stroke: WindowTheme.hairline)
        }
    }

    private func label(_ date: Date) -> String {
        PracticeStrings.periodLabel(date, period: period)
    }
}

private struct ProgressRow: View {
    let title: String
    let values: [Double?]
    let trend: (Double, Double) -> String
    let drawing: PracticeProgressDrawing.Kind
    let chartHeight: CGFloat

    var body: some View {
        let measured = values.compactMap { $0 }
        VStack(spacing: 6) {
            HStack(alignment: .firstTextBaseline, spacing: Spacing.small) {
                Text(title)
                    .font(TypeScale.caption)
                    .foregroundStyle(WindowTheme.secondaryText)
                    .lineLimit(1)
                Spacer(minLength: Spacing.small)
                if let first = measured.first, let last = measured.last, measured.count > 1 {
                    Text(trend(first, last))
                        .font(TypeScale.status)
                        .monospacedDigit()
                        .foregroundStyle(last.rounded() < first.rounded() ? WindowTheme.accent : WindowTheme.secondaryText)
                        .lineLimit(1)
                        .minimumScaleFactor(0.85)
                }
            }
            Canvas { context, size in
                PracticeProgressDrawing(values: values, kind: drawing).draw(in: &context, size: size)
            }
            .frame(height: chartHeight)
        }
    }
}

private struct PracticeProgressDrawing {
    enum Kind {
        case phaseError
        case timeToMatch
    }

    static let minimumMatchChartSeconds = 10.0

    let values: [Double?]
    let kind: Kind

    func draw(in context: inout GraphicsContext, size: CGSize) {
        guard !values.isEmpty else { return }
        let floor = kind == .phaseError ? PracticeErrorMeter.inPhase * 2 : Self.minimumMatchChartSeconds
        let top = max(values.compactMap { $0 }.max() ?? 0, floor) * 1.1
        let slots = CGFloat(max(values.count, 7))
        let slot = size.width / slots
        let barWidth = min(slot * 0.62, 18)
        let origin = size.width - CGFloat(values.count) * slot
        func y(_ value: Double) -> CGFloat { size.height - CGFloat(value / top) * size.height }

        if kind == .phaseError {
            let threshold = y(PracticeErrorMeter.inPhase)
            var dashes = Path()
            dashes.move(to: CGPoint(x: 0, y: threshold))
            dashes.addLine(to: CGPoint(x: size.width, y: threshold))
            context.stroke(dashes, with: .color(WindowTheme.deck.opacity(0.45)), style: StrokeStyle(lineWidth: 1, dash: [3, 3]))
        }
        context.fill(Path(CGRect(x: 0, y: size.height - 1, width: size.width, height: 1)), with: .color(WindowTheme.hairline))

        for (index, value) in values.enumerated() {
            let centre = origin + (CGFloat(index) + 0.5) * slot
            guard let value else {
                context.fill(Path(ellipseIn: CGRect(x: centre - 2, y: size.height - 6, width: 4, height: 4)),
                             with: .color(WindowTheme.sectionText))
                continue
            }
            let height = max(size.height - y(value), 3)
            let bar = CGRect(x: centre - barWidth / 2, y: size.height - height, width: barWidth, height: height)
            context.fill(Path(roundedRect: bar, cornerRadius: 3), with: .color(colour(for: value, isLatest: index == values.count - 1)))
        }
    }

    private func colour(for value: Double, isLatest: Bool) -> Color {
        switch kind {
        case .phaseError:
            value <= PracticeErrorMeter.inPhase
                ? (isLatest ? WindowTheme.deck : WindowTheme.deck.opacity(0.55))
                : (isLatest ? WindowTheme.master : WindowTheme.masterDim)
        case .timeToMatch:
            isLatest ? WindowTheme.accent : WindowTheme.accent.opacity(0.45)
        }
    }
}
