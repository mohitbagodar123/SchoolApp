import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import '../../models/admit_card_item.dart';

class IdCardPreviewCard extends StatelessWidget {
  final StudentIdCardItem card;
  final VoidCallback onDownloadPdf;
  final VoidCallback? onPreviewPdf;

  const IdCardPreviewCard({
    super.key,
    required this.card,
    required this.onDownloadPdf,
    this.onPreviewPdf,
  });

  @override
  Widget build(BuildContext context) {
    return Card(
      elevation: 4,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(16),
        side: BorderSide(color: context.borderColor),
      ),
      margin: const EdgeInsets.symmetric(vertical: 8, horizontal: 4),
      clipBehavior: Clip.antiAlias,
      child: Column(
        children: [
          // Header Band
          Container(
            padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
            decoration: BoxDecoration(
              gradient: LinearGradient(
                colors: [
                  AppColors.primary,
                  AppColors.primary.withValues(alpha: 0.85),
                ],
              ),
            ),
            child: Row(
              children: [
                const CircleAvatar(
                  radius: 16,
                  backgroundColor: Colors.white,
                  child: Icon(Icons.school, size: 20, color: Color(0xFF1E3A8A)),
                ),
                const SizedBox(width: 10),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        card.schoolName.toUpperCase(),
                        maxLines: 1,
                        overflow: TextOverflow.ellipsis,
                        style: AppTypography.labelLarge.copyWith(
                          color: Colors.white,
                          fontWeight: FontWeight.bold,
                          letterSpacing: 0.5,
                        ),
                      ),
                      Text(
                        'STUDENT IDENTITY CARD',
                        style: AppTypography.bodySmall.copyWith(
                          color: Colors.white70,
                          fontSize: 9,
                          letterSpacing: 1.2,
                        ),
                      ),
                    ],
                  ),
                ),
                if (onPreviewPdf != null)
                  IconButton(
                    icon: const Icon(Icons.visibility_outlined, color: Colors.white, size: 20),
                    tooltip: 'Preview ID Card PDF',
                    onPressed: onPreviewPdf,
                  ),
                IconButton(
                  icon: const Icon(Icons.picture_as_pdf, color: Colors.white, size: 20),
                  tooltip: 'Download ID Card PDF',
                  onPressed: onDownloadPdf,
                ),
              ],
            ),
          ),

          // Body Content
          Padding(
            padding: const EdgeInsets.all(16),
            child: Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                // Left Photo + Blood Group
                Column(
                  children: [
                    Container(
                      width: 80,
                      height: 96,
                      decoration: BoxDecoration(
                        color: context.backgroundColor,
                        borderRadius: BorderRadius.circular(8),
                        border: Border.all(color: context.borderColor, width: 1.5),
                      ),
                      child: card.photoUrl != null
                          ? ClipRRect(
                              borderRadius: BorderRadius.circular(7),
                              child: Image.network(
                                card.photoUrl!,
                                fit: BoxFit.cover,
                                errorBuilder: (_, __, ___) =>
                                    _photoPlaceholder(context),
                              ),
                            )
                          : _photoPlaceholder(context),
                    ),
                    const SizedBox(height: 6),
                    Container(
                      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                      decoration: BoxDecoration(
                        color: Colors.red.shade50,
                        border: Border.all(color: Colors.red.shade200),
                        borderRadius: BorderRadius.circular(12),
                      ),
                      child: Row(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          Icon(Icons.bloodtype, size: 12, color: Colors.red.shade700),
                          const SizedBox(width: 2),
                          Text(
                            card.bloodGroup,
                            style: AppTypography.bodySmall.copyWith(
                              fontSize: 10,
                              fontWeight: FontWeight.bold,
                              color: Colors.red.shade700,
                            ),
                          ),
                        ],
                      ),
                    ),
                  ],
                ),
                const SizedBox(width: 16),

                // Right: Details
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        card.fullName,
                        style: AppTypography.titleMedium.copyWith(
                          fontWeight: FontWeight.bold,
                          color: context.textPrimaryColor,
                        ),
                      ),
                      const SizedBox(height: 6),
                      _buildField(context, 'Admission No', card.admissionNumber),
                      _buildField(context, 'Roll No', card.rollNumber),
                      _buildField(context, 'Class & Section', card.classSection),
                      _buildField(context, 'DOB', card.dateOfBirth),
                      _buildField(context, 'Emergency Phone', card.emergencyContact),
                      _buildField(context, 'Valid Thru', card.validUntil),
                    ],
                  ),
                ),
              ],
            ),
          ),

          // Bottom Barcode & Footer
          Container(
            padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
            color: context.backgroundColor,
            child: Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                Row(
                  children: [
                    Icon(Icons.qr_code, size: 28, color: context.textSecondaryColor),
                    const SizedBox(width: 8),
                    Text(
                      'Helpline: ${card.schoolPhone}',
                      style: AppTypography.bodySmall.copyWith(
                        fontSize: 10,
                        color: context.textSecondaryColor,
                      ),
                    ),
                  ],
                ),
                Column(
                  crossAxisAlignment: CrossAxisAlignment.end,
                  children: [
                    Text(
                      'Principal',
                      style: AppTypography.bodySmall.copyWith(
                        fontWeight: FontWeight.bold,
                        fontSize: 10,
                        color: context.textPrimaryColor,
                      ),
                    ),
                    Text(
                      'Authorized Signatory',
                      style: AppTypography.bodySmall.copyWith(
                        fontSize: 8,
                        color: context.textSecondaryColor,
                      ),
                    ),
                  ],
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildField(BuildContext context, String label, String value) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 3),
      child: Row(
        children: [
          SizedBox(
            width: 90,
            child: Text(
              label,
              style: AppTypography.bodySmall.copyWith(
                fontSize: 11,
                color: context.textSecondaryColor,
              ),
            ),
          ),
          const Text(': ', style: TextStyle(fontSize: 11)),
          Expanded(
            child: Text(
              value,
              maxLines: 1,
              overflow: TextOverflow.ellipsis,
              style: AppTypography.bodyMedium.copyWith(
                fontSize: 11,
                fontWeight: FontWeight.w600,
                color: context.textPrimaryColor,
              ),
            ),
          ),
        ],
      ),
    );
  }

  Widget _photoPlaceholder(BuildContext context) {
    return Column(
      mainAxisAlignment: MainAxisAlignment.center,
      children: [
        Icon(Icons.person, size: 44, color: context.textSecondaryColor),
        const SizedBox(height: 2),
        Text('PHOTO', style: TextStyle(fontSize: 8, color: context.textSecondaryColor)),
      ],
    );
  }
}
