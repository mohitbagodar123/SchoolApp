import 'package:core/core.dart';
import 'package:test/test.dart';

void main() {
  test('UuidV7 generates valid RFC 9562 version 7 UUIDs', () {
    final id1 = UuidV7.generate();
    final id2 = UuidV7.generate();

    final uuidV7Pattern = RegExp(r'^[0-9a-f]{8}-[0-9a-f]{4}-7[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$');
    expect(uuidV7Pattern.hasMatch(id1), isTrue);
    expect(uuidV7Pattern.hasMatch(id2), isTrue);
    expect(id1, isNot(equals(id2)));
  });
}
