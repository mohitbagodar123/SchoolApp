library l10n;

import 'package:flutter/material.dart';

class VidyalayaLocalizations {
  final Locale locale;

  VidyalayaLocalizations(this.locale);

  static VidyalayaLocalizations of(BuildContext context) {
    return Localizations.of<VidyalayaLocalizations>(context, VidyalayaLocalizations) ??
        VidyalayaLocalizations(const Locale('en'));
  }

  bool get isHindi => locale.languageCode == 'hi';

  String get appTitle => isHindi ? 'विद्यालय' : 'Vidyalaya';
  String get loginTitle => isHindi ? 'लॉग इन करें' : 'Sign In';
  String get mobileNumberLabel => isHindi ? 'मोबाइल नंबर' : 'Mobile Number';
  String get requestOtpButton => isHindi ? 'ओटीपी भेजें' : 'Send OTP';
  String get verifyOtpButton => isHindi ? 'सत्यापित करें' : 'Verify & Sign In';
  String get staffLoginTab => isHindi ? 'कर्मचारी लॉगिन' : 'Staff Login';
  String get parentLoginTab => isHindi ? 'अभिभावक / छात्र' : 'Parent / Student';
  String get offlineBanner => isHindi
      ? 'आप ऑफलाइन हैं। इंटरनेट आने पर डेटा अपने आप सिंक हो जाएगा।'
      : 'You are offline. Changes will sync automatically.';
  String get syncNow => isHindi ? 'अभी सिंक करें' : 'Sync Now';
  String get attendanceTab => isHindi ? 'उपस्थिति' : 'Attendance';
  String get studentsTab => isHindi ? 'विद्यार्थी' : 'Students';
  String get settingsTab => isHindi ? 'सेटिंग्स' : 'Settings';
  String get switchSchool => isHindi ? 'विद्यालय बदलें' : 'Switch School';

  String syncPendingCount(int count) => isHindi
      ? '$count ऑफलाइन रिकॉर्ड सिंक होने बाकी हैं'
      : '$count offline records pending';
}
