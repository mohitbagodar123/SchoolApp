import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

class UpiApprovalsTabView extends StatefulWidget {
  final List<Map<String, dynamic>> verifications;
  final bool isLoading;
  final Future<void> Function() onRefresh;
  final Future<void> Function(String paymentId, bool approved, String? reason) onVerify;

  const UpiApprovalsTabView({
    super.key,
    required this.verifications,
    required this.isLoading,
    required this.onRefresh,
    required this.onVerify,
  });

  @override
  State<UpiApprovalsTabView> createState() => _UpiApprovalsTabViewState();
}

class _UpiApprovalsTabViewState extends State<UpiApprovalsTabView> {
  final _searchController = TextEditingController();
  String? _busyPaymentId;

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  Future<void> _confirmReject(Map<String, dynamic> item) async {
    final reasonController = TextEditingController();
    final reason = await showDialog<String>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Reject UPI Payment'),
        content: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              '${item['studentName']} • UTR: ${item['utrNumber']} • ₹${((item['amount'] as num?) ?? 0).toStringAsFixed(0)}',
              style: AppTypography.bodySmall,
            ),
            const SizedBox(height: 12),
            TextField(
              controller: reasonController,
              maxLines: 2,
              decoration: const InputDecoration(
                labelText: 'Rejection Reason',
                hintText: 'e.g. UTR not found in bank statement',
                border: OutlineInputBorder(),
              ),
            ),
          ],
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx), child: const Text('Cancel')),
          FilledButton(
            style: FilledButton.styleFrom(backgroundColor: AppColors.error),
            onPressed: () {
              final text = reasonController.text.trim();
              Navigator.pop(ctx, text.isEmpty ? 'UTR could not be verified in bank statement.' : text);
            },
            child: const Text('Reject'),
          ),
        ],
      ),
    );
    reasonController.dispose();
    if (reason == null) return;

    final id = item['paymentId'].toString();
    setState(() => _busyPaymentId = id);
    try {
      await widget.onVerify(id, false, reason);
    } finally {
      if (mounted) setState(() => _busyPaymentId = null);
    }
  }

  Future<void> _approve(Map<String, dynamic> item) async {
    final id = item['paymentId'].toString();
    setState(() => _busyPaymentId = id);
    try {
      await widget.onVerify(id, true, null);
    } finally {
      if (mounted) setState(() => _busyPaymentId = null);
    }
  }

  @override
  Widget build(BuildContext context) {
    final q = _searchController.text.trim().toLowerCase();
    final filtered = widget.verifications.where((v) {
      if (q.isEmpty) return true;
      return (v['studentName'] ?? '').toString().toLowerCase().contains(q) ||
          (v['admissionNumber'] ?? '').toString().toLowerCase().contains(q) ||
          (v['invoiceNumber'] ?? '').toString().toLowerCase().contains(q) ||
          (v['utrNumber'] ?? '').toString().toLowerCase().contains(q);
    }).toList();

    if (widget.isLoading) {
      return const AppLoader.page();
    }

    return RefreshIndicator(
      onRefresh: widget.onRefresh,
      child: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          TextField(
            controller: _searchController,
            onChanged: (_) => setState(() {}),
            decoration: InputDecoration(
              hintText: 'Search student, invoice #, or UTR...',
              prefixIcon: const Icon(Icons.search),
              border: OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
              isDense: true,
            ),
          ),
          const SizedBox(height: 12),
          if (filtered.isEmpty)
            Container(
              padding: const EdgeInsets.all(32),
              decoration: BoxDecoration(
                color: context.surfaceColor,
                borderRadius: BorderRadius.circular(14),
                border: Border.all(color: context.borderColor),
              ),
              child: Column(
                children: [
                  Icon(Icons.verified_outlined, size: 44, color: context.textSecondaryColor),
                  const SizedBox(height: 10),
                  Text('No UPI payments pending verification', style: AppTypography.titleSmall),
                  const SizedBox(height: 4),
                  Text(
                    'When parents submit a UPI UTR number after paying, it will appear here for bank statement verification.',
                    style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                    textAlign: TextAlign.center,
                  ),
                ],
              ),
            )
          else
            ...filtered.map((item) {
              final paymentId = item['paymentId'].toString();
              final isBusy = _busyPaymentId == paymentId;
              final amount = (item['amount'] as num?)?.toDouble() ?? 0.0;
              final utr = (item['utrNumber'] ?? '').toString();

              return Card(
                elevation: 0,
                margin: const EdgeInsets.only(bottom: 12),
                shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(14),
                  side: BorderSide(color: context.borderColor),
                ),
                child: Padding(
                  padding: const EdgeInsets.all(14),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        children: [
                          Expanded(
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                Text(
                                  '${item['studentName']} (${item['className']})',
                                  style: AppTypography.titleSmall.copyWith(fontWeight: FontWeight.bold),
                                ),
                                Text(
                                  'Adm: ${item['admissionNumber']} • ${item['invoiceNumber']} • ${item['termName']}',
                                  style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                                ),
                              ],
                            ),
                          ),
                          Text(
                            '₹ ${amount.toStringAsFixed(0)}',
                            style: AppTypography.titleMedium.copyWith(
                              color: AppColors.primary,
                              fontWeight: FontWeight.bold,
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 10),
                      Container(
                        padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8),
                        decoration: BoxDecoration(
                          color: context.surfaceColor,
                          borderRadius: BorderRadius.circular(8),
                          border: Border.all(color: context.borderColor),
                        ),
                        child: Row(
                          children: [
                            Expanded(
                              child: Text(
                                'UTR: $utr  •  Ref: ${item['merchantTransactionRef']}',
                                style: AppTypography.bodySmall.copyWith(fontFamily: 'monospace'),
                              ),
                            ),
                            IconButton(
                              tooltip: 'Copy UTR',
                              icon: const Icon(Icons.copy, size: 16),
                              onPressed: () {
                                Clipboard.setData(ClipboardData(text: utr));
                                ScaffoldMessenger.of(context).showSnackBar(
                                  const SnackBar(content: Text('UTR copied')),
                                );
                              },
                            ),
                          ],
                        ),
                      ),
                      if ((item['notes'] ?? '').toString().isNotEmpty) ...[
                        const SizedBox(height: 6),
                        Text(
                          'Note: ${item['notes']}',
                          style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                        ),
                      ],
                      const SizedBox(height: 12),
                      Row(
                        mainAxisAlignment: MainAxisAlignment.end,
                        children: [
                          OutlinedButton.icon(
                            icon: const Icon(Icons.close, size: 16),
                            label: const Text('Reject'),
                            style: OutlinedButton.styleFrom(foregroundColor: AppColors.error),
                            onPressed: isBusy ? null : () => _confirmReject(item),
                          ),
                          const SizedBox(width: 8),
                          FilledButton.icon(
                            icon: isBusy
                                ? const SizedBox(
                                    width: 14,
                                    height: 14,
                                    child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white),
                                  )
                                : const Icon(Icons.check, size: 16),
                            label: const Text('Approve & Issue Receipt'),
                            onPressed: isBusy ? null : () => _approve(item),
                          ),
                        ],
                      ),
                    ],
                  ),
                ),
              );
            }),
        ],
      ),
    );
  }
}
