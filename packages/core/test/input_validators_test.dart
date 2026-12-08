import 'package:core/core.dart';
import 'package:test/test.dart';

void main() {
  group('InputValidators', () {
    test('isValidIndianMobile validates 10-digit numbers starting 6-9', () {
      expect(InputValidators.isValidIndianMobile('9876543210'), isTrue);
      expect(InputValidators.isValidIndianMobile('+91 98765-43210'), isTrue);
      expect(InputValidators.isValidIndianMobile('09876543210'), isTrue);
      expect(InputValidators.isValidIndianMobile('5876543210'), isFalse);
      expect(InputValidators.isValidIndianMobile('987654321'), isFalse);
      expect(InputValidators.isValidIndianMobile('abcdefghij'), isFalse);
    });

    test('isValidEmail validates standard email addresses', () {
      expect(InputValidators.isValidEmail('principal@dps.edu.in'), isTrue);
      expect(InputValidators.isValidEmail('user+tag@school.org'), isTrue);
      expect(InputValidators.isValidEmail('invalid-email'), isFalse);
      expect(InputValidators.isValidEmail('missing@domain'), isFalse);
      expect(InputValidators.isValidEmail('@domain.com'), isFalse);
    });

    test('isValidPin6 validates 6-digit numeric PINs', () {
      expect(InputValidators.isValidPin6('123456'), isTrue);
      expect(InputValidators.isValidPin6('000001'), isTrue);
      expect(InputValidators.isValidPin6('12345'), isFalse);
      expect(InputValidators.isValidPin6('12345a'), isFalse);
    });

    test('isValidPinCode validates 6-digit Indian postal codes', () {
      expect(InputValidators.isValidPinCode('827004'), isTrue);
      expect(InputValidators.isValidPinCode('027004'), isFalse);
      expect(InputValidators.isValidPinCode('82704'), isFalse);
    });

    test('isValidAadhaar validates 12-digit numbers', () {
      expect(InputValidators.isValidAadhaar('123456789012'), isTrue);
      expect(InputValidators.isValidAadhaar('1234 5678 9012'), isTrue);
      expect(InputValidators.isValidAadhaar('12345678901'), isFalse);
    });

    test('isValidCode validates alphanumeric codes with - or _', () {
      expect(InputValidators.isValidCode('DPS-SEC4'), isTrue);
      expect(InputValidators.isValidCode('EMP_001'), isTrue);
      expect(InputValidators.isValidCode('DPS SEC4'), isFalse);
      expect(InputValidators.isValidCode(''), isFalse);
    });

    test('parseDdMmYyyy validates strict calendar dates', () {
      expect(InputValidators.parseDdMmYyyy('01-04-2026'), DateTime(2026, 4, 1));
      expect(InputValidators.parseDdMmYyyy('31-02-2026'), isNull);
      expect(InputValidators.parseDdMmYyyy('2026-04-01'), isNull);
    });

    test('parseDoubleInRange enforces min/max bounds', () {
      expect(InputValidators.parseDoubleInRange('50', min: 0, max: 100), 50.0);
      expect(InputValidators.parseDoubleInRange('-1', min: 0, max: 100), isNull);
      expect(InputValidators.parseDoubleInRange('101', min: 0, max: 100), isNull);
      expect(InputValidators.parseDoubleInRange('abc', min: 0, max: 100), isNull);
    });
  });
}
