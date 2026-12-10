import 'package:api_client/api_client.dart';
import 'package:flutter/material.dart';
import '../../help/data/help_content_repository.dart';
import '../../help/models/help_article.dart';
import '../models/search_result_item.dart';

class OmniSearchService {
  final VidyalayaApiClient _client;

  OmniSearchService(this._client);

  static final List<Map<String, dynamic>> _navigationActions = [
    {
      'id': 'nav_students',
      'title': 'Student Directory & Admissions',
      'subtitle': 'Student enrolments, 360° profile, attendance, marks & guardian contacts',
      'type': SearchResultType.navigation,
      'icon': Icons.people_alt_rounded,
      'badge': 'STUDENTS',
      'route': '/students',
      'keywords': ['students', 'directory', 'admission', 'enrolment', '360', 'children'],
    },
    {
      'id': 'nav_timetable',
      'title': 'Timetable & Proxy Substitution',
      'subtitle': 'Class weekly period matrix, teacher schedule, free periods & substitution',
      'type': SearchResultType.navigation,
      'icon': Icons.table_chart_rounded,
      'badge': 'TIMETABLE',
      'route': '/timetable',
      'keywords': ['timetable', 'schedule', 'periods', 'proxy', 'substitution', 'routine', 'clash'],
    },
    {
      'id': 'nav_admit_cards',
      'title': 'Cards & Report Cards',
      'subtitle': 'CBSE exam hall tickets, student ID cards & automatic report cards',
      'type': SearchResultType.navigation,
      'icon': Icons.badge_rounded,
      'badge': 'CARDS & REPORTS',
      'route': '/admit-cards',
      'keywords': ['admit card', 'hall ticket', 'id card', 'identity card', 'report card', 'marksheet', 'progress report', 'exam slip', 'examination', 'cbse'],
    },
    {
      'id': 'nav_financial_growth',
      'title': 'Financial Growth & Expenses',
      'subtitle': 'Record school expenses and visualize Fee vs Salary & Profit graph',
      'type': SearchResultType.navigation,
      'icon': Icons.trending_up,
      'badge': 'FINANCE',
      'route': '/finance/growth',
      'keywords': ['profit', 'loss', 'expense', 'expenses', 'growth', 'cashflow', 'salary vs fee', 'finance'],
    },
    {
      'id': 'nav_attendance_take',
      'title': 'Take Attendance',
      'subtitle': 'Daily roll call, mark present/absent with offline sync',
      'type': SearchResultType.navigation,
      'icon': Icons.fact_check_rounded,
      'badge': 'ATTENDANCE',
      'route': '/attendance/take',
      'keywords': ['attendance', 'roll call', 'present', 'absent', 'take', 'daily'],
    },
    {
      'id': 'nav_attendance_history',
      'title': 'Attendance History & Registers',
      'subtitle': 'Monthly classroom registers and student attendance records',
      'type': SearchResultType.navigation,
      'icon': Icons.calendar_month_rounded,
      'badge': 'REGISTERS',
      'route': '/attendance/history',
      'keywords': ['attendance', 'history', 'registers', 'reports', 'monthly'],
    },
    {
      'id': 'nav_marks_entry',
      'title': 'Academic Marks Entry',
      'subtitle': 'Class-wise student score entry with CBSE grading & draft auto-save',
      'type': SearchResultType.navigation,
      'icon': Icons.edit_note_rounded,
      'badge': 'ACADEMIC',
      'route': '/marks/entry',
      'keywords': ['marks', 'exams', 'grades', 'score', 'cbse', 'evaluation'],
    },
    {
      'id': 'nav_marks_approval',
      'title': 'Approve & Publish Mark Sheets',
      'subtitle': 'Principal review portal with pass percentages and one-click publish',
      'type': SearchResultType.navigation,
      'icon': Icons.verified_rounded,
      'badge': 'APPROVAL',
      'route': '/marks/approval',
      'keywords': ['approve', 'publish', 'mark sheets', 'principal', 'review', 'grades'],
    },
    {
      'id': 'nav_fees',
      'title': 'Fee Ledger & UPI Payments',
      'subtitle': 'Class-wise dues, counter receipt collection, NPCI UPI QR & receipts',
      'type': SearchResultType.navigation,
      'icon': Icons.currency_rupee_rounded,
      'badge': 'FEES',
      'route': '/fees',
      'keywords': ['fee', 'fees', 'invoice', 'payment', 'ledger', 'collection', 'receipt', 'dues', 'upi', 'qr'],
    },
    {
      'id': 'nav_master_data',
      'title': 'Master Data Hub',
      'subtitle': 'Manage staff, classrooms, sections, subjects & teacher allocations',
      'type': SearchResultType.navigation,
      'icon': Icons.hub_rounded,
      'badge': 'MASTER DATA',
      'route': '/master-data',
      'keywords': ['master data', 'teachers', 'staff', 'classes', 'sections', 'subjects', 'allocations'],
    },
    {
      'id': 'nav_homework',
      'title': 'Digital Homework Diary',
      'subtitle': 'Publish daily assignments by subject and track submissions',
      'type': SearchResultType.navigation,
      'icon': Icons.menu_book_rounded,
      'badge': 'HOMEWORK',
      'route': '/homework',
      'keywords': ['homework', 'assignments', 'diary', 'daily work', 'study'],
    },
    {
      'id': 'nav_leave',
      'title': 'Student Leave Requests',
      'subtitle': 'Review parent leave applications, approve / reject with excused roll call',
      'type': SearchResultType.navigation,
      'icon': Icons.event_busy_rounded,
      'badge': 'STUDENT LEAVES',
      'route': '/leave',
      'keywords': ['student leave', 'leave', 'leaves', 'vacation', 'absence', 'sick', 'medical'],
    },
    {
      'id': 'nav_staff_leave',
      'title': 'Staff Leave Requests',
      'subtitle': 'Review and approve teacher & staff leave applications',
      'type': SearchResultType.navigation,
      'icon': Icons.badge_outlined,
      'badge': 'STAFF LEAVES',
      'route': '/staff-leaves',
      'keywords': ['staff leave', 'teacher leave', 'casual leave', 'earned leave', 'staff board'],
    },
    {
      'id': 'nav_compose',
      'title': 'Compose Notice / Circular',
      'subtitle': 'Broadcast announcements as app notifications',
      'type': SearchResultType.navigation,
      'icon': Icons.campaign_rounded,
      'badge': 'CIRCULAR',
      'route': '/compose',
      'keywords': ['notice', 'circular', 'announcement', 'broadcast', 'message'],
    },
    {
      'id': 'nav_inbox',
      'title': 'School Notices & Messages',
      'subtitle': 'View official school notices, circulars and notification inbox',
      'type': SearchResultType.navigation,
      'icon': Icons.inbox_rounded,
      'badge': 'MESSAGES',
      'route': '/inbox',
      'keywords': ['inbox', 'messages', 'notices', 'circulars', 'alerts'],
    },
    {
      'id': 'nav_import',
      'title': 'Bulk CSV Data Import',
      'subtitle': 'Two-pass validated import for students, staff, and past records',
      'type': SearchResultType.navigation,
      'icon': Icons.cloud_upload_rounded,
      'badge': 'IMPORT',
      'route': '/admin/import',
      'keywords': ['csv', 'import', 'upload', 'feed', 'bulk', 'excel'],
    },
    {
      'id': 'nav_settings',
      'title': 'School Settings & Preferences',
      'subtitle': 'Cut-off time, language (English/Hindi), grading scheme',
      'type': SearchResultType.navigation,
      'icon': Icons.settings_rounded,
      'badge': 'SETTINGS',
      'route': '/settings',
      'keywords': ['settings', 'preferences', 'language', 'hindi', 'cutoff'],
    },
    {
      'id': 'nav_parent',
      'title': 'Parent Portal & Report Card',
      'subtitle': 'Student performance overview, CBSE 9-point progress report & PDF card',
      'type': SearchResultType.navigation,
      'icon': Icons.family_restroom_rounded,
      'badge': 'PORTAL',
      'route': '/parent',
      'keywords': ['parent', 'child', 'report card', 'progress', 'marksheet'],
    },
  ];

  Future<List<SearchResultItem>> search(
    String query, {
    HelpPersona persona = HelpPersona.principal,
    bool isHindi = false,
  }) async {
    final cleanQuery = query.trim().toLowerCase();
    if (cleanQuery.isEmpty) {
      // Return default navigation actions + top role-scoped help guides
      final navItems = _navigationActions.take(6).map((a) => SearchResultItem(
        id: a['id'] as String,
        title: a['title'] as String,
        subtitle: a['subtitle'] as String,
        type: a['type'] as SearchResultType,
        icon: a['icon'] as IconData,
        badge: a['badge'] as String?,
        route: a['route'] as String?,
      ));
      final helpItems = HelpContentRepository.articlesForPersona(persona)
          .take(3)
          .map((h) => _toHelpSearchItem(h, isHindi));
      return [...navItems, ...helpItems];
    }

    final List<SearchResultItem> results = [];

    // 1. Match Navigation Actions
    for (final act in _navigationActions) {
      final title = (act['title'] as String).toLowerCase();
      final subtitle = (act['subtitle'] as String).toLowerCase();
      final keywords = (act['keywords'] as List<String>);

      if (title.contains(cleanQuery) ||
          subtitle.contains(cleanQuery) ||
          keywords.any((k) => k.contains(cleanQuery))) {
        results.add(SearchResultItem(
          id: act['id'] as String,
          title: act['title'] as String,
          subtitle: act['subtitle'] as String,
          type: act['type'] as SearchResultType,
          icon: act['icon'] as IconData,
          badge: act['badge'] as String?,
          route: act['route'] as String?,
        ));
      }
    }

    // 1b. Match Role-Scoped Bilingual Help Guides
    for (final article in HelpContentRepository.articlesForPersona(persona)) {
      if (article.matchesQuery(cleanQuery)) {
        results.add(_toHelpSearchItem(article, isHindi));
      }
    }

    // 2. Query Backend APIs concurrently
    try {
      final futures = await Future.wait<List<dynamic>>([
        _client.searchStudents(query: cleanQuery).catchError((_) => <dynamic>[]),
        _client.getStaffList(query: cleanQuery).catchError((_) => <dynamic>[]),
        _client.getAcademicClasses().catchError((_) => <dynamic>[]),
        _client.getFeeInvoices(searchTerm: cleanQuery).catchError((_) => <dynamic>[]),
      ]);

      final rawStudents = futures[0];
      final rawStaff = futures[1];
      final rawClasses = futures[2];
      final rawInvoices = futures[3];

      // Parse Students
      for (final s in rawStudents.take(6)) {
        if (s is Map<String, dynamic>) {
          final fullName = s['fullName'] ?? '${s['firstName'] ?? ''} ${s['lastName'] ?? ''}'.trim();
          final admNo = s['admissionNumber']?.toString() ?? '';
          final roll = s['rollNumber']?.toString() ?? '-';
          results.add(SearchResultItem(
            id: (s['id'] ?? '').toString(),
            title: fullName,
            subtitle: 'Roll No: $roll • Admission No: $admNo',
            type: SearchResultType.student,
            icon: Icons.person_rounded,
            badge: admNo.isNotEmpty ? 'ADM: $admNo' : 'Student',
            route: '/students',
            metadata: s,
          ));
        }
      }

      // Parse Staff
      for (final st in rawStaff.take(5)) {
        if (st is Map<String, dynamic>) {
          final fullName = st['fullName'] ?? '${st['firstName'] ?? ''} ${st['lastName'] ?? ''}'.trim();
          final code = st['employeeCode']?.toString() ?? '';
          final role = st['role']?.toString() ?? 'Teacher';
          final desig = st['designation']?.toString() ?? role;
          results.add(SearchResultItem(
            id: (st['id'] ?? '').toString(),
            title: fullName,
            subtitle: '$desig • ${st['mobile'] ?? ''}',
            type: SearchResultType.staff,
            icon: Icons.school_rounded,
            badge: code.isNotEmpty ? 'EMP: $code' : role,
            route: '/master-data',
            metadata: st,
          ));
        }
      }

      // Parse Academic Classes & Sections
      for (final c in rawClasses) {
        if (c is Map<String, dynamic>) {
          final className = (c['name'] ?? '').toString();
          final classCode = (c['code'] ?? '').toString();
          final sections = (c['sections'] as List<dynamic>? ?? []);

          // Check if class matches
          if (className.toLowerCase().contains(cleanQuery) || classCode.toLowerCase().contains(cleanQuery)) {
            results.add(SearchResultItem(
              id: (c['id'] ?? '').toString(),
              title: className,
              subtitle: '${sections.length} Section(s) configured',
              type: SearchResultType.classroom,
              icon: Icons.domain_rounded,
              badge: '${sections.length} Sec',
              route: '/marks/entry',
              metadata: c,
            ));
          }

          // Check individual sections
          for (final sec in sections) {
            if (sec is Map<String, dynamic>) {
              final secName = (sec['name'] ?? '').toString();
              final room = (sec['roomNumber'] ?? '').toString();
              final fullSecLabel = '$className - Sec $secName';
              if (fullSecLabel.toLowerCase().contains(cleanQuery) ||
                  room.toLowerCase().contains(cleanQuery)) {
                results.add(SearchResultItem(
                  id: (sec['id'] ?? '').toString(),
                  title: fullSecLabel,
                  subtitle: '${room.isNotEmpty ? room : 'Classroom'} • Max Capacity: ${sec['capacity'] ?? 40}',
                  type: SearchResultType.classroom,
                  icon: Icons.meeting_room_rounded,
                  badge: 'Section $secName',
                  route: '/attendance/take',
                  metadata: sec,
                ));
              }
            }
          }
        }
      }

      // Parse Fee Invoices
      for (final inv in rawInvoices.take(5)) {
        if (inv is Map<String, dynamic>) {
          final invNumber = inv['invoiceNumber']?.toString() ?? 'INV';
          final studentName = inv['studentName']?.toString() ?? 'Student';
          final balance = (inv['balance'] is num) ? (inv['balance'] as num).toDouble() : 0.0;
          final status = inv['status']?.toString() ?? 'Pending';

          results.add(SearchResultItem(
            id: (inv['id'] ?? '').toString(),
            title: '$studentName ($invNumber)',
            subtitle: 'Status: $status • Term: ${inv['termName'] ?? 'Academic Session'}',
            type: SearchResultType.invoice,
            icon: Icons.receipt_long_rounded,
            badge: '₹ ${balance.toStringAsFixed(0)} Due',
            route: '/fees',
            metadata: inv,
          ));
        }
      }
    } catch (_) {
      // Swallowed: local actions are still provided
    }

    return results;
  }

  SearchResultItem _toHelpSearchItem(HelpArticle article, bool isHindi) {
    return SearchResultItem(
      id: 'help_${article.id}',
      title: article.title.resolve(isHindi),
      subtitle: article.summary.resolve(isHindi),
      type: SearchResultType.help,
      icon: Icons.help_outline_rounded,
      badge: isHindi ? 'सहायता' : 'GUIDE',
      route: '/help?articleId=${article.id}',
    );
  }
}
