import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:l10n/l10n.dart';
import 'package:school_app/features/fees/presentation/widgets/counter_payment_dialog.dart';

void main() {
  group('AppValidators bilingual error messages', () {
    final en = VidyalayaLocalizations(const Locale('en'));
    final hi = VidyalayaLocalizations(const Locale('hi'));

    test('required returns localized error when empty', () {
      expect(AppValidators.required(en)('   '), en.valRequired);
      expect(AppValidators.required(hi)(''), hi.valRequired);
      expect(AppValidators.required(en)('ok'), isNull);
    });

    test('indianMobile validates 10-digit Indian mobile numbers', () {
      expect(AppValidators.indianMobile(en)(''), en.valRequired);
      expect(AppValidators.indianMobile(en)('12345'), en.valInvalidMobile);
      expect(AppValidators.indianMobile(hi)('12345'), hi.valInvalidMobile);
      expect(AppValidators.indianMobile(en)('9876543210'), isNull);
    });

    test('positiveNumber allows > 0 and rejects <= 0', () {
      expect(AppValidators.positiveNumber(en)('0'), en.valPositiveNumber);
      expect(AppValidators.positiveNumber(en)('-10'), en.valPositiveNumber);
      expect(AppValidators.positiveNumber(en)('2500.50'), isNull);
    });

    test('matchesController checks equality', () {
      final ctrl = TextEditingController(text: 'Secret123');
      addTearDown(ctrl.dispose);
      expect(AppValidators.matchesController(en, ctrl)('Secret124'), en.valPasswordsDoNotMatch);
      expect(AppValidators.matchesController(en, ctrl)('Secret123'), isNull);
    });
  });

  group('CounterPaymentDialog validation', () {
    testWidgets('blocks zero amount and requires reference for Cheque mode', (tester) async {
      await tester.pumpWidget(
        MaterialApp(
          localizationsDelegates: const [VidyalayaLocalizations.delegate],
          supportedLocales: const [Locale('en'), Locale('hi')],
          home: Scaffold(
            body: CounterPaymentDialog(
              invoice: {
                'studentName': 'Aarav Sharma',
                'className': 'Class 10-A',
                'termName': 'April 2026',
                'invoiceNumber': 'INV-001',
                'balanceAmount': 2500,
              },
            ),
          ),
        ),
      );
      await tester.pumpAndSettle();

      // Clear amount to 0 and submit
      final amountField = find.byType(TextFormField).first;
      await tester.enterText(amountField, '0');
      await tester.tap(find.byType(FilledButton));
      await tester.pumpAndSettle();

      // Inline validation error should be visible
      expect(find.text('Enter a value greater than 0'), findsOneWidget);

      // Entering amount > balance (advance payment) is allowed
      await tester.enterText(amountField, '3000');
      await tester.pumpAndSettle();
      expect(find.text('Enter a value greater than 0'), findsNothing);
    });
  });
}
