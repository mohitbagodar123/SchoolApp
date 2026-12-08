import 'dart:math' as math;
import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import '../../models/financial_growth_models.dart';

class ProfitGrowthChart extends StatefulWidget {
  final List<MonthlyCashflowPoint> series;
  final bool isHindi;

  const ProfitGrowthChart({
    super.key,
    required this.series,
    this.isHindi = false,
  });

  @override
  State<ProfitGrowthChart> createState() => _ProfitGrowthChartState();
}

class _ProfitGrowthChartState extends State<ProfitGrowthChart> {
  int? _selectedIndex;

  @override
  void didUpdateWidget(covariant ProfitGrowthChart oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (_selectedIndex != null && _selectedIndex! >= widget.series.length) {
      _selectedIndex = null;
    }
  }

  String _formatInr(double value) {
    final neg = value < 0;
    final absVal = value.abs();
    final formatted = absVal >= 100000
        ? '${(absVal / 100000).toStringAsFixed(2)}L'
        : absVal >= 1000
            ? '${(absVal / 1000).toStringAsFixed(1)}K'
            : absVal.toStringAsFixed(0);
    return '${neg ? '-' : ''}₹$formatted';
  }

  @override
  Widget build(BuildContext context) {
    if (widget.series.isEmpty) {
      return SizedBox(
        height: 220,
        child: Center(
          child: Text(
            widget.isHindi ? 'कोई वित्तीय डेटा उपलब्ध नहीं है।' : 'No financial data available for this period.',
            style: AppTypography.bodyMedium.copyWith(color: context.textSecondaryColor),
          ),
        ),
      );
    }

    final selected = _selectedIndex != null
        ? widget.series[_selectedIndex!]
        : widget.series.last;

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        // Legend & Selected Month Summary Strip
        Wrap(
          spacing: 16,
          runSpacing: 8,
          alignment: WrapAlignment.spaceBetween,
          crossAxisAlignment: WrapCrossAlignment.center,
          children: [
            Wrap(
              spacing: 14,
              runSpacing: 6,
              children: [
                _LegendDot(
                  color: AppColors.success,
                  label: widget.isHindi ? 'शुल्क संग्रह' : 'Fee Collected',
                ),
                _LegendDot(
                  color: AppColors.warning,
                  label: widget.isHindi ? 'वेतन + खर्च' : 'Salaries + Expenses',
                ),
                _LegendDot(
                  color: AppColors.primary,
                  label: widget.isHindi ? 'शुद्ध लाभ' : 'Net Profit',
                  isLine: true,
                ),
              ],
            ),
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 5),
              decoration: BoxDecoration(
                color: context.backgroundColor,
                borderRadius: BorderRadius.circular(8),
                border: Border.all(color: context.borderColor),
              ),
              child: Text(
                '${selected.label}:  Fee ${_formatInr(selected.feeCollected)}  •  Out ${_formatInr(selected.totalOutflow)}  •  Net ${_formatInr(selected.netProfit)}',
                style: AppTypography.bodySmall.copyWith(
                  fontWeight: FontWeight.w600,
                  color: selected.netProfit >= 0 ? AppColors.success : AppColors.error,
                ),
              ),
            ),
          ],
        ),
        const SizedBox(height: 14),
        SizedBox(
          height: 230,
          child: LayoutBuilder(
            builder: (context, constraints) {
              return GestureDetector(
                onTapDown: (details) {
                  final leftPad = 48.0;
                  final usableWidth = constraints.maxWidth - leftPad - 12;
                  if (usableWidth <= 0) return;
                  final dx = details.localPosition.dx - leftPad;
                  if (dx < 0 || dx > usableWidth) return;
                  final idx = (dx / (usableWidth / widget.series.length))
                      .floor()
                      .clamp(0, widget.series.length - 1);
                  setState(() => _selectedIndex = idx);
                },
                child: CustomPaint(
                  size: Size(constraints.maxWidth, 230),
                  painter: _ProfitChartPainter(
                    series: widget.series,
                    selectedIndex: _selectedIndex ?? (widget.series.length - 1),
                    formatLabel: _formatInr,
                    borderColor: context.borderColor,
                    textSecondaryColor: context.textSecondaryColor,
                  ),
                ),
              );
            },
          ),
        ),
      ],
    );
  }
}

class _LegendDot extends StatelessWidget {
  final Color color;
  final String label;
  final bool isLine;

  const _LegendDot({
    required this.color,
    required this.label,
    this.isLine = false,
  });

  @override
  Widget build(BuildContext context) {
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Container(
          width: isLine ? 14 : 10,
          height: isLine ? 3 : 10,
          decoration: BoxDecoration(
            color: color,
            borderRadius: BorderRadius.circular(isLine ? 2 : 3),
          ),
        ),
        const SizedBox(width: 6),
        Text(label, style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor)),
      ],
    );
  }
}

class _ProfitChartPainter extends CustomPainter {
  final List<MonthlyCashflowPoint> series;
  final int selectedIndex;
  final String Function(double) formatLabel;
  final Color borderColor;
  final Color textSecondaryColor;

  _ProfitChartPainter({
    required this.series,
    required this.selectedIndex,
    required this.formatLabel,
    required this.borderColor,
    required this.textSecondaryColor,
  });

  @override
  void paint(Canvas canvas, Size size) {
    const double leftPad = 48;
    const double rightPad = 12;
    const double topPad = 14;
    const double bottomPad = 28;

    final chartWidth = size.width - leftPad - rightPad;
    final chartHeight = size.height - topPad - bottomPad;
    if (chartWidth <= 0 || chartHeight <= 0 || series.isEmpty) return;

    double maxVal = 1000;
    double minVal = 0;
    for (final pt in series) {
      maxVal = math.max(maxVal, math.max(pt.feeCollected, pt.totalOutflow));
      minVal = math.min(minVal, pt.netProfit);
    }
    maxVal *= 1.12;
    final range = math.max(1.0, maxVal - minVal);

    double yFor(double v) => topPad + chartHeight * (1 - (v - minVal) / range);

    final gridPaint = Paint()
      ..color = borderColor
      ..strokeWidth = 1;

    // Horizontal grid lines (4 steps)
    for (int i = 0; i <= 3; i++) {
      final val = minVal + (range * i / 3);
      final y = yFor(val);
      canvas.drawLine(Offset(leftPad, y), Offset(size.width - rightPad, y), gridPaint);
      final tp = TextPainter(
        text: TextSpan(
          text: formatLabel(val),
          style: TextStyle(fontSize: 10, color: textSecondaryColor),
        ),
        textDirection: TextDirection.ltr,
      )..layout();
      tp.paint(canvas, Offset(leftPad - tp.width - 6, y - tp.height / 2));
    }

    final zeroY = yFor(0);
    final zeroPaint = Paint()
      ..color = AppColors.textMuted
      ..strokeWidth = 1.2;
    canvas.drawLine(Offset(leftPad, zeroY), Offset(size.width - rightPad, zeroY), zeroPaint);

    final groupWidth = chartWidth / series.length;
    final barWidth = math.min(18.0, math.max(6.0, groupWidth * 0.26));

    final feePaint = Paint()..color = AppColors.success;
    final outPaint = Paint()..color = AppColors.warning;
    final highlightPaint = Paint()..color = AppColors.primary.withValues(alpha: 0.08);
    final profitLinePaint = Paint()
      ..color = AppColors.primary
      ..strokeWidth = 2.4
      ..style = PaintingStyle.stroke;
    final profitDotPaint = Paint()..color = AppColors.primary;

    final profitPath = Path();

    for (int i = 0; i < series.length; i++) {
      final pt = series[i];
      final centerX = leftPad + groupWidth * (i + 0.5);

      if (i == selectedIndex) {
        canvas.drawRRect(
          RRect.fromRectAndRadius(
            Rect.fromLTWH(leftPad + groupWidth * i + 2, topPad, groupWidth - 4, chartHeight),
            const Radius.circular(6),
          ),
          highlightPaint,
        );
      }

      // Fee bar (left)
      final feeTop = yFor(pt.feeCollected);
      canvas.drawRRect(
        RRect.fromRectAndRadius(
          Rect.fromLTRB(centerX - barWidth - 2, feeTop, centerX - 2, zeroY),
          const Radius.circular(3),
        ),
        feePaint,
      );

      // Outflow bar (right)
      final outTop = yFor(pt.totalOutflow);
      canvas.drawRRect(
        RRect.fromRectAndRadius(
          Rect.fromLTRB(centerX + 2, outTop, centerX + barWidth + 2, zeroY),
          const Radius.circular(3),
        ),
        outPaint,
      );

      // Profit trend line point
      final profitY = yFor(pt.netProfit);
      if (i == 0) {
        profitPath.moveTo(centerX, profitY);
      } else {
        profitPath.lineTo(centerX, profitY);
      }

      // X-axis label (skip every other label on 12m narrow screens)
      final showLabel = series.length <= 7 || i % 2 == 0 || i == series.length - 1;
      if (showLabel) {
        final tp = TextPainter(
          text: TextSpan(
            text: pt.label,
            style: TextStyle(
              fontSize: 10,
              fontWeight: i == selectedIndex ? FontWeight.bold : FontWeight.normal,
              color: i == selectedIndex ? AppColors.primary : textSecondaryColor,
            ),
          ),
          textDirection: TextDirection.ltr,
        )..layout();
        tp.paint(canvas, Offset(centerX - tp.width / 2, topPad + chartHeight + 6));
      }
    }

    canvas.drawPath(profitPath, profitLinePaint);

    for (int i = 0; i < series.length; i++) {
      final pt = series[i];
      final centerX = leftPad + groupWidth * (i + 0.5);
      final profitY = yFor(pt.netProfit);
      canvas.drawCircle(Offset(centerX, profitY), i == selectedIndex ? 5.0 : 3.5, profitDotPaint);
    }
  }

  @override
  bool shouldRepaint(covariant _ProfitChartPainter oldDelegate) {
    return oldDelegate.series != series || oldDelegate.selectedIndex != selectedIndex;
  }
}
