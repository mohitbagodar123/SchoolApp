import 'dart:typed_data';

/// Returns `true` when [bytes] begins with a supported raster image file header
/// (PNG, JPEG, GIF, WebP, BMP, or ICO), preventing HTML/text responses from
/// reaching Flutter's [ImageCodec].
bool isSupportedImageBytes(Uint8List? bytes) {
  if (bytes == null || bytes.length < 4) return false;

  // PNG: 89 50 4E 47
  if (bytes[0] == 0x89 &&
      bytes[1] == 0x50 &&
      bytes[2] == 0x4E &&
      bytes[3] == 0x47) {
    return true;
  }

  // JPEG: FF D8 FF
  if (bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF) {
    return true;
  }

  // GIF: GIF8
  if (bytes[0] == 0x47 &&
      bytes[1] == 0x49 &&
      bytes[2] == 0x46 &&
      bytes[3] == 0x38) {
    return true;
  }

  // WebP: RIFF....WEBP
  if (bytes.length >= 12 &&
      bytes[0] == 0x52 &&
      bytes[1] == 0x49 &&
      bytes[2] == 0x46 &&
      bytes[3] == 0x46 &&
      bytes[8] == 0x57 &&
      bytes[9] == 0x45 &&
      bytes[10] == 0x42 &&
      bytes[11] == 0x50) {
    return true;
  }

  // BMP: BM
  if (bytes[0] == 0x42 && bytes[1] == 0x4D) {
    return true;
  }

  // ICO: 00 00 01 00
  if (bytes[0] == 0x00 &&
      bytes[1] == 0x00 &&
      bytes[2] == 0x01 &&
      bytes[3] == 0x00) {
    return true;
  }

  return false;
}

/// Returns `true` when [url] is a valid absolute `http` or `https` URL.
bool isHttpImageUrl(String? url) {
  if (url == null) return false;
  final uri = Uri.tryParse(url.trim());
  return uri != null &&
      (uri.scheme == 'http' || uri.scheme == 'https') &&
      uri.host.isNotEmpty;
}
