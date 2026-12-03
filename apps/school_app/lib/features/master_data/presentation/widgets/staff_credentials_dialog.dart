import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

/// Displays a one-time copyable dialog with the issued staff login credentials.
Future<void> showIssuedStaffCredentialsDialog(
  BuildContext context, {
  required String staffName,
  required Map<String, dynamic> credentials,
}) async {
  final email = (credentials['email'] ?? '').toString();
  final tempPassword = credentials['temporaryPassword']?.toString();
  final existingLinked = credentials['existingAccountLinked'] == true;
  final mustChange = credentials['mustChangePassword'] == true;

  await showDialog<void>(
    context: context,
    barrierDismissible: false,
    builder: (ctx) => AlertDialog(
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
      title: Row(
        children: [
          Container(
            padding: const EdgeInsets.all(8),
            decoration: BoxDecoration(
              color: AppColors.success.withValues(alpha: 0.12),
              shape: BoxShape.circle,
            ),
            child: const Icon(Icons.vpn_key_rounded, color: AppColors.success, size: 22),
          ),
          const SizedBox(width: 12),
          const Expanded(
            child: Text('Login Credentials Issued', style: TextStyle(fontSize: 18, fontWeight: FontWeight.w700)),
          ),
        ],
      ),
      content: ConstrainedBox(
        constraints: const BoxConstraints(maxWidth: 420),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              existingLinked
                  ? '$staffName already has an active Vidyalaya account. Their school membership has been linked without changing their existing password.'
                  : 'Share these credentials with $staffName. They will be prompted to set a new password on first login.',
              style: const TextStyle(fontSize: 13, color: AppColors.textSecondary),
            ),
            const SizedBox(height: 16),
            Container(
              width: double.infinity,
              padding: const EdgeInsets.all(14),
              decoration: BoxDecoration(
                color: AppColors.surface,
                borderRadius: BorderRadius.circular(10),
                border: Border.all(color: AppColors.border),
              ),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  const Text('Login Email', style: TextStyle(fontSize: 11, color: AppColors.textSecondary)),
                  const SizedBox(height: 2),
                  SelectableText(email, style: const TextStyle(fontSize: 14, fontWeight: FontWeight.w600)),
                  if (tempPassword != null && tempPassword.isNotEmpty) ...[
                    const SizedBox(height: 12),
                    const Text('Temporary Password', style: TextStyle(fontSize: 11, color: AppColors.textSecondary)),
                    const SizedBox(height: 2),
                    SelectableText(
                      tempPassword,
                      style: const TextStyle(fontSize: 16, fontWeight: FontWeight.w700, letterSpacing: 0.5),
                    ),
                  ],
                  if (mustChange && !existingLinked) ...[
                    const SizedBox(height: 10),
                    const Text(
                      '• Password change required on first login',
                      style: TextStyle(fontSize: 11, color: AppColors.primary, fontWeight: FontWeight.w600),
                    ),
                  ],
                ],
              ),
            ),
          ],
        ),
      ),
      actions: [
        if (tempPassword != null && tempPassword.isNotEmpty)
          OutlinedButton.icon(
            icon: const Icon(Icons.copy_rounded, size: 16),
            label: const Text('Copy Credentials'),
            onPressed: () async {
              final text = 'Vidyalaya Staff Login\nName: $staffName\nEmail: $email\nTemporary Password: $tempPassword';
              await Clipboard.setData(ClipboardData(text: text));
              if (!ctx.mounted) return;
              ScaffoldMessenger.of(ctx).showSnackBar(
                const SnackBar(content: Text('Credentials copied to clipboard'), backgroundColor: AppColors.success),
              );
            },
          ),
        FilledButton(
          onPressed: () => Navigator.of(ctx).pop(),
          child: const Text('Done'),
        ),
      ],
    ),
  );
}

/// Prompts the Principal/SchoolAdmin to auto-generate or enter a temporary password.
/// Returns `null` if cancelled, empty string for auto-generate, or the custom password.
Future<String?> showResetStaffCredentialsDialog(
  BuildContext context, {
  required String staffName,
}) async {
  final formKey = GlobalKey<FormState>();
  final passwordController = TextEditingController();
  var useCustom = false;

  final result = await showDialog<String?>(
    context: context,
    builder: (ctx) => StatefulBuilder(
      builder: (ctx, setDialogState) => AlertDialog(
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
        title: const Text('Issue / Reset Login Password'),
        content: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 420),
          child: Form(
            key: formKey,
            child: Column(
              mainAxisSize: MainAxisSize.min,
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  'Issue a new temporary password for $staffName. They will be required to change it on their next login.',
                  style: const TextStyle(fontSize: 13, color: AppColors.textSecondary),
                ),
                const SizedBox(height: 12),
                SwitchListTile(
                  contentPadding: EdgeInsets.zero,
                  title: const Text('Set custom temporary password'),
                  subtitle: const Text('Turn off to auto-generate a strong password'),
                  value: useCustom,
                  onChanged: (v) => setDialogState(() => useCustom = v),
                ),
                if (useCustom) ...[
                  const SizedBox(height: 8),
                  TextFormField(
                    controller: passwordController,
                    obscureText: true,
                    decoration: const InputDecoration(
                      labelText: 'Temporary Password (min 8 chars)',
                      prefixIcon: Icon(Icons.lock_outline),
                    ),
                    validator: (v) {
                      if (!useCustom) return null;
                      if (v == null || v.trim().length < 8) {
                        return 'Must be at least 8 characters';
                      }
                      return null;
                    },
                  ),
                ],
              ],
            ),
          ),
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(ctx).pop(null),
            child: const Text('Cancel'),
          ),
          FilledButton.icon(
            icon: const Icon(Icons.vpn_key_outlined, size: 16),
            label: const Text('Issue Password'),
            onPressed: () {
              if (!formKey.currentState!.validate()) return;
              Navigator.of(ctx).pop(useCustom ? passwordController.text.trim() : '');
            },
          ),
        ],
      ),
    ),
  );

  passwordController.dispose();
  return result;
}
