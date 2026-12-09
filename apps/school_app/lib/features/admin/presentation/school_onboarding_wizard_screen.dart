import 'package:core/core.dart';
import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:l10n/l10n.dart';
import '../../../core/errors/error_presenter.dart';
import '../../../core/state/app_providers.dart';

class SchoolOnboardingWizardScreen extends ConsumerStatefulWidget {
  const SchoolOnboardingWizardScreen({super.key});

  @override
  ConsumerState<SchoolOnboardingWizardScreen> createState() => _SchoolOnboardingWizardScreenState();
}

class _SchoolOnboardingWizardScreenState extends ConsumerState<SchoolOnboardingWizardScreen> {
  final _step0FormKey = GlobalKey<FormState>();
  bool _step0Submitted = false;
  final _step1FormKey = GlobalKey<FormState>();
  bool _step1Submitted = false;
  int _currentStep = 0;
  bool _isSaving = false;

  // Step 1: School Identity & Principal
  final _schoolNameCtrl = TextEditingController(text: 'Delhi Public School, Sector 4');
  final _schoolCodeCtrl = TextEditingController(text: 'DPS-SEC4');
  final _affiliationNoCtrl = TextEditingController(text: 'CBSE-2130842');
  final _addressCtrl = TextEditingController(text: 'Sector 4, Bokaro Steel City, Jharkhand 827004');
  final _emailCtrl = TextEditingController(text: 'principal@dpsbokaro.com');
  final _phoneCtrl = TextEditingController(text: '+916542265001');
  final _principalNameCtrl = TextEditingController();
  final _principalEmailCtrl = TextEditingController();
  final _principalMobileCtrl = TextEditingController();
  final _principalTempPasswordCtrl = TextEditingController();
  final _maxStudentsCtrl = TextEditingController(text: '1500');
  String _selectedBoard = 'CBSE';

  // Step 2: Academic Year
  final _academicYearCtrl = TextEditingController(text: '2026-2027');
  final _startDateCtrl = TextEditingController(text: '01-04-2026');
  final _endDateCtrl = TextEditingController(text: '31-03-2027');
  TimeOfDay _cutOffTime = const TimeOfDay(hour: 11, minute: 0);

  // Step 3: Class & Section Matrix
  final List<String> _selectedClasses = [
    'Class 1', 'Class 2', 'Class 3', 'Class 4', 'Class 5',
    'Class 6', 'Class 7', 'Class 8', 'Class 9', 'Class 10',
    'Class 11-Sci', 'Class 12-Sci'
  ];
  final List<String> _sections = ['A', 'B'];

  @override
  void dispose() {
    _schoolNameCtrl.dispose();
    _schoolCodeCtrl.dispose();
    _affiliationNoCtrl.dispose();
    _addressCtrl.dispose();
    _emailCtrl.dispose();
    _phoneCtrl.dispose();
    _principalNameCtrl.dispose();
    _principalEmailCtrl.dispose();
    _principalMobileCtrl.dispose();
    _principalTempPasswordCtrl.dispose();
    _maxStudentsCtrl.dispose();
    _academicYearCtrl.dispose();
    _startDateCtrl.dispose();
    _endDateCtrl.dispose();
    super.dispose();
  }

  Future<void> _completeOnboarding() async {
    setState(() => _isSaving = true);
    try {
      final api = ref.read(apiClientProvider);
      final res = await api.createPlatformSchool(
        name: _schoolNameCtrl.text.trim(),
        code: _schoolCodeCtrl.text.trim(),
        board: _selectedBoard,
        timeZone: 'Asia/Kolkata',
        maxStudents: int.tryParse(_maxStudentsCtrl.text.trim()) ?? 1500,
        contactEmail: _emailCtrl.text.trim(),
        contactMobile: _phoneCtrl.text.replaceAll(' ', ''),
        principalName: _principalNameCtrl.text.trim(),
        principalEmail: _principalEmailCtrl.text.trim().isNotEmpty
            ? _principalEmailCtrl.text.trim()
            : _emailCtrl.text.trim(),
        principalMobile: _principalMobileCtrl.text.trim().isNotEmpty
            ? _principalMobileCtrl.text.replaceAll(' ', '')
            : _phoneCtrl.text.replaceAll(' ', ''),
        principalTemporaryPassword: _principalTempPasswordCtrl.text.trim(),
      );
      if (!mounted) return;
      setState(() => _isSaving = false);

      final principalEmail = res['principalEmail']?.toString() ?? _emailCtrl.text.trim();
      final tempPassword = res['temporaryPassword']?.toString() ?? '';

      await showDialog<void>(
        context: context,
        barrierDismissible: false,
        builder: (ctx) => AlertDialog(
          title: const Row(
            children: [
              Icon(Icons.verified_user, color: AppColors.success),
              SizedBox(width: 8),
              Text('School Provisioned'),
            ],
          ),
          content: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              const Text(
                'Hand over these one-time credentials to the School Principal. They will be required to set a new password on first login.',
              ),
              const SizedBox(height: 16),
              SelectableText('Principal Email: $principalEmail', style: AppTypography.bodyMedium),
              const SizedBox(height: 6),
              SelectableText('Temporary Password: $tempPassword', style: AppTypography.titleMedium),
            ],
          ),
          actions: [
            TextButton.icon(
              icon: const Icon(Icons.copy, size: 18),
              label: const Text('Copy Credentials'),
              onPressed: () {
                Clipboard.setData(ClipboardData(
                  text: 'Vidyalaya Principal Login\nEmail: $principalEmail\nTemporary Password: $tempPassword',
                ));
                ScaffoldMessenger.of(ctx).showSnackBar(
                  const SnackBar(content: Text('Credentials copied to clipboard.')),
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

      if (!mounted) return;
      context.go('/platform/schools');
    } catch (e) {
      if (!mounted) return;
      setState(() => _isSaving = false);
      ErrorPresenter.showSnackBar(
        context,
        e,
        fallback: 'Unable to provision school. Please check the details and try again.',
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('School Onboarding Wizard', style: AppTypography.titleMedium),
        leading: IconButton(
          icon: const Icon(Icons.arrow_back),
          onPressed: () {
            if (_currentStep > 0) {
              setState(() => _currentStep--);
            } else {
              context.go('/platform/schools');
            }
          },
        ),
      ),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(24),
        child: Center(
          child: ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 960),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                // Header
                Row(
                  children: [
                    Container(
                      padding: const EdgeInsets.all(12),
                      decoration: BoxDecoration(
                        color: AppColors.primary.withOpacity(0.1),
                        borderRadius: BorderRadius.circular(12),
                      ),
                      child: const Icon(Icons.apartment, color: AppColors.primary, size: 28),
                    ),
                    const SizedBox(width: 16),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          const Text('Setup New School Institution', style: AppTypography.displayLarge),
                          const SizedBox(height: 4),
                          Text(
                            'Configure school profile, academic calendar, classroom hierarchy, and initial data feed.',
                            style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                          ),
                        ],
                      ),
                    ),
                  ],
                ),
                const SizedBox(height: 24),

                // Stepper Indicator
                Container(
                  padding: const EdgeInsets.symmetric(horizontal: 20, vertical: 16),
                  decoration: BoxDecoration(
                    color: context.surfaceColor,
                    borderRadius: BorderRadius.circular(16),
                    border: Border.all(color: context.borderColor),
                  ),
                  child: Row(
                    children: [
                      _StepBadge(number: 1, title: 'School Profile', isActive: _currentStep == 0, isCompleted: _currentStep > 0),
                      Expanded(child: Divider(indent: 12, endIndent: 12, color: context.borderColor)),
                      _StepBadge(number: 2, title: 'Academic Year', isActive: _currentStep == 1, isCompleted: _currentStep > 1),
                      Expanded(child: Divider(indent: 12, endIndent: 12, color: context.borderColor)),
                      _StepBadge(number: 3, title: 'Classes & Sections', isActive: _currentStep == 2, isCompleted: _currentStep > 2),
                      Expanded(child: Divider(indent: 12, endIndent: 12, color: context.borderColor)),
                      _StepBadge(number: 4, title: 'Data Feed', isActive: _currentStep == 3, isCompleted: false),
                    ],
                  ),
                ),
                const SizedBox(height: 24),

                // Wizard Steps
                if (_currentStep == 0) _buildProfileStep(),
                if (_currentStep == 1) _buildAcademicYearStep(),
                if (_currentStep == 2) _buildClassesStep(),
                if (_currentStep == 3) _buildDataFeedStep(),
              ],
            ),
          ),
        ),
      ),
    );
  }

  // STEP 0: School Profile
  Widget _buildProfileStep() {
    final l10n = VidyalayaLocalizations.of(context);
    return Card(
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(16),
        side: BorderSide(color: context.borderColor),
      ),
      child: Padding(
        padding: const EdgeInsets.all(24),
        child: Form(
          key: _step0FormKey,
          autovalidateMode: _step0Submitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              const Text('School Profile & Identification', style: AppTypography.titleMedium),
              const SizedBox(height: 8),
              Text(
                'Enter the legal school information that will appear on official school records.',
                style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
              ),
              const SizedBox(height: 20),
              Row(
                children: [
                  Expanded(
                    flex: 3,
                    child: TextFormField(
                      controller: _schoolNameCtrl,
                      validator: AppValidators.required(l10n),
                      decoration: const InputDecoration(
                        labelText: 'Official School Name *',
                        border: OutlineInputBorder(),
                        prefixIcon: Icon(Icons.school_outlined),
                      ),
                    ),
                  ),
                  const SizedBox(width: 16),
                  Expanded(
                    flex: 1,
                    child: TextFormField(
                      controller: _schoolCodeCtrl,
                      inputFormatters: AppInputFormatters.code,
                      validator: AppValidators.code(l10n),
                      decoration: const InputDecoration(
                        labelText: 'School Code *',
                        border: OutlineInputBorder(),
                      ),
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 16),
              Row(
                children: [
                  Expanded(
                    child: DropdownButtonFormField<String>(
                      value: _selectedBoard,
                      decoration: const InputDecoration(
                        labelText: 'Affiliation Board *',
                        border: OutlineInputBorder(),
                      ),
                      items: const [
                        DropdownMenuItem(value: 'CBSE', child: Text('CBSE (Central Board)')),
                        DropdownMenuItem(value: 'ICSE', child: Text('ICSE / CISCE')),
                        DropdownMenuItem(value: 'StateBoard', child: Text('State Education Board')),
                        DropdownMenuItem(value: 'IB', child: Text('International Baccalaureate (IB)')),
                      ],
                      onChanged: (val) {
                        if (val != null) setState(() => _selectedBoard = val);
                      },
                    ),
                  ),
                  const SizedBox(width: 16),
                  Expanded(
                    child: TextFormField(
                      controller: _affiliationNoCtrl,
                      decoration: const InputDecoration(
                        labelText: 'Affiliation / Registration No.',
                        border: OutlineInputBorder(),
                      ),
                    ),
                  ),
                  const SizedBox(width: 16),
                  Expanded(
                    child: TextFormField(
                      controller: _maxStudentsCtrl,
                      keyboardType: TextInputType.number,
                      inputFormatters: AppInputFormatters.digitsOnly(maxLength: 6),
                      validator: AppValidators.numberRange(l10n, 10, 50000),
                      decoration: const InputDecoration(
                        labelText: 'Max Student Capacity *',
                        border: OutlineInputBorder(),
                        prefixIcon: Icon(Icons.groups_outlined),
                      ),
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 16),
              TextFormField(
                controller: _addressCtrl,
                validator: AppValidators.required(l10n),
                decoration: const InputDecoration(
                  labelText: 'Campus Address & Postal Code *',
                  border: OutlineInputBorder(),
                  prefixIcon: Icon(Icons.place_outlined),
                ),
              ),
              const SizedBox(height: 16),
              Row(
                children: [
                  Expanded(
                    child: TextFormField(
                      controller: _emailCtrl,
                      keyboardType: TextInputType.emailAddress,
                      validator: AppValidators.email(l10n),
                      decoration: const InputDecoration(
                        labelText: 'Official Email *',
                        border: OutlineInputBorder(),
                        prefixIcon: Icon(Icons.email_outlined),
                      ),
                    ),
                  ),
                  const SizedBox(width: 16),
                  Expanded(
                    child: TextFormField(
                      controller: _phoneCtrl,
                      keyboardType: TextInputType.phone,
                      validator: AppValidators.indianMobile(l10n),
                      decoration: const InputDecoration(
                        labelText: 'Official Phone *',
                        border: OutlineInputBorder(),
                        prefixIcon: Icon(Icons.phone_outlined),
                      ),
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 24),
              const Divider(),
              const SizedBox(height: 16),
              const Text('Initial Principal Account (One-Time Handoff)', style: AppTypography.titleMedium),
              const SizedBox(height: 6),
              Text(
                'Creates the Principal login for this school. Leave Temporary Password blank to auto-generate a secure one.',
                style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
              ),
              const SizedBox(height: 16),
              Row(
                children: [
                  Expanded(
                    child: TextFormField(
                      controller: _principalNameCtrl,
                      validator: AppValidators.required(l10n),
                      decoration: const InputDecoration(
                        labelText: 'Principal Name *',
                        border: OutlineInputBorder(),
                        prefixIcon: Icon(Icons.person_outline),
                      ),
                    ),
                  ),
                  const SizedBox(width: 16),
                  Expanded(
                    child: TextFormField(
                      controller: _principalEmailCtrl,
                      keyboardType: TextInputType.emailAddress,
                      validator: AppValidators.email(l10n, isRequired: false),
                      decoration: const InputDecoration(
                        labelText: 'Principal Login Email (defaults to Official Email)',
                        border: OutlineInputBorder(),
                        prefixIcon: Icon(Icons.alternate_email),
                      ),
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 16),
              Row(
                children: [
                  Expanded(
                    child: TextFormField(
                      controller: _principalMobileCtrl,
                      keyboardType: TextInputType.phone,
                      inputFormatters: AppInputFormatters.indianMobile,
                      validator: AppValidators.indianMobile(l10n, isRequired: false),
                      decoration: const InputDecoration(
                        labelText: 'Principal Mobile (defaults to Official Phone)',
                        border: OutlineInputBorder(),
                        prefixIcon: Icon(Icons.phone_android),
                      ),
                    ),
                  ),
                  const SizedBox(width: 16),
                  Expanded(
                    child: TextFormField(
                      controller: _principalTempPasswordCtrl,
                      validator: AppValidators.minLength(l10n, 8, isRequired: false),
                      decoration: const InputDecoration(
                        labelText: 'Temporary Password (optional)',
                        border: OutlineInputBorder(),
                        prefixIcon: Icon(Icons.password_outlined),
                      ),
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 28),
              Row(
                mainAxisAlignment: MainAxisAlignment.end,
                children: [
                  FilledButton.icon(
                    icon: const Icon(Icons.arrow_forward, size: 18),
                    label: const Text('Next: Academic Calendar'),
                    onPressed: () {
                      if (!(_step0FormKey.currentState?.validate() ?? false)) {
                        setState(() => _step0Submitted = true);
                        return;
                      }
                      setState(() => _currentStep = 1);
                    },
                  ),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }

  // STEP 1: Academic Year
  Widget _buildAcademicYearStep() {
    final l10n = VidyalayaLocalizations.of(context);
    return Card(
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(16),
        side: BorderSide(color: context.borderColor),
      ),
      child: Padding(
        padding: const EdgeInsets.all(24),
        child: Form(
          key: _step1FormKey,
          autovalidateMode: _step1Submitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              const Text('Academic Calendar & Terms', style: AppTypography.titleMedium),
              const SizedBox(height: 8),
              Text(
                'Establish the active academic session, term weightages, and the daily attendance notification cut-off.',
                style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
              ),
              const SizedBox(height: 20),
              Row(
                children: [
                  Expanded(
                    child: TextFormField(
                      controller: _academicYearCtrl,
                      validator: AppValidators.required(l10n),
                      decoration: const InputDecoration(
                        labelText: 'Academic Year Name *',
                        hintText: 'e.g. 2026-2027',
                        border: OutlineInputBorder(),
                        prefixIcon: Icon(Icons.calendar_today_outlined),
                      ),
                    ),
                  ),
                  const SizedBox(width: 16),
                  Expanded(
                    child: TextFormField(
                      controller: _startDateCtrl,
                      validator: AppValidators.ddMmYyyy(l10n),
                      decoration: const InputDecoration(
                        labelText: 'Session Start Date *',
                        hintText: 'DD-MM-YYYY',
                        border: OutlineInputBorder(),
                      ),
                    ),
                  ),
                  const SizedBox(width: 16),
                  Expanded(
                    child: TextFormField(
                      controller: _endDateCtrl,
                      validator: AppValidators.compose([
                        AppValidators.ddMmYyyy(l10n),
                        (v) {
                          final start = InputValidators.parseDdMmYyyy(_startDateCtrl.text);
                          final end = InputValidators.parseDdMmYyyy(v ?? '');
                          if (start != null && end != null && end.isBefore(start)) {
                            return l10n.valEndDateBeforeStart;
                          }
                          return null;
                        },
                      ]),
                      decoration: const InputDecoration(
                        labelText: 'Session End Date *',
                        hintText: 'DD-MM-YYYY',
                        border: OutlineInputBorder(),
                      ),
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 20),
              const Text('Daily Attendance Absentee Cut-Off Time', style: AppTypography.titleSmall),
              const SizedBox(height: 8),
              Container(
                padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
                decoration: BoxDecoration(
                  color: context.backgroundColor,
                  borderRadius: BorderRadius.circular(12),
                  border: Border.all(color: context.borderColor),
                ),
                child: Row(
                  children: [
                    const Icon(Icons.alarm, color: AppColors.primary),
                    const SizedBox(width: 12),
                    Text(
                      _cutOffTime.format(context),
                      style: AppTypography.titleMedium.copyWith(fontWeight: FontWeight.bold),
                    ),
                    const Spacer(),
                    OutlinedButton(
                      onPressed: () async {
                        final picked = await showTimePicker(context: context, initialTime: _cutOffTime);
                        if (picked != null) setState(() => _cutOffTime = picked);
                      },
                      child: const Text('Change Cut-Off Time'),
                    ),
                  ],
                ),
              ),
              const SizedBox(height: 28),
              Row(
                mainAxisAlignment: MainAxisAlignment.spaceBetween,
                children: [
                  OutlinedButton.icon(
                    icon: const Icon(Icons.arrow_back, size: 18),
                    label: const Text('Back'),
                    onPressed: () => setState(() => _currentStep = 0),
                  ),
                  FilledButton.icon(
                    icon: const Icon(Icons.arrow_forward, size: 18),
                    label: const Text('Next: Classes & Sections'),
                    onPressed: () {
                      if (!(_step1FormKey.currentState?.validate() ?? false)) {
                        setState(() => _step1Submitted = true);
                        return;
                      }
                      setState(() => _currentStep = 2);
                    },
                  ),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }

  // STEP 2: Classes & Sections
  Widget _buildClassesStep() {
    return Card(
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(16),
        side: BorderSide(color: context.borderColor),
      ),
      child: Padding(
        padding: const EdgeInsets.all(24),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Text('Classroom & Section Hierarchy', style: AppTypography.titleMedium),
            const SizedBox(height: 8),
            Text(
              'Select standard grade levels to generate. Each class will automatically be provisioned with sections ${_sections.join(", ")}.',
              style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
            ),
            const SizedBox(height: 20),

            Wrap(
              spacing: 8,
              runSpacing: 8,
              children: [
                for (final cls in [
                  'Class 1', 'Class 2', 'Class 3', 'Class 4', 'Class 5',
                  'Class 6', 'Class 7', 'Class 8', 'Class 9', 'Class 10',
                  'Class 11-Sci', 'Class 11-Com', 'Class 12-Sci', 'Class 12-Com'
                ])
                  FilterChip(
                    label: Text(cls),
                    selected: _selectedClasses.contains(cls),
                    onSelected: (selected) {
                      setState(() {
                        if (selected) {
                          _selectedClasses.add(cls);
                        } else {
                          _selectedClasses.remove(cls);
                        }
                      });
                    },
                  ),
              ],
            ),
            const SizedBox(height: 20),

            Container(
              padding: const EdgeInsets.all(16),
              decoration: BoxDecoration(
                color: context.backgroundColor,
                borderRadius: BorderRadius.circular(12),
                border: Border.all(color: context.borderColor),
              ),
              child: Row(
                children: [
                  const Icon(Icons.info_outline, color: AppColors.primary),
                  const SizedBox(width: 12),
                  Expanded(
                    child: Text(
                      'Ready to provision ${_selectedClasses.length} classes and ${_selectedClasses.length * _sections.length} total sections.',
                      style: AppTypography.bodySmall,
                    ),
                  ),
                ],
              ),
            ),
            const SizedBox(height: 28),
            Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                OutlinedButton.icon(
                  icon: const Icon(Icons.arrow_back, size: 18),
                  label: const Text('Back'),
                  onPressed: () => setState(() => _currentStep = 1),
                ),
                FilledButton.icon(
                  icon: const Icon(Icons.arrow_forward, size: 18),
                  label: const Text('Next: Data Feed Options'),
                  onPressed: () => setState(() => _currentStep = 3),
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }

  // STEP 3: Data Feed & Onboarding Complete
  Widget _buildDataFeedStep() {
    return Card(
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(16),
        side: BorderSide(color: context.borderColor),
      ),
      child: Padding(
        padding: const EdgeInsets.all(24),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Text('4. Initial Data Ingestion & Ready State', style: AppTypography.titleMedium),
            const SizedBox(height: 8),
            Text(
              'Your school structure is ready to be saved! Choose how you would like to populate student and staff records.',
              style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
            ),
            const SizedBox(height: 24),

            // Ingestion Choices
            Container(
              padding: const EdgeInsets.all(20),
              decoration: BoxDecoration(
                color: AppColors.primary.withOpacity(0.04),
                borderRadius: BorderRadius.circular(16),
                border: Border.all(color: AppColors.primary.withOpacity(0.3)),
              ),
              child: Row(
                children: [
                  const Icon(Icons.upload_file, size: 36, color: AppColors.primary),
                  const SizedBox(width: 16),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        const Text('Launch CSV Import Wizard (Bulk Onboarding)', style: AppTypography.titleMedium),
                        const SizedBox(height: 4),
                        Text(
                          'Upload student admission sheets, guardian contacts, and teacher assignments via pre-validated CSV files.',
                          style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                        ),
                      ],
                    ),
                  ),
                  FilledButton.tonal(
                    onPressed: () => context.push('/admin/import'),
                    child: const Text('Launch CSV Import'),
                  ),
                ],
              ),
            ),
            const SizedBox(height: 20),

            Container(
              padding: const EdgeInsets.all(20),
              decoration: BoxDecoration(
                color: context.backgroundColor,
                borderRadius: BorderRadius.circular(16),
                border: Border.all(color: context.borderColor),
              ),
              child: Row(
                children: [
                  Icon(Icons.person_add_outlined, size: 36, color: context.textSecondaryColor),
                  const SizedBox(width: 16),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        const Text('Manual Data Entry Later', style: AppTypography.titleMedium),
                        const SizedBox(height: 4),
                        Text(
                          'Finish tenant setup now. Administrators can manually add students and teachers from the dashboard anytime.',
                          style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                        ),
                      ],
                    ),
                  ),
                ],
              ),
            ),
            const SizedBox(height: 32),

            Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                OutlinedButton.icon(
                  icon: const Icon(Icons.arrow_back, size: 18),
                  label: const Text('Back'),
                  onPressed: () => setState(() => _currentStep = 2),
                ),
                FilledButton.icon(
                  icon: _isSaving
                      ? const SizedBox(width: 18, height: 18, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
                      : const Icon(Icons.check, size: 18),
                  label: Text(_isSaving ? 'Provisioning School...' : 'Complete Setup & Save'),
                  onPressed: _isSaving ? null : _completeOnboarding,
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }
}

class _StepBadge extends StatelessWidget {
  final int number;
  final String title;
  final bool isActive;
  final bool isCompleted;

  const _StepBadge({
    required this.number,
    required this.title,
    required this.isActive,
    required this.isCompleted,
  });

  @override
  Widget build(BuildContext context) {
    Color badgeColor;
    Color textColor;
    if (isCompleted) {
      badgeColor = AppColors.success;
      textColor = Colors.white;
    } else if (isActive) {
      badgeColor = AppColors.primary;
      textColor = Colors.white;
    } else {
      badgeColor = context.borderColor;
      textColor = AppColors.textMuted;
    }

    return Row(
      children: [
        CircleAvatar(
          radius: 12,
          backgroundColor: badgeColor,
          child: isCompleted
              ? const Icon(Icons.check, size: 14, color: Colors.white)
              : Text('$number', style: TextStyle(color: textColor, fontSize: 11, fontWeight: FontWeight.bold)),
        ),
        const SizedBox(width: 6),
        Text(
          title,
          style: AppTypography.titleSmall.copyWith(
            color: isActive ? AppColors.primary : (isCompleted ? context.textPrimaryColor : AppColors.textMuted),
            fontWeight: isActive ? FontWeight.bold : FontWeight.w500,
            fontSize: 12,
          ),
        ),
      ],
    );
  }
}
