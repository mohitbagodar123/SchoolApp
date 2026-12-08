import 'dart:typed_data';
import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:l10n/l10n.dart';
import 'package:printing/printing.dart';
import '../errors/error_presenter.dart';
import '../utils/file_download_helper.dart';

Future<void> showPdfPreviewDialog(
  BuildContext context, {
  required String title,
  required String fileName,
  required Future<List<int>> Function() fetchPdfBytes,
}) {
  return showDialog<void>(
    context: context,
    builder: (_) => PdfPreviewDialog(
      title: title,
      fileName: fileName,
      fetchPdfBytes: fetchPdfBytes,
    ),
  );
}

class PdfPreviewDialog extends StatefulWidget {
  final String title;
  final String fileName;
  final Future<List<int>> Function() fetchPdfBytes;

  const PdfPreviewDialog({
    super.key,
    required this.title,
    required this.fileName,
    required this.fetchPdfBytes,
  });

  @override
  State<PdfPreviewDialog> createState() => _PdfPreviewDialogState();
}

class _PdfPreviewDialogState extends State<PdfPreviewDialog> {
  bool _loading = true;
  bool _saving = false;
  Object? _error;
  Uint8List? _bytes;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final raw = await widget.fetchPdfBytes();
      final bytes = Uint8List.fromList(raw);
      if (bytes.isEmpty) {
        throw const FormatException('Generated PDF is empty.');
      }
      if (!mounted) return;
      setState(() {
        _bytes = bytes;
        _loading = false;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() {
        _error = e;
        _loading = false;
      });
    }
  }

  Future<void> _download() async {
    final bytes = _bytes;
    if (bytes == null || _saving) return;
    setState(() => _saving = true);
    try {
      final saved = await saveDownloadedBytes(widget.fileName, bytes);
      if (!mounted || saved == null) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Saved ${widget.fileName}'),
          backgroundColor: AppColors.success,
        ),
      );
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e);
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  Future<void> _print() async {
    final bytes = _bytes;
    if (bytes == null) return;
    try {
      await Printing.layoutPdf(
        name: widget.fileName,
        onLayout: (_) async => bytes,
      );
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e);
    }
  }

  @override
  Widget build(BuildContext context) {
    final isHindi = VidyalayaLocalizations.of(context).isHindi;
    final screenSize = MediaQuery.sizeOf(context);
    final maxAvailableWidth = (screenSize.width - 32).clamp(260.0, 920.0);
    final maxAvailableHeight = (screenSize.height - 48).clamp(320.0, 780.0);
    final dialogWidth = (screenSize.width * 0.92).clamp(260.0, maxAvailableWidth);
    final dialogHeight = (screenSize.height * 0.85).clamp(320.0, maxAvailableHeight);

    return Dialog(
      insetPadding: const EdgeInsets.all(16),
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
      child: SizedBox(
        width: dialogWidth,
        height: dialogHeight,
        child: Column(
          children: [
            // Header
            Padding(
              padding: const EdgeInsets.fromLTRB(20, 14, 12, 10),
              child: Row(
                children: [
                  const Icon(Icons.picture_as_pdf_outlined, color: AppColors.primary),
                  const SizedBox(width: 10),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(widget.title, style: AppTypography.titleMedium, overflow: TextOverflow.ellipsis),
                        Text(widget.fileName, style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary), overflow: TextOverflow.ellipsis),
                      ],
                    ),
                  ),
                  IconButton(
                    icon: const Icon(Icons.close),
                    tooltip: isHindi ? 'बंद करें' : 'Close',
                    onPressed: () => Navigator.of(context).pop(),
                  ),
                ],
              ),
            ),
            const Divider(height: 1),
            // Body
            Expanded(
              child: _loading
                  ? Center(
                      child: Column(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          const CircularProgressIndicator(),
                          const SizedBox(height: 12),
                          Text(isHindi ? 'PDF पूर्वावलोकन तैयार हो रहा है...' : 'Loading PDF preview...'),
                        ],
                      ),
                    )
                  : _error != null
                      ? Center(
                          child: Padding(
                            padding: const EdgeInsets.all(24),
                            child: ErrorPresenter.buildStateCard(
                              context,
                              _error!,
                              onRetry: _load,
                            ),
                          ),
                        )
                      : PdfPreview(
                          build: (_) async => _bytes!,
                          useActions: false,
                          canChangeOrientation: false,
                          canChangePageFormat: false,
                          canDebug: false,
                          allowPrinting: false,
                          allowSharing: false,
                          pdfFileName: widget.fileName,
                        ),
            ),
            const Divider(height: 1),
            // Footer Actions
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
              child: SizedBox(
                width: double.infinity,
                child: Wrap(
                  alignment: WrapAlignment.end,
                  spacing: 8,
                  runSpacing: 8,
                  crossAxisAlignment: WrapCrossAlignment.center,
                  children: [
                    TextButton(
                      onPressed: () => Navigator.of(context).pop(),
                      child: Text(isHindi ? 'बंद करें' : 'Close'),
                    ),
                    if (_bytes != null) ...[
                      OutlinedButton.icon(
                        onPressed: _print,
                        icon: const Icon(Icons.print_outlined, size: 18),
                        label: Text(isHindi ? 'प्रिंट' : 'Print'),
                      ),
                      FilledButton.icon(
                        onPressed: _saving ? null : _download,
                        icon: _saving
                            ? const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
                            : const Icon(Icons.download, size: 18),
                        label: Text(isHindi ? 'PDF डाउनलोड करें' : 'Download PDF'),
                      ),
                    ],
                  ],
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
