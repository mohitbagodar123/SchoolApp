import 'dart:async';
import 'dart:typed_data';

import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:l10n/l10n.dart';
import 'package:school_app/core/widgets/pdf_preview_dialog.dart';

void main() {
  Widget wrapDialog(Widget dialog) {
    return MaterialApp(
      localizationsDelegates: const [
        VidyalayaLocalizations.delegate,
        GlobalMaterialLocalizations.delegate,
        GlobalWidgetsLocalizations.delegate,
        GlobalCupertinoLocalizations.delegate,
      ],
      supportedLocales: const [Locale('en'), Locale('hi')],
      home: Scaffold(body: dialog),
    );
  }

  testWidgets('PdfPreviewDialog shows loading indicator while fetching', (tester) async {
    final completer = Completer<List<int>>();

    await tester.pumpWidget(
      wrapDialog(
        PdfPreviewDialog(
          title: 'Report Card Preview',
          fileName: 'report-card.pdf',
          fetchPdfBytes: () => completer.future,
        ),
      ),
    );
    await tester.pump();

    expect(find.text('Report Card Preview'), findsOneWidget);
    expect(find.text('Loading PDF preview...'), findsOneWidget);
    expect(find.byType(CircularProgressIndicator), findsOneWidget);
  });

  testWidgets('PdfPreviewDialog shows error state card and retries on tap', (tester) async {
    var attempts = 0;
    final completer = Completer<List<int>>();

    await tester.pumpWidget(
      wrapDialog(
        PdfPreviewDialog(
          title: 'Fee Receipt Preview',
          fileName: 'receipt.pdf',
          fetchPdfBytes: () {
            attempts++;
            if (attempts == 1) {
              return Future<List<int>>.error(const FormatException('bad pdf'));
            }
            return completer.future;
          },
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Retry'), findsOneWidget);
    await tester.tap(find.text('Retry'));
    await tester.pump();

    expect(attempts, 2);
    expect(find.text('Loading PDF preview...'), findsOneWidget);
  });

  testWidgets('PdfPreviewDialog renders Print and Download PDF buttons when bytes arrive', (tester) async {
    await tester.pumpWidget(
      wrapDialog(
        PdfPreviewDialog(
          title: 'Admit Card Preview',
          fileName: 'admit-card.pdf',
          fetchPdfBytes: () async => Uint8List.fromList('%PDF-1.4\n%%EOF'.codeUnits),
        ),
      ),
    );
    await tester.pump();
    await tester.pump();

    expect(find.text('Print'), findsOneWidget);
    expect(find.text('Download PDF'), findsOneWidget);
  });
}
