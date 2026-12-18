import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import '../../../../core/widgets/profile_avatar.dart';

class FeeInvoiceCard extends StatelessWidget {
  final Map<String, dynamic> invoice;
  final bool canManage;
  final bool canPayViaUpi;
  final VoidCallback onPayViaUpi;
  final void Function(Map<String, dynamic> pendingPayment)? onResumeUpi;
  final VoidCallback onRecordCounterPayment;
  final void Function(String paymentId, String receiptNumber) onDownloadReceipt;
  final void Function(String paymentId, String receiptNumber)? onPreviewReceipt;

  const FeeInvoiceCard({
    super.key,
    required this.invoice,
    required this.canManage,
    this.canPayViaUpi = false,
    required this.onPayViaUpi,
    this.onResumeUpi,
    required this.onRecordCounterPayment,
    required this.onDownloadReceipt,
    this.onPreviewReceipt,
  });

  Color _getStatusColor(BuildContext context, String status) {
    switch (status.toLowerCase()) {
      case 'paid':
        return context.isDarkMode ? const Color(0xFF34D399) : AppColors.success;
      case 'partial':
        return context.primaryColor;
      case 'overdue':
        return context.isDarkMode ? const Color(0xFFF87171) : AppColors.error;
      default:
        return context.isDarkMode ? const Color(0xFFFBBF24) : AppColors.warning;
    }
  }

  @override
  Widget build(BuildContext context) {
    final status = (invoice['status'] ?? 'Pending').toString();
    final statusColor = _getStatusColor(context, status);
    final primaryColor = context.primaryColor;
    final net = (invoice['netAmount'] as num?)?.toDouble() ?? 0.0;
    final paid = (invoice['paidAmount'] as num?)?.toDouble() ?? 0.0;
    final balance = (invoice['balanceAmount'] as num?)?.toDouble() ?? 0.0;
    final payments = (invoice['payments'] as List<dynamic>? ?? [])
        .whereType<Map<String, dynamic>>()
        .toList();
    final succeededPayments = payments
        .where((p) => (p['status'] ?? '').toString().toLowerCase() == 'succeeded')
        .toList();
    final pendingVerificationUpi = payments.cast<Map<String, dynamic>?>().firstWhere(
          (p) =>
              (p!['method'] ?? '').toString().toLowerCase() == 'upiintent' &&
              (p['status'] ?? '').toString().toLowerCase() == 'pendingverification',
          orElse: () => null,
        );
    final pendingUpi = payments.cast<Map<String, dynamic>?>().firstWhere(
          (p) =>
              (p!['method'] ?? '').toString().toLowerCase() == 'upiintent' &&
              (p['status'] ?? '').toString().toLowerCase() == 'pending',
          orElse: () => null,
        );
    final latestRejectedUpi = payments.cast<Map<String, dynamic>?>().firstWhere(
          (p) =>
              (p!['method'] ?? '').toString().toLowerCase() == 'upiintent' &&
              (p['status'] ?? '').toString().toLowerCase() == 'failed' &&
              (p['rejectionReason'] ?? '').toString().isNotEmpty,
          orElse: () => null,
        );

    return Card(
      elevation: 0,
      margin: const EdgeInsets.only(bottom: 12),
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(16),
        side: BorderSide(color: context.borderColor),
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
                              color: primaryColor.withValues(alpha: 0.14),
                              borderRadius: BorderRadius.circular(6),
                            ),
                            child: Text(
                              invoice['className']?.toString() ?? 'Class',
                              style: AppTypography.bodySmall.copyWith(
                                color: primaryColor,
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
                        style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor, fontSize: 11),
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
                color: context.surfaceColor,
                borderRadius: BorderRadius.circular(10),
                border: Border.all(color: context.borderColor),
              ),
              child: Row(
                mainAxisAlignment: MainAxisAlignment.spaceBetween,
                children: [
                  Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text('Month', style: TextStyle(color: context.textSecondaryColor, fontSize: 11)),
                      Text(invoice['termName']?.toString() ?? 'Monthly', style: AppTypography.titleSmall),
                    ],
                  ),
                  Column(
                    crossAxisAlignment: CrossAxisAlignment.center,
                    children: [
                      Text('Net Billed', style: TextStyle(color: context.textSecondaryColor, fontSize: 11)),
                      Text('₹ ${net.toStringAsFixed(0)}', style: AppTypography.titleSmall),
                    ],
                  ),
                  Column(
                    crossAxisAlignment: CrossAxisAlignment.center,
                    children: [
                      Text('Paid', style: TextStyle(color: context.textSecondaryColor, fontSize: 11)),
                      Text('₹ ${paid.toStringAsFixed(0)}', style: AppTypography.titleSmall.copyWith(color: AppColors.success)),
                    ],
                  ),
                  Column(
                    crossAxisAlignment: CrossAxisAlignment.end,
                    children: [
                      Text('Balance Due', style: TextStyle(color: context.textSecondaryColor, fontSize: 11)),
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
                      color: context.backgroundColor,
                      borderRadius: BorderRadius.circular(6),
                      border: Border.all(color: context.borderColor),
                    ),
                    child: Text(
                      '${item['headName']}: ₹ ${((item['amount'] as num?) ?? 0).toStringAsFixed(0)}',
                      style: AppTypography.bodySmall.copyWith(fontSize: 11),
                    ),
                  );
                }).toList(),
              ),

            const SizedBox(height: 12),

            if (pendingVerificationUpi != null) ...[
              Container(
                width: double.infinity,
                padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8),
                margin: const EdgeInsets.only(bottom: 10),
                decoration: BoxDecoration(
                  color: AppColors.warning.withValues(alpha: 0.12),
                  borderRadius: BorderRadius.circular(8),
                  border: Border.all(color: AppColors.warning.withValues(alpha: 0.4)),
                ),
                child: Row(
                  children: [
                    const Icon(Icons.hourglass_top, size: 16, color: AppColors.warning),
                    const SizedBox(width: 8),
                    Expanded(
                      child: Text(
                        'UPI Verification Pending • UTR: ${pendingVerificationUpi['providerTransactionId'] ?? '-'}',
                        style: AppTypography.bodySmall.copyWith(fontWeight: FontWeight.w600),
                      ),
                    ),
                  ],
                ),
              ),
            ] else if (latestRejectedUpi != null && balance > 0) ...[
              Container(
                width: double.infinity,
                padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8),
                margin: const EdgeInsets.only(bottom: 10),
                decoration: BoxDecoration(
                  color: AppColors.error.withValues(alpha: 0.08),
                  borderRadius: BorderRadius.circular(8),
                  border: Border.all(color: AppColors.error.withValues(alpha: 0.35)),
                ),
                child: Row(
                  children: [
                    const Icon(Icons.error_outline, size: 16, color: AppColors.error),
                    const SizedBox(width: 8),
                    Expanded(
                      child: Text(
                        'Previous UPI rejected: ${latestRejectedUpi['rejectionReason']}',
                        style: AppTypography.bodySmall.copyWith(color: AppColors.error),
                      ),
                    ),
                  ],
                ),
              ),
            ],

            // Action Buttons
            Wrap(
              spacing: 8,
              runSpacing: 8,
              crossAxisAlignment: WrapCrossAlignment.center,
              children: [
                if (balance > 0) ...[
                  if (canPayViaUpi && pendingVerificationUpi == null)
                    pendingUpi != null && onResumeUpi != null
                        ? FilledButton.icon(
                            icon: const Icon(Icons.verified_outlined, size: 16),
                            label: const Text('Submit UTR'),
                            onPressed: () => onResumeUpi!(pendingUpi),
                          )
                        : FilledButton.icon(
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
                if (succeededPayments.isNotEmpty) ...[
                  if (onPreviewReceipt != null)
                    OutlinedButton.icon(
                      icon: const Icon(Icons.visibility_outlined, size: 16),
                      label: const Text('Preview'),
                      onPressed: () {
                        final latestPayment = succeededPayments.last;
                        final paymentId = latestPayment['id']?.toString() ?? '';
                        final receiptNo = latestPayment['receiptNumber']?.toString() ?? 'Receipt';
                        onPreviewReceipt!(paymentId, receiptNo);
                      },
                    ),
                  OutlinedButton.icon(
                    icon: const Icon(Icons.receipt_long, size: 16),
                    label: const Text('Receipt PDF'),
                    onPressed: () {
                      final latestPayment = succeededPayments.last;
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
