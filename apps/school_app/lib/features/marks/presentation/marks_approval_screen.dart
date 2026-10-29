import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:l10n/l10n.dart';

class MarksApprovalScreen extends StatefulWidget {
  final String examName;
  final String className;
  final String subjectName;
  final String teacherName;

  const MarksApprovalScreen({
    super.key,
    this.examName = 'Term 1 Final Examination',
    this.className = 'Class 10 - Section A',
    this.subjectName = 'Mathematics (041)',
    this.teacherName = 'Mr. Rajesh Sharma',
  });

  @override
  State<MarksApprovalScreen> createState() => _MarksApprovalScreenState();
}

class _MarksApprovalScreenState extends State<MarksApprovalScreen> {
  bool _isProcessing = false;
  bool _isApproved = false;

  Future<void> _approveAndPublish() async {
    setState(() => _isProcessing = true);
    await Future.delayed(const Duration(milliseconds: 700));
    if (!mounted) return;
    setState(() {
      _isProcessing = false;
      _isApproved = true;
    });

    ScaffoldMessenger.of(context).showSnackBar(
      const SnackBar(
        content: Text('Mark sheet approved and published. Parents notified via Push/SMS.'),
        backgroundColor: AppColors.success,
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);

    return Scaffold(
      backgroundColor: AppColors.background,
      appBar: AppBar(
        title: Text(l10n.isHindi ? 'अंक सत्यापन' : 'Mark Sheet Review', style: AppTypography.titleMedium),
      ),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            // Status Card
            Card(
              elevation: 0,
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(16),
                side: const BorderSide(color: AppColors.border),
              ),
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Text(widget.subjectName, style: AppTypography.titleLarge),
                        Container(
                          padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                          decoration: BoxDecoration(
                            color: _isApproved
                                ? AppColors.success.withOpacity(0.12)
                                : AppColors.primary.withOpacity(0.12),
                            borderRadius: BorderRadius.circular(12),
                          ),
                          child: Text(
                            _isApproved ? 'Published' : 'Submitted for Approval',
                            style: AppTypography.labelLarge.copyWith(
                              color: _isApproved ? AppColors.success : AppColors.primary,
                              fontWeight: FontWeight.bold,
                            ),
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: 6),
                    Text('${widget.examName} • ${widget.className}', style: AppTypography.bodySmall),
                    Text('Submitted by: ${widget.teacherName}', style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary)),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 20),

            // Class Evaluation Metrics
            Text(l10n.isHindi ? 'कक्षा परिणाम विश्लेषण' : 'Class Performance Summary', style: AppTypography.titleMedium),
            const SizedBox(height: 12),

            Row(
              children: [
                Expanded(
                  child: _buildMetricCard(
                    title: l10n.isHindi ? 'औसत अंक' : 'Class Average',
                    value: '78.4%',
                    color: AppColors.primary,
                    icon: Icons.trending_up,
                  ),
                ),
                const SizedBox(width: 12),
                Expanded(
                  child: _buildMetricCard(
                    title: l10n.isHindi ? 'उत्तीर्ण %' : 'Pass Rate',
                    value: '97.5%',
                    color: AppColors.success,
                    icon: Icons.check_circle_outline,
                  ),
                ),
                const SizedBox(width: 12),
                Expanded(
                  child: _buildMetricCard(
                    title: l10n.isHindi ? 'उच्चतम अंक' : 'Highest Marks',
                    value: '98 / 100',
                    color: AppColors.secondary,
                    icon: Icons.emoji_events_outlined,
                  ),
                ),
              ],
            ),
            const SizedBox(height: 24),

            // CBSE 9-Point Grade Distribution
            Card(
              elevation: 0,
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(16),
                side: const BorderSide(color: AppColors.border),
              ),
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(l10n.isHindi ? 'सीबीएसई ग्रेड वितरण' : 'CBSE Grade Distribution (40 Students)', style: AppTypography.titleSmall),
                    const SizedBox(height: 12),
                    _buildGradeBar('A1 (91-100%)', 10, 40, AppColors.success),
                    _buildGradeBar('A2 (81-90%)', 14, 40, AppColors.primary),
                    _buildGradeBar('B1 (71-80%)', 8, 40, AppColors.primaryLight),
                    _buildGradeBar('B2 (61-70%)', 5, 40, Colors.amber),
                    _buildGradeBar('C1/C2 (41-60%)', 2, 40, Colors.orange),
                    _buildGradeBar('D (33-40%)', 1, 40, Colors.grey),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 30),

            // Actions
            if (!_isApproved) ...[
              SizedBox(
                width: double.infinity,
                height: 48,
                child: FilledButton.icon(
                  onPressed: _isProcessing ? null : _approveAndPublish,
                  style: FilledButton.styleFrom(
                    backgroundColor: AppColors.success,
                    shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                  ),
                  icon: _isProcessing
                      ? const SizedBox(width: 20, height: 20, child: CircularProgressIndicator(color: Colors.white, strokeWidth: 2))
                      : const Icon(Icons.verified),
                  label: Text(l10n.approveAndPublish, style: AppTypography.labelLarge.copyWith(color: Colors.white)),
                ),
              ),
              const SizedBox(height: 12),
              SizedBox(
                width: double.infinity,
                height: 48,
                child: OutlinedButton.icon(
                  onPressed: () {
                    ScaffoldMessenger.of(context).showSnackBar(
                      const SnackBar(content: Text('Correction request sent back to teacher.')),
                    );
                  },
                  style: OutlinedButton.styleFrom(
                    foregroundColor: AppColors.error,
                    side: const BorderSide(color: AppColors.error),
                    shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                  ),
                  icon: const Icon(Icons.replay),
                  label: Text(l10n.isHindi ? 'संशोधन का अनुरोध करें' : 'Request Corrections'),
                ),
              ),
            ],
          ],
        ),
      ),
    );
  }

  Widget _buildMetricCard({
    required String title,
    required String value,
    required Color color,
    required IconData icon,
  }) {
    return Card(
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
        side: const BorderSide(color: AppColors.border),
      ),
      child: Padding(
        padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 16),
        child: Column(
          children: [
            Icon(icon, color: color, size: 24),
            const SizedBox(height: 8),
            Text(value, style: AppTypography.titleMedium.copyWith(color: color, fontWeight: FontWeight.bold)),
            const SizedBox(height: 2),
            Text(title, style: AppTypography.bodySmall, textAlign: TextAlign.center),
          ],
        ),
      ),
    );
  }

  Widget _buildGradeBar(String label, int count, int total, Color color) {
    final pct = total > 0 ? count / total : 0.0;
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 4),
      child: Row(
        children: [
          SizedBox(width: 120, child: Text(label, style: AppTypography.bodySmall)),
          Expanded(
            child: LinearProgressIndicator(
              value: pct,
              backgroundColor: AppColors.border,
              valueColor: AlwaysStoppedAnimation<Color>(color),
              borderRadius: BorderRadius.circular(4),
              minHeight: 8,
            ),
          ),
          const SizedBox(width: 12),
          SizedBox(
            width: 28,
            child: Text('$count', style: AppTypography.bodySmall.copyWith(fontWeight: FontWeight.bold), textAlign: TextAlign.right),
          ),
        ],
      ),
    );
  }
}
