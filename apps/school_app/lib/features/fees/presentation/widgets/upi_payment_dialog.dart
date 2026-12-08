import 'package:design_system/design_system.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

class UpiPaymentDialog extends StatelessWidget {
  final Map<String, dynamic> invoice;
  final String upiUri;
  final String merchantRef;
  final double amount;
  final VoidCallback? onSimulateSuccess;

  const UpiPaymentDialog({
    super.key,
    required this.invoice,
    required this.upiUri,
    required this.merchantRef,
    required this.amount,
    this.onSimulateSuccess,
  });

  static void show({
    required BuildContext context,
    required Map<String, dynamic> invoice,
    required String upiUri,
    required String merchantRef,
    required double amount,
    VoidCallback? onSimulateSuccess,
  }) {
    showDialog(
      context: context,
      builder: (_) => UpiPaymentDialog(
        invoice: invoice,
        upiUri: upiUri,
        merchantRef: merchantRef,
        amount: amount,
        onSimulateSuccess: onSimulateSuccess,
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      title: Text('UPI Intent • ${invoice['invoiceNumber']}'),
      content: SizedBox(
        width: 380,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text('Student: ${invoice['studentName']} (${invoice['className']})', style: AppTypography.titleSmall),
            const SizedBox(height: 12),
            Container(
              padding: const EdgeInsets.all(12),
              decoration: BoxDecoration(
                color: context.surfaceColor,
                borderRadius: BorderRadius.circular(8),
                border: Border.all(color: context.borderColor),
              ),
              child: Row(
                children: [
                  Expanded(
                    child: Text(
                      upiUri,
                      style: AppTypography.bodySmall.copyWith(fontFamily: 'monospace', fontSize: 11),
                      maxLines: 3,
                      overflow: TextOverflow.ellipsis,
                    ),
                  ),
                  IconButton(
                    tooltip: 'Copy UPI URI',
                    icon: const Icon(Icons.copy, size: 18),
                    onPressed: () {
                      Clipboard.setData(ClipboardData(text: upiUri));
                      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('UPI Intent URL copied')));
                    },
                  ),
                ],
              ),
            ),
            const SizedBox(height: 16),
            Container(
              padding: const EdgeInsets.all(12),
              decoration: BoxDecoration(
                color: AppColors.primary.withValues(alpha: 0.08),
                borderRadius: BorderRadius.circular(8),
              ),
              child: Row(
                mainAxisAlignment: MainAxisAlignment.spaceBetween,
                children: [
                  Text('Amount to Pay:', style: AppTypography.titleSmall),
                  Text('₹ ${amount.toStringAsFixed(2)}', style: AppTypography.titleLarge.copyWith(color: AppColors.primary)),
                ],
              ),
            ),
            const SizedBox(height: 12),
            Text('Ref: $merchantRef', style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor)),
          ],
        ),
      ),
      actions: [
        TextButton(onPressed: () => Navigator.pop(context), child: const Text('Close')),
        if (kDebugMode && onSimulateSuccess != null)
          FilledButton.icon(
            icon: const Icon(Icons.check_circle_outline, size: 16),
            label: const Text('Simulate Webhook Success'),
            onPressed: () {
              Navigator.pop(context);
              onSimulateSuccess!();
            },
          ),
      ],
    );
  }
}
