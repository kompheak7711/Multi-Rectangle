/// WideTwelfthCalculation.swift

import Foundation

/// Twelfths laid out as 6 columns by 2 rows on a landscape display: six on top,
/// six on the bottom, each one column of Sixths Vertical wide and half the
/// screen tall. On a portrait display the grid rotates to 2 columns by 6 rows.
/// Index 0-5 is the top row left to right, 6-11 the bottom row.
class WideTwelfthCalculation: WindowCalculation, OrientationAware {

    private let baseIndex: Int

    init(index: Int) {
        baseIndex = index
    }

    override func calculateRect(_ params: RectCalculationParameters) -> RectResult {
        let index = resolvedIndex(params)
        if index == baseIndex {
            return orientationBasedRect(params.visibleFrameOfScreen)
        }
        return WideTwelfthCalculation(index: index).orientationBasedRect(params.visibleFrameOfScreen)
    }

    private var row: Int { baseIndex / 6 }
    private var column: Int { baseIndex % 6 }

    func landscapeRect(_ visibleFrameOfScreen: CGRect) -> RectResult {
        let rect = cellRect(visibleFrameOfScreen, columns: 6, rows: 2, column: column, row: row)
        return RectResult(rect, subAction: landscapeSubAction)
    }

    func portraitRect(_ visibleFrameOfScreen: CGRect) -> RectResult {
        let rect = cellRect(visibleFrameOfScreen, columns: 2, rows: 6, column: row, row: column)
        return RectResult(rect, subAction: portraitSubAction)
    }

    /// Row 0 is the top row. Boundaries use floor so the cells tile exactly.
    private func cellRect(_ frame: CGRect, columns: Int, rows: Int, column: Int, row: Int) -> CGRect {
        let left = floor(frame.width * CGFloat(column) / CGFloat(columns))
        let right = floor(frame.width * CGFloat(column + 1) / CGFloat(columns))
        let topOffset = floor(frame.height * CGFloat(row) / CGFloat(rows))
        let bottomOffset = floor(frame.height * CGFloat(row + 1) / CGFloat(rows))
        return CGRect(x: frame.minX + left,
                      y: frame.maxY - bottomOffset,
                      width: right - left,
                      height: bottomOffset - topOffset)
    }

    private func resolvedIndex(_ params: RectCalculationParameters) -> Int {
        guard Defaults.subsequentExecutionMode.value != .none,
              let lastAction = params.lastAction,
              lastAction.action == params.action,
              let previousIndex = lastAction.subAction?.wideTwelfthIndex
        else {
            return baseIndex
        }

        switch params.action {
        case .topFirstTwelfth:
            return (previousIndex + 1) % 12
        case .bottomLastTwelfth:
            return (previousIndex + 11) % 12
        default:
            return baseIndex
        }
    }

    private var landscapeSubAction: SubWindowAction {
        switch baseIndex {
        case 0: return .topFirstTwelfthLandscape
        case 1: return .topSecondTwelfthLandscape
        case 2: return .topThirdTwelfthLandscape
        case 3: return .topFourthTwelfthLandscape
        case 4: return .topFifthTwelfthLandscape
        case 5: return .topLastTwelfthLandscape
        case 6: return .bottomFirstTwelfthLandscape
        case 7: return .bottomSecondTwelfthLandscape
        case 8: return .bottomThirdTwelfthLandscape
        case 9: return .bottomFourthTwelfthLandscape
        case 10: return .bottomFifthTwelfthLandscape
        default: return .bottomLastTwelfthLandscape
        }
    }

    private var portraitSubAction: SubWindowAction {
        switch baseIndex {
        case 0: return .topFirstTwelfthPortrait
        case 1: return .topSecondTwelfthPortrait
        case 2: return .topThirdTwelfthPortrait
        case 3: return .topFourthTwelfthPortrait
        case 4: return .topFifthTwelfthPortrait
        case 5: return .topLastTwelfthPortrait
        case 6: return .bottomFirstTwelfthPortrait
        case 7: return .bottomSecondTwelfthPortrait
        case 8: return .bottomThirdTwelfthPortrait
        case 9: return .bottomFourthTwelfthPortrait
        case 10: return .bottomFifthTwelfthPortrait
        default: return .bottomLastTwelfthPortrait
        }
    }
}

private extension SubWindowAction {
    var wideTwelfthIndex: Int? {
        switch self {
        case .topFirstTwelfthLandscape, .topFirstTwelfthPortrait: return 0
        case .topSecondTwelfthLandscape, .topSecondTwelfthPortrait: return 1
        case .topThirdTwelfthLandscape, .topThirdTwelfthPortrait: return 2
        case .topFourthTwelfthLandscape, .topFourthTwelfthPortrait: return 3
        case .topFifthTwelfthLandscape, .topFifthTwelfthPortrait: return 4
        case .topLastTwelfthLandscape, .topLastTwelfthPortrait: return 5
        case .bottomFirstTwelfthLandscape, .bottomFirstTwelfthPortrait: return 6
        case .bottomSecondTwelfthLandscape, .bottomSecondTwelfthPortrait: return 7
        case .bottomThirdTwelfthLandscape, .bottomThirdTwelfthPortrait: return 8
        case .bottomFourthTwelfthLandscape, .bottomFourthTwelfthPortrait: return 9
        case .bottomFifthTwelfthLandscape, .bottomFifthTwelfthPortrait: return 10
        case .bottomLastTwelfthLandscape, .bottomLastTwelfthPortrait: return 11
        default: return nil
        }
    }
}
