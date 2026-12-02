import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:school_app/core/state/app_providers.dart';
import 'package:school_app/features/parent_portal/presentation/widgets/parent_child_selector.dart';

void main() {
  testWidgets('ParentChildSelector displays all linked children and switches selection', (tester) async {
    final children = [
      <String, dynamic>{
        'studentId': 'child-1',
        'fullName': 'Aarav Sharma',
        'admissionNumber': 'ADM-001',
        'sectionId': 'sec-1',
      },
      <String, dynamic>{
        'studentId': 'child-2',
        'fullName': 'Ananya Sharma',
        'admissionNumber': 'ADM-002',
        'sectionId': 'sec-2',
      },
    ];

    String? selectedId = 'child-1';

    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(
          body: StatefulBuilder(
            builder: (context, setState) => ParentChildSelector(
              children: children,
              selectedChildId: selectedId,
              onSelect: (child) => setState(() => selectedId = childIdOf(child)),
            ),
          ),
        ),
      ),
    );

    expect(find.text('Aarav Sharma'), findsOneWidget);
    expect(find.text('Ananya Sharma'), findsOneWidget);

    await tester.tap(find.text('Ananya Sharma'));
    await tester.pumpAndSettle();

    expect(selectedId, 'child-2');
    expect(childNameOf(resolveSelectedChild(children, selectedId)!), 'Ananya Sharma');
  });
}
