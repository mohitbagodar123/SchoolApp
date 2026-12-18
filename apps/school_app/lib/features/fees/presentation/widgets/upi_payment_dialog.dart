import 'package:design_system/design_system.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:qr_flutter/qr_flutter.dart';
import 'package:url_launcher/url_launcher.dart';

class UpiPaymentDialog extends StatefulWidget {
  final Map<String, dynamic> invoice;
  final String upiUri;
  final String merchantRef;
  final double amount;
  final Future<void> Function(String utrNumber, String? notes) onSubmitUtr;
  final VoidCallback? onSimulateSuccess;

  const UpiPaymentDialog({
    super.key,
    required this.invoice,
    required this.upiUri,
    required this.merchantRef,
    required this.amount,
    required this.onSubmitUtr,
    this.onSimulateSuccess,
  });

  static Future<void> show({
    required BuildContext context,
    required Map<String, dynamic> invoice,
    required String upiUri,
    required String merchantRef,
    required double amount,
    required Future<void> Function(String utrNumber, String? notes) onSubmitUtr,
    VoidCallback? onSimulateSuccess,
  }) {
    return showDialog<void>(
      context: context,
      barrierDismissible: false,
      builder: (_) => UpiPaymentDialog(
        invoice: invoice,
        upiUri: upiUri,
        merchantRef: merchantRef,
        amount: amount,
        onSubmitUtr: onSubmitUtr,
        onSimulateSuccess: onSimulateSuccess,
      ),
    );
  }

  @override
  State<UpiPaymentDialog> createState() => _UpiPaymentDialogState();
}

class _UpiPaymentDialogState extends State<UpiPaymentDialog> {
  final _utrController = TextEditingController();
  final _notesController = TextEditingController();
  String? _utrError;
  bool _submitting = false;

  @override
  void dispose() {
    _utrController.dispose();
    _notesController.dispose();
    super.dispose();
  }

  Future<void> _launchUpiApp() async {
    final uri = Uri.tryParse(widget.upiUri);
    if (uri == null) return;
    final launched = await launchUrl(uri, mode: LaunchMode.externalApplication);
    if (!launched && mounted) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('No UPI app found on this device. Scan the QR code from your phone instead.'),
        ),
      );
    }
  }

  Future<void> _handleSubmitUtr() async {
    final utr = _utrController.text.trim().toUpperCase();
    if (utr.length < 8 || utr.length > 30 || !RegExp(r'^[A-Z0-9]+$').hasMatch(utr)) {
      setState(() => _utrError = 'Enter a valid 8–30 character UPI Ref / 12-digit UTR number');
      return;
    }

    setState(() {
      _utrError = null;
      _submitting = true;
    });

    try {
      await widget.onSubmitUtr(utr, _notesController.text.trim().isEmpty ? null : _notesController.text.trim());
      if (mounted) Navigator.pop(context);
    } catch (_) {
      if (mounted) setState(() => _submitting = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      title: Text('Pay via UPI • ${widget.invoice['invoiceNumber']}'),
      content: SizedBox(
        width: 420,
        child: SingleChildScrollView(
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                '${widget.invoice['studentName']} (${widget.invoice['className']})',
                style: AppTypography.titleSmall,
              ),
              const SizedBox(height: 12),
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
                    Text(
                      '₹ ${widget.amount.toStringAsFixed(2)}',
                      style: AppTypography.titleLarge.copyWith(color: AppColors.primary),
                    ),
                  ],
                ),
              ),
              const SizedBox(height: 14),

              // Step 1: QR Code & UPI App Launch
              Center(
                child: Container(
                  padding: const EdgeInsets.all(10),
                  decoration: BoxDecoration(
                    color: Colors.white,
                    borderRadius: BorderRadius.circular(12),
                    border: Border.all(color: context.borderColor),
                  ),
                  child: QrImageView(
                    data: widget.upiUri,
                    version: QrVersions.auto,
                    size: 164,
                  ),
                ),
              ),
              const SizedBox(height: 10),
              Row(
                children: [
                  Expanded(
                    child: OutlinedButton.icon(
                      icon: const Icon(Icons.open_in_new, size: 16),
                      label: const Text('Open UPI App'),
                      onPressed: _submitting ? null : _launchUpiApp,
                    ),
                  ),
                  const SizedBox(width: 8),
                  IconButton(
                    tooltip: 'Copy UPI Intent URI',
                    icon: const Icon(Icons.copy, size: 18),
                    onPressed: () {
                      Clipboard.setData(ClipboardData(text: widget.upiUri));
                      ScaffoldMessenger.of(context).showSnackBar(
                        const SnackBar(content: Text('UPI link copied')),
                      );
                    },
                  ),
                ],
              ),
              const SizedBox(height: 6),
              Text(
                'Ref: ${widget.merchantRef}',
                style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
              ),
              const Divider(height: 24),

              // Step 2: Enter UTR after paying
              Text(
                'After paying, enter your UPI Ref / UTR number:',
                style: AppTypography.titleSmall,
              ),
              const SizedBox(height: 8),
              TextField(
                controller: _utrController,
                enabled: !_submitting,
                textCapitalization: TextCapitalization.characters,
                decoration: InputDecoration(
                  labelText: '12-digit UTR / UPI Ref No.',
                  hintText: 'e.g. 432198765432',
                  errorText: _utrError,
                  border: const OutlineInputBorder(),
                  isDense: true,
                ),
              ),
              const SizedBox(height: 8),
              TextField(
                controller: _notesController,
                enabled: !_submitting,
                decoration: const InputDecoration(
                  labelText: 'Notes (optional, e.g. Paid via GPay)',
                  border: OutlineInputBorder(),
                  isDense: true,
                ),
              ),
            ],
          ),
        ),
      ),
      actions: [
        TextButton(
          onPressed: _submitting ? null : () => Navigator.pop(context),
          child: const Text('Close'),
        ),
        if (kDebugMode && widget.onSimulateSuccess != null)
          TextButton.icon(
            icon: const Icon(Icons.bolt, size: 16),
            label: const Text('Simulate Webhook'),
            onPressed: _submitting
                ? null
                : () {
                    Navigator.pop(context);
                    widget.onSimulateSuccess!();
                  },
          ),
        FilledButton.icon(
          icon: _submitting
              ? const SizedBox(
                  width: 14,
                  height: 14,
                  child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white),
                )
              : const Icon(Icons.verified_outlined, size: 16),
          label: Text(_submitting ? 'Submitting...' : 'Submit UTR'),
          onPressed: _submitting ? null : _handleSubmitUtr,
        ),
      ],
    );
  }
}
