import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:l10n/l10n.dart';

class ReopenSheetDialog extends StatefulWidget {
  final String subjectName;

  const ReopenSheetDialog({super.key, required this.subjectName});

  static Future<String?> show(BuildContext context, String subjectName) {
    return showDialog<String>(
      context: context,
      builder: (_) => ReopenSheetDialog(subjectName: subjectName),
    );
  }

  @override
  State<ReopenSheetDialog> createState() => _ReopenSheetDialogState();
}

class _ReopenSheetDialogState extends State<ReopenSheetDialog> {
  final _formKey = GlobalKey<FormState>();
  bool _submitted = false;
  final _reasonController = TextEditingController();

  @override
  void dispose() {
    _reasonController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    return AlertDialog(
      title: Text('Reopen ${widget.subjectName} Mark Sheet'),
      content: Form(
        key: _formKey,
        autovalidateMode: _submitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Text('Please specify a mandatory reason for reopening this mark sheet for teacher revision:'),
            const SizedBox(height: 12),
            TextFormField(
              controller: _reasonController,
              maxLines: 3,
              validator: AppValidators.minLength(l10n, 5),
              decoration: InputDecoration(
                labelText: 'Reason *',
                hintText: 'e.g. Please re-check marks for question 4...',
                border: OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
              ),
            ),
          ],
        ),
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.of(context).pop(null),
          child: const Text('Cancel'),
        ),
        FilledButton(
          onPressed: () {
            if (!(_formKey.currentState?.validate() ?? false)) {
              setState(() => _submitted = true);
              return;
            }
            Navigator.of(context).pop(_reasonController.text.trim());
          },
          child: const Text('Reopen Sheet'),
        ),
      ],
    );
  }
}
