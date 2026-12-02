library l10n;

import 'package:flutter/material.dart';

class VidyalayaLocalizations {
  final Locale locale;

  VidyalayaLocalizations(this.locale);

  static const LocalizationsDelegate<VidyalayaLocalizations> delegate =
      _VidyalayaLocalizationsDelegate();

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
  String get marksTab => isHindi ? 'अंक (Marks)' : 'Marks & Exams';
  String get parentPortalTab => isHindi ? 'अभिभावक पोर्टल' : 'Parent Portal';
  String get inboxTab => isHindi ? 'संदेश' : 'Notices & Inbox';
  String get settingsTab => isHindi ? 'सेटिंग्स' : 'Settings';
  String get switchSchool => isHindi ? 'विद्यालय बदलें' : 'Switch School';
  String get dashboardTab => isHindi ? 'डैशबोर्ड' : 'Dashboard';
  String get homeworkTab => isHindi ? 'गृहकार्य' : 'Homework';
  String get leaveTab => isHindi ? 'अवकाश' : 'Leaves';
  String get feesTab => isHindi ? 'शुल्क (Fees)' : 'Fees';
  String get myChildTab => isHindi ? 'मेरा बच्चा' : 'My Child';
  String get moreTab => isHindi ? 'अन्य' : 'More';
  String get homeworkTitle => isHindi ? 'दैनिक गृहकार्य डायरी' : 'Homework Diary';
  String get publishHomework => isHindi ? 'गृहकार्य जोड़ें' : 'Publish Homework';
  String get leaveRequestsTitle => isHindi ? 'अवकाश आवेदन' : 'Leave Requests';
  String get applyLeave => isHindi ? 'अवकाश आवेदन करें' : 'Apply for Leave';
  String get feesTitle => isHindi ? 'शुल्क एवं यूपीआई भुगतान' : 'Fees & UPI Payments';
  String get masterDataTitle => isHindi ? 'मास्टर डेटा प्रबंधन' : 'Master Data Management';
  String get teachersTab => isHindi ? 'शिक्षक एवं कर्मचारी' : 'Staff & Teachers';
  String get classesTab => isHindi ? 'कक्षाएं एवं वर्ग' : 'Classes & Sections';
  String get subjectsTab => isHindi ? 'विषय सूची' : 'Subjects Catalog';
  String get addTeacher => isHindi ? 'शिक्षक जोड़ें' : 'Add Teacher';
  String get addClass => isHindi ? 'कक्षा जोड़ें' : 'Add Class';
  String get addSection => isHindi ? 'वर्ग जोड़ें' : 'Add Section';
  String get addSubject => isHindi ? 'विषय जोड़ें' : 'Add Subject';
  String get allocateTeacher => isHindi ? 'कक्षा आवंटन' : 'Allocate Classroom';

  // Attendance
  String get presentLabel => isHindi ? 'उपस्थित' : 'Present';
  String get absentLabel => isHindi ? 'अनुपस्थित' : 'Absent';
  String get lateLabel => isHindi ? 'देरी से' : 'Late';
  String get halfDayLabel => isHindi ? 'आधा दिन' : 'Half Day';
  String get submitAttendance => isHindi ? 'उपस्थिति दर्ज करें' : 'Submit Attendance';

  // Marks & Exams
  String get saveDraft => isHindi ? 'ड्राफ्ट सहेजें' : 'Save Draft';
  String get submitForApproval => isHindi ? 'अनुमोदन के लिए भेजें' : 'Submit for Approval';
  String get approveAndPublish => isHindi ? 'स्वीकार करें और प्रकाशित करें' : 'Approve & Publish';
  String get reportCard => isHindi ? 'प्रगति पत्र (Report Card)' : 'Report Card';
  String get downloadPdf => isHindi ? 'पीडीएफ डाउनलोड करें' : 'Download PDF';
  String get allClasses => isHindi ? 'सभी कक्षाएं' : 'All Classes';
  String get scheduleSubject => isHindi ? 'विषय शेड्यूल करें' : 'Schedule Subject';
  String get editSchedule => isHindi ? 'शेड्यूल संपादित करें' : 'Edit Schedule';
  String get timeslot => isHindi ? 'समय स्लॉट' : 'Timeslot';
  String get roomOrHall => isHindi ? 'कक्ष / हॉल' : 'Room / Hall';
  String get maxMarks => isHindi ? 'अधिकतम अंक' : 'Max Marks';
  String get passMarks => isHindi ? 'उत्तीर्ण अंक' : 'Pass Marks';
  String get weightage => isHindi ? 'भार %' : 'Weightage %';
  String get noExamSubjectsYet => isHindi ? 'इस कक्षा के लिए अभी कोई विषय शेड्यूल नहीं है।' : 'No subjects scheduled for this class yet.';
  String get morningSlot => isHindi ? 'सुबह (09:00 - 12:00)' : 'Morning (09:00 AM - 12:00 PM)';
  String get midDaySlot => isHindi ? 'मध्याह्न (10:00 - 01:00)' : 'Mid-Day (10:00 AM - 01:00 PM)';
  String get afternoonSlot => isHindi ? 'दोपहर (01:30 - 04:30)' : 'Afternoon (01:30 PM - 04:30 PM)';
  String get customSlot => isHindi ? 'कस्टम समय' : 'Custom';
  String get clashWarningClass => isHindi ? 'चेतावनी: इस कक्षा के लिए इस दिनांक व समय पर पहले से एक परीक्षा तय है।' : 'Warning: This class already has an exam scheduled in this date & timeslot.';
  String get clashWarningRoom => isHindi ? 'चेतावनी: यह कक्ष/हॉल इस दिनांक व समय पर पहले से आवंटित है।' : 'Warning: This room/hall is already assigned in this date & timeslot.';
  String get removeSchedule => isHindi ? 'शेड्यूल हटाएं' : 'Remove';
  String get cancel => isHindi ? 'रद्द करें' : 'Cancel';
  String get save => isHindi ? 'सहेजें' : 'Save';

  // Parent Portal
  String get todayStatus => isHindi ? 'आज की स्थिति' : 'Today\'s Status';
  String get cumulativeAttendance => isHindi ? 'कुल उपस्थिति' : 'Overall Attendance';
  String get announcements => isHindi ? 'सूचनाएं' : 'Announcements';

  String syncPendingCount(int count) => isHindi
      ? '$count ऑफलाइन रिकॉर्ड सिंक होने बाकी हैं'
      : '$count offline records pending';
}

class _VidyalayaLocalizationsDelegate extends LocalizationsDelegate<VidyalayaLocalizations> {
  const _VidyalayaLocalizationsDelegate();

  @override
  bool isSupported(Locale locale) => ['en', 'hi'].contains(locale.languageCode);

  @override
  Future<VidyalayaLocalizations> load(Locale locale) async => VidyalayaLocalizations(locale);

  @override
  bool shouldReload(covariant LocalizationsDelegate<VidyalayaLocalizations> old) => false;
}
