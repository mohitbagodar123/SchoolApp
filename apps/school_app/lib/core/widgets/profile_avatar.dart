import 'dart:typed_data';
import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';

import '../utils/image_bytes_validator.dart';

class ProfileAvatar extends StatelessWidget {
  final String? resolvedPhotoUrl;
  final Uint8List? localImageBytes;
  final String fallbackText;
  final double radius;
  final VoidCallback? onUploadTap;

  const ProfileAvatar({
    super.key,
    required this.resolvedPhotoUrl,
    this.localImageBytes,
    required this.fallbackText,
    this.radius = 22,
    this.onUploadTap,
  });

  static String initialsFromName(String fullName) {
    final parts = fullName.trim().split(RegExp(r'\s+')).where((p) => p.isNotEmpty).toList();
    if (parts.isEmpty) return '?';
    if (parts.length == 1) return parts.first[0].toUpperCase();
    return '${parts.first[0]}${parts.last[0]}'.toUpperCase();
  }

  @override
  Widget build(BuildContext context) {
    final trimmedUrl = resolvedPhotoUrl?.trim();
    final hasLocalBytes = isSupportedImageBytes(localImageBytes);
    final hasPhoto = isHttpImageUrl(trimmedUrl);

    Widget content;
    if (hasLocalBytes) {
      content = ClipOval(
        child: Image.memory(
          localImageBytes!,
          width: radius * 2,
          height: radius * 2,
          fit: BoxFit.cover,
          errorBuilder: (_, __, ___) => _fallbackChild(),
        ),
      );
    } else if (hasPhoto) {
      content = ClipOval(
        child: Image.network(
          trimmedUrl!,
          width: radius * 2,
          height: radius * 2,
          fit: BoxFit.cover,
          errorBuilder: (_, __, ___) => _fallbackChild(),
        ),
      );
    } else {
      content = _fallbackChild();
    }

    final avatar = CircleAvatar(
      radius: radius,
      backgroundColor: AppColors.primary.withValues(alpha: 0.12),
      child: content,
    );

    if (onUploadTap == null) return avatar;

    return Stack(
      clipBehavior: Clip.none,
      children: [
        InkWell(
          onTap: onUploadTap,
          customBorder: const CircleBorder(),
          child: avatar,
        ),
        Positioned(
          right: -2,
          bottom: -2,
          child: InkWell(
            onTap: onUploadTap,
            child: Container(
              padding: const EdgeInsets.all(4),
              decoration: BoxDecoration(
                color: AppColors.primary,
                shape: BoxShape.circle,
                border: Border.all(color: Colors.white, width: 1.5),
              ),
              child: const Icon(Icons.camera_alt, size: 12, color: Colors.white),
            ),
          ),
        ),
      ],
    );
  }

  Widget _fallbackChild() {
    final display = fallbackText.trim().isEmpty ? '?' : fallbackText.trim();
    return Text(
      display,
      style: TextStyle(
        fontWeight: FontWeight.bold,
        color: AppColors.primary,
        fontSize: radius * 0.6,
      ),
    );
  }
}
