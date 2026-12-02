import 'package:api_client/api_client.dart';
import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:l10n/l10n.dart';
import 'package:school_app/core/errors/error_presenter.dart';

void main() {
  DioException makeResponseError(int statusCode, Map<String, dynamic> data) {
    final req = RequestOptions(path: '/test');
    return DioException(
      requestOptions: req,
      type: DioExceptionType.badResponse,
      response: Response(requestOptions: req, statusCode: statusCode, data: data),
    );
  }

  test('ApiErrorMapper maps ProblemDetails 409 conflict with code', () {
    final err = makeResponseError(409, {
      'detail': 'Teacher is already assigned to Class 9-B in Period 3.',
      'code': 'TIMETABLE_CONFLICT',
    });

    final info = ApiErrorMapper.toErrorInfo(err);
    expect(info.category, ApiErrorCategory.conflict);
    expect(info.code, 'TIMETABLE_CONFLICT');
    expect(info.message, 'Teacher is already assigned to Class 9-B in Period 3.');
    expect(info.isRetryable, isFalse);
  });

  test('ApiErrorMapper extracts first field error on 422 validation', () {
    final err = makeResponseError(422, {
      'errors': {
        'Reason': ['Audit reason is required.'],
      },
    });

    final info = ApiErrorMapper.toErrorInfo(err);
    expect(info.category, ApiErrorCategory.validation);
    expect(info.message, 'Audit reason is required.');
    expect(info.fieldErrors['Reason'], ['Audit reason is required.']);
  });

  test('ApiErrorMapper hides 5xx internals and marks retryable', () {
    final err = makeResponseError(500, {
      'detail': 'NullReferenceException in FooService',
    });

    final info = ApiErrorMapper.toErrorInfo(err);
    expect(info.category, ApiErrorCategory.server);
    expect(info.isRetryable, isTrue);
    expect(info.message, isNot(contains('NullReferenceException')));
  });

  testWidgets('ErrorPresenter builds banner and state card with retry CTA', (tester) async {
    var retried = false;
    final err = makeResponseError(409, {
      'detail': 'Slot already booked.',
      'code': 'SLOT_CONFLICT',
    });

    await tester.pumpWidget(
      MaterialApp(
        localizationsDelegates: const [
          VidyalayaLocalizations.delegate,
          GlobalMaterialLocalizations.delegate,
          GlobalWidgetsLocalizations.delegate,
          GlobalCupertinoLocalizations.delegate,
        ],
        supportedLocales: const [Locale('en'), Locale('hi')],
        home: Scaffold(
          body: Builder(
            builder: (context) => Column(
              children: [
                ErrorPresenter.buildBanner(context, err),
                Expanded(
                  child: ErrorPresenter.buildStateCard(
                    context,
                    DioException(
                      requestOptions: RequestOptions(path: '/test'),
                      type: DioExceptionType.connectionError,
                    ),
                    onRetry: () => retried = true,
                  ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Schedule / Record Conflict'), findsOneWidget);
    expect(find.text('SLOT_CONFLICT'), findsOneWidget);
    expect(find.text('Slot already booked.'), findsOneWidget);
    expect(find.text('Connection Issue'), findsOneWidget);

    await tester.tap(find.text('Retry'));
    expect(retried, isTrue);
  });
}
