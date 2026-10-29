import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';

class SchoolOnboardingWizardScreen extends StatefulWidget {
  const SchoolOnboardingWizardScreen({super.key});

  @override
  State<SchoolOnboardingWizardScreen> createState() => _SchoolOnboardingWizardScreenState();
}

class _SchoolOnboardingWizardScreenState extends State<SchoolOnboardingWizardScreen> {
  int _currentStep = 0;
  bool _isSaving = false;

  // Step 1: School Identity
  final _schoolNameCtrl = TextEditingController(text: 'Delhi Public School, Sector 4');
  final _schoolCodeCtrl = TextEditingController(text: 'DPS-SEC4');
  final _affiliationNoCtrl = TextEditingController(text: 'CBSE-2130842');
  final _addressCtrl = TextEditingController(text: 'Sector 4, Bokaro Steel City, Jharkhand 827004');
  final _emailCtrl = TextEditingController(text: 'principal@dpsbokaro.com');
  final _phoneCtrl = TextEditingController(text: '+91 6542 265 001');
  String _selectedBoard = 'CBSE';
  final String _selectedTimeZone = 'Asia/Kolkata (IST +05:30)';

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
    _academicYearCtrl.dispose();
    _startDateCtrl.dispose();
    _endDateCtrl.dispose();
    super.dispose();
  }

  Future<void> _completeOnboarding() async {
    setState(() => _isSaving = true);
    await Future.delayed(const Duration(milliseconds: 1000));
    if (!mounted) return;
    setState(() => _isSaving = false);

    ScaffoldMessenger.of(context).showSnackBar(
      const SnackBar(
        content: Text('School tenant and academic structure provisioned successfully!'),
        backgroundColor: AppColors.success,
      ),
    );

    context.go('/dashboard');
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: AppColors.background,
      appBar: AppBar(
        title: const Text('School Onboarding Wizard', style: AppTypography.titleMedium),
        leading: IconButton(
          icon: const Icon(Icons.arrow_back),
          onPressed: () {
            if (_currentStep > 0) {
              setState(() => _currentStep--);
            } else {
              context.go('/dashboard');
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
                            style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary),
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
                    color: AppColors.surface,
                    borderRadius: BorderRadius.circular(16),
                    border: Border.all(color: AppColors.border),
                  ),
                  child: Row(
                    children: [
                      _StepBadge(number: 1, title: 'School Profile', isActive: _currentStep == 0, isCompleted: _currentStep > 0),
                      const Expanded(child: Divider(indent: 12, endIndent: 12, color: AppColors.border)),
                      _StepBadge(number: 2, title: 'Academic Year', isActive: _currentStep == 1, isCompleted: _currentStep > 1),
                      const Expanded(child: Divider(indent: 12, endIndent: 12, color: AppColors.border)),
                      _StepBadge(number: 3, title: 'Classes & Sections', isActive: _currentStep == 2, isCompleted: _currentStep > 2),
                      const Expanded(child: Divider(indent: 12, endIndent: 12, color: AppColors.border)),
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
    return Card(
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(16),
        side: const BorderSide(color: AppColors.border),
      ),
      child: Padding(
        padding: const EdgeInsets.all(24),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Text('School Profile & Identification', style: AppTypography.titleMedium),
            const SizedBox(height: 8),
            Text(
              'Enter legal school information. This will be printed on report cards and DLT-SMS registrations.',
              style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary),
            ),
            const SizedBox(height: 20),
            Row(
              children: [
                Expanded(
                  flex: 3,
                  child: TextField(
                    controller: _schoolNameCtrl,
                    decoration: const InputDecoration(
                      labelText: 'Official School Name',
                      border: OutlineInputBorder(),
                      prefixIcon: Icon(Icons.school_outlined),
                    ),
                  ),
                ),
                const SizedBox(width: 16),
                Expanded(
                  flex: 1,
                  child: TextField(
                    controller: _schoolCodeCtrl,
                    decoration: const InputDecoration(
                      labelText: 'School Code',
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
                      labelText: 'Affiliation Board',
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
                  child: TextField(
                    controller: _affiliationNoCtrl,
                    decoration: const InputDecoration(
                      labelText: 'Affiliation / Registration No.',
                      border: OutlineInputBorder(),
                    ),
                  ),
                ),
              ],
            ),
            const SizedBox(height: 16),
            TextField(
              controller: _addressCtrl,
              decoration: const InputDecoration(
                labelText: 'Campus Address & Postal Code',
                border: OutlineInputBorder(),
                prefixIcon: Icon(Icons.place_outlined),
              ),
            ),
            const SizedBox(height: 16),
            Row(
              children: [
                Expanded(
                  child: TextField(
                    controller: _emailCtrl,
                    decoration: const InputDecoration(
                      labelText: 'Official Email',
                      border: OutlineInputBorder(),
                      prefixIcon: Icon(Icons.email_outlined),
                    ),
                  ),
                ),
                const SizedBox(width: 16),
                Expanded(
                  child: TextField(
                    controller: _phoneCtrl,
                    decoration: const InputDecoration(
                      labelText: 'Official Phone',
                      border: OutlineInputBorder(),
                      prefixIcon: Icon(Icons.phone_outlined),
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
                  onPressed: () => setState(() => _currentStep = 1),
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }

  // STEP 1: Academic Year
  Widget _buildAcademicYearStep() {
    return Card(
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(16),
        side: const BorderSide(color: AppColors.border),
      ),
      child: Padding(
        padding: const EdgeInsets.all(24),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Text('Academic Calendar & Terms', style: AppTypography.titleMedium),
            const SizedBox(height: 8),
            Text(
              'Establish the active academic session, term weightages, and the daily attendance notification cut-off.',
              style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary),
            ),
            const SizedBox(height: 20),
            Row(
              children: [
                Expanded(
                  child: TextField(
                    controller: _academicYearCtrl,
                    decoration: const InputDecoration(
                      labelText: 'Academic Year Name',
                      hintText: 'e.g. 2026-2027',
                      border: OutlineInputBorder(),
                      prefixIcon: Icon(Icons.calendar_today_outlined),
                    ),
                  ),
                ),
                const SizedBox(width: 16),
                Expanded(
                  child: TextField(
                    controller: _startDateCtrl,
                    decoration: const InputDecoration(
                      labelText: 'Session Start Date',
                      hintText: 'DD-MM-YYYY',
                      border: OutlineInputBorder(),
                    ),
                  ),
                ),
                const SizedBox(width: 16),
                Expanded(
                  child: TextField(
                    controller: _endDateCtrl,
                    decoration: const InputDecoration(
                      labelText: 'Session End Date',
                      hintText: 'DD-MM-YYYY',
                      border: OutlineInputBorder(),
                    ),
                  ),
                ),
              ],
            ),
            const SizedBox(height: 20),
            const Text('Daily Attendance Absentee Cut-Off Time (DLT-SMS dispatch trigger)', style: AppTypography.titleSmall),
            const SizedBox(height: 8),
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
              decoration: BoxDecoration(
                color: AppColors.background,
                borderRadius: BorderRadius.circular(12),
                border: Border.all(color: AppColors.border),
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
                  onPressed: () => setState(() => _currentStep = 2),
                ),
              ],
            ),
          ],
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
        side: const BorderSide(color: AppColors.border),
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
              style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary),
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
                color: AppColors.background,
                borderRadius: BorderRadius.circular(12),
                border: Border.all(color: AppColors.border),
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
        side: const BorderSide(color: AppColors.border),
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
              style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary),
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
                          style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary),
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
                color: AppColors.background,
                borderRadius: BorderRadius.circular(16),
                border: Border.all(color: AppColors.border),
              ),
              child: Row(
                children: [
                  const Icon(Icons.person_add_outlined, size: 36, color: AppColors.textSecondary),
                  const SizedBox(width: 16),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        const Text('Manual Data Entry Later', style: AppTypography.titleMedium),
                        const SizedBox(height: 4),
                        Text(
                          'Finish tenant setup now. Administrators can manually add students and teachers from the dashboard anytime.',
                          style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary),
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
      badgeColor = AppColors.border;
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
            color: isActive ? AppColors.primary : (isCompleted ? AppColors.textPrimary : AppColors.textMuted),
            fontWeight: isActive ? FontWeight.bold : FontWeight.w500,
            fontSize: 12,
          ),
        ),
      ],
    );
  }
}
