import 'package:file_picker/file_picker.dart';
import 'package:file_picker_web/file_picker_web.dart';

Future<PlatformFile?> pickCsvPlatformFile() {
  return FilePicker.pickFile(
    type: FileType.custom,
    allowedExtensions: const ['csv'],
    webOptions: const FilePickerWebOptions(
      cancelUploadOnWindowBlur: false,
    ),
  );
}
