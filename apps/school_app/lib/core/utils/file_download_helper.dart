import 'dart:io';

import 'package:file_picker/file_picker.dart';
import 'package:flutter/foundation.dart';

/// Saves [bytes] using the platform file-save dialog and ensures desktop
/// targets write the file to disk when [FilePicker.saveFile] returns a file URI.
Future<Uri?> saveDownloadedBytes(String fileName, Uint8List bytes) async {
  final savedUri = await FilePicker.saveFile(fileName: fileName, bytes: bytes);
  if (savedUri == null) {
    return null;
  }

  if (!kIsWeb &&
      (Platform.isWindows || Platform.isLinux || Platform.isMacOS) &&
      savedUri.scheme == 'file') {
    await File.fromUri(savedUri).writeAsBytes(bytes, flush: true);
  }

  return savedUri;
}
