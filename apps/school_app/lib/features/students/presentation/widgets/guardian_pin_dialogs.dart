import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:l10n/l10n.dart';

/// Prompts the Principal/SchoolAdmin to auto-generate or enter a custom 6-digit temporary PIN.
/// Returns `null` if cancelled, empty string for auto-generate, or the 6-digit custom PIN.
Future<String?> showResetGuardianPinDialog(
  BuildContext context, {
  required String guardianName,
  required String mobile,
}) async {
  final formKey = GlobalKey<FormState>();
  final pinController = TextEditingController();
  var useCustom = false;

  final result = await showDialog<String?>(
    context: context,
    builder: (ctx) => StatefulBuilder(
      builder: (ctx, setDialogState) {
        final l10n = VidyalayaLocalizations.of(ctx);
        return AlertDialog(
          shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
          title: Text(l10n.resetGuardianPinTitle),
          content: ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 420),
            child: Form(
              key: formKey,
              child: Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    l10n.resetGuardianPinSubtitle(guardianName, mobile),
                    style: TextStyle(fontSize: 13, color: ctx.textSecondaryColor),
                  ),
                  const SizedBox(height: 12),
                  SwitchListTile(
                    contentPadding: EdgeInsets.zero,
                    title: Text(l10n.customPinOption),
                    subtitle: Text(l10n.autoGeneratePinOption),
                    value: useCustom,
                    onChanged: (v) => setDialogState(() => useCustom = v),
                  ),
                  if (useCustom) ...[
                    const SizedBox(height: 8),
                    TextFormField(
                      controller: pinController,
                      keyboardType: TextInputType.number,
                      maxLength: 6,
                      inputFormatters: [FilteringTextInputFormatter.digitsOnly],
                      decoration: InputDecoration(
                        labelText: l10n.enterSixDigitPin,
                        prefixIcon: const Icon(Icons.pin_outlined),
                        counterText: '',
                      ),
                      validator: (v) {
                        if (!useCustom) return null;
                        final trimmed = v?.trim() ?? '';
                        if (!RegExp(r'^\d{6}$').hasMatch(trimmed)) {
                          return l10n.valInvalidPin6;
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
              child: Text(MaterialLocalizations.of(ctx).cancelButtonLabel),
            ),
            FilledButton.icon(
              icon: const Icon(Icons.vpn_key_outlined, size: 16),
              label: Text(l10n.resetPinAction),
              onPressed: () {
                if (!formKey.currentState!.validate()) return;
                Navigator.of(ctx).pop(useCustom ? pinController.text.trim() : '');
              },
            ),
          ],
        );
      },
    ),
  );

  pinController.dispose();
  return result;
}

/// Displays a one-time copyable dialog with the newly issued parent login PIN.
Future<void> showIssuedGuardianPinDialog(
  BuildContext context, {
  required String guardianName,
  required Map<String, dynamic> credentials,
}) async {
  final mobile = (credentials['mobile'] ?? '').toString();
  final tempPin = credentials['temporaryPin']?.toString() ?? '';
  final mustChange = credentials['mustChangePassword'] == true;

  await showDialog<void>(
    context: context,
    barrierDismissible: false,
    builder: (ctx) {
      final l10n = VidyalayaLocalizations.of(ctx);
      return AlertDialog(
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
            Expanded(
              child: Text(
                l10n.guardianPinIssuedTitle,
                style: const TextStyle(fontSize: 18, fontWeight: FontWeight.w700),
              ),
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
                l10n.guardianPinIssuedMessage(guardianName),
                style: TextStyle(fontSize: 13, color: ctx.textSecondaryColor),
              ),
              const SizedBox(height: 16),
              Container(
                width: double.infinity,
                padding: const EdgeInsets.all(14),
                decoration: BoxDecoration(
                  color: ctx.surfaceColor,
                  borderRadius: BorderRadius.circular(10),
                  border: Border.all(color: ctx.borderColor),
                ),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(l10n.mobileNumberLabel, style: TextStyle(fontSize: 11, color: ctx.textSecondaryColor)),
                    const SizedBox(height: 2),
                    SelectableText(mobile, style: const TextStyle(fontSize: 14, fontWeight: FontWeight.w600)),
                    if (tempPin.isNotEmpty) ...[
                      const SizedBox(height: 12),
                      Text(l10n.temporaryPinLabel, style: TextStyle(fontSize: 11, color: ctx.textSecondaryColor)),
                      const SizedBox(height: 2),
                      SelectableText(
                        tempPin,
                        style: const TextStyle(fontSize: 20, fontWeight: FontWeight.w700, letterSpacing: 2),
                      ),
                    ],
                    if (mustChange) ...[
                      const SizedBox(height: 10),
                      Text(
                        l10n.pinChangeRequiredHint,
                        style: const TextStyle(fontSize: 11, color: AppColors.primary, fontWeight: FontWeight.w600),
                      ),
                    ],
                  ],
                ),
              ),
            ],
          ),
        ),
        actions: [
          if (tempPin.isNotEmpty)
            OutlinedButton.icon(
              icon: const Icon(Icons.copy_rounded, size: 16),
              label: Text(l10n.copyCredentialsAction),
              onPressed: () async {
                final text = 'Vidyalaya Parent Login\nName: $guardianName\nMobile: $mobile\nTemporary PIN: $tempPin';
                await Clipboard.setData(ClipboardData(text: text));
                if (!ctx.mounted) return;
                ScaffoldMessenger.of(ctx).showSnackBar(
                  SnackBar(content: Text(l10n.credentialsCopiedMessage), backgroundColor: AppColors.success),
                );
              },
            ),
          FilledButton(
            onPressed: () => Navigator.of(ctx).pop(),
            child: Text(MaterialLocalizations.of(ctx).okButtonLabel),
          ),
        ],
      );
    },
  );
}
