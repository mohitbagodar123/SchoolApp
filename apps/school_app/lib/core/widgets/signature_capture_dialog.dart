import 'dart:io';
import 'dart:typed_data';
import 'dart:ui' as ui;
import 'package:design_system/design_system.dart';
import 'package:file_picker/file_picker.dart';
import 'package:flutter/material.dart';
import 'package:l10n/l10n.dart';

class SignatureCaptureResult {
  final Uint8List bytes;
  final String fileName;
  final String? signatoryName;

  const SignatureCaptureResult({
    required this.bytes,
    required this.fileName,
    this.signatoryName,
  });
}

class SignatureCaptureDialog extends StatefulWidget {
  final String title;
  final bool showSignatoryName;
  final String? initialSignatoryName;

  const SignatureCaptureDialog({
    super.key,
    required this.title,
    this.showSignatoryName = false,
    this.initialSignatoryName,
  });

  @override
  State<SignatureCaptureDialog> createState() => _SignatureCaptureDialogState();
}

class _SignatureCaptureDialogState extends State<SignatureCaptureDialog>
    with SingleTickerProviderStateMixin {
  late final TabController _tabController;
  late final TextEditingController _nameController;

  final List<_Stroke> _strokes = [];
  _Stroke? _currentStroke;
  Color _penColor = const Color(0xFF0F2942);
  Size _canvasSize = const Size(380, 160);

  Uint8List? _uploadedBytes;
  String? _uploadedFileName;
  bool _saving = false;

  @override
  void initState() {
    super.initState();
    _tabController = TabController(length: 2, vsync: this);
    _nameController = TextEditingController(text: widget.initialSignatoryName ?? '');
  }

  @override
  void dispose() {
    _tabController.dispose();
    _nameController.dispose();
    super.dispose();
  }

  Future<void> _pickFile() async {
    final result = await FilePicker.pickFiles(
      type: FileType.custom,
      allowedExtensions: const ['png', 'jpg', 'jpeg'],
    );
    if (result.isEmpty) return;
    final file = result.first;
    final bytes = file.path != null ? await File(file.path!).readAsBytes() : null;
    if (bytes == null || bytes.isEmpty) return;
    setState(() {
      _uploadedBytes = bytes;
      _uploadedFileName = file.name;
    });
  }

  Future<Uint8List?> _renderStrokesToPng() async {
    if (_strokes.isEmpty) return null;
    const scale = 2.0;
    final recorder = ui.PictureRecorder();
    final canvas = Canvas(recorder);
    canvas.scale(scale);

    for (final stroke in _strokes) {
      if (stroke.points.isEmpty) continue;
      final paint = Paint()
        ..color = stroke.color
        ..strokeWidth = 2.8
        ..strokeCap = StrokeCap.round
        ..strokeJoin = StrokeJoin.round
        ..style = PaintingStyle.stroke;

      if (stroke.points.length == 1) {
        canvas.drawCircle(stroke.points.first, 1.4, paint..style = PaintingStyle.fill);
      } else {
        final path = Path()..moveTo(stroke.points.first.dx, stroke.points.first.dy);
        for (var i = 1; i < stroke.points.length; i++) {
          path.lineTo(stroke.points[i].dx, stroke.points[i].dy);
        }
        canvas.drawPath(path, paint);
      }
    }

    final picture = recorder.endRecording();
    final img = await picture.toImage(
      (_canvasSize.width * scale).round(),
      (_canvasSize.height * scale).round(),
    );
    final byteData = await img.toByteData(format: ui.ImageByteFormat.png);
    return byteData?.buffer.asUint8List();
  }

  Future<void> _submit() async {
    setState(() => _saving = true);
    try {
      Uint8List? bytes;
      String fileName = 'signature.png';
      if (_tabController.index == 0) {
        bytes = await _renderStrokesToPng();
      } else {
        bytes = _uploadedBytes;
        fileName = _uploadedFileName ?? 'signature.png';
      }

      if (bytes == null || bytes.isEmpty) {
        if (!mounted) return;
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(
              VidyalayaLocalizations.of(context).isHindi
                  ? 'कृपया पहले हस्ताक्षर बनाएं या फ़ाइल चुनें।'
                  : 'Please draw a signature or upload an image first.',
            ),
          ),
        );
        return;
      }

      if (!mounted) return;
      Navigator.of(context).pop(
        SignatureCaptureResult(
          bytes: bytes,
          fileName: fileName,
          signatoryName: widget.showSignatoryName ? _nameController.text.trim() : null,
        ),
      );
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final isHindi = VidyalayaLocalizations.of(context).isHindi;
    return AlertDialog(
      title: Text(widget.title),
      content: SizedBox(
        width: 440,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            if (widget.showSignatoryName) ...[
              TextField(
                controller: _nameController,
                decoration: InputDecoration(
                  labelText: isHindi ? 'हस्ताक्षरकर्ता का नाम (वैकल्पिक)' : 'Signatory Name (optional)',
                  hintText: isHindi ? 'उदा. डॉ. ए. शर्मा' : 'e.g. Dr. A. Sharma',
                ),
              ),
              const SizedBox(height: 12),
            ],
            TabBar(
              controller: _tabController,
              tabs: [
                Tab(
                  icon: const Icon(Icons.draw_outlined, size: 18),
                  text: isHindi ? 'हस्ताक्षर बनाएं' : 'Draw Signature',
                ),
                Tab(
                  icon: const Icon(Icons.upload_file_outlined, size: 18),
                  text: isHindi ? 'इमेज अपलोड करें' : 'Upload PNG/JPG',
                ),
              ],
            ),
            const SizedBox(height: 12),
            SizedBox(
              height: 220,
              child: TabBarView(
                controller: _tabController,
                physics: const NeverScrollableScrollPhysics(),
                children: [
                  // Tab 1: Draw Canvas
                  Column(
                    children: [
                      Expanded(
                        child: LayoutBuilder(
                          builder: (context, constraints) {
                            _canvasSize = Size(constraints.maxWidth, constraints.maxHeight);
                            return Container(
                              decoration: BoxDecoration(
                                color: Colors.white,
                                borderRadius: BorderRadius.circular(10),
                                border: Border.all(color: AppColors.border),
                              ),
                              child: ClipRRect(
                                borderRadius: BorderRadius.circular(10),
                                child: GestureDetector(
                                  onPanStart: (details) {
                                    setState(() {
                                      _currentStroke = _Stroke(
                                        color: _penColor,
                                        points: [details.localPosition],
                                      );
                                      _strokes.add(_currentStroke!);
                                    });
                                  },
                                  onPanUpdate: (details) {
                                    setState(() {
                                      _currentStroke?.points.add(details.localPosition);
                                    });
                                  },
                                  onPanEnd: (_) => _currentStroke = null,
                                  child: CustomPaint(
                                    painter: _SignaturePainter(_strokes),
                                    size: Size.infinite,
                                  ),
                                ),
                              ),
                            );
                          },
                        ),
                      ),
                      const SizedBox(height: 8),
                      Row(
                        children: [
                          _ColorDot(
                            color: const Color(0xFF0F2942),
                            selected: _penColor == const Color(0xFF0F2942),
                            onTap: () => setState(() => _penColor = const Color(0xFF0F2942)),
                          ),
                          const SizedBox(width: 8),
                          _ColorDot(
                            color: Colors.black,
                            selected: _penColor == Colors.black,
                            onTap: () => setState(() => _penColor = Colors.black),
                          ),
                          const Spacer(),
                          TextButton.icon(
                            onPressed: _strokes.isEmpty
                                ? null
                                : () => setState(() => _strokes.removeLast()),
                            icon: const Icon(Icons.undo, size: 16),
                            label: Text(isHindi ? 'पूर्ववत' : 'Undo'),
                          ),
                          TextButton.icon(
                            onPressed: _strokes.isEmpty
                                ? null
                                : () => setState(() => _strokes.clear()),
                            icon: const Icon(Icons.clear, size: 16),
                            label: Text(isHindi ? 'साफ़ करें' : 'Clear'),
                          ),
                        ],
                      ),
                    ],
                  ),
                  // Tab 2: Upload Image
                  Column(
                    mainAxisAlignment: MainAxisAlignment.center,
                    children: [
                      if (_uploadedBytes != null) ...[
                        Container(
                          height: 120,
                          width: double.infinity,
                          padding: const EdgeInsets.all(8),
                          decoration: BoxDecoration(
                            color: Colors.white,
                            borderRadius: BorderRadius.circular(10),
                            border: Border.all(color: AppColors.border),
                          ),
                          child: Image.memory(_uploadedBytes!, fit: BoxFit.contain),
                        ),
                        const SizedBox(height: 8),
                        Text(_uploadedFileName ?? '', style: AppTypography.bodySmall),
                        const SizedBox(height: 8),
                      ],
                      OutlinedButton.icon(
                        onPressed: _pickFile,
                        icon: const Icon(Icons.folder_open),
                        label: Text(
                          _uploadedBytes == null
                              ? (isHindi ? 'PNG या JPG चुनें' : 'Choose PNG or JPG')
                              : (isHindi ? 'दूसरी फ़ाइल चुनें' : 'Choose Another File'),
                        ),
                      ),
                    ],
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
      actions: [
        TextButton(
          onPressed: _saving ? null : () => Navigator.of(context).pop(),
          child: Text(isHindi ? 'रद्द करें' : 'Cancel'),
        ),
        FilledButton.icon(
          onPressed: _saving ? null : _submit,
          icon: _saving
              ? const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
              : const Icon(Icons.check, size: 18),
          label: Text(isHindi ? 'सहेजें' : 'Save Signature'),
        ),
      ],
    );
  }
}

class _Stroke {
  final Color color;
  final List<Offset> points;

  _Stroke({required this.color, required this.points});
}

class _SignaturePainter extends CustomPainter {
  final List<_Stroke> strokes;

  _SignaturePainter(this.strokes);

  @override
  void paint(Canvas canvas, Size size) {
    for (final stroke in strokes) {
      if (stroke.points.isEmpty) continue;
      final paint = Paint()
        ..color = stroke.color
        ..strokeWidth = 2.8
        ..strokeCap = StrokeCap.round
        ..strokeJoin = StrokeJoin.round
        ..style = PaintingStyle.stroke;

      if (stroke.points.length == 1) {
        canvas.drawCircle(stroke.points.first, 1.4, paint..style = PaintingStyle.fill);
      } else {
        final path = Path()..moveTo(stroke.points.first.dx, stroke.points.first.dy);
        for (var i = 1; i < stroke.points.length; i++) {
          path.lineTo(stroke.points[i].dx, stroke.points[i].dy);
        }
        canvas.drawPath(path, paint);
      }
    }
  }

  @override
  bool shouldRepaint(covariant _SignaturePainter oldDelegate) => true;
}

class _ColorDot extends StatelessWidget {
  final Color color;
  final bool selected;
  final VoidCallback onTap;

  const _ColorDot({required this.color, required this.selected, required this.onTap});

  @override
  Widget build(BuildContext context) {
    return InkWell(
      onTap: onTap,
      borderRadius: BorderRadius.circular(14),
      child: Container(
        width: 24,
        height: 24,
        decoration: BoxDecoration(
          color: color,
          shape: BoxShape.circle,
          border: Border.all(
            color: selected ? AppColors.primary : Colors.transparent,
            width: 2.5,
          ),
        ),
      ),
    );
  }
}
