import 'package:api_client/api_client.dart';
import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:l10n/l10n.dart';

class ErrorPresenter {
  static AppErrorTone toneFor(ApiErrorCategory category) {
    return switch (category) {
      ApiErrorCategory.validation ||
      ApiErrorCategory.conflict ||
      ApiErrorCategory.notFound ||
      ApiErrorCategory.rateLimited =>
        AppErrorTone.warning,
      ApiErrorCategory.unauthorized || ApiErrorCategory.forbidden => AppErrorTone.auth,
      ApiErrorCategory.network => AppErrorTone.network,
      ApiErrorCategory.server || ApiErrorCategory.unknown => AppErrorTone.server,
    };
  }

  static String titleFor(ApiErrorCategory category, {required bool isHindi}) {
    return switch (category) {
      ApiErrorCategory.validation => isHindi ? 'जानकारी जांचें' : 'Check Details',
      ApiErrorCategory.conflict => isHindi ? 'समय या रिकॉर्ड टकराव' : 'Schedule / Record Conflict',
      ApiErrorCategory.notFound => isHindi ? 'रिकॉर्ड नहीं मिला' : 'Record Not Found',
      ApiErrorCategory.rateLimited => isHindi ? 'बहुत अधिक प्रयास' : 'Too Many Attempts',
      ApiErrorCategory.unauthorized => isHindi ? 'सत्र समाप्त' : 'Session Expired',
      ApiErrorCategory.forbidden => isHindi ? 'अनुमति नहीं है' : 'Access Restricted',
      ApiErrorCategory.network => isHindi ? 'नेटवर्क कनेक्शन समस्या' : 'Connection Issue',
      ApiErrorCategory.server => isHindi ? 'सर्वर अस्थायी रूप से अनुपलब्ध' : 'Server Error',
      ApiErrorCategory.unknown => isHindi ? 'कार्रवाई विफल' : 'Action Failed',
    };
  }

  static void showSnackBar(
    BuildContext context,
    Object error, {
    String? fallback,
    VoidCallback? onRetry,
  }) {
    final isHindi = VidyalayaLocalizations.of(context).isHindi;
    final info = ApiErrorMapper.toErrorInfo(
      error,
      fallback: fallback ?? (isHindi ? 'कुछ गलत हो गया। कृपया पुनः प्रयास करें।' : 'Something went wrong. Please try again.'),
    );
    final tone = toneFor(info.category);
    final title = titleFor(info.category, isHindi: isHindi);

    AppFeedback.showError(
      context,
      tone: tone,
      title: title,
      message: info.message,
      code: info.code,
      actionLabel: (info.isRetryable && onRetry != null)
          ? (isHindi ? 'पुनः प्रयास' : 'Retry')
          : null,
      onAction: onRetry,
    );
  }

  static Widget buildBanner(
    BuildContext context,
    Object error, {
    String? fallback,
    VoidCallback? onRetry,
    VoidCallback? onDismiss,
  }) {
    final isHindi = VidyalayaLocalizations.of(context).isHindi;
    final info = ApiErrorMapper.toErrorInfo(
      error,
      fallback: fallback ?? (isHindi ? 'कुछ गलत हो गया। कृपया पुनः प्रयास करें।' : 'Something went wrong. Please try again.'),
    );
    return AppErrorBanner(
      tone: toneFor(info.category),
      title: titleFor(info.category, isHindi: isHindi),
      message: info.message,
      code: info.code,
      actionLabel: (info.isRetryable && onRetry != null)
          ? (isHindi ? 'पुनः प्रयास' : 'Retry')
          : null,
      onAction: onRetry,
      onDismiss: onDismiss,
    );
  }

  static Widget buildStateCard(
    BuildContext context,
    Object error, {
    String? fallback,
    VoidCallback? onRetry,
  }) {
    final isHindi = VidyalayaLocalizations.of(context).isHindi;
    final info = ApiErrorMapper.toErrorInfo(
      error,
      fallback: fallback ?? (isHindi ? 'डेटा लोड नहीं हो सका। कृपया पुनः प्रयास करें।' : 'Could not load data. Please try again.'),
    );
    return AppErrorStateCard(
      tone: toneFor(info.category),
      title: titleFor(info.category, isHindi: isHindi),
      message: info.message,
      code: info.code,
      retryLabel: isHindi ? 'पुनः प्रयास करें' : 'Retry',
      onRetry: onRetry,
    );
  }
}
