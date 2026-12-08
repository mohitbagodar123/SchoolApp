import 'package:flutter/services.dart';

/// Reusable [TextInputFormatter] presets to prevent invalid characters while typing.
class AppInputFormatters {
  AppInputFormatters._();

  static List<TextInputFormatter> digitsOnly({int? maxLength}) => [
        FilteringTextInputFormatter.digitsOnly,
        if (maxLength != null) LengthLimitingTextInputFormatter(maxLength),
      ];

  static final List<TextInputFormatter> indianMobile = digitsOnly(maxLength: 10);
  static final List<TextInputFormatter> pin6 = digitsOnly(maxLength: 6);
  static final List<TextInputFormatter> pinCode = digitsOnly(maxLength: 6);
  static final List<TextInputFormatter> aadhaar = digitsOnly(maxLength: 12);

  static List<TextInputFormatter> decimal({int decimals = 2}) => [
        FilteringTextInputFormatter.allow(RegExp('^\\d*\\.?\\d{0,$decimals}')),
      ];

  static final List<TextInputFormatter> code = [
    FilteringTextInputFormatter.allow(RegExp(r'[A-Za-z0-9_-]')),
  ];
}
