import 'dart:math';
import 'dart:typed_data';

/// Client-side UUIDv7 generator per RFC 9562 and ADR-4.
/// Combines 48-bit millisecond timestamp with random bits for sortable, distributed identifiers.
class UuidV7 {
  static final Random _random = Random.secure();

  static String generate() {
    final timestamp = DateTime.now().millisecondsSinceEpoch;
    final bytes = Uint8List(16);

    // 48-bit timestamp (bytes 0-5)
    bytes[0] = (timestamp >> 40) & 0xFF;
    bytes[1] = (timestamp >> 32) & 0xFF;
    bytes[2] = (timestamp >> 24) & 0xFF;
    bytes[3] = (timestamp >> 16) & 0xFF;
    bytes[4] = (timestamp >> 8) & 0xFF;
    bytes[5] = timestamp & 0xFF;

    // Random bytes for the rest
    for (int i = 6; i < 16; i++) {
      bytes[i] = _random.nextInt(256);
    }

    // Set version to 7 (bits 4-7 of byte 6: 0111)
    bytes[6] = (bytes[6] & 0x0F) | 0x70;

    // Set variant to RFC 4122 (bits 6-7 of byte 8: 10)
    bytes[8] = (bytes[8] & 0x3F) | 0x80;

    // Convert to standard UUID hex format: 8-4-4-4-12
    final buffer = StringBuffer();
    for (int i = 0; i < 16; i++) {
      if (i == 4 || i == 6 || i == 8 || i == 10) {
        buffer.write('-');
      }
      buffer.write(bytes[i].toRadixString(16).padLeft(2, '0'));
    }

    return buffer.toString();
  }
}
