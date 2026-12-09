import 'package:api_client/api_client.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:school_app/core/state/app_providers.dart';
import 'package:school_app/features/help/data/help_content_repository.dart';
import 'package:school_app/features/help/models/help_article.dart';
import 'package:school_app/features/help/presentation/help_center_screen.dart';
import 'package:school_app/features/help/presentation/widgets/help_drawer.dart';
import 'package:school_app/features/help/state/help_providers.dart';
import 'package:school_app/features/search/data/omni_search_service.dart';
import 'package:school_app/features/search/models/search_result_item.dart';

class _NoopTokenStorage implements TokenStorage {
  @override
  Future<void> clearTokens() async {}

  @override
  Future<String?> getAccessToken() async => null;

  @override
  Future<String?> getRefreshToken() async => null;

  @override
  Future<void> saveTokens({required String accessToken, required String refreshToken}) async {}
}

class _FakeLocaleNotifier extends LocaleNotifier {
  _FakeLocaleNotifier(Locale initial) {
    state = initial;
  }

  @override
  Future<void> setLanguageCode(String code) async {
    state = Locale(code);
  }
}

void main() {
  group('HelpContentRepository & Role Isolation', () {
    test('Parent only receives parent-scoped articles', () {
      final parentArticles = HelpContentRepository.articlesForPersona(HelpPersona.parent);
      final ids = parentArticles.map((a) => a.id).toSet();

      expect(ids, containsAll(['parent_dashboard', 'parent_report_card', 'parent_fees', 'shared_homework']));
      expect(ids, isNot(contains('principal_payroll')));
      expect(ids, isNot(contains('principal_master_data')));
      expect(ids, isNot(contains('teacher_marks_entry')));
    });

    test('Teacher only receives teacher-scoped articles', () {
      final teacherArticles = HelpContentRepository.articlesForPersona(HelpPersona.teacher);
      final ids = teacherArticles.map((a) => a.id).toSet();

      expect(ids, containsAll(['teacher_dashboard', 'teacher_attendance', 'teacher_marks_entry']));
      expect(ids, isNot(contains('principal_payroll')));
      expect(ids, isNot(contains('parent_fees')));
    });

    test('Principal receives admin-scoped and shared articles', () {
      final principalArticles = HelpContentRepository.articlesForPersona(HelpPersona.principal);
      final ids = principalArticles.map((a) => a.id).toSet();

      expect(ids, containsAll(['principal_dashboard', 'principal_fees', 'principal_master_data', 'shared_concerns']));
      expect(ids, isNot(contains('parent_dashboard')));
    });

    test('Bilingual search matches English and Hindi queries', () {
      final attendanceArticle = HelpContentRepository.allArticles
          .firstWhere((a) => a.id == 'teacher_attendance');

      expect(attendanceArticle.matchesQuery('attendance'), isTrue);
      expect(attendanceArticle.matchesQuery('उपस्थिति'), isTrue);
      expect(attendanceArticle.matchesQuery('ऑफलाइन'), isTrue);
      expect(attendanceArticle.matchesQuery('payroll'), isFalse);
    });

    test('Contextual route matching handles nested routes', () {
      final concernArticle = HelpContentRepository.allArticles
          .firstWhere((a) => a.id == 'shared_concerns');

      expect(concernArticle.matchesRoute('/concerns'), isTrue);
      expect(concernArticle.matchesRoute('/concerns/abc-123'), isTrue);
      expect(concernArticle.matchesRoute('/fees'), isFalse);
    });
  });

  group('OmniSearchService Help Integration', () {
    test('Returns role-scoped bilingual Help items', () async {
      final service = OmniSearchService(
        VidyalayaApiClient(
          baseUrl: 'http://localhost',
          tokenStorage: _NoopTokenStorage(),
        ),
      );
      final results = await service.search(
        'उपस्थिति',
        persona: HelpPersona.teacher,
        isHindi: true,
      );

      final helpResults = results.where((r) => r.type == SearchResultType.help).toList();
      expect(helpResults, isNotEmpty);
      expect(helpResults.any((r) => r.route == '/help?articleId=teacher_attendance'), isTrue);
    });
  });

  group('HelpCenterScreen & HelpDrawer Widgets', () {
    Widget buildTestApp({
      required Widget child,
      required Locale locale,
      required HelpPersona persona,
    }) {
      return ProviderScope(
        overrides: [
          localeProvider.overrideWith((ref) => _FakeLocaleNotifier(locale)),
          currentHelpPersonaProvider.overrideWithValue(persona),
        ],
        child: MaterialApp(
          locale: locale,
          home: child,
        ),
      );
    }

    testWidgets('HelpCenterScreen renders in English for Parent', (tester) async {
      await tester.pumpWidget(
        buildTestApp(
          locale: const Locale('en'),
          persona: HelpPersona.parent,
          child: const HelpCenterScreen(),
        ),
      );
      await tester.pumpAndSettle();

      expect(find.text('Help Center & User Guide'), findsOneWidget);
      expect(find.textContaining('Parent / Guardian'), findsOneWidget);
      expect(find.text('My Child Dashboard & Multi-Child Switcher'), findsOneWidget);
      expect(find.text('Monthly Payroll & Salary Structures'), findsNothing);
    });

    testWidgets('HelpCenterScreen renders in Hindi for Teacher', (tester) async {
      await tester.pumpWidget(
        buildTestApp(
          locale: const Locale('hi'),
          persona: HelpPersona.teacher,
          child: const HelpCenterScreen(),
        ),
      );
      await tester.pumpAndSettle();

      expect(find.text('सहायता केंद्र व उपयोग मार्गदर्शिका'), findsOneWidget);
      expect(find.text('कक्षा उपस्थिति दर्ज करें (ऑफलाइन-सक्षम)'), findsOneWidget);
    });

    testWidgets('HelpDrawer renders contextual guide for current route', (tester) async {
      await tester.pumpWidget(
        buildTestApp(
          locale: const Locale('en'),
          persona: HelpPersona.principal,
          child: const Scaffold(
            body: HelpDrawer(currentRoute: '/fees'),
          ),
        ),
      );
      await tester.pumpAndSettle();

      expect(find.text('Help & User Guide'), findsOneWidget);
      expect(find.text('Fee Ledger, Counter Cash & UPI Collections'), findsOneWidget);
      expect(find.text('Current Page'), findsOneWidget);
      expect(find.text('Open Full Help Center'), findsOneWidget);
    });
  });
}
