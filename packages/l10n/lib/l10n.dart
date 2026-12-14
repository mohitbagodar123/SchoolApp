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
  String get studentLeavesTab => isHindi ? 'छात्र अवकाश' : 'Student Leaves';
  String get staffLeavesTab => isHindi ? 'स्टाफ अवकाश' : 'Staff Leaves';
  String get feesTab => isHindi ? 'शुल्क (Fees)' : 'Fees';
  String get myChildTab => isHindi ? 'मेरा बच्चा' : 'My Child';
  String get moreTab => isHindi ? 'अन्य' : 'More';
  String get homeworkTitle => isHindi ? 'दैनिक गृहकार्य डायरी' : 'Homework Diary';
  String get publishHomework => isHindi ? 'गृहकार्य जोड़ें' : 'Publish Homework';
  String get leaveRequestsTitle => isHindi ? 'अवकाश आवेदन' : 'Leave Requests';
  String get studentLeaveRequestsTitle => isHindi ? 'छात्र अवकाश आवेदन' : 'Student Leave Requests';
  String get staffLeaveRequestsTitle => isHindi ? 'स्टाफ अवकाश आवेदन' : 'Staff Leave Requests';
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

  // Concerns & Grievance Workflow
  String get concernsTab => isHindi ? 'शिकायत / संपर्क' : 'Concerns';
  String get concernsTitle => isHindi ? 'विद्यालय से संपर्क व शिकायत' : 'Concerns & Support';
  String get raiseConcern => isHindi ? 'नई शिकायत / चिंता दर्ज करें' : 'Raise a Concern';
  String get contactSchoolCta => isHindi ? 'विद्यालय या प्राचार्य से संपर्क करें' : 'Contact Teacher / Principal';
  String get contactSchoolSubtitle => isHindi
      ? 'कॉल या स्कूल जाए बिना किसी भी समस्या की जानकारी दें और स्थिति ट्रैक करें।'
      : 'Share concerns directly without calling or visiting school.';
  String get recipientLabel => isHindi ? 'किसे भेजें' : 'Send To';
  String get recipientClassTeacher => isHindi ? 'कक्षा शिक्षक' : 'Class Teacher';
  String get recipientPrincipal => isHindi ? 'प्राचार्य' : 'Principal';
  String get recipientSchoolOffice => isHindi ? 'विद्यालय कार्यालय' : 'School Office';
  String get categoryLabel => isHindi ? 'श्रेणी' : 'Category';
  String get priorityLabel => isHindi ? 'प्राथमिकता' : 'Priority';
  String get priorityNormal => isHindi ? 'सामान्य' : 'Normal';
  String get priorityUrgent => isHindi ? 'अति आवश्यक' : 'Urgent';
  String get concernSubject => isHindi ? 'विषय' : 'Subject';
  String get concernDescription => isHindi ? 'विवरण' : 'Description';
  String get submitAnonymously => isHindi ? 'गुमनाम (Anonymous) रूप से भेजें' : 'Submit Anonymously';
  String get anonymousHint => isHindi
      ? 'आपका नाम व बच्चे का नाम स्टाफ को नहीं दिखेगा, फिर भी आप उत्तर देख सकेंगे।'
      : 'Your name and student identity are hidden from staff, while you can still track replies.';
  String get requestCallback => isHindi ? 'कॉल या मुलाकात का अनुरोध करें' : 'Request Callback / Visit';
  String get callbackModePhone => isHindi ? 'फ़ोन कॉल' : 'Phone Call';
  String get callbackModeVisit => isHindi ? 'स्कूल में मुलाकात' : 'In-Person Visit';
  String get preferredSlotLabel => isHindi ? 'पसंदीदा समय' : 'Preferred Time Slot';
  String get offlineAttachmentNote => isHindi
      ? 'ऑफलाइन होने पर फ़ाइल संलग्न नहीं की जा सकती; आप टेक्स्ट शिकायत भेज सकते हैं।'
      : 'Attachments require internet; you can still submit your concern offline.';
  String get escalateToPrincipal => isHindi ? 'प्राचार्य को भेजें (Escalate)' : 'Escalate to Principal';
  String get markResolved => isHindi ? 'हल के रूप में चिह्नित करें' : 'Mark Resolved';
  String get confirmAndClose => isHindi ? 'पुष्टि करें व बंद करें' : 'Confirm & Close';
  String get reopenConcern => isHindi ? 'पुनः खोलें' : 'Reopen';
  String get scheduleCallback => isHindi ? 'कॉल / मुलाकात तय करें' : 'Schedule Callback';
  String get internalNoteLabel => isHindi ? 'आंतरिक नोट (अभिभावक को नहीं दिखेगा)' : 'Internal Staff Note (hidden from parent)';

  String syncPendingCount(int count) => isHindi
      ? '$count ऑफलाइन रिकॉर्ड सिंक होने बाकी हैं'
      : '$count offline records pending';

  // Form validation messages (EN / HI)
  String get valRequired => isHindi ? 'यह फ़ील्ड आवश्यक है' : 'This field is required';
  String get valInvalidEmail => isHindi ? 'सही ईमेल पता दर्ज करें' : 'Enter a valid email address';
  String get valInvalidMobile => isHindi ? 'सही 10-अंकीय मोबाइल नंबर दर्ज करें' : 'Enter a valid 10-digit mobile number';
  String get valInvalidPin6 => isHindi ? '6-अंकीय संख्यात्मक पिन दर्ज करें' : 'Enter a 6-digit numeric PIN';
  String get valInvalidPostalCode => isHindi ? 'सही 6-अंकीय पिन कोड दर्ज करें' : 'Enter a valid 6-digit PIN code';
  String get valInvalidAadhaar => isHindi ? 'सही 12-अंकीय आधार नंबर दर्ज करें' : 'Enter a valid 12-digit Aadhaar number';
  String get valInvalidCode => isHindi ? 'केवल अक्षर, अंक, - या _ का उपयोग करें' : 'Use only letters, numbers, - or _';
  String get valInvalidDate => isHindi ? 'सही तिथि (DD-MM-YYYY) दर्ज करें' : 'Enter a valid date (DD-MM-YYYY)';
  String get valPositiveNumber => isHindi ? '0 से अधिक मान दर्ज करें' : 'Enter a value greater than 0';
  String get valNonNegativeNumber => isHindi ? 'मान ऋणात्मक नहीं हो सकता' : 'Value cannot be negative';
  String get valPasswordsDoNotMatch => isHindi ? 'पासवर्ड / पिन मेल नहीं खाते' : 'Passwords / PINs do not match';
  String get valEndDateBeforeStart => isHindi ? 'अंतिम तिथि प्रारंभ तिथि से पहले नहीं हो सकती' : 'End date cannot be before start date';
  String get valReferenceRequired => isHindi ? 'संदर्भ / ट्रांज़ैक्शन आईडी आवश्यक है' : 'Reference / Transaction ID is required';
  String valMinLength(int min) => isHindi ? 'कम से कम $min अक्षर होने चाहिए' : 'Must be at least $min characters';
  String valMaxLength(int max) => isHindi ? 'अधिकतम $max अक्षर हो सकते हैं' : 'Must be at most $max characters';
  String valNumberRange(num min, num max) =>
      isHindi ? '$min से $max के बीच मान दर्ज करें' : 'Enter a value between $min and $max';

  // Guardian PIN reset (EN / HI)
  String get resetPinAction => isHindi ? 'पिन रीसेट करें' : 'Reset PIN';
  String get resetGuardianPinTitle => isHindi ? 'अभिभावक पिन रीसेट करें' : 'Reset Parent PIN';
  String resetGuardianPinSubtitle(String guardianName, String mobile) => isHindi
      ? '$guardianName ($mobile) के लिए लॉगिन पिन रीसेट करें। इस विद्यालय में उनके सभी सक्रिय सत्र लॉगआउट हो जाएंगे।'
      : 'Reset login PIN for $guardianName ($mobile). Any active parent sessions in this school will be signed out.';
  String get autoGeneratePinOption =>
      isHindi ? '6-अंकीय पिन स्वतः बनाएं (अनुशंसित)' : 'Auto-generate 6-digit PIN (Recommended)';
  String get customPinOption => isHindi ? 'कस्टम 6-अंकीय पिन दर्ज करें' : 'Enter custom 6-digit PIN';
  String get enterSixDigitPin => isHindi ? '6-अंकीय अस्थायी पिन' : '6-Digit Temporary PIN';
  String get guardianPinIssuedTitle => isHindi ? 'अभिभावक पिन रीसेट हुआ' : 'Parent PIN Reset';
  String guardianPinIssuedMessage(String guardianName) => isHindi
      ? 'यह अस्थायी पिन $guardianName के साथ साझा करें। अगले लॉगिन पर उन्हें नया पिन सेट करना होगा।'
      : 'Share this temporary PIN with $guardianName. They will be required to set a new PIN on next login.';
  String get temporaryPinLabel => isHindi ? 'अस्थायी पिन' : 'Temporary PIN';
  String get pinChangeRequiredHint =>
      isHindi ? '• पहले लॉगिन पर पिन बदलना आवश्यक है' : '• PIN change required on first login';
  String get copyCredentialsAction => isHindi ? 'विवरण कॉपी करें' : 'Copy Credentials';
  String get credentialsCopiedMessage =>
      isHindi ? 'विवरण क्लिपबोर्ड पर कॉपी हो गया' : 'Credentials copied to clipboard';
  String get crossTenantPinResetError => isHindi
      ? 'यह अभिभावक किसी अन्य विद्यालय से जुड़े हैं। पिन रीसेट करने के लिए विद्यालय प्रशासक से संपर्क करें।'
      : 'This parent belongs to another school. Contact the school administrator to reset the PIN.';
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
