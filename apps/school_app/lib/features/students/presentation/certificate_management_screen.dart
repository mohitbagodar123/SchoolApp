import 'dart:typed_data';

import 'package:api_client/api_client.dart';
import 'package:core/core.dart';
import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';

import '../../../core/errors/error_presenter.dart';
import '../../../core/state/app_providers.dart';
import '../../../core/utils/file_download_helper.dart';

class CertificateManagementScreen extends ConsumerStatefulWidget {
  final String? initialStudentId;
  final String? initialType;

  const CertificateManagementScreen(
      {super.key, this.initialStudentId, this.initialType});

  @override
  ConsumerState<CertificateManagementScreen> createState() =>
      _CertificateManagementScreenState();
}

class _CertificateManagementScreenState
    extends ConsumerState<CertificateManagementScreen>
    with SingleTickerProviderStateMixin {
  late final TabController _tabs;
  final _formKey = GlobalKey<FormState>();
  bool _submitted = false;
  final _searchController = TextEditingController();
  final _classController = TextEditingController();
  final _detailsController = TextEditingController();
  final _academicYearController = TextEditingController();
  bool _loading = false;
  bool _issuing = false;
  bool _downloading = false;
  String _type = 'Bonafide';
  String? _error;
  Map<String, dynamic>? _selectedStudent;
  List<Map<String, dynamic>> _students = [];
  List<Map<String, dynamic>> _issuances = [];
  Map<String, String> _classNames = {};

  bool get _isHindi => VidyalayaLocalizations.of(context).isHindi;
  String _text(String english, String hindi) => _isHindi ? hindi : english;

  @override
  void initState() {
    super.initState();
    if (widget.initialType?.toLowerCase() == 'transfer') _type = 'Transfer';
    _tabs = TabController(length: 2, vsync: this)
      ..addListener(_handleTabChange);
    _loadInitial();
  }

  @override
  void dispose() {
    _tabs.removeListener(_handleTabChange);
    _tabs.dispose();
    _searchController.dispose();
    _classController.dispose();
    _detailsController.dispose();
    _academicYearController.dispose();
    super.dispose();
  }

  void _handleTabChange() {
    if (!_tabs.indexIsChanging && _tabs.index == 1) _loadHistory();
  }

  Future<void> _loadInitial() async {
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final api = ref.read(apiClientProvider);
      final results = await Future.wait([
        api.getAcademicClasses(),
        api.getAcademicYears(),
        api.searchStudents(),
      ]);
      final classes = results[0].whereType<Map<String, dynamic>>();
      _classNames = {
        for (final item in classes)
          item['id'].toString(): item['name'].toString()
      };
      final years = results[1].whereType<Map<String, dynamic>>().toList();
      final currentYear =
          years.where((year) => year['isCurrent'] == true).firstOrNull ??
              years.firstOrNull;
      _academicYearController.text = currentYear?['name']?.toString() ?? '';
      _students = results[2].whereType<Map<String, dynamic>>().toList();
      if (widget.initialStudentId != null) {
        final student = await api.getStudentById(widget.initialStudentId!);
        _selectStudent(student);
      }
      await _loadHistory(showLoading: false);
    } catch (error) {
      _error = error.toString();
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _searchStudents() async {
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final results = await ref.read(apiClientProvider).searchStudents(
            query: _searchController.text.trim().isEmpty
                ? null
                : _searchController.text.trim(),
          );
      if (mounted)
        setState(() =>
            _students = results.whereType<Map<String, dynamic>>().toList());
    } catch (error) {
      if (mounted) setState(() => _error = error.toString());
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _loadHistory({bool showLoading = true}) async {
    if (showLoading && mounted) setState(() => _loading = true);
    try {
      final results = await ref.read(apiClientProvider).getIssuedCertificates();
      if (mounted)
        setState(() =>
            _issuances = results.whereType<Map<String, dynamic>>().toList());
    } catch (error) {
      if (mounted) setState(() => _error = error.toString());
    } finally {
      if (showLoading && mounted) setState(() => _loading = false);
    }
  }

  void _selectStudent(Map<String, dynamic> student) {
    final classRoomId = student['classRoomId']?.toString() ?? '';
    setState(() {
      _selectedStudent = student;
      _classController.text =
          _classNames[classRoomId] ?? student['className']?.toString() ?? '';
    });
  }

  Future<void> _issueCertificate() async {
    if (!(_formKey.currentState?.validate() ?? false)) {
      setState(() => _submitted = true);
    }
    final student = _selectedStudent;
    if (student == null ||
        _classController.text.trim().isEmpty ||
        _detailsController.text.trim().isEmpty ||
        (_type == 'Bonafide' && _academicYearController.text.trim().isEmpty)) {
      ErrorPresenter.showSnackBar(
        context,
        ApiErrorInfo(
          category: ApiErrorCategory.validation,
          message: _text(
            'Select a student and complete required fields, including the academic year for Bonafide.',
            'विद्यार्थी चुनें और आवश्यक जानकारी भरें। बोनाफाइड के लिए शैक्षणिक वर्ष भी आवश्यक है।',
          ),
        ),
      );
      return;
    }

    final confirmed = await showDialog<bool>(
      context: context,
      builder: (dialogContext) => AlertDialog(
        title: Text(_text('Issue certificate?', 'प्रमाण पत्र जारी करें?')),
        content: Text(_text(
          'This will create a permanent issuance record for ${student['fullName']}.',
          '${student['fullName']} के लिए प्रमाण पत्र जारी करने का स्थायी रिकॉर्ड बनेगा।',
        )),
        actions: [
          TextButton(
              onPressed: () => Navigator.pop(dialogContext, false),
              child: Text(_text('Cancel', 'रद्द करें'))),
          FilledButton(
              onPressed: () => Navigator.pop(dialogContext, true),
              child: Text(_text('Issue', 'जारी करें'))),
        ],
      ),
    );
    if (confirmed != true || !mounted) return;

    setState(() => _issuing = true);
    try {
      final issued = await ref.read(apiClientProvider).issueStudentCertificate(
            student['id'].toString(),
            type: _type,
            className: _classController.text.trim(),
            details: _detailsController.text.trim(),
            operationId: UuidV7.generate(),
            academicYear: _type == 'Bonafide'
                ? _academicYearController.text.trim()
                : null,
            language: _isHindi ? 'hi' : 'en',
          );
      await _loadHistory(showLoading: false);
      final id = issued['id']?.toString() ?? '';
      var downloaded = true;
      if (id.isNotEmpty) {
        downloaded = await _downloadIssuance(
            id, issued['certificateNumber']?.toString() ?? 'certificate',
            silent: true);
      }
      if (mounted && downloaded) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(_text(
              'Certificate ${issued['certificateNumber']} issued and saved to history.',
              'प्रमाण पत्र ${issued['certificateNumber']} जारी हुआ और इतिहास में सहेजा गया।',
            )),
            backgroundColor: AppColors.success,
          ),
        );
      }
    } catch (error) {
      if (mounted) ErrorPresenter.showSnackBar(context, error);
    } finally {
      if (mounted) setState(() => _issuing = false);
    }
  }

  Future<bool> _downloadIssuance(String id, String certificateNumber,
      {bool silent = false}) async {
    if (mounted) setState(() => _downloading = true);
    try {
      final bytes = Uint8List.fromList(await ref
          .read(apiClientProvider)
          .downloadIssuedCertificatePdfBytes(id));
      if (bytes.isEmpty) {
        throw ApiErrorInfo(
          category: ApiErrorCategory.server,
          message: _text(
            'The certificate PDF is empty.',
            'प्रमाण पत्र PDF खाली है।',
          ),
        );
      }
      if (!mounted) return true;
      final safeNumber =
          certificateNumber.replaceAll(RegExp(r'[^a-zA-Z0-9._-]'), '_');
      final saved = await saveDownloadedBytes('$safeNumber.pdf', bytes);
      if (!mounted || saved == null || silent) return true;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
            content: Text(
                _text('Certificate PDF saved.', 'प्रमाण पत्र PDF सहेजा गया।')),
            backgroundColor: AppColors.success),
      );
      return true;
    } catch (error) {
      if (mounted) {
        ErrorPresenter.showSnackBar(context, error,
            fallback: _text(
              'Could not download the issued certificate.',
              'जारी प्रमाण पत्र डाउनलोड नहीं हो सका।',
            ));
      }
      return false;
    } finally {
      if (mounted) setState(() => _downloading = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: context.backgroundColor,
      appBar: AppBar(
        title: Text(_text('Certificates', 'प्रमाण पत्र'),
            style: AppTypography.titleMedium),
        bottom: TabBar(
          controller: _tabs,
          tabs: [
            Tab(text: _text('Issue Certificate', 'प्रमाण पत्र जारी करें')),
            Tab(text: _text('Issuance History', 'जारी प्रमाण पत्र')),
          ],
        ),
      ),
      body: _loading && _students.isEmpty && _issuances.isEmpty
          ? const Center(child: CircularProgressIndicator())
          : _error != null && _students.isEmpty && _issuances.isEmpty
              ? Center(
                  child: ErrorPresenter.buildStateCard(
                      context, StateError(_error!),
                      onRetry: _loadInitial))
              : TabBarView(
                  controller: _tabs,
                  children: [_buildIssueTab(), _buildHistoryTab()],
                ),
    );
  }

  Widget _buildIssueTab() {
    final student = _selectedStudent;
    final isBonafide = _type == 'Bonafide';
    return SingleChildScrollView(
      padding: const EdgeInsets.all(20),
      child: Center(
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 900),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Card(
                child: Padding(
                  padding: const EdgeInsets.all(20),
                  child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(_text('Find a student', 'विद्यार्थी खोजें'),
                            style: AppTypography.titleMedium),
                        const SizedBox(height: 12),
                        Row(children: [
                          Expanded(
                            child: TextField(
                              controller: _searchController,
                              textInputAction: TextInputAction.search,
                              onSubmitted: (_) => _searchStudents(),
                              decoration: InputDecoration(
                                prefixIcon: const Icon(Icons.search),
                                hintText: _text('Name or admission number',
                                    'नाम या प्रवेश संख्या'),
                                border: const OutlineInputBorder(),
                              ),
                            ),
                          ),
                          const SizedBox(width: 8),
                          IconButton.filled(
                            tooltip:
                                _text('Search students', 'विद्यार्थी खोजें'),
                            onPressed: _loading ? null : _searchStudents,
                            icon: const Icon(Icons.search),
                            constraints: const BoxConstraints(
                                minWidth: 48, minHeight: 48),
                          ),
                        ]),
                        if (student == null && _students.isNotEmpty) ...[
                          const SizedBox(height: 12),
                          ..._students.take(8).map((item) => ListTile(
                                contentPadding: EdgeInsets.zero,
                                title: Text(item['fullName']?.toString() ?? ''),
                                subtitle: Text(
                                    '${item['admissionNumber'] ?? ''}  •  ${_classNames[item['classRoomId']?.toString()] ?? ''}'),
                                trailing: const Icon(Icons.chevron_right),
                                onTap: () => _selectStudent(item),
                              )),
                        ],
                        if (student != null) ...[
                          const SizedBox(height: 12),
                          Container(
                            padding: const EdgeInsets.all(12),
                            decoration: BoxDecoration(
                              color: AppColors.primary.withValues(alpha: 0.06),
                              borderRadius: BorderRadius.circular(AppRadius.md),
                              border: Border.all(color: context.borderColor),
                            ),
                            child: Row(children: [
                              const Icon(Icons.person_outline,
                                  color: AppColors.primary),
                              const SizedBox(width: 10),
                              Expanded(
                                  child: Text(
                                      '${student['fullName']} • ${student['admissionNumber']}')),
                              TextButton(
                                  onPressed: () =>
                                      setState(() => _selectedStudent = null),
                                  child: Text(_text('Change', 'बदलें'))),
                            ]),
                          ),
                        ],
                      ]),
                ),
              ),
              const SizedBox(height: 12),
              Card(
                child: Padding(
                  padding: const EdgeInsets.all(20),
                  child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                            _text(
                                'Certificate details', 'प्रमाण पत्र का विवरण'),
                            style: AppTypography.titleMedium),
                        const SizedBox(height: 12),
                        Wrap(spacing: 8, children: [
                          ChoiceChip(
                            label: Text(_text('Bonafide', 'बोनाफाइड')),
                            selected: isBonafide,
                            onSelected: (_) => setState(() {
                              _type = 'Bonafide';
                              _detailsController.clear();
                            }),
                          ),
                          ChoiceChip(
                            label: Text(_text('Transfer Certificate',
                                'स्थानांतरण प्रमाण पत्र')),
                            selected: !isBonafide,
                            onSelected: (_) => setState(() {
                              _type = 'Transfer';
                              _detailsController.text = 'Course Completed';
                            }),
                          ),
                        ]),
                        const SizedBox(height: 12),
                        Form(
                          key: _formKey,
                          autovalidateMode: _submitted
                              ? AutovalidateMode.onUserInteraction
                              : AutovalidateMode.disabled,
                          child: Column(
                            children: [
                              TextFormField(
                                controller: _classController,
                                validator: AppValidators.required(VidyalayaLocalizations.of(context)),
                                decoration: InputDecoration(
                                  labelText: '${_text('Class / last class attended', 'कक्षा / अंतिम कक्षा')} *',
                                  border: const OutlineInputBorder(),
                                ),
                              ),
                              if (isBonafide) ...[
                                const SizedBox(height: 12),
                                TextFormField(
                                  controller: _academicYearController,
                                  validator: AppValidators.required(VidyalayaLocalizations.of(context)),
                                  decoration: InputDecoration(
                                    labelText: '${_text('Academic year', 'शैक्षणिक वर्ष')} *',
                                    border: const OutlineInputBorder(),
                                  ),
                                ),
                              ],
                              const SizedBox(height: 12),
                              TextFormField(
                                controller: _detailsController,
                                maxLength: 300,
                                validator: AppValidators.required(VidyalayaLocalizations.of(context)),
                                decoration: InputDecoration(
                                  labelText: isBonafide
                                      ? '${_text('Purpose', 'उद्देश्य')} *'
                                      : '${_text('Reason for leaving', 'विद्यालय छोड़ने का कारण')} *',
                                  border: const OutlineInputBorder(),
                                ),
                              ),
                            ],
                          ),
                        ),
                        const SizedBox(height: 8),
                        Align(
                          alignment: Alignment.centerRight,
                          child: FilledButton.icon(
                            onPressed: student == null || _issuing
                                ? null
                                : _issueCertificate,
                            icon: _issuing
                                ? const SizedBox.square(
                                    dimension: 18,
                                    child: CircularProgressIndicator(
                                        strokeWidth: 2))
                                : const Icon(Icons.verified_outlined),
                            label: Text(_issuing
                                ? _text('Issuing...', 'जारी हो रहा है...')
                                : _text('Issue & Download PDF',
                                    'जारी करें और PDF डाउनलोड करें')),
                            style: FilledButton.styleFrom(
                                minimumSize: const Size(0, 48)),
                          ),
                        ),
                      ]),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  Widget _buildHistoryTab() {
    return RefreshIndicator(
      onRefresh: _loadHistory,
      child: _issuances.isEmpty
          ? ListView(children: [
              const SizedBox(height: 120),
              Icon(Icons.description_outlined,
                  size: 48, color: AppColors.textMuted),
              const SizedBox(height: 12),
              Center(
                  child: Text(_text('No certificates have been issued yet.',
                      'अभी तक कोई प्रमाण पत्र जारी नहीं हुआ है।'))),
            ])
          : ListView.separated(
              padding: const EdgeInsets.all(16),
              itemCount: _issuances.length,
              separatorBuilder: (_, __) => const SizedBox(height: 8),
              itemBuilder: (context, index) {
                final item = _issuances[index];
                final date =
                    DateTime.tryParse(item['issuedAt']?.toString() ?? '')
                        ?.toLocal();
                final type = item['type']?.toString() ?? '';
                return Card(
                  child: ListTile(
                    leading: Icon(
                        type == 'Transfer'
                            ? Icons.exit_to_app
                            : Icons.verified_outlined,
                        color: AppColors.primary),
                    title: Text(
                        '${item['studentName']} • ${item['certificateNumber']}'),
                    subtitle: Text(
                        '${type == 'Transfer' ? _text('Transfer Certificate', 'स्थानांतरण प्रमाण पत्र') : _text('Bonafide Certificate', 'बोनाफाइड प्रमाण पत्र')}  •  ${item['admissionNumber']}  •  ${date == null ? '' : '${date.day.toString().padLeft(2, '0')}-${date.month.toString().padLeft(2, '0')}-${date.year}'}'),
                    trailing: IconButton(
                      tooltip: _text('Download PDF', 'PDF डाउनलोड करें'),
                      onPressed: _downloading
                          ? null
                          : () => _downloadIssuance(item['id'].toString(),
                              item['certificateNumber'].toString()),
                      icon: const Icon(Icons.download_outlined),
                    ),
                  ),
                );
              },
            ),
    );
  }
}
