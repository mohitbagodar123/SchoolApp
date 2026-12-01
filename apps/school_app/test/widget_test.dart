import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:school_app/app.dart';
import 'package:shared_preferences/shared_preferences.dart';

void main() {
  testWidgets('VidyalayaApp renders LoginScreen, enters demo workspace, and switches locale', (tester) async {
    SharedPreferences.setMockInitialValues({});

    await tester.pumpWidget(
      const ProviderScope(
        child: VidyalayaApp(),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Vidyalaya'), findsOneWidget);
    expect(find.text('Parent / Student'), findsOneWidget);
    expect(find.text('Staff Login'), findsOneWidget);

    final demoButton = find.text('Preview Demo Workspace (Offline)');
    await tester.ensureVisible(demoButton);
    await tester.pumpAndSettle();
    await tester.tap(demoButton);
    await tester.pumpAndSettle();

    expect(find.text('School Administration'), findsOneWidget);

    // Toggle language from English to Hindi via AppBar action
    await tester.tap(find.text('हिं'));
    await tester.pumpAndSettle();

    expect(find.text('विद्यालय'), findsOneWidget);
  });
}
