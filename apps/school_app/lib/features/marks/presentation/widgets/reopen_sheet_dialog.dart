import 'package:flutter/material.dart';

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
  final _reasonController = TextEditingController();

  @override
  void dispose() {
    _reasonController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      title: Text('Reopen ${widget.subjectName} Mark Sheet'),
      content: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          const Text('Please specify a mandatory reason for reopening this mark sheet for teacher revision:'),
          const SizedBox(height: 12),
          TextField(
            controller: _reasonController,
            maxLines: 3,
            decoration: InputDecoration(
              hintText: 'e.g. Please re-check marks for question 4...',
              border: OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
            ),
          ),
        ],
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.of(context).pop(null),
          child: const Text('Cancel'),
        ),
        FilledButton(
          onPressed: () {
            final text = _reasonController.text.trim();
            if (text.length >= 5) {
              Navigator.of(context).pop(text);
            } else {
              ScaffoldMessenger.of(context).showSnackBar(
                const SnackBar(content: Text('Reason must be at least 5 characters long.')),
              );
            }
          },
          child: const Text('Reopen Sheet'),
        ),
      ],
    );
  }
}
