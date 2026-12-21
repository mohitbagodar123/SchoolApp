import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../../../core/state/app_providers.dart';
import '../../../../core/widgets/profile_avatar.dart';
import '../../models/student_item.dart';

class StudentCard extends ConsumerWidget {
  final StudentDirectoryItem student;
  final String classSectionLabel;
  final VoidCallback onTap;

  const StudentCard({
    super.key,
    required this.student,
    required this.classSectionLabel,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final resolvedPhoto = ref.read(apiClientProvider).resolveMediaUrl(student.photoUrl);
    final fallback = ProfileAvatar.initialsFromName(student.fullName);
    final isCompact = MediaQuery.sizeOf(context).width < 520;
    final primaryColor = context.primaryColor;

    return Card(
      elevation: 0,
      margin: const EdgeInsets.only(bottom: 8),
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
        side: BorderSide(color: context.dividerColor),
      ),
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(12),
        child: Padding(
          padding: EdgeInsets.symmetric(horizontal: isCompact ? 12 : 16, vertical: 12),
          child: Row(
            children: [
              ProfileAvatar(
                resolvedPhotoUrl: resolvedPhoto,
                fallbackText: fallback,
                radius: isCompact ? 20 : 22,
              ),
              SizedBox(width: isCompact ? 12 : 14),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      student.fullName,
                      style: TextStyle(fontSize: 15, fontWeight: FontWeight.w600, color: context.textPrimaryColor),
                      maxLines: 2,
                      overflow: TextOverflow.ellipsis,
                    ),
                    const SizedBox(height: 4),
                    Wrap(
                      spacing: 8,
                      runSpacing: 4,
                      crossAxisAlignment: WrapCrossAlignment.center,
                      children: [
                        Container(
                          padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
                          decoration: BoxDecoration(
                            color: context.surfaceColor,
                            borderRadius: BorderRadius.circular(4),
                            border: Border.all(color: context.dividerColor),
                          ),
                          child: Text(
                            student.admissionNumber,
                            style: TextStyle(fontSize: 11, fontWeight: FontWeight.bold, color: context.textSecondaryColor),
                          ),
                        ),
                        Text(
                          classSectionLabel,
                          style: TextStyle(fontSize: 12, color: context.textSecondaryColor),
                        ),
                      ],
                    ),
                  ],
                ),
              ),
              const SizedBox(width: 8),
              if (isCompact)
                IconButton(
                  tooltip: '360 Profile',
                  onPressed: onTap,
                  icon: Icon(Icons.visibility_outlined, size: 20, color: primaryColor),
                  style: IconButton.styleFrom(
                    side: BorderSide(color: primaryColor.withValues(alpha: 0.45)),
                    shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
                  ),
                )
              else
                OutlinedButton.icon(
                  onPressed: onTap,
                  style: OutlinedButton.styleFrom(
                    side: BorderSide(color: primaryColor),
                    padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
                    shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
                  ),
                  icon: Icon(Icons.visibility_outlined, size: 16, color: primaryColor),
                  label: Text('360 Profile', style: TextStyle(fontSize: 12, color: primaryColor, fontWeight: FontWeight.w600)),
                ),
            ],
          ),
        ),
      ),
    );
  }
}
