import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../core/state/app_providers.dart';

class ChangePasswordScreen extends ConsumerStatefulWidget {
  const ChangePasswordScreen({super.key});

  @override
  ConsumerState<ChangePasswordScreen> createState() => _ChangePasswordScreenState();
}

class _ChangePasswordScreenState extends ConsumerState<ChangePasswordScreen> {
  final _formKey = GlobalKey<FormState>();
  bool _submitted = false;
  final _currentCtrl = TextEditingController();
  final _newCtrl = TextEditingController();
  final _confirmCtrl = TextEditingController();
  bool _obscure = true;

  @override
  void dispose() {
    _currentCtrl.dispose();
    _newCtrl.dispose();
    _confirmCtrl.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    if (!(_formKey.currentState?.validate() ?? false)) {
      setState(() => _submitted = true);
      return;
    }
    final isParent = ref.read(authProvider).role == 'Parent';
    final current = _currentCtrl.text.trim();
    final next = _newCtrl.text.trim();

    if (isParent) {
      final ok = await ref.read(authProvider.notifier).changePin(current, next);
      if (!mounted) return;
      if (ok) {
        _showMsg('PIN updated successfully!', isError: false);
      } else {
        final err = ref.read(authProvider).errorMessage ?? 'Unable to update PIN.';
        _showMsg(err, isError: true);
      }
      return;
    }

    final ok = await ref.read(authProvider.notifier).changePassword(current, next);
    if (!mounted) return;
    if (ok) {
      _showMsg('Password updated successfully!', isError: false);
    } else {
      final err = ref.read(authProvider).errorMessage ?? 'Unable to update password.';
      _showMsg(err, isError: true);
    }
  }

  void _showMsg(String msg, {required bool isError}) {
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(
        content: Text(msg),
        backgroundColor: isError ? AppColors.error : AppColors.success,
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final isLoading = ref.watch(authProvider.select((s) => s.isLoading));
    final isParent = ref.watch(authProvider.select((s) => s.role == 'Parent'));

    return Scaffold(
      body: Center(
        child: SingleChildScrollView(
          padding: const EdgeInsets.all(24),
          child: ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 440),
            child: Card(
              child: Padding(
                padding: const EdgeInsets.all(28),
                child: Form(
                  key: _formKey,
                  autovalidateMode: _submitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
                  child: Column(
                    mainAxisSize: MainAxisSize.min,
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      const Icon(Icons.lock_reset, color: AppColors.primary, size: 40),
                      const SizedBox(height: 16),
                      Text(
                        isParent ? 'Set Your New 6-Digit PIN' : 'Set Your New Password',
                        style: AppTypography.displayLarge,
                        textAlign: TextAlign.center,
                      ),
                      const SizedBox(height: 8),
                      Text(
                        isParent
                            ? 'Please replace the temporary onboarding PIN provided by your school before continuing.'
                            : 'For security, please replace your temporary onboarding password before continuing.',
                        style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                        textAlign: TextAlign.center,
                      ),
                      const SizedBox(height: 24),
                      TextFormField(
                        controller: _currentCtrl,
                        obscureText: _obscure,
                        keyboardType: isParent ? TextInputType.number : TextInputType.text,
                        inputFormatters: isParent ? AppInputFormatters.pin6 : null,
                        maxLength: isParent ? 6 : null,
                        validator: isParent ? AppValidators.pin6(l10n) : AppValidators.required(l10n),
                        decoration: InputDecoration(
                          labelText: isParent ? 'Current / Onboarding 6-digit PIN *' : 'Temporary / Current Password *',
                          prefixIcon: const Icon(Icons.lock_outline),
                        ),
                      ),
                      const SizedBox(height: 16),
                      TextFormField(
                        controller: _newCtrl,
                        obscureText: _obscure,
                        keyboardType: isParent ? TextInputType.number : TextInputType.text,
                        inputFormatters: isParent ? AppInputFormatters.pin6 : null,
                        maxLength: isParent ? 6 : null,
                        validator: isParent ? AppValidators.pin6(l10n) : AppValidators.minLength(l10n, 8),
                        decoration: InputDecoration(
                          labelText: isParent ? 'New 6-digit PIN *' : 'New Password (min 8 chars) *',
                          prefixIcon: const Icon(Icons.key_outlined),
                          suffixIcon: IconButton(
                            icon: Icon(_obscure ? Icons.visibility_off : Icons.visibility),
                            onPressed: () => setState(() => _obscure = !_obscure),
                          ),
                        ),
                      ),
                      const SizedBox(height: 16),
                      TextFormField(
                        controller: _confirmCtrl,
                        obscureText: _obscure,
                        keyboardType: isParent ? TextInputType.number : TextInputType.text,
                        inputFormatters: isParent ? AppInputFormatters.pin6 : null,
                        maxLength: isParent ? 6 : null,
                        validator: AppValidators.matchesController(l10n, _newCtrl),
                        onFieldSubmitted: (_) => isLoading ? null : _submit(),
                        decoration: InputDecoration(
                          labelText: isParent ? 'Confirm New 6-digit PIN *' : 'Confirm New Password *',
                          prefixIcon: const Icon(Icons.check_circle_outline),
                        ),
                      ),
                      const SizedBox(height: 24),
                      ElevatedButton(
                        onPressed: isLoading ? null : _submit,
                        child: isLoading
                            ? const AppLoader.inline(color: Colors.white, size: 20)
                            : Text(isParent ? 'Update PIN & Continue' : 'Update Password & Continue'),
                      ),
                      const SizedBox(height: 8),
                      TextButton(
                        onPressed: isLoading ? null : () => ref.read(authProvider.notifier).logout(),
                        child: const Text('Sign Out'),
                      ),
                    ],
                  ),
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}
