import 'package:file_picker/file_picker.dart';

Future<PlatformFile?> pickCsvPlatformFile() {
  return FilePicker.pickFile(
    type: FileType.custom,
    allowedExtensions: const ['csv'],
  );
}
