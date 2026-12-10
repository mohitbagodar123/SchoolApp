import 'package:flutter/material.dart';

enum SearchResultType {
  student,
  staff,
  classroom,
  invoice,
  navigation,
  help,
}

class SearchResultItem {
  final String id;
  final String title;
  final String subtitle;
  final SearchResultType type;
  final IconData icon;
  final String? badge;
  final String? route;
  final Map<String, dynamic> metadata;

  const SearchResultItem({
    required this.id,
    required this.title,
    required this.subtitle,
    required this.type,
    required this.icon,
    this.badge,
    this.route,
    this.metadata = const {},
  });

  String get typeLabel {
    switch (type) {
      case SearchResultType.student:
        return 'Student';
      case SearchResultType.staff:
        return 'Staff';
      case SearchResultType.classroom:
        return 'Class';
      case SearchResultType.invoice:
        return 'Fee Invoice';
      case SearchResultType.navigation:
        return 'Action';
      case SearchResultType.help:
        return 'Help';
    }
  }

  Color get typeColor {
    switch (type) {
      case SearchResultType.student:
        return const Color(0xFF2563EB); // Blue
      case SearchResultType.staff:
        return const Color(0xFF7C3AED); // Purple
      case SearchResultType.classroom:
        return const Color(0xFF059669); // Emerald
      case SearchResultType.invoice:
        return const Color(0xFFD97706); // Amber
      case SearchResultType.navigation:
        return const Color(0xFF0284C7); // Sky
      case SearchResultType.help:
        return const Color(0xFF0D9488); // Teal
    }
  }
}
