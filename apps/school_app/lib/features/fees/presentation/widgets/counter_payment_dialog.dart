import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:l10n/l10n.dart';

class CounterPaymentResult {
  final double amount;
  final String method;
  final String? referenceNo;
  final String? notes;

  CounterPaymentResult({
    required this.amount,
    required this.method,
    this.referenceNo,
    this.notes,
  });
}

class CounterPaymentDialog extends StatefulWidget {
  final Map<String, dynamic> invoice;

  const CounterPaymentDialog({super.key, required this.invoice});

  static Future<CounterPaymentResult?> show(BuildContext context, Map<String, dynamic> invoice) {
    return showDialog<CounterPaymentResult>(
      context: context,
      builder: (_) => CounterPaymentDialog(invoice: invoice),
    );
  }

  @override
  State<CounterPaymentDialog> createState() => _CounterPaymentDialogState();
}

class _CounterPaymentDialogState extends State<CounterPaymentDialog> {
  final _formKey = GlobalKey<FormState>();
  bool _submitted = false;
  late final TextEditingController _amountCtrl;
  late final TextEditingController _lateFeeCtrl;
  final _refCtrl = TextEditingController();
  final _notesCtrl = TextEditingController();
  String _method = 'Cash';

  @override
  void initState() {
    super.initState();
    final balance = (widget.invoice['balanceAmount'] as num?)?.toDouble() ?? 0.0;
    _amountCtrl = TextEditingController(text: balance.toStringAsFixed(0));
    _lateFeeCtrl = TextEditingController(text: '0');
  }

  @override
  void dispose() {
    _amountCtrl.dispose();
    _lateFeeCtrl.dispose();
    _refCtrl.dispose();
    _notesCtrl.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final balance = (widget.invoice['balanceAmount'] as num?)?.toDouble() ?? 0.0;
    final requiresRef = _method != 'Cash';

    return AlertDialog(
      title: Text('Counter Payment • ${widget.invoice['studentName']}'),
      content: SizedBox(
        width: 420,
        child: SingleChildScrollView(
          child: Form(
            key: _formKey,
            autovalidateMode: _submitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
            child: Column(
              mainAxisSize: MainAxisSize.min,
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text('Class: ${widget.invoice['className']} • Month: ${widget.invoice['termName']}', style: AppTypography.bodySmall),
                Text('Invoice: ${widget.invoice['invoiceNumber']}', style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor)),
                const SizedBox(height: 16),
                DropdownButtonFormField<String>(
                  value: _method,
                  decoration: const InputDecoration(labelText: 'Payment Mode *', border: OutlineInputBorder()),
                  items: const [
                    DropdownMenuItem(value: 'Cash', child: Text('Cash at Counter')),
                    DropdownMenuItem(value: 'Cheque', child: Text('Cheque')),
                    DropdownMenuItem(value: 'DemandDraft', child: Text('Demand Draft (DD)')),
                    DropdownMenuItem(value: 'PosCard', child: Text('POS Card Swipe')),
                    DropdownMenuItem(value: 'NetBanking', child: Text('Bank Transfer (NEFT/RTGS)')),
                  ],
                  onChanged: (v) {
                    if (v != null) setState(() => _method = v);
                  },
                ),
                const SizedBox(height: 12),
                TextFormField(
                  controller: _amountCtrl,
                  keyboardType: const TextInputType.numberWithOptions(decimal: true),
                  inputFormatters: AppInputFormatters.decimal(),
                  validator: AppValidators.positiveNumber(l10n),
                  decoration: InputDecoration(
                    labelText: 'Amount Received (₹) *',
                    border: const OutlineInputBorder(),
                    helperText: 'Current Balance: ₹ ${balance.toStringAsFixed(0)} (advance allowed)',
                  ),
                ),
                const SizedBox(height: 12),
                TextFormField(
                  controller: _lateFeeCtrl,
                  keyboardType: const TextInputType.numberWithOptions(decimal: true),
                  inputFormatters: AppInputFormatters.decimal(),
                  validator: AppValidators.nonNegativeNumber(l10n, isRequired: false),
                  decoration: const InputDecoration(
                    labelText: 'Manual Late Fee / Fine (₹) [0 if waived]',
                    border: OutlineInputBorder(),
                  ),
                ),
                const SizedBox(height: 12),
                TextFormField(
                  controller: _refCtrl,
                  validator: requiresRef
                      ? (v) => (v == null || v.trim().isEmpty) ? l10n.valReferenceRequired : null
                      : null,
                  decoration: InputDecoration(
                    labelText: requiresRef
                        ? 'Cheque No. / Transaction ID / Slip No. *'
                        : 'Cheque No. / Transaction ID / Slip No.',
                    border: const OutlineInputBorder(),
                  ),
                ),
                const SizedBox(height: 12),
                TextFormField(
                  controller: _notesCtrl,
                  decoration: const InputDecoration(
                    labelText: 'Notes (e.g. Received by Mohan - Fee Counter)',
                    border: OutlineInputBorder(),
                  ),
                ),
              ],
            ),
          ),
        ),
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.pop(context, null),
          child: const Text('Cancel'),
        ),
        FilledButton(
          onPressed: () {
            if (!(_formKey.currentState?.validate() ?? false)) {
              setState(() => _submitted = true);
              return;
            }
            final amt = double.parse(_amountCtrl.text.trim());
            Navigator.pop(
              context,
              CounterPaymentResult(
                amount: amt,
                method: _method,
                referenceNo: _refCtrl.text.trim().isNotEmpty ? _refCtrl.text.trim() : null,
                notes: _notesCtrl.text.trim().isNotEmpty ? _notesCtrl.text.trim() : null,
              ),
            );
          },
          child: const Text('Issue Receipt'),
        ),
      ],
    );
  }
}
