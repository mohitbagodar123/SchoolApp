import 'package:api_client/api_client.dart';
import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../core/state/app_providers.dart';
import '../models/class_item.dart';
import '../models/subject_item.dart';
import 'widgets/classes_tab_view.dart';
import 'widgets/exams_tab_view.dart';
import 'widgets/staff_tab_view.dart';
import 'widgets/subjects_tab_view.dart';

class MasterDataHubScreen extends ConsumerStatefulWidget {
  const MasterDataHubScreen({super.key});

  @override
  ConsumerState<MasterDataHubScreen> createState() => _MasterDataHubScreenState();
}

class _MasterDataHubScreenState extends ConsumerState<MasterDataHubScreen> {
  bool _isLoading = true;
  String? _errorMessage;
  List<ClassRoomItem> _classes = [];
  List<SubjectItem> _subjects = [];

  @override
  void initState() {
    super.initState();
    _loadMetadata();
  }

  Future<void> _loadMetadata() async {
    setState(() {
      _isLoading = true;
      _errorMessage = null;
    });

    try {
      final client = ref.read(apiClientProvider);

      final results = await Future.wait([
        client.getAcademicClasses(),
        client.getAcademicSubjects(),
      ]);

      final rawClasses = results[0];
      final rawSubjects = results[1];

      final classes = rawClasses
          .whereType<Map<String, dynamic>>()
          .map((c) => ClassRoomItem.fromJson(c))
          .toList();

      final subjects = rawSubjects
          .whereType<Map<String, dynamic>>()
          .map((s) => SubjectItem.fromJson(s))
          .toList();

      if (mounted) {
        setState(() {
          _classes = classes;
          _subjects = subjects;
          _isLoading = false;
        });
      }
    } catch (e) {
      if (mounted) {
        setState(() {
          _isLoading = false;
          _errorMessage = ApiErrorMapper.toUserMessage(e, fallback: 'Unable to load school metadata.');
        });
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);

    return DefaultTabController(
      length: 4,
      child: Scaffold(
        appBar: AppBar(
          title: Text(
            l10n.masterDataTitle,
            style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 18),
          ),
          actions: [
            IconButton(
              icon: const Icon(Icons.refresh),
              tooltip: 'Refresh All',
              onPressed: _loadMetadata,
            ),
          ],
          bottom: TabBar(
            isScrollable: MediaQuery.sizeOf(context).width < 600,
            tabAlignment: MediaQuery.sizeOf(context).width < 600 ? TabAlignment.start : TabAlignment.fill,
            indicatorColor: context.primaryColor,
            labelColor: context.primaryColor,
            unselectedLabelColor: context.textSecondaryColor,
            labelStyle: const TextStyle(fontWeight: FontWeight.w600, fontSize: 13),
            tabs: [
              Tab(
                icon: const Icon(Icons.people_alt_outlined, size: 20),
                text: l10n.teachersTab,
              ),
              Tab(
                icon: const Icon(Icons.domain_outlined, size: 20),
                text: l10n.classesTab,
              ),
              Tab(
                icon: const Icon(Icons.menu_book_outlined, size: 20),
                text: l10n.subjectsTab,
              ),
              const Tab(
                icon: Icon(Icons.assignment_outlined, size: 20),
                text: 'Exams',
              ),
            ],
          ),
        ),
        body: _isLoading
            ? const Center(child: CircularProgressIndicator())
            : _errorMessage != null
                ? Center(
                    child: Column(
                      mainAxisAlignment: MainAxisAlignment.center,
                      children: [
                        const Icon(Icons.error_outline, color: AppColors.error, size: 48),
                        const SizedBox(height: 12),
                        Text(_errorMessage!, style: const TextStyle(color: AppColors.error)),
                        const SizedBox(height: 12),
                        ElevatedButton(onPressed: _loadMetadata, child: const Text('Retry')),
                      ],
                    ),
                  )
                : TabBarView(
                    children: [
                      StaffTabView(classes: _classes, subjects: _subjects),
                      ClassesTabView(
                        classes: _classes,
                        isLoading: _isLoading,
                        onRefresh: _loadMetadata,
                      ),
                      SubjectsTabView(
                        subjects: _subjects,
                        classes: _classes,
                        isLoading: _isLoading,
                        onRefresh: _loadMetadata,
                      ),
                      ExamsTabView(
                        classes: _classes,
                        subjects: _subjects,
                      ),
                    ],
                  ),
      ),
    );
  }
}
