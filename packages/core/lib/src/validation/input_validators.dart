/// Pure Dart input validation rules shared across packages and UI forms.
class InputValidators {
  InputValidators._();

  static final RegExp _emailRegex = RegExp(r'^[^\s@]+@[^\s@]+\.[^\s@]+$');
  static final RegExp _indianMobileRegex = RegExp(r'^[6-9]\d{9}$');
  static final RegExp _pinCodeRegex = RegExp(r'^[1-9]\d{5}$');
  static final RegExp _pin6Regex = RegExp(r'^\d{6}$');
  static final RegExp _aadhaarRegex = RegExp(r'^\d{12}$');
  static final RegExp _codeRegex = RegExp(r'^[A-Za-z0-9_-]+$');
  static final RegExp _ddMmYyyyRegex = RegExp(r'^(\d{2})-(\d{2})-(\d{4})$');

  /// Normalizes a mobile string by stripping `+91`, spaces, and dashes.
  static String normalizeIndianMobile(String value) {
    var cleaned = value.trim().replaceAll(RegExp(r'[\s\-\(\)]'), '');
    if (cleaned.startsWith('+91')) {
      cleaned = cleaned.substring(3);
    } else if (cleaned.startsWith('91') && cleaned.length == 12) {
      cleaned = cleaned.substring(2);
    } else if (cleaned.startsWith('0') && cleaned.length == 11) {
      cleaned = cleaned.substring(1);
    }
    return cleaned;
  }

  static bool isValidIndianMobile(String value) =>
      _indianMobileRegex.hasMatch(normalizeIndianMobile(value));

  static bool isValidEmail(String value) => _emailRegex.hasMatch(value.trim());

  static bool isValidPinCode(String value) => _pinCodeRegex.hasMatch(value.trim());

  static bool isValidPin6(String value) => _pin6Regex.hasMatch(value.trim());

  static bool isValidAadhaar(String value) =>
      _aadhaarRegex.hasMatch(value.replaceAll(RegExp(r'[\s-]'), ''));

  static bool isValidCode(String value) => _codeRegex.hasMatch(value.trim());

  static bool isValidPassword(String value, {int minLength = 8}) =>
      value.trim().length >= minLength;

  /// Parses a `DD-MM-YYYY` string into a strict calendar [DateTime], or `null` if invalid.
  static DateTime? parseDdMmYyyy(String value) {
    final match = _ddMmYyyyRegex.firstMatch(value.trim());
    if (match == null) return null;
    final day = int.tryParse(match.group(1)!);
    final month = int.tryParse(match.group(2)!);
    final year = int.tryParse(match.group(3)!);
    if (day == null || month == null || year == null) return null;
    if (month < 1 || month > 12 || day < 1 || day > 31) return null;
    final parsed = DateTime(year, month, day);
    if (parsed.year != year || parsed.month != month || parsed.day != day) {
      return null;
    }
    return parsed;
  }

  /// Parses [value] as a finite double within optional [min]..[max] bounds.
  static double? parseDoubleInRange(String value, {double? min, double? max}) {
    final parsed = double.tryParse(value.trim());
    if (parsed == null || !parsed.isFinite) return null;
    if (min != null && parsed < min) return null;
    if (max != null && parsed > max) return null;
    return parsed;
  }

  /// Parses [value] as an integer within optional [min]..[max] bounds.
  static int? parseIntInRange(String value, {int? min, int? max}) {
    final parsed = int.tryParse(value.trim());
    if (parsed == null) return null;
    if (min != null && parsed < min) return null;
    if (max != null && parsed > max) return null;
    return parsed;
  }
}
