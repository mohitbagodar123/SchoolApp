import 'dart:async';
import 'package:design_system/design_system.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../core/state/app_providers.dart';

class LoginScreen extends ConsumerStatefulWidget {
  const LoginScreen({super.key});

  @override
  ConsumerState<LoginScreen> createState() => _LoginScreenState();
}

class _LoginScreenState extends ConsumerState<LoginScreen> with TickerProviderStateMixin {
  late TabController _tabController;
  late AnimationController _entranceController;
  late AnimationController _floatController;
  late Animation<double> _fadeAnimation;
  late Animation<Offset> _slideAnimation;
  Timer? _cooldownTimer;

  // Parent OTP state
  final _mobileController = TextEditingController();
  final _otpController = TextEditingController();
  bool _otpSent = false;
  int _cooldownSeconds = 0;

  // Staff Password state
  final _emailController = TextEditingController();
  final _passwordController = TextEditingController();
  final _masterPinController = TextEditingController();
  bool _obscurePassword = true;
  bool _obscureMasterPin = true;

  @override
  void initState() {
    super.initState();
    _tabController = TabController(length: 2, vsync: this);
    _tabController.addListener(() {
      if (mounted) setState(() {});
    });
    _entranceController = AnimationController(
      vsync: this,
      duration: const Duration(milliseconds: 650),
    )..forward();
    _fadeAnimation = CurvedAnimation(parent: _entranceController, curve: Curves.easeOut);
    _slideAnimation = Tween<Offset>(begin: const Offset(0, 0.04), end: Offset.zero).animate(
      CurvedAnimation(parent: _entranceController, curve: Curves.easeOutCubic),
    );
    _floatController = AnimationController(
      vsync: this,
      duration: const Duration(seconds: 3),
    )..repeat(reverse: true);
  }

  @override
  void dispose() {
    _cooldownTimer?.cancel();
    _entranceController.dispose();
    _floatController.dispose();
    _tabController.dispose();
    _mobileController.dispose();
    _otpController.dispose();
    _emailController.dispose();
    _passwordController.dispose();
    _masterPinController.dispose();
    super.dispose();
  }

  void _startCooldown() {
    _cooldownTimer?.cancel();
    setState(() => _cooldownSeconds = 60);
    _cooldownTimer = Timer.periodic(const Duration(seconds: 1), (timer) {
      if (!mounted) {
        timer.cancel();
        return;
      }
      if (_cooldownSeconds <= 1) {
        timer.cancel();
        setState(() => _cooldownSeconds = 0);
      } else {
        setState(() => _cooldownSeconds--);
      }
    });
  }

  Future<void> _requestOtp() async {
    final mobile = _mobileController.text.trim();
    if (mobile.isEmpty) return;

    final ok = await ref.read(authProvider.notifier).requestOtp(mobile);
    if (!mounted) return;

    if (ok) {
      setState(() => _otpSent = true);
      _startCooldown();
    } else {
      final err = ref.read(authProvider).errorMessage ?? 'Unable to send OTP';
      _showError(err);
    }
  }

  Future<void> _verifyOtp() async {
    final mobile = _mobileController.text.trim();
    final otp = _otpController.text.trim();
    if (mobile.isEmpty || otp.isEmpty) return;

    final ok = await ref.read(authProvider.notifier).verifyOtp(mobile, otp);
    if (!mounted || ok) return;

    final err = ref.read(authProvider).errorMessage ?? 'Invalid OTP';
    _showError(err);
  }

  Future<void> _staffLogin() async {
    final email = _emailController.text.trim();
    final password = _passwordController.text;
    if (email.isEmpty || password.isEmpty) return;

    final ok = await ref.read(authProvider.notifier).staffLogin(email, password);
    if (!mounted || ok) return;

    final authState = ref.read(authProvider);
    if (authState.requiresMfa) return;

    final err = authState.errorMessage ?? 'Login failed';
    _showError(err);
  }

  Future<void> _verifyMfa() async {
    final pin = _masterPinController.text.trim();
    if (pin.isEmpty) return;

    final ok = await ref.read(authProvider.notifier).verifySuperAdminMfa(pin);
    if (!mounted || ok) return;

    final err = ref.read(authProvider).errorMessage ?? 'Invalid Master PIN';
    _showError(err);
  }

  void _showError(String message) {
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(content: Text(message), backgroundColor: AppColors.error),
    );
  }

  Widget _buildAuthCard(VidyalayaLocalizations l10n, bool isLoading, bool isHindi) {
    return ConstrainedBox(
      constraints: const BoxConstraints(maxWidth: 440),
      child: Card(
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.xxl),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Align(
                alignment: Alignment.centerRight,
                child: ActionChip(
                  avatar: const Icon(Icons.translate, size: 16, color: AppColors.primary),
                  label: Text(isHindi ? 'English' : 'हिन्दी'),
                  onPressed: () {
                    ref.read(localeProvider.notifier).setLanguageCode(isHindi ? 'en' : 'hi');
                  },
                ),
              ),
              const SizedBox(height: AppSpacing.sm),
              Container(
                padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 10),
                decoration: BoxDecoration(
                  color: Colors.white,
                  borderRadius: BorderRadius.circular(AppRadius.md),
                  border: Border.all(color: AppColors.border),
                ),
                child: Image.asset(
                  'assets/images/brand_logo.jpg',
                  height: 68,
                  fit: BoxFit.contain,
                ),
              ),
              const SizedBox(height: AppSpacing.lg),
              Text(l10n.appTitle, style: AppTypography.displayLarge),
              const SizedBox(height: 4),
              Text(
                isHindi ? 'विद्यालय प्रबंधन मंच' : 'School Management Platform',
                style: AppTypography.bodyMedium.copyWith(color: AppColors.textSecondary),
              ),
              const SizedBox(height: AppSpacing.xl),
              TabBar(
                controller: _tabController,
                labelColor: AppColors.primary,
                unselectedLabelColor: AppColors.textSecondary,
                indicatorColor: AppColors.primary,
                tabs: [
                  Tab(text: l10n.parentLoginTab),
                  Tab(text: l10n.staffLoginTab),
                ],
              ),
              const SizedBox(height: AppSpacing.xl),
              AnimatedSize(
                duration: const Duration(milliseconds: 200),
                curve: Curves.easeInOut,
                child: _tabController.index == 0
                    ? _buildParentTab(l10n, isLoading, isHindi)
                    : _buildStaffTab(l10n, isLoading),
              ),
              if (kDebugMode) ...[
                const SizedBox(height: AppSpacing.md),
                TextButton(
                  onPressed: isLoading ? null : () => ref.read(authProvider.notifier).enterDemoMode(),
                  child: const Text('Preview Demo Workspace (Offline)'),
                ),
              ],
            ],
          ),
        ),
      ),
    );
  }

  Widget _buildParentTab(VidyalayaLocalizations l10n, bool isLoading, bool isHindi) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      mainAxisSize: MainAxisSize.min,
      children: [
        TextField(
          controller: _mobileController,
          keyboardType: TextInputType.phone,
          enabled: !_otpSent,
          decoration: InputDecoration(
            labelText: l10n.mobileNumberLabel,
            prefixText: '+91 ',
            prefixIcon: const Icon(Icons.phone_android),
          ),
        ),
        if (_otpSent) ...[
          const SizedBox(height: AppSpacing.lg),
          TextField(
            controller: _otpController,
            keyboardType: TextInputType.number,
            maxLength: 6,
            decoration: const InputDecoration(
              labelText: '6-digit OTP',
              prefixIcon: Icon(Icons.lock_outline),
            ),
          ),
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              TextButton(
                onPressed: isLoading
                    ? null
                    : () {
                        _cooldownTimer?.cancel();
                        _otpController.clear();
                        setState(() {
                          _otpSent = false;
                          _cooldownSeconds = 0;
                        });
                      },
                child: Text(isHindi ? 'नंबर बदलें' : 'Change number'),
              ),
              TextButton(
                onPressed: (isLoading || _cooldownSeconds > 0) ? null : _requestOtp,
                child: Text(
                  _cooldownSeconds > 0
                      ? 'Resend in ${_cooldownSeconds}s'
                      : (isHindi ? 'OTP पुनः भेजें' : 'Resend OTP'),
                ),
              ),
            ],
          ),
          const SizedBox(height: AppSpacing.sm),
          ElevatedButton(
            onPressed: isLoading ? null : _verifyOtp,
            child: isLoading
                ? const AppLoader.inline(color: Colors.white, size: 20)
                : Text(l10n.verifyOtpButton),
          ),
        ] else ...[
          const SizedBox(height: AppSpacing.xl),
          ElevatedButton(
            onPressed: isLoading ? null : _requestOtp,
            child: isLoading
                ? const AppLoader.inline(color: Colors.white, size: 20)
                : Text(l10n.requestOtpButton),
          ),
        ],
      ],
    );
  }

  Widget _buildStaffTab(VidyalayaLocalizations l10n, bool isLoading) {
    final authState = ref.watch(authProvider);
    if (authState.requiresMfa) {
      return Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        mainAxisSize: MainAxisSize.min,
        children: [
          Container(
            padding: const EdgeInsets.all(12),
            decoration: BoxDecoration(
              color: AppColors.primary.withValues(alpha: 0.08),
              borderRadius: BorderRadius.circular(AppRadius.md),
              border: Border.all(color: AppColors.primary.withValues(alpha: 0.25)),
            ),
            child: Row(
              children: [
                const Icon(Icons.security, color: AppColors.primary, size: 20),
                const SizedBox(width: 10),
                Expanded(
                  child: Text(
                    'Platform Operator verification required for ${authState.pendingMfaEmail ?? 'SuperAdmin'}.',
                    style: AppTypography.bodySmall.copyWith(color: AppColors.textPrimary),
                  ),
                ),
              ],
            ),
          ),
          const SizedBox(height: AppSpacing.lg),
          TextField(
            controller: _masterPinController,
            obscureText: _obscureMasterPin,
            autofocus: true,
            onSubmitted: (_) => isLoading ? null : _verifyMfa(),
            decoration: InputDecoration(
              labelText: 'Platform Master PIN / Passphrase',
              prefixIcon: const Icon(Icons.vpn_key_outlined),
              suffixIcon: IconButton(
                icon: Icon(_obscureMasterPin ? Icons.visibility_off : Icons.visibility),
                onPressed: () => setState(() => _obscureMasterPin = !_obscureMasterPin),
              ),
            ),
          ),
          const SizedBox(height: AppSpacing.md),
          Row(
            children: [
              TextButton(
                onPressed: isLoading
                    ? null
                    : () {
                        _masterPinController.clear();
                        ref.read(authProvider.notifier).cancelMfaChallenge();
                      },
                child: const Text('Back'),
              ),
              const Spacer(),
              Expanded(
                flex: 2,
                child: ElevatedButton(
                  onPressed: isLoading ? null : _verifyMfa,
                  child: isLoading
                      ? const AppLoader.inline(color: Colors.white, size: 20)
                      : const Text('Verify & Sign In'),
                ),
              ),
            ],
          ),
        ],
      );
    }

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      mainAxisSize: MainAxisSize.min,
      children: [
        TextField(
          controller: _emailController,
          keyboardType: TextInputType.emailAddress,
          decoration: const InputDecoration(
            labelText: 'Email Address',
            prefixIcon: Icon(Icons.email_outlined),
          ),
        ),
        const SizedBox(height: AppSpacing.lg),
        TextField(
          controller: _passwordController,
          obscureText: _obscurePassword,
          onSubmitted: (_) => isLoading ? null : _staffLogin(),
          decoration: InputDecoration(
            labelText: 'Password',
            prefixIcon: const Icon(Icons.lock_outline),
            suffixIcon: IconButton(
              icon: Icon(_obscurePassword ? Icons.visibility_off : Icons.visibility),
              onPressed: () => setState(() => _obscurePassword = !_obscurePassword),
            ),
          ),
        ),
        const SizedBox(height: AppSpacing.xl),
        ElevatedButton(
          onPressed: isLoading ? null : _staffLogin,
          child: isLoading
              ? const AppLoader.inline(color: Colors.white, size: 20)
              : Text(l10n.loginTitle),
        ),
      ],
    );
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final isLoading = ref.watch(authProvider.select((s) => s.isLoading));
    final isHindi = ref.watch(localeProvider).languageCode == 'hi';
    final isWide = MediaQuery.sizeOf(context).width >= 900;

    return Scaffold(
      backgroundColor: AppColors.background,
      body: isWide
          ? Row(
              children: [
                Expanded(
                  child: Container(
                    color: AppColors.primary,
                    padding: const EdgeInsets.all(48),
                    child: Center(
                      child: ConstrainedBox(
                        constraints: const BoxConstraints(maxWidth: 460),
                        child: Column(
                          mainAxisSize: MainAxisSize.min,
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Container(
                              padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 10),
                              decoration: BoxDecoration(
                                color: Colors.white,
                                borderRadius: BorderRadius.circular(14),
                              ),
                              child: Image.asset(
                                'assets/images/brand_logo.jpg',
                                height: 72,
                                fit: BoxFit.contain,
                              ),
                            ),
                            const SizedBox(height: 18),
                            AnimatedBuilder(
                              animation: _floatController,
                              builder: (context, child) {
                                final dy = -6.0 * _floatController.value;
                                return Transform.translate(offset: Offset(0, dy), child: child);
                              },
                              child: ClipRRect(
                                borderRadius: BorderRadius.circular(20),
                                child: Image.asset(
                                  'assets/images/login_hero.jpg',
                                  height: 220,
                                  width: double.infinity,
                                  fit: BoxFit.cover,
                                ),
                              ),
                            ),
                            const SizedBox(height: 24),
                            const Text(
                              'Vidyalaya',
                              style: TextStyle(
                                fontSize: 36,
                                fontWeight: FontWeight.bold,
                                color: Colors.white,
                              ),
                            ),
                            const SizedBox(height: 12),
                            Text(
                              isHindi
                                  ? 'भारतीय K-12 विद्यालयों के लिए ऑफ़लाइन-प्रथम डिजिटल परिसर।'
                                  : 'Offline-first school operations, attendance, report cards, and parent communication for Indian K-12 schools.',
                              style: TextStyle(
                                fontSize: 16,
                                height: 1.5,
                                color: Colors.white.withValues(alpha: 0.9),
                              ),
                            ),
                            const SizedBox(height: 24),
                            const _FeatureBullet(icon: Icons.offline_bolt_outlined, text: 'Works offline for classroom attendance & marks'),
                            const SizedBox(height: 12),
                            const _FeatureBullet(icon: Icons.verified_user_outlined, text: 'Role-scoped workspaces for Principal, Teacher & Parent'),
                            const SizedBox(height: 12),
                            const _FeatureBullet(icon: Icons.translate, text: 'Full English & हिन्दी bilingual support'),
                          ],
                        ),
                      ),
                    ),
                  ),
                ),
                Expanded(
                  child: Center(
                    child: SingleChildScrollView(
                      padding: const EdgeInsets.all(AppSpacing.xl),
                      child: FadeTransition(
                        opacity: _fadeAnimation,
                        child: SlideTransition(
                          position: _slideAnimation,
                          child: _buildAuthCard(l10n, isLoading, isHindi),
                        ),
                      ),
                    ),
                  ),
                ),
              ],
            )
          : Center(
              child: SingleChildScrollView(
                padding: const EdgeInsets.all(AppSpacing.xl),
                child: FadeTransition(
                  opacity: _fadeAnimation,
                  child: SlideTransition(
                    position: _slideAnimation,
                    child: Column(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        ConstrainedBox(
                          constraints: const BoxConstraints(maxWidth: 440),
                          child: ClipRRect(
                            borderRadius: BorderRadius.circular(16),
                            child: Image.asset(
                              'assets/images/login_hero.jpg',
                              height: 140,
                              width: double.infinity,
                              fit: BoxFit.cover,
                            ),
                          ),
                        ),
                        const SizedBox(height: AppSpacing.md),
                        _buildAuthCard(l10n, isLoading, isHindi),
                      ],
                    ),
                  ),
                ),
              ),
            ),
    );
  }
}

class _FeatureBullet extends StatelessWidget {
  final IconData icon;
  final String text;

  const _FeatureBullet({required this.icon, required this.text});

  @override
  Widget build(BuildContext context) {
    return Row(
      children: [
        Icon(icon, color: Colors.white, size: 20),
        const SizedBox(width: 12),
        Expanded(
          child: Text(
            text,
            style: TextStyle(color: Colors.white.withValues(alpha: 0.92), fontSize: 14),
          ),
        ),
      ],
    );
  }
}
