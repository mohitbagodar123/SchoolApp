import 'dart:convert';
import 'dart:typed_data';

import 'package:design_system/design_system.dart';
import 'package:file_picker/file_picker.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../../core/errors/error_presenter.dart';
import '../../../core/state/app_providers.dart';
import '../../../core/utils/file_download_helper.dart';
import 'csv_file_picker.dart';

class CsvImportWizardScreen extends ConsumerStatefulWidget {
  final String? initialSchoolId;

  const CsvImportWizardScreen({super.key, this.initialSchoolId});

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
  bool _isLoadingSchools = false;

  // SuperAdmin target school selection
  List<Map<String, dynamic>> _schools = [];
  String? _selectedSchoolId;

  // Selected file state
  String? _selectedFileName;
  Uint8List? _selectedFileBytes;
  int _fileSizeBytes = 0;

  // Backend job & validation results
  String? _importJobId;
  int _totalRows = 0;
  int _validRows = 0;
  int _errorRows = 0;
  int _createdCount = 0;
  int _updatedCount = 0;
  List<Map<String, dynamic>> _validationErrors = [];
  List<Map<String, dynamic>> _provisionedCredentials = [];

  bool get _hasFileSelected =>
      _selectedFileName != null &&
      _selectedFileBytes != null &&
      _selectedFileBytes!.isNotEmpty;

  @override
  void initState() {
    super.initState();
    _selectedSchoolId = widget.initialSchoolId;
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (mounted && ref.read(authProvider).isSuperAdmin) {
        _loadSchools();
      }
    });
  }

  Future<void> _loadSchools() async {
    setState(() => _isLoadingSchools = true);
    try {
      final list = await ref.read(apiClientProvider).getPlatformSchoolsSummary();
      if (!mounted) return;
      final schools = list.cast<Map<String, dynamic>>();
      setState(() {
        _schools = schools;
        if (_selectedSchoolId == null && schools.isNotEmpty) {
          _selectedSchoolId =
              (schools.first['schoolId'] ?? schools.first['id'])?.toString();
        }
        _isLoadingSchools = false;
      });
    } catch (error) {
      if (!mounted) return;
      setState(() => _isLoadingSchools = false);
      ErrorPresenter.showSnackBar(
        context,
        error,
        fallback: 'Could not load the schools list.',
      );
    }
  }

  Future<Uint8List> _readPickedFileBytes(PlatformFile file) async {
    try {
      final bytes = await file.readAsBytes();
      if (bytes.isNotEmpty) return bytes;
    } catch (_) {}
    try {
      final xBytes = await file.xFile.readAsBytes();
      if (xBytes.isNotEmpty) return xBytes;
    } catch (_) {}
    final chunks = <int>[];
    await for (final chunk in file.readAsByteStream()) {
      chunks.addAll(chunk);
    }
    return Uint8List.fromList(chunks);
  }

  Future<void> _pickCsvFile() async {
    try {
      final file = await pickCsvPlatformFile();
      if (file == null) return;

      final bytes = await _readPickedFileBytes(file);
      if (bytes.isEmpty) {
        if (!mounted) return;
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('The selected CSV file is empty or unreadable.'),
            backgroundColor: AppColors.warning,
          ),
        );
        return;
      }

      if (!mounted) return;
      setState(() {
        _selectedFileName = file.name;
        _selectedFileBytes = bytes;
        _fileSizeBytes = bytes.length;
        _importJobId = null;
        _validationErrors = [];
        _provisionedCredentials = [];
      });
    } catch (error) {
      if (mounted) {
        ErrorPresenter.showSnackBar(
          context,
          error,
          fallback: 'Could not open the selected CSV file.',
        );
      }
    }
  }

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
      if (mounted) {
        ErrorPresenter.showSnackBar(context, error,
            fallback: 'Could not download the CSV template.');
      }
    } finally {
      if (mounted) setState(() => _isDownloadingTemplate = false);
    }
  }

  Future<void> _runValidation() async {
    if (!_hasFileSelected) return;
    final isSuperAdmin = ref.read(authProvider).isSuperAdmin;
    if (isSuperAdmin &&
        (_selectedSchoolId == null || _selectedSchoolId!.isEmpty)) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Please select a target school before importing.'),
          backgroundColor: AppColors.warning,
        ),
      );
      return;
    }

    setState(() => _isValidating = true);
    try {
      final res = await ref.read(apiClientProvider).uploadCsvImport(
            type: _selectedType,
            fileName: _selectedFileName!,
            bytes: _selectedFileBytes!,
            isDryRun: _isDryRun,
            targetSchoolId: isSuperAdmin ? _selectedSchoolId : null,
          );
      if (!mounted) return;

      final errors = (res['errors'] as List<dynamic>? ?? const [])
          .map((e) => Map<String, dynamic>.from(e as Map))
          .toList();
      final creds =
          (res['provisionedCredentials'] as List<dynamic>? ?? const [])
              .map((e) => Map<String, dynamic>.from(e as Map))
              .toList();
      final totalRows = (res['totalRows'] as num?)?.toInt() ?? 0;
      final successRows = (res['successRows'] as num?)?.toInt() ?? 0;
      final errorRows = (res['errorRows'] as num?)?.toInt() ?? errors.length;

      setState(() {
        _importJobId = res['id']?.toString();
        _totalRows = totalRows;
        _validRows = successRows;
        _errorRows = errorRows;
        _validationErrors = errors;
        _provisionedCredentials = creds;
        _isValidating = false;
        if (!_isDryRun && errorRows == 0) {
          _createdCount = successRows;
          _updatedCount = 0;
          _hasCommitted = true;
          _currentStep = 2;
        } else {
          _currentStep = 1;
        }
      });
    } catch (error) {
      if (!mounted) return;
      setState(() => _isValidating = false);
      ErrorPresenter.showSnackBar(
        context,
        error,
        fallback: 'Could not validate the CSV file. Please check the format and try again.',
      );
    }
  }

  Future<void> _commitImport() async {
    if (_importJobId == null || _importJobId!.isEmpty) return;
    final isSuperAdmin = ref.read(authProvider).isSuperAdmin;

    setState(() => _isCommitting = true);
    try {
      final res = await ref.read(apiClientProvider).commitCsvImport(
            _importJobId!,
            targetSchoolId: isSuperAdmin ? _selectedSchoolId : null,
          );
      if (!mounted) return;

      final creds =
          (res['provisionedCredentials'] as List<dynamic>? ?? const [])
              .map((e) => Map<String, dynamic>.from(e as Map))
              .toList();
      final created = (res['createdCount'] as num?)?.toInt() ?? _validRows;
      final updated = (res['updatedCount'] as num?)?.toInt() ?? 0;

      setState(() {
        _isCommitting = false;
        _hasCommitted = true;
        _createdCount = created;
        _updatedCount = updated;
        _provisionedCredentials = creds;
        _currentStep = 2;
      });

      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(
            'Import committed: $created created, $updated updated.',
          ),
          backgroundColor: AppColors.success,
        ),
      );
    } catch (error) {
      if (!mounted) return;
      setState(() => _isCommitting = false);
      ErrorPresenter.showSnackBar(
        context,
        error,
        fallback: 'Could not commit the CSV import.',
      );
    }
  }

  String _escapeCsv(String? value) {
    final v = value ?? '';
    if (v.contains(',') || v.contains('"') || v.contains('\n')) {
      return '"${v.replaceAll('"', '""')}"';
    }
    return v;
  }

  /// Wraps numeric identifiers/PINs as Excel text formulas (`="value"`) so Excel
  /// does not convert phone numbers to scientific notation or strip leading zeros.
  String _escapeCsvTextForExcel(String? value) {
    final v = (value ?? '').trim();
    if (v.isEmpty) return '';
    if (RegExp(r'^\+?\d+$').hasMatch(v)) {
      return _escapeCsv('="$v"');
    }
    return _escapeCsv(v);
  }

  Future<void> _exportErrorReport() async {
    if (_validationErrors.isEmpty) return;
    final buffer = StringBuffer('RowNumber,ColumnName,ErrorCode,ErrorMessage,RawValue\n');
    for (final err in _validationErrors) {
      buffer.writeln([
        err['rowNumber']?.toString() ?? '',
        _escapeCsv(err['columnName']?.toString()),
        _escapeCsv(err['errorCode']?.toString()),
        _escapeCsv(err['errorMessage']?.toString()),
        _escapeCsv(err['rawValue']?.toString()),
      ].join(','));
    }
    final bytes = Uint8List.fromList(utf8.encode(buffer.toString()));
    final saved = await saveDownloadedBytes('import_errors.csv', bytes);
    if (!mounted || saved == null) return;
    ScaffoldMessenger.of(context).showSnackBar(
      const SnackBar(
        content: Text('Error report saved as import_errors.csv.'),
        backgroundColor: AppColors.success,
      ),
    );
  }

  Future<void> _downloadCredentialsCsv() async {
    if (_provisionedCredentials.isEmpty) return;
    final buffer = StringBuffer('Role,Name,LoginIdentifier,TemporaryPasswordOrPin,MustChangeOnFirstLogin\n');
    for (final c in _provisionedCredentials) {
      buffer.writeln([
        _escapeCsv(c['role']?.toString()),
        _escapeCsv(c['name']?.toString()),
        _escapeCsvTextForExcel(c['identifier']?.toString()),
        _escapeCsvTextForExcel(c['temporarySecret']?.toString()),
        c['mustChangeOnFirstLogin']?.toString() ?? 'true',
      ].join(','));
    }
    final bytes = Uint8List.fromList([0xEF, 0xBB, 0xBF, ...utf8.encode(buffer.toString())]);
    final saved = await saveDownloadedBytes(
      '${_selectedType.toLowerCase()}_login_credentials.csv',
      bytes,
    );
    if (!mounted || saved == null) return;
    ScaffoldMessenger.of(context).showSnackBar(
      const SnackBar(
        content: Text('Login credentials CSV saved. Share securely with users.'),
        backgroundColor: AppColors.success,
      ),
    );
  }

  String _selectedSchoolName() {
    if (_selectedSchoolId == null) return 'Current School';
    for (final s in _schools) {
      final id = (s['schoolId'] ?? s['id'])?.toString();
      if (id == _selectedSchoolId) {
        return (s['schoolName'] ?? s['name'] ?? 'Selected School').toString();
      }
    }
    return 'Selected School';
  }

  void _exitWizard() {
    if (context.canPop()) {
      context.pop();
      return;
    }
    final isSuperAdmin = ref.read(authProvider).isSuperAdmin;
    context.go(isSuperAdmin ? '/platform/schools' : '/dashboard');
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('CSV Import & Data Feed',
            style: AppTypography.titleMedium),
        leading: IconButton(
          icon: const Icon(Icons.arrow_back),
          onPressed: () {
            if (_currentStep > 0 && !_hasCommitted) {
              setState(() => _currentStep--);
            } else {
              _exitWizard();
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
                                .copyWith(color: context.textSecondaryColor),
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
                    color: context.surfaceColor,
                    borderRadius: BorderRadius.circular(16),
                    border: Border.all(color: context.borderColor),
                  ),
                  child: Row(
                    children: [
                      _StepBadge(
                          number: 1,
                          title: 'Upload & Configure',
                          isActive: _currentStep == 0,
                          isCompleted: _currentStep > 0),
                      Expanded(
                          child: Divider(
                              indent: 16,
                              endIndent: 16,
                              color: context.borderColor)),
                      _StepBadge(
                          number: 2,
                          title: 'Dry-Run Validation',
                          isActive: _currentStep == 1,
                          isCompleted: _currentStep > 1),
                      Expanded(
                          child: Divider(
                              indent: 16,
                              endIndent: 16,
                              color: context.borderColor)),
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
        side: BorderSide(color: context.borderColor),
      ),
      child: Padding(
        padding: const EdgeInsets.all(24),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            if (ref.watch(authProvider).isSuperAdmin) ...[
              const Text('0. Select Target School',
                  style: AppTypography.titleMedium),
              const SizedBox(height: 8),
              if (_isLoadingSchools)
                const LinearProgressIndicator()
              else if (_schools.isEmpty)
                Text(
                  'No schools found. Onboard a school first before importing records.',
                  style: AppTypography.bodySmall
                      .copyWith(color: AppColors.warning),
                )
              else
                DropdownButtonFormField<String>(
                  value: _selectedSchoolId,
                  decoration: const InputDecoration(
                    labelText: 'Target School',
                    border: OutlineInputBorder(),
                    prefixIcon: Icon(Icons.account_balance_outlined),
                  ),
                  items: _schools.map((s) {
                    final id = (s['schoolId'] ?? s['id']).toString();
                    final name =
                        (s['schoolName'] ?? s['name'] ?? 'School').toString();
                    final code = (s['code'] ?? '').toString();
                    return DropdownMenuItem<String>(
                      value: id,
                      child: Text(code.isNotEmpty ? '$name ($code)' : name),
                    );
                  }).toList(),
                  onChanged: (val) => setState(() => _selectedSchoolId = val),
                ),
              const SizedBox(height: 24),
            ],
            const Text('1. Select Data Entity to Import',
                style: AppTypography.titleMedium),
            const SizedBox(height: 8),
            Text(
              'Select the target data entity schema for automatic validation and relational linking.',
              style: AppTypography.bodySmall
                  .copyWith(color: context.textSecondaryColor),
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
                color: context.backgroundColor,
                borderRadius: BorderRadius.circular(16),
                border: Border.all(
                  color:
                      _hasFileSelected ? AppColors.primary : context.borderColor,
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
                    Text(_selectedFileName ?? '',
                        style: AppTypography.titleMedium
                            .copyWith(color: AppColors.primary)),
                    const SizedBox(height: 4),
                    Text(
                      '${(_fileSizeBytes / 1024).toStringAsFixed(1)} KB • CSV Format (UTF-8)',
                      style: AppTypography.bodySmall
                          .copyWith(color: context.textSecondaryColor),
                    ),
                    const SizedBox(height: 16),
                    OutlinedButton.icon(
                      icon: const Icon(Icons.swap_horiz, size: 18),
                      onPressed: _pickCsvFile,
                      label: const Text('Choose Different File'),
                    ),
                  ] else ...[
                    const Text('Select your CSV file to upload and validate',
                        style: AppTypography.bodyMedium),
                    const SizedBox(height: 6),
                    Text(
                      'Supported format: .csv (Max 5 MB per batch)',
                      style: AppTypography.bodySmall
                          .copyWith(color: AppColors.textMuted),
                    ),
                    const SizedBox(height: 16),
                    FilledButton.tonalIcon(
                      icon: const Icon(Icons.folder_open_outlined, size: 18),
                      onPressed: _pickCsvFile,
                      label: const Text('Browse CSV File'),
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
                  onPressed: _exitWizard,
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
                FilledButton.tonalIcon(
                  icon: const Icon(Icons.upload_file, size: 18),
                  onPressed: () => setState(() => _currentStep = 0),
                  label: const Text('Re-upload Corrected CSV'),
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
              side: BorderSide(color: context.borderColor),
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
                        onPressed: _exportErrorReport,
                      ),
                    ],
                  ),
                  const SizedBox(height: 16),
                  SingleChildScrollView(
                    scrollDirection: Axis.horizontal,
                    child: DataTable(
                      headingRowColor:
                          WidgetStateProperty.all(context.backgroundColor),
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
                      rows: _validationErrors.map((err) {
                        return DataRow(cells: [
                          DataCell(Text('Row ${err['rowNumber'] ?? ''}',
                              style: const TextStyle(
                                  fontWeight: FontWeight.w600))),
                          DataCell(Chip(
                            label: Text(
                                (err['columnName'] ?? '-').toString(),
                                style: const TextStyle(fontSize: 12)),
                            visualDensity: VisualDensity.compact,
                          )),
                          DataCell(Text((err['errorCode'] ?? '').toString(),
                              style: const TextStyle(
                                  color: AppColors.error, fontSize: 13))),
                          DataCell(Text(
                              (err['errorMessage'] ?? '').toString(),
                              style: const TextStyle(fontSize: 13))),
                          DataCell(Container(
                            padding: const EdgeInsets.symmetric(
                                horizontal: 8, vertical: 4),
                            decoration: BoxDecoration(
                              color: context.backgroundColor,
                              borderRadius: BorderRadius.circular(4),
                              border: Border.all(color: context.borderColor),
                            ),
                            child: Text(
                              (err['rawValue'] ?? '').toString(),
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
        side: BorderSide(color: context.borderColor),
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
              '$_createdCount created and $_updatedCount updated in the database.',
              textAlign: TextAlign.center,
              style: AppTypography.bodyMedium
                  .copyWith(color: context.textSecondaryColor),
            ),
            const SizedBox(height: 24),

            // Ingestion Summary Box
            Container(
              padding: const EdgeInsets.all(20),
              decoration: BoxDecoration(
                color: context.backgroundColor,
                borderRadius: BorderRadius.circular(12),
                border: Border.all(color: context.borderColor),
              ),
              child: Column(
                children: [
                  if (ref.watch(authProvider).isSuperAdmin) ...[
                    _SummaryRow(
                        label: 'Target School', value: _selectedSchoolName()),
                    const Divider(height: 20),
                  ],
                  _SummaryRow(label: 'Entity Type', value: _selectedType),
                  const Divider(height: 20),
                  _SummaryRow(
                      label: 'Records Processed',
                      value: '$_createdCount created, $_updatedCount updated'),
                  const Divider(height: 20),
                  _SummaryRow(
                      label: 'New Login Accounts',
                      value: _provisionedCredentials.isEmpty
                          ? '0 new accounts (existing logins kept)'
                          : '${_provisionedCredentials.length} accounts (must change on first login)'),
                ],
              ),
            ),
            if (_provisionedCredentials.isNotEmpty) ...[
              const SizedBox(height: 20),
              Container(
                padding: const EdgeInsets.all(16),
                decoration: BoxDecoration(
                  color: AppColors.primary.withValues(alpha: 0.08),
                  borderRadius: BorderRadius.circular(12),
                  border: Border.all(
                      color: AppColors.primary.withValues(alpha: 0.3)),
                ),
                child: Row(
                  children: [
                    const Icon(Icons.key_outlined, color: AppColors.primary),
                    const SizedBox(width: 12),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          const Text('One-Time Login Credentials Ready',
                              style: AppTypography.titleSmall),
                          const SizedBox(height: 4),
                          Text(
                            'Download this CSV now and share credentials securely. Passwords/PINs are not stored in plaintext.',
                            style: AppTypography.bodySmall
                                .copyWith(color: context.textSecondaryColor),
                          ),
                        ],
                      ),
                    ),
                    const SizedBox(width: 12),
                    FilledButton.icon(
                      icon: const Icon(Icons.download, size: 18),
                      label: const Text('Download Credentials CSV'),
                      onPressed: _downloadCredentialsCsv,
                    ),
                  ],
                ),
              ),
            ],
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
                      _selectedFileName = null;
                      _selectedFileBytes = null;
                      _fileSizeBytes = 0;
                      _importJobId = null;
                      _validationErrors = [];
                      _provisionedCredentials = [];
                    });
                  },
                ),
                FilledButton.icon(
                  icon: const Icon(Icons.dashboard),
                  label: Text(ref.watch(authProvider).isSuperAdmin
                      ? 'Return to Schools Console'
                      : 'Return to Admin Dashboard'),
                  onPressed: _exitWizard,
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
                : (isCompleted ? context.textPrimaryColor : AppColors.textMuted),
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
        color: context.surfaceColor,
        borderRadius: BorderRadius.circular(16),
        border: Border.all(color: context.borderColor),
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
                  .copyWith(color: context.textSecondaryColor)),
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
                .copyWith(color: context.textSecondaryColor)),
        Text(value,
            style:
                AppTypography.bodySmall.copyWith(fontWeight: FontWeight.w600)),
      ],
    );
  }
}
