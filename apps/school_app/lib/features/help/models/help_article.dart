import 'package:flutter/material.dart';

enum HelpPersona {
  principal,
  teacher,
  parent;

  LocalizedText get displayName {
    switch (this) {
      case HelpPersona.principal:
        return const LocalizedText(
          en: 'Principal / School Admin',
          hi: 'प्रधानाचार्य / विद्यालय व्यवस्थापक',
        );
      case HelpPersona.teacher:
        return const LocalizedText(
          en: 'Teacher',
          hi: 'शिक्षक',
        );
      case HelpPersona.parent:
        return const LocalizedText(
          en: 'Parent / Guardian',
          hi: 'अभिभावक',
        );
    }
  }
}

enum HelpCategory {
  gettingStarted,
  students,
  academics,
  attendance,
  staff,
  finance,
  communication,
  settings;

  LocalizedText get label {
    switch (this) {
      case HelpCategory.gettingStarted:
        return const LocalizedText(en: 'Getting Started', hi: 'शुरुआत करें');
      case HelpCategory.students:
        return const LocalizedText(en: 'Students', hi: 'विद्यार्थी');
      case HelpCategory.academics:
        return const LocalizedText(en: 'Academics & Exams', hi: 'शैक्षणिक व परीक्षा');
      case HelpCategory.attendance:
        return const LocalizedText(en: 'Attendance & Leaves', hi: 'उपस्थिति व अवकाश');
      case HelpCategory.staff:
        return const LocalizedText(en: 'Staff & Payroll', hi: 'स्टाफ व वेतन');
      case HelpCategory.finance:
        return const LocalizedText(en: 'Fees & Finance', hi: 'शुल्क व वित्त');
      case HelpCategory.communication:
        return const LocalizedText(en: 'Communication', hi: 'संपर्क व सूचनाएँ');
      case HelpCategory.settings:
        return const LocalizedText(en: 'Setup & Settings', hi: 'सेटअप व सेटिंग्स');
    }
  }
}

class LocalizedText {
  final String en;
  final String hi;

  const LocalizedText({required this.en, required this.hi});

  String resolve(bool isHindi) => isHindi ? hi : en;

  bool containsQuery(String lowerQuery) =>
      en.toLowerCase().contains(lowerQuery) || hi.toLowerCase().contains(lowerQuery);
}

class HelpStep {
  final LocalizedText title;
  final LocalizedText description;

  const HelpStep({required this.title, required this.description});
}

class HelpArticle {
  final String id;
  final Set<HelpPersona> personas;
  final HelpCategory category;
  final LocalizedText title;
  final LocalizedText summary;
  final List<HelpStep> steps;
  final List<LocalizedText> tips;
  final String route;
  final List<String> relatedRoutes;
  final List<String> keywords;
  final String? screenshotAsset;
  final IconData icon;
  final bool supportsOffline;

  const HelpArticle({
    required this.id,
    required this.personas,
    required this.category,
    required this.title,
    required this.summary,
    required this.steps,
    this.tips = const [],
    required this.route,
    this.relatedRoutes = const [],
    this.keywords = const [],
    this.screenshotAsset,
    required this.icon,
    this.supportsOffline = false,
  });

  bool matchesPersona(HelpPersona persona) => personas.contains(persona);

  bool matchesRoute(String currentRoute) {
    final normalized = currentRoute.split('?').first;
    if (normalized == route || normalized.startsWith('$route/')) return true;
    return relatedRoutes.any((r) {
      final clean = r.endsWith('/') ? r.substring(0, r.length - 1) : r;
      return normalized == clean || normalized.startsWith('$clean/');
    });
  }

  bool matchesQuery(String query) {
    final clean = query.trim().toLowerCase();
    if (clean.isEmpty) return true;
    final terms = clean.split(RegExp(r'\s+')).where((t) => t.isNotEmpty);
    return terms.every(_matchesSingleTerm);
  }

  bool _matchesSingleTerm(String term) {
    if (title.containsQuery(term) || summary.containsQuery(term)) return true;
    if (category.label.containsQuery(term)) return true;
    if (keywords.any((k) => k.toLowerCase().contains(term))) return true;
    return steps.any(
      (s) => s.title.containsQuery(term) || s.description.containsQuery(term),
    );
  }
}
