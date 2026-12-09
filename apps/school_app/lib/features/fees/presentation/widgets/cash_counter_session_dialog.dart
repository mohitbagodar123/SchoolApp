import 'package:api_client/api_client.dart';
import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:l10n/l10n.dart';

class CashCounterSessionDialog extends StatefulWidget {
  final VidyalayaApiClient api;
  final bool isDemoMode;

  const CashCounterSessionDialog({
    super.key,
    required this.api,
    required this.isDemoMode,
  });

  @override
  State<CashCounterSessionDialog> createState() => _CashCounterSessionDialogState();
}

class _CashCounterSessionDialogState extends State<CashCounterSessionDialog> {
  final _formKey = GlobalKey<FormState>();
  bool _submitted = false;
  final _amountController = TextEditingController();
  final _notesController = TextEditingController();
  bool _loading = true;
  bool _submitting = false;
  String? _loadError;
  Map<String, dynamic>? _activeSession;
  List<dynamic> _history = [];

  @override
  void initState() {
    super.initState();
    _load();
  }

  @override
  void dispose() {
    _amountController.dispose();
    _notesController.dispose();
    super.dispose();
  }

  Future<void> _load() async {
    setState(() {
      _loading = true;
      _loadError = null;
    });
    if (widget.isDemoMode) {
      setState(() {
        _activeSession = {
          'id': 'demo-counter-1',
          'openedByName': 'Counter Clerk',
          'openingCashAmount': 1000.0,
          'expectedCashAmount': 4500.0,
          'expectedUpiAmount': 12500.0,
          'expectedCardAmount': 0.0,
          'expectedChequeAmount': 0.0,
          'status': 'Open',
        };
        _history = [];
        _loading = false;
      });
      return;
    }

    try {
      final active = await widget.api.getActiveCashCounterSession();
      final sessions = await widget.api.getCashCounterSessions(limit: 10);
      if (!mounted) return;
      setState(() {
        _activeSession = active;
        _history = sessions;
        _loading = false;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() {
        _loading = false;
        _loadError = ApiErrorMapper.toUserMessage(e, fallback: 'Unable to load counter session.');
      });
    }
  }

  Future<void> _openSession() async {
    final amount = double.tryParse(_amountController.text.trim()) ?? 0;
    if (amount < 0) return;

    setState(() => _submitting = true);
    try {
      if (widget.isDemoMode) {
        setState(() {
          _activeSession = {
            'id': 'demo-counter-new',
            'openedByName': 'Counter Clerk',
            'openingCashAmount': amount,
            'expectedCashAmount': 0.0,
            'expectedUpiAmount': 0.0,
            'expectedCardAmount': 0.0,
            'expectedChequeAmount': 0.0,
            'status': 'Open',
          };
          _submitting = false;
        });
        _amountController.clear();
        _notesController.clear();
        return;
      }

      final created = await widget.api.openCashCounterSession(
        openingCashAmount: amount,
        notes: _notesController.text.trim().isEmpty ? null : _notesController.text.trim(),
      );
      if (!mounted) return;
      _amountController.clear();
      _notesController.clear();
      setState(() {
        _activeSession = created;
        _submitting = false;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() => _submitting = false);
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Could not open counter shift.')),
          backgroundColor: AppColors.error,
        ),
      );
    }
  }

  Future<void> _closeSession() async {
    final active = _activeSession;
    if (active == null) return;
    final declared = double.tryParse(_amountController.text.trim());
    if (declared == null || declared < 0) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Enter a valid declared cash amount.'), backgroundColor: AppColors.warning),
      );
      return;
    }

    setState(() => _submitting = true);
    try {
      if (widget.isDemoMode) {
        final opening = (active['openingCashAmount'] as num?)?.toDouble() ?? 0;
        final expCash = (active['expectedCashAmount'] as num?)?.toDouble() ?? 0;
        final closed = {
          ...active,
          'declaredCashAmount': declared,
          'varianceAmount': declared - (opening + expCash),
          'status': 'Closed',
        };
        setState(() {
          _activeSession = null;
          _history = [closed, ..._history];
          _submitting = false;
        });
        _amountController.clear();
        _notesController.clear();
        return;
      }

      await widget.api.closeCashCounterSession(
        active['id'].toString(),
        declaredCashAmount: declared,
        notes: _notesController.text.trim().isEmpty ? null : _notesController.text.trim(),
      );
      _amountController.clear();
      _notesController.clear();
      await _load();
      if (!mounted) return;
      setState(() => _submitting = false);
    } catch (e) {
      if (!mounted) return;
      setState(() => _submitting = false);
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Could not close counter shift.')),
          backgroundColor: AppColors.error,
        ),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final active = _activeSession;
    return AlertDialog(
      title: const Text('Cash Counter Shift'),
      content: SizedBox(
        width: 440,
        child: _loading
            ? const SizedBox(height: 120, child: Center(child: CircularProgressIndicator()))
            : _loadError != null
                ? Padding(
                    padding: const EdgeInsets.symmetric(vertical: 12),
                    child: Column(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        const Icon(Icons.error_outline, color: AppColors.error, size: 36),
                        const SizedBox(height: 10),
                        Text(
                          _loadError!,
                          textAlign: TextAlign.center,
                          style: AppTypography.bodyMedium,
                        ),
                        const SizedBox(height: 14),
                        OutlinedButton.icon(
                          onPressed: _load,
                          icon: const Icon(Icons.refresh, size: 18),
                          label: const Text('Retry'),
                        ),
                      ],
                    ),
                  )
                : SingleChildScrollView(
                child: Form(
                  key: _formKey,
                  autovalidateMode: _submitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
                  child: Column(
                    mainAxisSize: MainAxisSize.min,
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      if (active != null) ...[
                        _buildActiveSummary(active),
                        const SizedBox(height: 12),
                        TextFormField(
                          controller: _amountController,
                          keyboardType: const TextInputType.numberWithOptions(decimal: true),
                          inputFormatters: AppInputFormatters.decimal(),
                          validator: AppValidators.nonNegativeNumber(l10n),
                          decoration: const InputDecoration(
                            labelText: 'Declared Cash in Drawer (₹) *',
                            border: OutlineInputBorder(),
                          ),
                        ),
                      ] else ...[
                        Text('No active shift open.', style: AppTypography.bodyMedium.copyWith(color: context.textSecondaryColor)),
                        const SizedBox(height: 12),
                        TextFormField(
                          controller: _amountController,
                          keyboardType: const TextInputType.numberWithOptions(decimal: true),
                          inputFormatters: AppInputFormatters.decimal(),
                          validator: AppValidators.nonNegativeNumber(l10n),
                          decoration: const InputDecoration(
                            labelText: 'Opening Cash Float (₹) *',
                            hintText: '0',
                            border: OutlineInputBorder(),
                          ),
                        ),
                      ],
                      const SizedBox(height: 10),
                      TextFormField(
                        controller: _notesController,
                        decoration: const InputDecoration(
                          labelText: 'Shift Notes (optional)',
                          border: OutlineInputBorder(),
                        ),
                      ),
                    if (_history.isNotEmpty) ...[
                      const SizedBox(height: 16),
                      Text('Recent Shifts', style: AppTypography.labelLarge.copyWith(fontWeight: FontWeight.w600)),
                      const SizedBox(height: 6),
                      ..._history.take(4).map((s) {
                        final variance = (s['varianceAmount'] as num?)?.toDouble();
                        return ListTile(
                          dense: true,
                          contentPadding: EdgeInsets.zero,
                          title: Text('${s['openedByName'] ?? 'Staff'} • ${s['status']}'),
                          subtitle: Text(
                            'Cash ₹${((s['expectedCashAmount'] as num?) ?? 0).toStringAsFixed(0)} | '
                            'UPI ₹${((s['expectedUpiAmount'] as num?) ?? 0).toStringAsFixed(0)}',
                          ),
                          trailing: variance == null
                              ? null
                              : Text(
                                  'Var ₹${variance.toStringAsFixed(0)}',
                                  style: TextStyle(
                                    color: variance == 0 ? AppColors.success : AppColors.error,
                                    fontWeight: FontWeight.w600,
                                  ),
                                ),
                        );
                      }),
                    ],
                  ],
                ),
              ),
              ),
      ),
      actions: [
        TextButton(
          onPressed: _submitting ? null : () => Navigator.of(context).pop(),
          child: const Text('Close'),
        ),
        if (_loadError == null)
          FilledButton(
            onPressed: _submitting || _loading
                ? null
                : () {
                    if (!(_formKey.currentState?.validate() ?? false)) {
                      setState(() => _submitted = true);
                      return;
                    }
                    if (active != null) {
                      _closeSession();
                    } else {
                      _openSession();
                    }
                  },
            child: Text(active != null ? 'Close & Reconcile' : 'Open Shift'),
          ),
      ],
    );
  }

  Widget _buildActiveSummary(Map<String, dynamic> active) {
    final opening = (active['openingCashAmount'] as num?)?.toDouble() ?? 0;
    final cash = (active['expectedCashAmount'] as num?)?.toDouble() ?? 0;
    final upi = (active['expectedUpiAmount'] as num?)?.toDouble() ?? 0;
    final card = (active['expectedCardAmount'] as num?)?.toDouble() ?? 0;
    final cheque = (active['expectedChequeAmount'] as num?)?.toDouble() ?? 0;

    return Container(
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: AppColors.primary.withValues(alpha: 0.06),
        borderRadius: BorderRadius.circular(12),
        border: Border.all(color: AppColors.primary.withValues(alpha: 0.25)),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text('Active Shift Open', style: AppTypography.labelLarge.copyWith(color: AppColors.primary, fontWeight: FontWeight.bold)),
          const SizedBox(height: 6),
          Text('Opening Float: ₹${opening.toStringAsFixed(2)}'),
          Text('Expected Cash Collected: ₹${cash.toStringAsFixed(2)} (Total Drawer: ₹${(opening + cash).toStringAsFixed(2)})'),
          Text('UPI: ₹${upi.toStringAsFixed(2)}  •  Card: ₹${card.toStringAsFixed(2)}  •  Cheque: ₹${cheque.toStringAsFixed(2)}'),
        ],
      ),
    );
  }
}
