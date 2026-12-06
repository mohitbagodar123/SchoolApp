import 'dart:typed_data';

import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../../core/errors/error_presenter.dart';
import '../../../core/state/app_providers.dart';
import '../../../core/utils/file_download_helper.dart';

class CsvImportWizardScreen extends ConsumerStatefulWidget {
  const CsvImportWizardScreen({super.key});

  @override
  ConsumerState<CsvImportWizardScreen> createState() =>
      _CsvImportWizardScreenState();
}

class _CsvImportWizardScreenState extends ConsumerState<CsvImportWizardScreen> {
  int _currentStep = 0;
  String _selectedType = 'Students';
  bool _isDryRun = true;
  bool _isValidating = false;
  bool _isCommitting = false;
  bool _hasCommitted = false;
  bool _isDownloadingTemplate = false;

  // Selected sample file state
  String _selectedFileName = 'dps_students_batch_2026.csv';
  int _fileSizeBytes = 48512;
  bool _hasFileSelected = true;

  // Simulated validation results
  int _totalRows = 150;
  int _validRows = 147;
  int _errorRows = 3;

  final List<Map<String, dynamic>> _sampleErrors = [
    {
      'rowNumber': 4,
      'columnName': 'GuardianPhone',
      'errorCode': 'INVALID_PHONE_FORMAT',
      'errorMessage':
          'Must be a 10-digit Indian mobile number starting with 6-9',
      'rawValue': '98765',
    },
    {
      'rowNumber': 12,
      'columnName': 'DateOfBirth',
      'errorCode': 'INVALID_DATE',
      'errorMessage':
          "Invalid date value '31-02-2012'. February 31st does not exist",
      'rawValue': '31-02-2012',
    },
    {
      'rowNumber': 45,
      'columnName': 'AdmissionNumber',
      'errorCode': 'DUPLICATE_KEY',
      'errorMessage':
          "Admission number 'ADM-2026-045' already exists in school records",
      'rawValue': 'ADM-2026-045',
    },
  ];

  Future<void> _downloadTemplate() async {
    setState(() => _isDownloadingTemplate = true);
    try {
      final type = _selectedType.toLowerCase();
      final bytes = Uint8List.fromList(
        await ref.read(apiClientProvider).downloadImportTemplateBytes(type),
      );
      if (bytes.isEmpty) {
        throw StateError('The server returned an empty CSV template.');
      }
      if (!mounted) return;

      final saved =
          await saveDownloadedBytes('${type}_import_template.csv', bytes);
      if (!mounted || saved == null) return;

      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('$_selectedType CSV template saved.'),
          backgroundColor: AppColors.success,
        ),
      );
    } catch (error) {
      if (mounted)
        ErrorPresenter.showSnackBar(context, error,
            fallback: 'Could not download the CSV template.');
    } finally {
      if (mounted) setState(() => _isDownloadingTemplate = false);
    }
  }

  Future<void> _runValidation() async {
    setState(() => _isValidating = true);
    await Future.delayed(const Duration(milliseconds: 900));
    if (!mounted) return;
    setState(() {
      _isValidating = false;
      _currentStep = 1;
    });
  }

  Future<void> _commitImport() async {
    setState(() => _isCommitting = true);
    await Future.delayed(const Duration(milliseconds: 1200));
    if (!mounted) return;
    setState(() {
      _isCommitting = false;
      _hasCommitted = true;
      _currentStep = 2;
    });

    ScaffoldMessenger.of(context).showSnackBar(
      const SnackBar(
        content: Text(
            'Atomic import committed! 147 student records created in database.'),
        backgroundColor: AppColors.success,
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: AppColors.background,
      appBar: AppBar(
        title: const Text('CSV Import & Data Feed',
            style: AppTypography.titleMedium),
        leading: IconButton(
          icon: const Icon(Icons.arrow_back),
          onPressed: () {
            if (_currentStep > 0 && !_hasCommitted) {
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
                      child: const Icon(Icons.upload_file,
                          color: AppColors.primary, size: 28),
                    ),
                    const SizedBox(width: 16),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          const Text('Bulk Data Onboarding & Feed',
                              style: AppTypography.displayLarge),
                          const SizedBox(height: 4),
                          Text(
                            'Tenant: Delhi Public School • Target: Academic Year 2026-2027',
                            style: AppTypography.bodySmall
                                .copyWith(color: AppColors.textSecondary),
                          ),
                        ],
                      ),
                    ),
                    OutlinedButton.icon(
                      icon: _isDownloadingTemplate
                          ? const SizedBox.square(
                              dimension: 18,
                              child: CircularProgressIndicator(strokeWidth: 2),
                            )
                          : const Icon(Icons.download, size: 18),
                      label: Text(_isDownloadingTemplate
                          ? 'Downloading...'
                          : 'Download Template CSV'),
                      onPressed:
                          _isDownloadingTemplate ? null : _downloadTemplate,
                      style: OutlinedButton.styleFrom(
                          minimumSize: const Size(0, 44)),
                    ),
                  ],
                ),
                const SizedBox(height: 24),

                // Stepper Header
                Container(
                  padding:
                      const EdgeInsets.symmetric(horizontal: 20, vertical: 16),
                  decoration: BoxDecoration(
                    color: AppColors.surface,
                    borderRadius: BorderRadius.circular(16),
                    border: Border.all(color: AppColors.border),
                  ),
                  child: Row(
                    children: [
                      _StepBadge(
                          number: 1,
                          title: 'Upload & Configure',
                          isActive: _currentStep == 0,
                          isCompleted: _currentStep > 0),
                      const Expanded(
                          child: Divider(
                              indent: 16,
                              endIndent: 16,
                              color: AppColors.border)),
                      _StepBadge(
                          number: 2,
                          title: 'Dry-Run Validation',
                          isActive: _currentStep == 1,
                          isCompleted: _currentStep > 1),
                      const Expanded(
                          child: Divider(
                              indent: 16,
                              endIndent: 16,
                              color: AppColors.border)),
                      _StepBadge(
                          number: 3,
                          title: 'Atomic Commit',
                          isActive: _currentStep == 2,
                          isCompleted: _hasCommitted),
                    ],
                  ),
                ),
                const SizedBox(height: 24),

                // Current Step Content
                if (_currentStep == 0) _buildUploadStep(),
                if (_currentStep == 1) _buildValidationStep(),
                if (_currentStep == 2) _buildCommitStep(),
              ],
            ),
          ),
        ),
      ),
    );
  }

  // STEP 0: Upload & Configure
  Widget _buildUploadStep() {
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
            const Text('1. Select Data Entity to Import',
                style: AppTypography.titleMedium),
            const SizedBox(height: 8),
            Text(
              'Select the target data entity schema for automatic validation and relational linking.',
              style: AppTypography.bodySmall
                  .copyWith(color: AppColors.textSecondary),
            ),
            const SizedBox(height: 16),
            Wrap(
              spacing: 12,
              children: [
                ChoiceChip(
                  label: const Text('Students (with Guardians)'),
                  avatar: const Icon(Icons.school, size: 18),
                  selected: _selectedType == 'Students',
                  onSelected: (val) =>
                      setState(() => _selectedType = 'Students'),
                ),
                ChoiceChip(
                  label: const Text('Staff & Teachers'),
                  avatar: const Icon(Icons.badge, size: 18),
                  selected: _selectedType == 'Staff',
                  onSelected: (val) => setState(() => _selectedType = 'Staff'),
                ),
                ChoiceChip(
                  label: const Text('Guardians Only'),
                  avatar: const Icon(Icons.family_restroom, size: 18),
                  selected: _selectedType == 'Guardians',
                  onSelected: (val) =>
                      setState(() => _selectedType = 'Guardians'),
                ),
              ],
            ),
            const SizedBox(height: 28),

            const Text('2. Choose CSV Data File',
                style: AppTypography.titleMedium),
            const SizedBox(height: 12),

            // Dropzone UI
            Container(
              width: double.infinity,
              padding: const EdgeInsets.symmetric(vertical: 36, horizontal: 24),
              decoration: BoxDecoration(
                color: AppColors.background,
                borderRadius: BorderRadius.circular(16),
                border: Border.all(
                  color:
                      _hasFileSelected ? AppColors.primary : AppColors.border,
                  style: BorderStyle.solid,
                  width: 1.5,
                ),
              ),
              child: Column(
                children: [
                  Icon(
                    _hasFileSelected
                        ? Icons.check_circle_outline
                        : Icons.cloud_upload_outlined,
                    size: 48,
                    color: _hasFileSelected
                        ? AppColors.primary
                        : AppColors.textMuted,
                  ),
                  const SizedBox(height: 12),
                  if (_hasFileSelected) ...[
                    Text(_selectedFileName,
                        style: AppTypography.titleMedium
                            .copyWith(color: AppColors.primary)),
                    const SizedBox(height: 4),
                    Text(
                      '${(_fileSizeBytes / 1024).toStringAsFixed(1)} KB • CSV Format (UTF-8)',
                      style: AppTypography.bodySmall
                          .copyWith(color: AppColors.textSecondary),
                    ),
                    const SizedBox(height: 16),
                    OutlinedButton(
                      onPressed: () {
                        setState(() {
                          _selectedFileName =
                              'dps_students_corrected_batch.csv';
                          _errorRows = 0;
                          _validRows = 150;
                        });
                      },
                      child: const Text('Replace With Clean File'),
                    ),
                  ] else ...[
                    const Text('Drag & drop your CSV file here, or browse',
                        style: AppTypography.bodyMedium),
                    const SizedBox(height: 6),
                    Text(
                      'Supported format: .csv (Max 10 MB, up to 5,000 rows per batch)',
                      style: AppTypography.bodySmall
                          .copyWith(color: AppColors.textMuted),
                    ),
                    const SizedBox(height: 16),
                    FilledButton.tonal(
                      onPressed: () => setState(() => _hasFileSelected = true),
                      child: const Text('Browse Files'),
                    ),
                  ],
                ],
              ),
            ),
            const SizedBox(height: 24),

            // Dry-Run Switch
            SwitchListTile(
              contentPadding: EdgeInsets.zero,
              title: const Text(
                  'Perform Dry-Run Validation First (Recommended)',
                  style: AppTypography.titleSmall),
              subtitle: const Text(
                'Parses all records and checks schema, phone formats, and duplicate admission keys without inserting into database.',
                style: AppTypography.bodySmall,
              ),
              value: _isDryRun,
              onChanged: (val) => setState(() => _isDryRun = val),
            ),
            const SizedBox(height: 28),

            // Action Bar
            Row(
              mainAxisAlignment: MainAxisAlignment.end,
              children: [
                OutlinedButton(
                  onPressed: () => context.go('/dashboard'),
                  child: const Text('Cancel'),
                ),
                const SizedBox(width: 12),
                FilledButton.icon(
                  icon: _isValidating
                      ? const SizedBox(
                          width: 18,
                          height: 18,
                          child: CircularProgressIndicator(
                              strokeWidth: 2, color: Colors.white))
                      : const Icon(Icons.rule, size: 18),
                  label: Text(_isValidating
                      ? 'Validating CSV...'
                      : 'Validate CSV File'),
                  onPressed: (_hasFileSelected && !_isValidating)
                      ? _runValidation
                      : null,
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }

  // STEP 1: Dry-Run Validation Inspection
  Widget _buildValidationStep() {
    final bool hasBlockingErrors = _errorRows > 0;

    return Column(
      children: [
        // KPI Summary Cards
        Row(
          children: [
            Expanded(
              child: _SummaryCard(
                title: 'Total Rows',
                value: '$_totalRows',
                subtitle: 'Parsed from CSV',
                icon: Icons.list_alt,
                color: AppColors.primary,
              ),
            ),
            const SizedBox(width: 16),
            Expanded(
              child: _SummaryCard(
                title: 'Valid Records',
                value: '$_validRows',
                subtitle: 'Ready to commit',
                icon: Icons.check_circle,
                color: AppColors.success,
              ),
            ),
            const SizedBox(width: 16),
            Expanded(
              child: _SummaryCard(
                title: 'Validation Errors',
                value: '$_errorRows',
                subtitle:
                    hasBlockingErrors ? 'Requires correction' : 'Zero errors',
                icon: hasBlockingErrors ? Icons.error : Icons.verified,
                color: hasBlockingErrors ? AppColors.error : AppColors.success,
              ),
            ),
          ],
        ),
        const SizedBox(height: 24),

        // Status Banner
        Container(
          padding: const EdgeInsets.all(16),
          decoration: BoxDecoration(
            color: (hasBlockingErrors ? AppColors.warning : AppColors.success)
                .withOpacity(0.08),
            borderRadius: BorderRadius.circular(16),
            border: Border.all(
                color:
                    (hasBlockingErrors ? AppColors.warning : AppColors.success)
                        .withOpacity(0.4)),
          ),
          child: Row(
            children: [
              Icon(
                hasBlockingErrors
                    ? Icons.warning_amber_rounded
                    : Icons.check_circle_outline,
                color:
                    hasBlockingErrors ? AppColors.warning : AppColors.success,
                size: 28,
              ),
              const SizedBox(width: 16),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      hasBlockingErrors
                          ? 'Dry-Run Completed with $_errorRows Validation Issues'
                          : 'Dry-Run Succeeded! All $_validRows Records are Valid',
                      style: AppTypography.titleSmall.copyWith(
                        color: hasBlockingErrors
                            ? AppColors.warning
                            : AppColors.success,
                        fontWeight: FontWeight.bold,
                      ),
                    ),
                    const SizedBox(height: 2),
                    Text(
                      hasBlockingErrors
                          ? 'Per TEN-006, database commit requires zero unresolved errors. You can download the error report below to correct the file.'
                          : 'You can now proceed to commit all records into the live database.',
                      style: AppTypography.bodySmall,
                    ),
                  ],
                ),
              ),
              if (hasBlockingErrors)
                FilledButton.tonal(
                  onPressed: () {
                    setState(() {
                      _errorRows = 0;
                      _validRows = 150;
                    });
                    ScaffoldMessenger.of(context).showSnackBar(
                      const SnackBar(
                          content: Text(
                              'Simulated file correction: 0 errors remaining.')),
                    );
                  },
                  child: const Text('Fix Sample Errors'),
                ),
            ],
          ),
        ),
        const SizedBox(height: 24),

        // Error Report Table
        if (hasBlockingErrors) ...[
          Card(
            elevation: 0,
            shape: RoundedRectangleBorder(
              borderRadius: BorderRadius.circular(16),
              side: const BorderSide(color: AppColors.border),
            ),
            child: Padding(
              padding: const EdgeInsets.all(20),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Row(
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      const Text(
                          'Row-by-Row Error Details (tenancy.import_row_errors)',
                          style: AppTypography.titleMedium),
                      OutlinedButton.icon(
                        icon: const Icon(Icons.download, size: 16),
                        label: const Text('Export Error Report (CSV)'),
                        onPressed: () {
                          ScaffoldMessenger.of(context).showSnackBar(
                            const SnackBar(
                                content:
                                    Text('Exporting import_errors.csv...')),
                          );
                        },
                      ),
                    ],
                  ),
                  const SizedBox(height: 16),
                  SingleChildScrollView(
                    scrollDirection: Axis.horizontal,
                    child: DataTable(
                      headingRowColor:
                          WidgetStateProperty.all(AppColors.background),
                      columns: const [
                        DataColumn(
                            label: Text('Row #',
                                style: TextStyle(fontWeight: FontWeight.bold))),
                        DataColumn(
                            label: Text('Column',
                                style: TextStyle(fontWeight: FontWeight.bold))),
                        DataColumn(
                            label: Text('Error Code',
                                style: TextStyle(fontWeight: FontWeight.bold))),
                        DataColumn(
                            label: Text('Validation Message',
                                style: TextStyle(fontWeight: FontWeight.bold))),
                        DataColumn(
                            label: Text('Raw Value',
                                style: TextStyle(fontWeight: FontWeight.bold))),
                      ],
                      rows: _sampleErrors.map((err) {
                        return DataRow(cells: [
                          DataCell(Text('Row ${err['rowNumber']}',
                              style: const TextStyle(
                                  fontWeight: FontWeight.w600))),
                          DataCell(Chip(
                            label: Text(err['columnName'] as String,
                                style: const TextStyle(fontSize: 12)),
                            visualDensity: VisualDensity.compact,
                          )),
                          DataCell(Text(err['errorCode'] as String,
                              style: const TextStyle(
                                  color: AppColors.error, fontSize: 13))),
                          DataCell(Text(err['errorMessage'] as String,
                              style: const TextStyle(fontSize: 13))),
                          DataCell(Container(
                            padding: const EdgeInsets.symmetric(
                                horizontal: 8, vertical: 4),
                            decoration: BoxDecoration(
                              color: AppColors.background,
                              borderRadius: BorderRadius.circular(4),
                              border: Border.all(color: AppColors.border),
                            ),
                            child: Text(
                              err['rawValue'] as String,
                              style: const TextStyle(
                                  fontFamily: 'monospace', fontSize: 12),
                            ),
                          )),
                        ]);
                      }).toList(),
                    ),
                  ),
                ],
              ),
            ),
          ),
          const SizedBox(height: 24),
        ],

        // Navigation Actions
        Row(
          mainAxisAlignment: MainAxisAlignment.spaceBetween,
          children: [
            OutlinedButton.icon(
              icon: const Icon(Icons.arrow_back, size: 18),
              label: const Text('Back to Upload'),
              onPressed: () => setState(() => _currentStep = 0),
            ),
            FilledButton.icon(
              icon: _isCommitting
                  ? const SizedBox(
                      width: 18,
                      height: 18,
                      child: CircularProgressIndicator(
                          strokeWidth: 2, color: Colors.white))
                  : const Icon(Icons.cloud_upload, size: 18),
              label: Text(_isCommitting
                  ? 'Committing...'
                  : 'Commit Import to Database'),
              onPressed:
                  (!hasBlockingErrors && !_isCommitting) ? _commitImport : null,
            ),
          ],
        ),
      ],
    );
  }

  // STEP 2: Commit Success & Database Ingestion
  Widget _buildCommitStep() {
    return Card(
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(16),
        side: const BorderSide(color: AppColors.border),
      ),
      child: Padding(
        padding: const EdgeInsets.all(32),
        child: Column(
          children: [
            Container(
              padding: const EdgeInsets.all(20),
              decoration: BoxDecoration(
                color: AppColors.success.withOpacity(0.12),
                shape: BoxShape.circle,
              ),
              child: const Icon(Icons.check_circle,
                  color: AppColors.success, size: 64),
            ),
            const SizedBox(height: 20),
            const Text('Import Committed Successfully!',
                style: AppTypography.displayLarge),
            const SizedBox(height: 8),
            Text(
              '$_validRows student records, parent links, and user credentials have been created in the database.',
              textAlign: TextAlign.center,
              style: AppTypography.bodyMedium
                  .copyWith(color: AppColors.textSecondary),
            ),
            const SizedBox(height: 24),

            // Ingestion Summary Box
            Container(
              padding: const EdgeInsets.all(20),
              decoration: BoxDecoration(
                color: AppColors.background,
                borderRadius: BorderRadius.circular(12),
                border: Border.all(color: AppColors.border),
              ),
              child: Column(
                children: [
                  _SummaryRow(
                      label: 'Target School', value: 'Delhi Public School'),
                  const Divider(height: 20),
                  _SummaryRow(label: 'Academic Year', value: '2026-2027'),
                  const Divider(height: 20),
                  _SummaryRow(label: 'Entity Type', value: _selectedType),
                  const Divider(height: 20),
                  _SummaryRow(
                      label: 'Total Enrolled', value: '$_validRows Students'),
                  const Divider(height: 20),
                  _SummaryRow(
                      label: 'Guardian Logins Created',
                      value: '$_validRows accounts (share the PIN securely)'),
                ],
              ),
            ),
            const SizedBox(height: 32),

            // Action Buttons
            Wrap(
              spacing: 16,
              runSpacing: 12,
              alignment: WrapAlignment.center,
              children: [
                OutlinedButton.icon(
                  icon: const Icon(Icons.add),
                  label: const Text('Import Another Batch'),
                  onPressed: () {
                    setState(() {
                      _currentStep = 0;
                      _hasCommitted = false;
                      _selectedFileName = 'dps_students_batch_2.csv';
                    });
                  },
                ),
                FilledButton.icon(
                  icon: const Icon(Icons.dashboard),
                  label: const Text('Return to Admin Dashboard'),
                  onPressed: () => context.go('/dashboard'),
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
          radius: 14,
          backgroundColor: badgeColor,
          child: isCompleted
              ? const Icon(Icons.check, size: 16, color: Colors.white)
              : Text('$number',
                  style: TextStyle(
                      color: textColor,
                      fontSize: 12,
                      fontWeight: FontWeight.bold)),
        ),
        const SizedBox(width: 8),
        Text(
          title,
          style: AppTypography.titleSmall.copyWith(
            color: isActive
                ? AppColors.primary
                : (isCompleted ? AppColors.textPrimary : AppColors.textMuted),
            fontWeight: isActive ? FontWeight.bold : FontWeight.w500,
          ),
        ),
      ],
    );
  }
}

class _SummaryCard extends StatelessWidget {
  final String title;
  final String value;
  final String subtitle;
  final IconData icon;
  final Color color;

  const _SummaryCard({
    required this.title,
    required this.value,
    required this.subtitle,
    required this.icon,
    required this.color,
  });

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.all(20),
      decoration: BoxDecoration(
        color: AppColors.surface,
        borderRadius: BorderRadius.circular(16),
        border: Border.all(color: AppColors.border),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Text(title,
                  style: AppTypography.bodySmall
                      .copyWith(fontWeight: FontWeight.w600)),
              Icon(icon, color: color, size: 22),
            ],
          ),
          const SizedBox(height: 12),
          Text(value,
              style: AppTypography.displayLarge
                  .copyWith(fontSize: 28, color: color)),
          const SizedBox(height: 4),
          Text(subtitle,
              style: AppTypography.bodySmall
                  .copyWith(color: AppColors.textSecondary)),
        ],
      ),
    );
  }
}

class _SummaryRow extends StatelessWidget {
  final String label;
  final String value;

  const _SummaryRow({required this.label, required this.value});

  @override
  Widget build(BuildContext context) {
    return Row(
      mainAxisAlignment: MainAxisAlignment.spaceBetween,
      children: [
        Text(label,
            style: AppTypography.bodySmall
                .copyWith(color: AppColors.textSecondary)),
        Text(value,
            style:
                AppTypography.bodySmall.copyWith(fontWeight: FontWeight.w600)),
      ],
    );
  }
}
