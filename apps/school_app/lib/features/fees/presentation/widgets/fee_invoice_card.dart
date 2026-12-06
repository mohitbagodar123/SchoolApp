import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import '../../../../core/widgets/profile_avatar.dart';

class FeeInvoiceCard extends StatelessWidget {
  final Map<String, dynamic> invoice;
  final bool canManage;
  final bool canPayViaUpi;
  final VoidCallback onPayViaUpi;
  final VoidCallback onRecordCounterPayment;
  final void Function(String paymentId, String receiptNumber) onDownloadReceipt;
  final void Function(String paymentId, String receiptNumber)? onPreviewReceipt;

  const FeeInvoiceCard({
    super.key,
    required this.invoice,
    required this.canManage,
    this.canPayViaUpi = false,
    required this.onPayViaUpi,
    required this.onRecordCounterPayment,
    required this.onDownloadReceipt,
    this.onPreviewReceipt,
  });

  Color _getStatusColor(String status) {
    switch (status.toLowerCase()) {
      case 'paid':
        return AppColors.success;
      case 'partial':
        return AppColors.primary;
      case 'overdue':
        return AppColors.error;
      default:
        return AppColors.warning;
    }
  }

  @override
  Widget build(BuildContext context) {
    final status = (invoice['status'] ?? 'Pending').toString();
    final statusColor = _getStatusColor(status);
    final net = (invoice['netAmount'] as num?)?.toDouble() ?? 0.0;
    final paid = (invoice['paidAmount'] as num?)?.toDouble() ?? 0.0;
    final balance = (invoice['balanceAmount'] as num?)?.toDouble() ?? 0.0;
    final payments = (invoice['payments'] as List<dynamic>? ?? []);

    return Card(
      elevation: 0,
      margin: const EdgeInsets.only(bottom: 12),
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(16),
        side: const BorderSide(color: AppColors.border),
      ),
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            // Top Row: Student Name, Class Badge, Status Badge
            Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                ProfileAvatar(
                  resolvedPhotoUrl: null,
                  fallbackText: ProfileAvatar.initialsFromName(invoice['studentName']?.toString() ?? 'Student'),
                  radius: 20,
                ),
                const SizedBox(width: 12),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        children: [
                          Flexible(
                            child: Text(
                              invoice['studentName']?.toString() ?? 'Student',
                              style: AppTypography.titleMedium.copyWith(fontWeight: FontWeight.bold),
                              overflow: TextOverflow.ellipsis,
                            ),
                          ),
                          const SizedBox(width: 8),
                          Container(
                            padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                            decoration: BoxDecoration(
                              color: AppColors.primary.withOpacity(0.08),
                              borderRadius: BorderRadius.circular(6),
                            ),
                            child: Text(
                              invoice['className']?.toString() ?? 'Class',
                              style: AppTypography.bodySmall.copyWith(
                                color: AppColors.primary,
                                fontWeight: FontWeight.bold,
                                fontSize: 11,
                              ),
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 2),
                      Text(
                        'Adm: ${invoice['admissionNumber'] ?? '-'} • Inv: ${invoice['invoiceNumber']}',
                        style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary, fontSize: 11),
                      ),
                    ],
                  ),
                ),
                Container(
                  padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                  decoration: BoxDecoration(
                    color: statusColor.withOpacity(0.12),
                    borderRadius: BorderRadius.circular(12),
                    border: Border.all(color: statusColor.withOpacity(0.5)),
                  ),
                  child: Text(
                    status.toUpperCase(),
                    style: TextStyle(
                      color: statusColor,
                      fontWeight: FontWeight.bold,
                      fontSize: 11,
                    ),
                  ),
                ),
              ],
            ),
            const SizedBox(height: 14),

            // Financial Breakdown Row
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
              decoration: BoxDecoration(
                color: AppColors.surface,
                borderRadius: BorderRadius.circular(10),
                border: Border.all(color: AppColors.border),
              ),
              child: Row(
                mainAxisAlignment: MainAxisAlignment.spaceBetween,
                children: [
                  Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      const Text('Month', style: TextStyle(color: AppColors.textSecondary, fontSize: 11)),
                      Text(invoice['termName']?.toString() ?? 'Monthly', style: AppTypography.titleSmall),
                    ],
                  ),
                  Column(
                    crossAxisAlignment: CrossAxisAlignment.center,
                    children: [
                      const Text('Net Billed', style: TextStyle(color: AppColors.textSecondary, fontSize: 11)),
                      Text('₹ ${net.toStringAsFixed(0)}', style: AppTypography.titleSmall),
                    ],
                  ),
                  Column(
                    crossAxisAlignment: CrossAxisAlignment.center,
                    children: [
                      const Text('Paid', style: TextStyle(color: AppColors.textSecondary, fontSize: 11)),
                      Text('₹ ${paid.toStringAsFixed(0)}', style: AppTypography.titleSmall.copyWith(color: AppColors.success)),
                    ],
                  ),
                  Column(
                    crossAxisAlignment: CrossAxisAlignment.end,
                    children: [
                      const Text('Balance Due', style: TextStyle(color: AppColors.textSecondary, fontSize: 11)),
                      Text(
                        '₹ ${balance.toStringAsFixed(0)}',
                        style: AppTypography.titleMedium.copyWith(
                          fontWeight: FontWeight.bold,
                          color: balance > 0 ? AppColors.error : AppColors.success,
                        ),
                      ),
                    ],
                  ),
                ],
              ),
            ),
            const SizedBox(height: 12),

            // Itemized line heads
            if ((invoice['lineItems'] as List<dynamic>? ?? []).isNotEmpty)
              Wrap(
                spacing: 8,
                runSpacing: 4,
                children: (invoice['lineItems'] as List<dynamic>).map((item) {
                  return Container(
                    padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
                    decoration: BoxDecoration(
                      color: AppColors.background,
                      borderRadius: BorderRadius.circular(6),
                      border: Border.all(color: AppColors.border),
                    ),
                    child: Text(
                      '${item['headName']}: ₹ ${((item['amount'] as num?) ?? 0).toStringAsFixed(0)}',
                      style: AppTypography.bodySmall.copyWith(fontSize: 11),
                    ),
                  );
                }).toList(),
              ),

            const SizedBox(height: 12),

            // Action Buttons
            Wrap(
              spacing: 8,
              runSpacing: 8,
              crossAxisAlignment: WrapCrossAlignment.center,
              children: [
                if (balance > 0) ...[
                  if (canPayViaUpi)
                    FilledButton.icon(
                      icon: const Icon(Icons.qr_code, size: 16),
                      label: const Text('Pay via UPI'),
                      onPressed: onPayViaUpi,
                    ),
                  if (canManage)
                    OutlinedButton.icon(
                      icon: const Icon(Icons.point_of_sale, size: 16),
                      label: const Text('Record Counter Payment'),
                      onPressed: onRecordCounterPayment,
                    ),
                ] else
                  Row(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      const Icon(Icons.check_circle, size: 18, color: AppColors.success),
                      const SizedBox(width: 6),
                      Text('Fees fully settled', style: AppTypography.bodySmall.copyWith(color: AppColors.success)),
                    ],
                  ),
                if (payments.isNotEmpty) ...[
                  if (onPreviewReceipt != null)
                    OutlinedButton.icon(
                      icon: const Icon(Icons.visibility_outlined, size: 16),
                      label: const Text('Preview'),
                      onPressed: () {
                        final latestPayment = payments.last as Map<String, dynamic>;
                        final paymentId = latestPayment['id']?.toString() ?? '';
                        final receiptNo = latestPayment['receiptNumber']?.toString() ?? 'Receipt';
                        onPreviewReceipt!(paymentId, receiptNo);
                      },
                    ),
                  OutlinedButton.icon(
                    icon: const Icon(Icons.receipt_long, size: 16),
                    label: const Text('Receipt PDF'),
                    onPressed: () {
                      final latestPayment = payments.last as Map<String, dynamic>;
                      final paymentId = latestPayment['id']?.toString() ?? '';
                      final receiptNo = latestPayment['receiptNumber']?.toString() ?? 'Receipt';
                      onDownloadReceipt(paymentId, receiptNo);
                    },
                  ),
                ],
              ],
            ),
          ],
        ),
      ),
    );
  }
}
