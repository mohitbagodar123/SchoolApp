import 'package:flutter/material.dart';
import '../models/help_article.dart';

class HelpContentRepository {
  const HelpContentRepository._();

  static List<HelpArticle> articlesForPersona(HelpPersona persona) =>
      allArticles.where((a) => a.matchesPersona(persona)).toList();

  static const List<HelpArticle> allArticles = [
    // =========================================================================
    // PRINCIPAL / SCHOOL ADMIN GUIDES
    // =========================================================================
    HelpArticle(
      id: 'principal_dashboard',
      personas: {HelpPersona.principal},
      category: HelpCategory.gettingStarted,
      title: LocalizedText(
        en: 'Principal Dashboard & Daily KPIs',
        hi: 'प्रधानाचार्य डैशबोर्ड और दैनिक KPI',
      ),
      summary: LocalizedText(
        en: 'Monitor school-wide attendance, pending mark sheets, fee collection, staff attendance, and approvals from one screen.',
        hi: 'एक ही स्क्रीन से विद्यालय की उपस्थिति, लंबित अंकतालिकाएँ, शुल्क संग्रह, स्टाफ उपस्थिति और अनुमोदन की निगरानी करें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Switch Overview & Analytics', hi: 'सारांश और विश्लेषण बदलें'),
          description: LocalizedText(
            en: 'Use the Overview / Analytics tabs at the top to switch between today\'s operational KPIs and trend charts.',
            hi: 'आज के मुख्य आंकड़ों और ट्रेंड चार्ट के बीच स्विच करने के लिए ऊपर दिए गए सारांश / विश्लेषण टैब का उपयोग करें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Act on Pending Banners', hi: 'लंबित सूचनाओं पर कार्रवाई करें'),
          description: LocalizedText(
            en: 'Tap pending Staff Leave or Student Leave banners to jump straight to approvals.',
            hi: 'सीधे अनुमोदन पृष्ठ पर जाने के लिए लंबित स्टाफ या छात्र अवकाश बैनर पर टैप करें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Use Quick Actions & Ctrl+K', hi: 'त्वरित कार्य और Ctrl+K का उपयोग करें'),
          description: LocalizedText(
            en: 'Use Quick Actions or press Ctrl+K anywhere to search students, staff, classes, invoices, or help guides.',
            hi: 'छात्रों, स्टाफ, कक्षाओं, चालान या सहायता गाइड खोजने के लिए त्वरित कार्य या Ctrl+K का उपयोग करें।',
          ),
        ),
      ],
      tips: [
        LocalizedText(
          en: 'Use the हिं / EN button in the top bar anytime to switch the entire app between Hindi and English.',
          hi: 'पूरे ऐप की भाषा हिंदी और अंग्रेजी में बदलने के लिए शीर्ष बार में हिं / EN बटन दबाएँ।',
        ),
      ],
      route: '/dashboard',
      keywords: ['dashboard', 'kpi', 'overview', 'analytics', 'principal', 'डैशबोर्ड', 'सारांश', 'प्रधानाचार्य'],
      screenshotAsset: 'assets/help/principal_dashboard.jpg',
      icon: Icons.dashboard_outlined,
    ),
    HelpArticle(
      id: 'principal_students',
      personas: {HelpPersona.principal},
      category: HelpCategory.students,
      title: LocalizedText(
        en: 'Student Directory, Admissions & 360° Profile',
        hi: 'विद्यार्थी निर्देशिका, प्रवेश और 360° प्रोफ़ाइल',
      ),
      summary: LocalizedText(
        en: 'Search enrolled students, admit new students, and view complete 360° profiles with attendance, marks, and guardian contacts.',
        hi: 'नामांकित विद्यार्थियों को खोजें, नया प्रवेश जोड़ें, और उपस्थिति, अंक व अभिभावक विवरण सहित 360° प्रोफ़ाइल देखें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Filter & Search Students', hi: 'विद्यार्थियों को फ़िल्टर व खोजें'),
          description: LocalizedText(
            en: 'Filter by Class and Section or type a student name or admission number in the search bar.',
            hi: 'कक्षा और सेक्शन के अनुसार फ़िल्टर करें या खोज बार में नाम व प्रवेश संख्या लिखें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Admit a New Student', hi: 'नया विद्यार्थी प्रवेश जोड़ें'),
          description: LocalizedText(
            en: 'Click New Admission to enter student details, class assignment, and parent/guardian contact.',
            hi: 'विद्यार्थी विवरण, कक्षा और अभिभावक संपर्क दर्ज करने के लिए New Admission पर क्लिक करें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Open 360° Profile', hi: '360° प्रोफ़ाइल खोलें'),
          description: LocalizedText(
            en: 'Click 360 Profile on any student card to inspect attendance history, marks, fees, and certificates.',
            hi: 'उपस्थिति इतिहास, अंक, शुल्क और प्रमाण पत्र देखने के लिए किसी भी कार्ड पर 360 Profile चुनें।',
          ),
        ),
      ],
      route: '/students',
      relatedRoutes: ['/session-closeout'],
      keywords: ['students', 'directory', 'admission', '360', 'profile', 'विद्यार्थी', 'प्रवेश', 'प्रोफ़ाइल'],
      screenshotAsset: 'assets/help/principal_students.jpg',
      icon: Icons.people_alt_outlined,
    ),
    HelpArticle(
      id: 'principal_certificates',
      personas: {HelpPersona.principal},
      category: HelpCategory.students,
      title: LocalizedText(
        en: 'Transfer, Bonafide & Character Certificates',
        hi: 'स्थानांतरण, बोनाफ़ाइड व चरित्र प्रमाण पत्र',
      ),
      summary: LocalizedText(
        en: 'Issue official PDF certificates for students and audit past issuance history.',
        hi: 'विद्यार्थियों के लिए आधिकारिक PDF प्रमाण पत्र जारी करें और पिछले रिकॉर्ड की जाँच करें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Select Student', hi: 'विद्यार्थी चुनें'),
          description: LocalizedText(
            en: 'Search by name or admission number under the Issue Certificate tab and select the student.',
            hi: 'Issue Certificate टैब में नाम या प्रवेश संख्या से विद्यार्थी खोजें और चुनें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Generate & Download PDF', hi: 'PDF बनाएँ व डाउनलोड करें'),
          description: LocalizedText(
            en: 'Choose Certificate Type (Transfer Certificate, Bonafide, Character), verify details, and download the PDF.',
            hi: 'प्रमाण पत्र का प्रकार चुनें, विवरण सत्यापित करें और PDF डाउनलोड करें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Check Issuance History', hi: 'जारी इतिहास देखें'),
          description: LocalizedText(
            en: 'Switch to the Issuance History tab to view or re-download previously issued certificates.',
            hi: 'पहले जारी किए गए प्रमाण पत्र देखने या पुनः डाउनलोड करने के लिए Issuance History टैब खोलें।',
          ),
        ),
      ],
      route: '/certificates',
      keywords: ['certificate', 'tc', 'bonafide', 'character', 'प्रमाण पत्र', 'टीसी'],
      screenshotAsset: 'assets/help/principal_certificates.jpg',
      icon: Icons.article_outlined,
    ),
    HelpArticle(
      id: 'principal_timetable',
      personas: {HelpPersona.principal},
      category: HelpCategory.academics,
      title: LocalizedText(
        en: 'Timetable & Daily Proxy Substitutions',
        hi: 'समय सारणी और दैनिक प्रॉक्सी प्रतिस्थापन',
      ),
      summary: LocalizedText(
        en: 'Configure school periods, manage class weekly timetables, inspect teacher schedules, and assign proxy teachers.',
        hi: 'विद्यालय के पीरियड सेट करें, साप्ताहिक समय सारणी प्रबंधित करें, शिक्षक सारणी देखें और प्रॉक्सी शिक्षक नियुक्त करें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Configure Periods & Schedule', hi: 'पीरियड व समय सारणी सेट करें'),
          description: LocalizedText(
            en: 'Use Setup Schedule or Configure Periods to define bell timings and assign subjects/teachers to each slot.',
            hi: 'घंटी का समय तय करने और प्रत्येक स्लॉट में विषय/शिक्षक जोड़ने के लिए Setup Schedule या Configure Periods चुनें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Inspect Teacher Schedule', hi: 'शिक्षक सारणी देखें'),
          description: LocalizedText(
            en: 'Switch to the Teacher Schedule tab to review any teacher\'s weekly workload and free periods.',
            hi: 'किसी भी शिक्षक के साप्ताहिक पीरियड और खाली समय देखने के लिए Teacher Schedule टैब चुनें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Assign Daily Proxy', hi: 'दैनिक प्रॉक्सी नियुक्त करें'),
          description: LocalizedText(
            en: 'Click Proxy on any slot or open Daily Substitutions to assign an available teacher when someone is on leave.',
            hi: 'अवकाश पर गए शिक्षक के स्थान पर उपलब्ध शिक्षक नियुक्त करने के लिए Proxy या Daily Substitutions का उपयोग करें।',
          ),
        ),
      ],
      route: '/timetable',
      keywords: ['timetable', 'proxy', 'substitution', 'periods', 'schedule', 'समय सारणी', 'प्रॉक्सी', 'प्रतिस्थापन'],
      screenshotAsset: 'assets/help/principal_timetable.jpg',
      icon: Icons.table_chart_outlined,
    ),
    HelpArticle(
      id: 'principal_marks_approval',
      personas: {HelpPersona.principal},
      category: HelpCategory.academics,
      title: LocalizedText(
        en: 'Marks Approval & Result Publishing',
        hi: 'अंक अनुमोदन और परिणाम प्रकाशन',
      ),
      summary: LocalizedText(
        en: 'Review subject mark sheets submitted by teachers, approve and publish results, or reopen sheets for corrections.',
        hi: 'शिक्षकों द्वारा भेजी गई अंकतालिकाओं की समीक्षा करें, अनुमोदित कर प्रकाशित करें, या सुधार के लिए पुनः खोलें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Filter by Exam & Class', hi: 'परीक्षा और कक्षा चुनें'),
          description: LocalizedText(
            en: 'Select the Exam, Class, and Section from the dropdown filters to view submitted mark sheets.',
            hi: 'जमा की गई अंकतालिकाएँ देखने के लिए Exam, Class और Section चुनें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Review & Approve or Reopen', hi: 'समीक्षा करें और अनुमोदित/पुनः खोलें'),
          description: LocalizedText(
            en: 'Open a submission to inspect student marks, then click Approve & Publish or Reopen for Teacher Edit.',
            hi: 'छात्रों के अंक जाँचने के लिए प्रविष्टि खोलें, फिर अनुमोदित करें या सुधार हेतु पुनः खोलें।',
          ),
        ),
      ],
      route: '/marks/approval',
      keywords: ['marks', 'approval', 'publish', 'exam', 'reopen', 'अंक', 'अनुमोदन', 'परीक्षा'],
      screenshotAsset: 'assets/help/principal_marks_approval.jpg',
      icon: Icons.verified_outlined,
    ),
    HelpArticle(
      id: 'principal_admit_cards',
      personas: {HelpPersona.principal},
      category: HelpCategory.academics,
      title: LocalizedText(
        en: 'Admit Cards, ID Cards & Report Cards Hub',
        hi: 'प्रवेश पत्र, पहचान पत्र और रिपोर्ट कार्ड केंद्र',
      ),
      summary: LocalizedText(
        en: 'Preview and bulk-download CBSE exam hall tickets, student ID cards, and bilingual QuestPDF report cards.',
        hi: 'CBSE परीक्षा प्रवेश पत्र, छात्र पहचान पत्र और द्विभाषी रिपोर्ट कार्ड का पूर्वावलोकन और बल्क PDF डाउनलोड करें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Choose Document Tab', hi: 'दस्तावेज़ टैब चुनें'),
          description: LocalizedText(
            en: 'Switch between Exam Admit Cards, Student ID Cards, and Report Cards at the top.',
            hi: 'ऊपर दिए गए Exam Admit Cards, Student ID Cards या Report Cards टैब में से चुनें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Filter & Bulk Download PDF', hi: 'फ़िल्टर करें व बल्क PDF डाउनलोड करें'),
          description: LocalizedText(
            en: 'Filter by Exam, Class, or student name, then click Preview / Print All (PDF) or download individual cards.',
            hi: 'परीक्षा, कक्षा या छात्र नाम से फ़िल्टर करें, फिर सभी का PDF डाउनलोड करें या अलग-अलग कार्ड प्रिंट करें।',
          ),
        ),
      ],
      route: '/admit-cards',
      keywords: ['admit card', 'hall ticket', 'id card', 'report card', 'pdf', 'प्रवेश पत्र', 'पहचान पत्र', 'रिपोर्ट कार्ड'],
      screenshotAsset: 'assets/help/principal_admit_cards.jpg',
      icon: Icons.badge_outlined,
    ),
    HelpArticle(
      id: 'principal_staff_board',
      personas: {HelpPersona.principal},
      category: HelpCategory.staff,
      title: LocalizedText(
        en: 'Staff Attendance Board & Leave Approvals',
        hi: 'स्टाफ उपस्थिति बोर्ड और अवकाश अनुमोदन',
      ),
      summary: LocalizedText(
        en: 'Track daily staff GPS check-ins, apply manual attendance overrides, and approve or reject staff leave requests.',
        hi: 'दैनिक स्टाफ उपस्थिति देखें, मैन्युअल सुधार करें, और स्टाफ के अवकाश आवेदनों को स्वीकृत या अस्वीकृत करें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Monitor Daily Board', hi: 'दैनिक बोर्ड देखें'),
          description: LocalizedText(
            en: 'Check present, late, absent, and on-leave counts on the Daily Board tab.',
            hi: 'Daily Board टैब पर उपस्थित, देर से आए, अनुपस्थित और अवकाश पर स्टाफ की संख्या देखें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Review Staff Leaves & Overrides', hi: 'अवकाश और सुधार की समीक्षा करें'),
          description: LocalizedText(
            en: 'Switch to Staff Leaves or Overrides to approve leave applications or resolve manual check-in requests.',
            hi: 'अवकाश स्वीकृत करने या मैन्युअल उपस्थिति सुधारने के लिए Staff Leaves या Overrides टैब खोलें।',
          ),
        ),
      ],
      route: '/staff-board',
      relatedRoutes: ['/staff-leaves'],
      keywords: ['staff', 'attendance', 'leave', 'override', 'board', 'स्टाफ', 'उपस्थिति', 'अवकाश'],
      screenshotAsset: 'assets/help/principal_staff_board.jpg',
      icon: Icons.badge_outlined,
    ),
    HelpArticle(
      id: 'principal_payroll',
      personas: {HelpPersona.principal},
      category: HelpCategory.staff,
      title: LocalizedText(
        en: 'Monthly Payroll & Salary Structures',
        hi: 'मासिक वेतन और सैलरी संरचना',
      ),
      summary: LocalizedText(
        en: 'Configure staff salary structures, generate monthly payroll runs, finalize payslips, and export CSV.',
        hi: 'स्टाफ की सैलरी संरचना सेट करें, मासिक वेतन रन तैयार करें, पेस्लिप अंतिम रूप दें और CSV निर्यात करें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Configure Salary Structures', hi: 'सैलरी संरचना सेट करें'),
          description: LocalizedText(
            en: 'Open the Salary Structures tab (or click Configure on the warning banner) to set Basic, HRA, and deductions.',
            hi: 'बेसिक, HRA और कटौती सेट करने के लिए Salary Structures टैब खोलें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Generate & Export Monthly Run', hi: 'मासिक वेतन बनाएँ व निर्यात करें'),
          description: LocalizedText(
            en: 'Select Month and Year, click Generate Payroll, review payslips, and click Export CSV for bank/accounting.',
            hi: 'माह और वर्ष चुनें, Generate Payroll दबाएँ, विवरण जाँचें और Export CSV से रिपोर्ट डाउनलोड करें।',
          ),
        ),
      ],
      route: '/payroll',
      keywords: ['payroll', 'salary', 'payslip', 'csv', 'वेतन', 'पेरोल', 'सैलरी'],
      screenshotAsset: 'assets/help/principal_payroll.jpg',
      icon: Icons.payments_outlined,
    ),
    HelpArticle(
      id: 'principal_fees',
      personas: {HelpPersona.principal},
      category: HelpCategory.finance,
      title: LocalizedText(
        en: 'Fee Ledger, Counter Cash & UPI Collections',
        hi: 'शुल्क बहीखाता, काउंटर नकद और UPI संग्रह',
      ),
      summary: LocalizedText(
        en: 'Track total billed vs. collected fees, record cash/UPI counter payments, manage cash counter sessions, and edit fee structures.',
        hi: 'कुल बिल बनाम संग्रहित शुल्क देखें, नकद/UPI काउंटर भुगतान दर्ज करें, कैश काउंटर सत्र प्रबंधित करें और शुल्क संरचना संपादित करें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Monitor Recovery & Class Rates', hi: 'वसूली और कक्षावार दरें देखें'),
          description: LocalizedText(
            en: 'Check the top summary bar (Total Billed, Collected, Outstanding, Recovery %) and Class Collection Rates chips.',
            hi: 'शीर्ष सारांश बार में कुल बिल, संकलित, बकाया और वसूली प्रतिशत तथा कक्षावार दरें देखें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Collect Counter or UPI Payment', hi: 'काउंटर या UPI भुगतान दर्ज करें'),
          description: LocalizedText(
            en: 'Filter by Class, Month, or Pending/Partial status and click Collect on any invoice to record Cash or UPI receipts.',
            hi: 'कक्षा, माह या बकाया स्थिति से फ़िल्टर करें और रसीद जारी करने के लिए किसी भी चालान पर भुगतान दर्ज करें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Manage Fee Structures', hi: 'शुल्क संरचना प्रबंधित करें'),
          description: LocalizedText(
            en: 'Switch to the Fee Structures tab to create or update tuition, transport, or exam fee heads per class.',
            hi: 'प्रत्येक कक्षा के लिए ट्यूशन, परिवहन या परीक्षा शुल्क मद सेट करने हेतु Fee Structures टैब खोलें।',
          ),
        ),
      ],
      route: '/fees',
      keywords: ['fees', 'upi', 'cash', 'counter', 'invoice', 'receipt', 'ledger', 'शुल्क', 'फीस', 'रसीद'],
      screenshotAsset: 'assets/help/principal_fees.jpg',
      icon: Icons.currency_rupee,
    ),
    HelpArticle(
      id: 'principal_financial_growth',
      personas: {HelpPersona.principal},
      category: HelpCategory.finance,
      title: LocalizedText(
        en: 'Financial Growth, Expenses & Profit Charts',
        hi: 'वित्तीय विकास, व्यय और लाभ चार्ट',
      ),
      summary: LocalizedText(
        en: 'Record operational school expenses and visualize Fee Inflow vs. Salaries & Expenses across 6M, 12M, or Current FY.',
        hi: 'विद्यालय के अन्य खर्च दर्ज करें और 6 माह, 12 माह या चालू वित्त वर्ष में शुल्क आय बनाम वेतन व व्यय का ग्राफ़ देखें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Select Timeframe', hi: 'समय अवधि चुनें'),
          description: LocalizedText(
            en: 'Toggle between 6 Months, 12 Months, and Current FY (Apr–Mar) to update KPIs and monthly bar charts.',
            hi: 'KPI और मासिक चार्ट अपडेट करने के लिए 6 Months, 12 Months या Current FY चुनें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Record New Expense', hi: 'नया व्यय दर्ज करें'),
          description: LocalizedText(
            en: 'Click + Record Expense to log utilities, maintenance, or vendor bills into the Expense Breakdown.',
            hi: 'बिजली, रखरखाव या अन्य खर्च दर्ज करने के लिए + Record Expense पर क्लिक करें।',
          ),
        ),
      ],
      route: '/finance/growth',
      keywords: ['growth', 'profit', 'expense', 'chart', 'margin', 'वित्तीय', 'विकास', 'व्यय', 'लाभ'],
      screenshotAsset: 'assets/help/principal_financial_growth.jpg',
      icon: Icons.trending_up,
    ),
    HelpArticle(
      id: 'principal_master_data',
      personas: {HelpPersona.principal},
      category: HelpCategory.settings,
      title: LocalizedText(
        en: 'Master Data Hub (Staff, Classes, Subjects & Exams)',
        hi: 'मास्टर डेटा केंद्र (स्टाफ, कक्षाएँ, विषय व परीक्षाएँ)',
      ),
      summary: LocalizedText(
        en: 'Manage staff accounts & credentials, classes & sections, subject catalog, teacher allocations, and exam datesheets.',
        hi: 'स्टाफ खाते व पासवर्ड, कक्षाएँ व सेक्शन, विषय सूची, शिक्षक आवंटन और परीक्षा समय-सारणी प्रबंधित करें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Manage Staff & Allocations', hi: 'स्टाफ और कक्षा आवंटन प्रबंधित करें'),
          description: LocalizedText(
            en: 'Under Staff & Teachers, click + Add Staff to create accounts, or + Add Allocation to assign class-teacher and subject duties.',
            hi: 'Staff & Teachers में नया स्टाफ जोड़ने के लिए + Add Staff या विषय/कक्षा सौंपने के लिए + Add Allocation दबाएँ।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Configure Classes, Subjects & Exams', hi: 'कक्षा, विषय व परीक्षा सेट करें'),
          description: LocalizedText(
            en: 'Use the Classes & Sections, Subjects Catalog, and Exams tabs to set up your academic structure and exam datesheets.',
            hi: 'अपनी शैक्षणिक संरचना और परीक्षा डेटशीट सेट करने के लिए Classes, Subjects और Exams टैब का उपयोग करें।',
          ),
        ),
      ],
      route: '/master-data',
      relatedRoutes: ['/admin/import'],
      keywords: ['master data', 'staff', 'classes', 'sections', 'subjects', 'exams', 'csv', 'मास्टर डेटा', 'कक्षा', 'विषय'],
      screenshotAsset: 'assets/help/principal_master_data.jpg',
      icon: Icons.hub_outlined,
    ),
    HelpArticle(
      id: 'principal_compose',
      personas: {HelpPersona.principal},
      category: HelpCategory.communication,
      title: LocalizedText(
        en: 'Send School Circulars & Announcements',
        hi: 'विद्यालय परिपत्र और सूचना भेजें',
      ),
      summary: LocalizedText(
        en: 'Broadcast targeted or school-wide announcements with critical priority and parent acknowledgement tracking.',
        hi: 'पूरे विद्यालय या चुनिंदा वर्ग के लिए महत्वपूर्ण सूचनाएँ और अभिभावक पावती ट्रैकिंग के साथ परिपत्र भेजें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Select Target Audience', hi: 'लक्षित वर्ग चुनें'),
          description: LocalizedText(
            en: 'Choose Entire School (All Users) or a specific class/group from the Target Audience dropdown.',
            hi: 'Target Audience ड्रॉपडाउन से Entire School या विशिष्ट कक्षा/समूह चुनें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Write & Configure Options', hi: 'संदेश लिखें और विकल्प चुनें'),
          description: LocalizedText(
            en: 'Enter Title (max 80 chars) and Message Body (max 500 chars), toggle Critical Priority or Require Acknowledgement if needed, and send.',
            hi: 'शीर्षक और संदेश लिखें, आवश्यकतानुसार Critical Priority या Require Acknowledgement चुनें और भेजें।',
          ),
        ),
      ],
      route: '/compose',
      keywords: ['circular', 'announcement', 'compose', 'broadcast', 'notice', 'परिपत्र', 'सूचना', 'घोषणा'],
      screenshotAsset: 'assets/help/principal_compose.jpg',
      icon: Icons.campaign_outlined,
    ),

    // =========================================================================
    // TEACHER GUIDES
    // =========================================================================
    HelpArticle(
      id: 'teacher_dashboard',
      personas: {HelpPersona.teacher},
      category: HelpCategory.gettingStarted,
      title: LocalizedText(
        en: 'My Classes Dashboard & Quick Actions',
        hi: 'मेरी कक्षाएँ डैशबोर्ड और त्वरित कार्य',
      ),
      summary: LocalizedText(
        en: 'View assigned classes, today\'s teaching periods, proxy duties, pending student leaves, and one-tap classroom actions.',
        hi: 'आवंटित कक्षाएँ, आज के पीरियड, प्रॉक्सी ड्यूटी, लंबित छात्र अवकाश और त्वरित कक्षा कार्य देखें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Review Today\'s KPIs & Schedule', hi: 'आज के आंकड़े और समय-सारणी देखें'),
          description: LocalizedText(
            en: 'Check your Assigned Classes, Today\'s Periods, Proxy Duties, and Pending Leaves at the top, and Today\'s Schedule below.',
            hi: 'ऊपर आवंटित कक्षाएँ, आज के पीरियड, प्रॉक्सी ड्यूटी व लंबित अवकाश और नीचे Today\'s Schedule देखें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Launch Quick Classroom Actions', hi: 'त्वरित कक्षा कार्य शुरू करें'),
          description: LocalizedText(
            en: 'Tap Take Attendance, Enter Marks, Post Homework, or Admit & ID Cards directly from the dashboard.',
            hi: 'सीधे डैशबोर्ड से Take Attendance, Enter Marks, Post Homework या Admit & ID Cards पर टैप करें।',
          ),
        ),
      ],
      route: '/teacher',
      keywords: ['teacher', 'my classes', 'dashboard', 'schedule', 'शिक्षक', 'मेरी कक्षाएँ', 'डैशबोर्ड'],
      screenshotAsset: 'assets/help/teacher_dashboard.jpg',
      icon: Icons.class_outlined,
    ),
    HelpArticle(
      id: 'teacher_attendance',
      personas: {HelpPersona.teacher},
      category: HelpCategory.attendance,
      title: LocalizedText(
        en: 'Take Class Attendance (Offline-First)',
        hi: 'कक्षा उपस्थिति दर्ज करें (ऑफलाइन-सक्षम)',
      ),
      summary: LocalizedText(
        en: 'Mark daily Present, Absent, or Late status for your class or proxy classes—even without internet.',
        hi: 'बिना इंटरनेट के भी अपनी कक्षा या प्रॉक्सी कक्षा के लिए दैनिक उपस्थिति (उपस्थित/अनुपस्थित/देर) दर्ज करें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Select Class, Section & Date', hi: 'कक्षा, सेक्शन और तिथि चुनें'),
          description: LocalizedText(
            en: 'Choose your Class & Section and Date (toggle All Classes (Proxy) if taking attendance for another teacher).',
            hi: 'कक्षा, सेक्शन और तिथि चुनें (अन्य कक्षा के लिए All Classes (Proxy) चालू करें)।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Mark Students & Submit', hi: 'विद्यार्थियों को चिह्नित कर जमा करें'),
          description: LocalizedText(
            en: 'Tap All Present for quick marking, adjust individual Absent/Late toggles, and click Submit Attendance.',
            hi: 'त्वरित चिह्नांकन के लिए All Present दबाएँ, आवश्यकतानुसार Absent/Late बदलें और Submit Attendance पर क्लिक करें।',
          ),
        ),
      ],
      tips: [
        LocalizedText(
          en: 'Works 100% offline: attendance is saved locally and syncs automatically when connectivity returns (watch the sync badge in the top bar).',
          hi: '100% ऑफलाइन काम करता है: उपस्थिति स्थानीय रूप से सहेजी जाती है और इंटरनेट आने पर अपने आप सिंक हो जाती है।',
        ),
      ],
      route: '/attendance',
      relatedRoutes: ['/attendance/take', '/attendance/history'],
      keywords: ['attendance', 'roll call', 'present', 'absent', 'offline', 'proxy', 'उपस्थिति', 'हाजिरी', 'ऑफलाइन'],
      screenshotAsset: 'assets/help/teacher_attendance.jpg',
      icon: Icons.fact_check_outlined,
      supportsOffline: true,
    ),
    HelpArticle(
      id: 'teacher_staff_checkin',
      personas: {HelpPersona.teacher},
      category: HelpCategory.attendance,
      title: LocalizedText(
        en: 'My Staff Check-In & Personal Leaves',
        hi: 'मेरा स्टाफ चेक-इन और व्यक्तिगत अवकाश',
      ),
      summary: LocalizedText(
        en: 'Record your daily campus GPS check-in, request manual overrides/on-duty (OD), and view or apply for personal leaves.',
        hi: 'अपना दैनिक कैंपस GPS चेक-इन दर्ज करें, मैन्युअल सुधार/ऑन-ड्यूटी अनुरोध भेजें और अपने अवकाश देखें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Check In on Campus', hi: 'कैंपस में चेक-इन करें'),
          description: LocalizedText(
            en: 'Allow browser/device location access and click Check In Now when inside the school geofence.',
            hi: 'डिवाइस लोकेशन की अनुमति दें और विद्यालय क्षेत्र के अंदर होने पर Check In Now दबाएँ।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Request Override or Apply Leave', hi: 'सुधार अनुरोध या अवकाश आवेदन करें'),
          description: LocalizedText(
            en: 'Use Request Override / OD if GPS is unavailable, or switch to the My Leaves tab to apply for leave.',
            hi: 'GPS उपलब्ध न होने पर Request Override / OD चुनें, या अवकाश के लिए My Leaves टैब का उपयोग करें।',
          ),
        ),
      ],
      route: '/staff-attendance',
      keywords: ['check-in', 'geofence', 'gps', 'staff attendance', 'my leaves', 'चेक-इन', 'अवकाश'],
      screenshotAsset: 'assets/help/teacher_staff_checkin.jpg',
      icon: Icons.location_on_outlined,
    ),
    HelpArticle(
      id: 'teacher_marks_entry',
      personas: {HelpPersona.teacher},
      category: HelpCategory.academics,
      title: LocalizedText(
        en: 'Marks Entry & Submission for Approval',
        hi: 'अंक प्रविष्टि और अनुमोदन हेतु सबमिशन',
      ),
      summary: LocalizedText(
        en: 'Enter subject-wise exam marks (offline-capable), save drafts, and submit mark sheets for Principal approval.',
        hi: 'विषयवार परीक्षा अंक दर्ज करें (ऑफलाइन-सक्षम), ड्राफ्ट सहेजें और प्रधानाचार्य के अनुमोदन के लिए जमा करें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Select Exam, Class, Section & Subject', hi: 'परीक्षा, कक्षा, सेक्शन और विषय चुनें'),
          description: LocalizedText(
            en: 'Use the four dropdown filters at the top to load the student roster and Max/Pass marks.',
            hi: 'छात्र सूची और अधिकतम/उत्तीर्ण अंक लोड करने के लिए ऊपर दिए गए ड्रॉपडाउन फ़िल्टर चुनें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Save Draft or Submit for Approval', hi: 'ड्राफ्ट सहेजें या अनुमोदन हेतु भेजें'),
          description: LocalizedText(
            en: 'Enter marks per student, click Save Draft anytime while working, and click Submit for Approval once finalized.',
            hi: 'प्रत्येक छात्र के अंक दर्ज करें, बीच में Save Draft सहेजें और अंतिम रूप देने पर Submit for Approval दबाएँ।',
          ),
        ),
      ],
      route: '/marks/entry',
      keywords: ['marks', 'entry', 'exam', 'draft', 'submit', 'अंक', 'प्रविष्टि', 'परीक्षा'],
      screenshotAsset: 'assets/help/teacher_marks_entry.jpg',
      icon: Icons.edit_note_outlined,
      supportsOffline: true,
    ),
    HelpArticle(
      id: 'teacher_session_closeout',
      personas: {HelpPersona.principal, HelpPersona.teacher},
      category: HelpCategory.academics,
      title: LocalizedText(
        en: 'Academic Session Closeout & Promotion',
        hi: 'शैक्षणिक सत्र समापन और कक्षा पदोन्नति',
      ),
      summary: LocalizedText(
        en: 'Verify year-end readiness (zero unapproved mark sheets) and promote students to the next academic session.',
        hi: 'वर्षांत तैयारी (शून्य लंबित अंकतालिका) सत्यापित करें और विद्यार्थियों को अगले शैक्षणिक सत्र में पदोन्नत करें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Check 1. Readiness', hi: '1. तैयारी (Readiness) जाँचें'),
          description: LocalizedText(
            en: 'Confirm Unapproved Mark Sheets is 0 and Published Report Cards are complete.',
            hi: 'सुनिश्चित करें कि Unapproved Mark Sheets 0 हैं और रिपोर्ट कार्ड प्रकाशित हो चुके हैं।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Proceed to Student Promotion & New Session', hi: 'पदोन्नति और नया सत्र पूरा करें'),
          description: LocalizedText(
            en: 'Follow tabs 2. Student Promotion and 3. New Session Setup to roll over classes.',
            hi: 'कक्षाओं को अगले सत्र में ले जाने के लिए 2. Student Promotion और 3. New Session Setup चरण पूरे करें।',
          ),
        ),
      ],
      route: '/session-closeout',
      keywords: ['session', 'closeout', 'promotion', 'rollover', 'सत्र', 'समापन', 'पदोन्नति'],
      screenshotAsset: 'assets/help/teacher_session_closeout.jpg',
      icon: Icons.school_outlined,
    ),
    HelpArticle(
      id: 'teacher_timetable',
      personas: {HelpPersona.teacher},
      category: HelpCategory.academics,
      title: LocalizedText(
        en: 'Teacher Timetable & Proxy Duties',
        hi: 'शिक्षक समय सारणी और प्रॉक्सी ड्यूटी',
      ),
      summary: LocalizedText(
        en: 'View your class timetable, personal Teacher Schedule, and daily proxy substitutions.',
        hi: 'कक्षा समय सारणी, अपनी व्यक्तिगत शिक्षक सारणी और दैनिक प्रॉक्सी प्रतिस्थापन देखें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Switch Between Timetable Tabs', hi: 'समय सारणी टैब बदलें'),
          description: LocalizedText(
            en: 'Use Class Timetable, Teacher Schedule, and Daily Substitutions tabs to view room numbers and assigned proxies.',
            hi: 'कमरा नंबर और प्रॉक्सी ड्यूटी देखने के लिए Class Timetable, Teacher Schedule और Daily Substitutions टैब चुनें।',
          ),
        ),
      ],
      route: '/timetable',
      keywords: ['timetable', 'teacher schedule', 'proxy', 'periods', 'समय सारणी', 'प्रॉक्सी'],
      screenshotAsset: 'assets/help/teacher_timetable.jpg',
      icon: Icons.table_chart_outlined,
    ),

    // =========================================================================
    // PARENT GUIDES
    // =========================================================================
    HelpArticle(
      id: 'parent_dashboard',
      personas: {HelpPersona.parent},
      category: HelpCategory.gettingStarted,
      title: LocalizedText(
        en: 'My Child Dashboard & Multi-Child Switcher',
        hi: 'मेरा बच्चा डैशबोर्ड और बहु-बच्चा चयनकर्ता',
      ),
      summary: LocalizedText(
        en: 'View today\'s attendance status, overall attendance %, latest report card grade, and quick links for your child.',
        hi: 'आज की उपस्थिति स्थिति, कुल उपस्थिति प्रतिशत, नवीनतम रिपोर्ट कार्ड ग्रेड और त्वरित लिंक एक ही स्थान पर देखें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Switch Children (If Applicable)', hi: 'बच्चा बदलें (यदि एक से अधिक हों)'),
          description: LocalizedText(
            en: 'If you have multiple children enrolled, use the child selector banner at the top to switch profiles.',
            hi: 'यदि एक से अधिक बच्चे नामांकित हैं, तो प्रोफ़ाइल बदलने के लिए शीर्ष चयनकर्ता बैनर का उपयोग करें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Use Quick-Navigation Cards', hi: 'त्वरित नेविगेशन कार्ड का उपयोग करें'),
          description: LocalizedText(
            en: 'Tap View Log, View Report Card, Exam Admit Card, Homework Diary, Fees & UPI Payments, or Contact Teacher / Principal.',
            hi: 'सीधे संबंधित अनुभाग खोलने के लिए View Log, Report Card, Admit Card, Homework या Fees कार्ड पर टैप करें।',
          ),
        ),
      ],
      tips: [
        LocalizedText(
          en: 'You can change your 6-digit Parent login PIN anytime from the PIN icon in the top bar.',
          hi: 'आप शीर्ष बार में PIN आइकन से कभी भी अपना 6-अंकीय लॉगिन पिन बदल सकते हैं।',
        ),
      ],
      route: '/parent',
      keywords: ['parent', 'my child', 'dashboard', 'attendance', 'pin', 'अभिभावक', 'मेरा बच्चा', 'डैशबोर्ड'],
      screenshotAsset: 'assets/help/parent_dashboard.jpg',
      icon: Icons.family_restroom_outlined,
    ),
    HelpArticle(
      id: 'parent_report_card',
      personas: {HelpPersona.parent},
      category: HelpCategory.academics,
      title: LocalizedText(
        en: 'View & Download Report Cards',
        hi: 'रिपोर्ट कार्ड देखें और डाउनलोड करें',
      ),
      summary: LocalizedText(
        en: 'Inspect your child\'s subject-wise marks, grades, percentage, term attendance, and download the official PDF.',
        hi: 'अपने बच्चे के विषयवार अंक, ग्रेड, प्रतिशत, उपस्थिति देखें और आधिकारिक PDF रिपोर्ट कार्ड डाउनलोड करें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Open Report Card', hi: 'रिपोर्ट कार्ड खोलें'),
          description: LocalizedText(
            en: 'Click View Report Card on the My Child dashboard to open the Scholastic Assessment sheet.',
            hi: 'अंकतालिका खोलने के लिए मेरा बच्चा डैशबोर्ड पर View Report Card पर क्लिक करें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Download Official PDF', hi: 'आधिकारिक PDF डाउनलोड करें'),
          description: LocalizedText(
            en: 'Tap the Download icon in the top-right corner to save or print the QuestPDF report card.',
            hi: 'रिपोर्ट कार्ड सहेजने या प्रिंट करने के लिए ऊपरी दाएँ कोने में डाउनलोड आइकन दबाएँ।',
          ),
        ),
      ],
      route: '/parent/report-card',
      keywords: ['report card', 'marksheet', 'grades', 'pdf', 'रिपोर्ट कार्ड', 'अंकतालिका'],
      screenshotAsset: 'assets/help/parent_report_card.jpg',
      icon: Icons.assessment_outlined,
    ),
    HelpArticle(
      id: 'parent_admit_cards',
      personas: {HelpPersona.parent},
      category: HelpCategory.academics,
      title: LocalizedText(
        en: 'Download Exam Admit & ID Cards',
        hi: 'परीक्षा प्रवेश पत्र और पहचान पत्र डाउनलोड करें',
      ),
      summary: LocalizedText(
        en: 'Preview and download your child\'s exam hall ticket, student ID card, or report card PDFs.',
        hi: 'अपने बच्चे के परीक्षा प्रवेश पत्र, छात्र पहचान पत्र या रिपोर्ट कार्ड PDF का पूर्वावलोकन व डाउनलोड करें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Select Exam & Card Tab', hi: 'परीक्षा और कार्ड टैब चुनें'),
          description: LocalizedText(
            en: 'Choose Exam Admit Cards, Student ID Cards, or Report Cards and select the exam.',
            hi: 'Exam Admit Cards, Student ID Cards या Report Cards टैब और परीक्षा चुनें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Preview or Download PDF', hi: 'पूर्वावलोकन या PDF डाउनलोड करें'),
          description: LocalizedText(
            en: 'Tap Preview to inspect the hall ticket or Download PDF to save a printable copy.',
            hi: 'हॉल टिकट देखने के लिए Preview या प्रिंट कॉपी सहेजने के लिए Download PDF दबाएँ।',
          ),
        ),
      ],
      route: '/admit-cards',
      keywords: ['admit card', 'hall ticket', 'id card', 'प्रवेश पत्र', 'हॉल टिकट', 'पहचान पत्र'],
      screenshotAsset: 'assets/help/parent_admit_cards.jpg',
      icon: Icons.badge_outlined,
    ),
    HelpArticle(
      id: 'parent_fees',
      personas: {HelpPersona.parent},
      category: HelpCategory.finance,
      title: LocalizedText(
        en: 'View Fee Invoices & Pay via UPI',
        hi: 'शुल्क चालान देखें और UPI से भुगतान करें',
      ),
      summary: LocalizedText(
        en: 'Check pending or paid fee invoices, inspect line-item breakdowns, pay online via UPI, and download receipt PDFs.',
        hi: 'बकाया या भुगतान किए गए शुल्क चालान देखें, मदवार विवरण जाँचें, UPI से भुगतान करें और रसीद PDF डाउनलोड करें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Filter Invoices by Month or Status', hi: 'माह या स्थिति से चालान फ़िल्टर करें'),
          description: LocalizedText(
            en: 'Use the Month dropdown and All / Pending / Partial / Paid chips to find any fee invoice.',
            hi: 'किसी भी चालान को खोजने के लिए Month ड्रॉपडाउन और All / Pending / Partial / Paid चिप्स का उपयोग करें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Pay via UPI or Download Receipt', hi: 'UPI से भुगतान करें या रसीद डाउनलोड करें'),
          description: LocalizedText(
            en: 'Tap Pay via UPI on pending invoices to complete payment, or Preview / Receipt PDF on paid invoices.',
            hi: 'बकाया चालान पर Pay via UPI दबाएँ, या भुगतान हो चुके चालान पर Preview / Receipt PDF से रसीद लें।',
          ),
        ),
      ],
      route: '/fees',
      keywords: ['fees', 'upi', 'payment', 'receipt', 'invoice', 'शुल्क', 'फीस', 'भुगतान', 'रसीद'],
      screenshotAsset: 'assets/help/parent_fees.jpg',
      icon: Icons.currency_rupee,
    ),

    // =========================================================================
    // SHARED GUIDES (MULTI-PERSONA)
    // =========================================================================
    HelpArticle(
      id: 'shared_homework',
      personas: {HelpPersona.principal, HelpPersona.teacher, HelpPersona.parent},
      category: HelpCategory.academics,
      title: LocalizedText(
        en: 'Homework Diary & Attachments',
        hi: 'दैनिक गृहकार्य डायरी और संलग्नक',
      ),
      summary: LocalizedText(
        en: 'Teachers publish class homework with attachments; parents and students view due dates and download files.',
        hi: 'शिक्षक कक्षा के लिए गृहकार्य और फ़ाइलें प्रकाशित करते हैं; अभिभावक व छात्र अंतिम तिथि देख सकते हैं और फ़ाइल डाउनलोड कर सकते हैं।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'View Assigned Homework', hi: 'दिया गया गृहकार्य देखें'),
          description: LocalizedText(
            en: 'Browse homework cards showing subject chips, due dates, instructions, and attachment download chips.',
            hi: 'विषय चिप, अंतिम तिथि, निर्देश और संलग्नक डाउनलोड बटन के साथ गृहकार्य कार्ड देखें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Publish or Mark Done (Teachers)', hi: 'गृहकार्य जोड़ें या पूर्ण चिह्नित करें (शिक्षक)'),
          description: LocalizedText(
            en: 'Teachers can tap + Publish Homework to post new assignments or mark student completion.',
            hi: 'शिक्षक नया गृहकार्य जोड़ने के लिए + Publish Homework दबा सकते हैं या छात्र की पूर्णता चिह्नित कर सकते हैं।',
          ),
        ),
      ],
      route: '/homework',
      keywords: ['homework', 'diary', 'assignment', 'attachment', 'गृहकार्य', 'डायरी'],
      screenshotAsset: 'assets/help/teacher_homework.jpg',
      icon: Icons.menu_book_outlined,
    ),
    HelpArticle(
      id: 'shared_leave',
      personas: {HelpPersona.principal, HelpPersona.teacher, HelpPersona.parent},
      category: HelpCategory.attendance,
      title: LocalizedText(
        en: 'Student Leave Requests',
        hi: 'छात्र अवकाश आवेदन',
      ),
      summary: LocalizedText(
        en: 'Parents submit leave requests with dates and category; teachers and principals review and approve/reject them.',
        hi: 'अभिभावक तिथि व कारण के साथ अवकाश आवेदन भेजते हैं; शिक्षक और प्रधानाचार्य उन्हें स्वीकृत या अस्वीकृत करते हैं।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Apply for Leave (Parents)', hi: 'अवकाश आवेदन करें (अभिभावक)'),
          description: LocalizedText(
            en: 'Tap + Apply for Leave, select category (Medical, FamilyEvent, Other), date range, and reason.',
            hi: '+ Apply for Leave दबाएँ, श्रेणी (चिकित्सा, पारिवारिक, अन्य), तिथि और कारण चुनें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Track or Approve Status', hi: 'स्थिति देखें या स्वीकृत करें'),
          description: LocalizedText(
            en: 'View Approved, Pending, or Rejected badges on each leave card; staff can approve/reject pending requests.',
            hi: 'प्रत्येक कार्ड पर स्वीकृत, लंबित या अस्वीकृत स्थिति देखें; स्टाफ लंबित आवेदनों पर कार्रवाई कर सकता है।',
          ),
        ),
      ],
      route: '/leave',
      keywords: ['leave', 'absence', 'medical', 'apply', 'अवकाश', 'छुट्टी'],
      screenshotAsset: 'assets/help/parent_leave.jpg',
      icon: Icons.event_busy_outlined,
    ),
    HelpArticle(
      id: 'shared_calendar',
      personas: {HelpPersona.principal, HelpPersona.teacher, HelpPersona.parent},
      category: HelpCategory.academics,
      title: LocalizedText(
        en: 'School Calendar & Holidays',
        hi: 'विद्यालय कैलेंडर और अवकाश',
      ),
      summary: LocalizedText(
        en: 'View school holidays, exam dates, PTMs, and events in Monthly Calendar or Agenda view.',
        hi: 'मासिक कैलेंडर या एजेंडा दृश्य में विद्यालय की छुट्टियाँ, परीक्षा तिथियाँ, PTM और कार्यक्रम देखें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Switch Calendar & Agenda Views', hi: 'कैलेंडर और एजेंडा दृश्य बदलें'),
          description: LocalizedText(
            en: 'Use the Calendar / Agenda toggle at the top and filter by color-coded categories (Holiday, Exam, PTM, Event).',
            hi: 'ऊपर Calendar / Agenda टॉगल का उपयोग करें और रंग-कोडित श्रेणियों (अवकाश, परीक्षा, PTM, कार्यक्रम) के अनुसार देखें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Inspect Day Details', hi: 'दिन का विवरण देखें'),
          description: LocalizedText(
            en: 'Click any date on the calendar grid to inspect scheduled events in the right-hand detail panel.',
            hi: 'दाईं ओर विवरण पैनल में कार्यक्रम देखने के लिए कैलेंडर पर किसी भी तिथि पर क्लिक करें।',
          ),
        ),
      ],
      route: '/calendar',
      keywords: ['calendar', 'holiday', 'exam', 'ptm', 'event', 'कैलेंडर', 'छुट्टी', 'अवकाश'],
      screenshotAsset: 'assets/help/parent_calendar.jpg',
      icon: Icons.calendar_month_outlined,
    ),
    HelpArticle(
      id: 'shared_concerns',
      personas: {HelpPersona.principal, HelpPersona.teacher, HelpPersona.parent},
      category: HelpCategory.communication,
      title: LocalizedText(
        en: 'Concerns, Support & Callback Requests',
        hi: 'शिकायतें, सहायता और कॉलबैक अनुरोध',
      ),
      summary: LocalizedText(
        en: 'Parents can raise concerns (even anonymously or offline) and request callbacks; teachers and principals track, reply, escalate, and resolve tickets.',
        hi: 'अभिभावक शिकायत या प्रश्न दर्ज कर सकते हैं और कॉलबैक का अनुरोध कर सकते हैं; शिक्षक व प्रधानाचार्य उत्तर देकर समाधान कर सकते हैं।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Raise a Concern (Parents)', hi: 'शिकायत दर्ज करें (अभिभावक)'),
          description: LocalizedText(
            en: 'Tap + Raise a Concern, choose category (Academic, Fee, Transport, etc.), optionally request a callback or submit anonymously.',
            hi: '+ Raise a Concern दबाएँ, श्रेणी चुनें, और आवश्यकतानुसार कॉलबैक या गुमनाम सबमिशन चुनें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Filter & Resolve Tickets (Staff)', hi: 'टिकट फ़िल्टर और हल करें (स्टाफ)'),
          description: LocalizedText(
            en: 'Filter by Open, InProgress, Resolved, or Callbacks, open a ticket to reply, add internal notes, escalate, or mark resolved.',
            hi: 'Open, InProgress, Resolved या Callbacks से फ़िल्टर करें, उत्तर देने या समाधान करने के लिए टिकट खोलें।',
          ),
        ),
      ],
      route: '/concerns',
      relatedRoutes: ['/concerns/'],
      keywords: ['concern', 'support', 'ticket', 'callback', 'complaint', 'शिकायत', 'सहायता', 'कॉलबैक'],
      screenshotAsset: 'assets/help/parent_concerns.jpg',
      icon: Icons.support_agent_outlined,
      supportsOffline: true,
    ),
    HelpArticle(
      id: 'shared_inbox',
      personas: {HelpPersona.principal, HelpPersona.teacher, HelpPersona.parent},
      category: HelpCategory.communication,
      title: LocalizedText(
        en: 'Notices & Inbox',
        hi: 'सूचनाएँ और इनबॉक्स',
      ),
      summary: LocalizedText(
        en: 'Read school circulars, concern updates, homework alerts, and filter by Unread or Action Required.',
        hi: 'विद्यालय के परिपत्र, शिकायत अपडेट और गृहकार्य अलर्ट पढ़ें तथा अपठित या कार्रवाई आवश्यक के अनुसार फ़िल्टर करें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Filter & Open Notifications', hi: 'सूचनाएँ फ़िल्टर करें व खोलें'),
          description: LocalizedText(
            en: 'Use All, Unread, and Action Required chips, or click Open on any card to jump directly to the related page.',
            hi: 'All, Unread और Action Required चिप्स का उपयोग करें, या संबंधित पृष्ठ पर जाने के लिए Open पर क्लिक करें।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Mark All Read', hi: 'सभी को पठित चिह्नित करें'),
          description: LocalizedText(
            en: 'Click Mark all read in the header to clear unread notification badges.',
            hi: 'अपठित बैज साफ़ करने के लिए शीर्ष पर Mark all read पर क्लिक करें।',
          ),
        ),
      ],
      route: '/inbox',
      keywords: ['inbox', 'notices', 'notifications', 'unread', 'संदेश', 'सूचनाएँ', 'इनबॉक्स'],
      screenshotAsset: 'assets/help/parent_inbox.jpg',
      icon: Icons.inbox_outlined,
    ),
    HelpArticle(
      id: 'shared_settings',
      personas: {HelpPersona.principal, HelpPersona.parent},
      category: HelpCategory.settings,
      title: LocalizedText(
        en: 'Settings, Language & School Configuration',
        hi: 'सेटिंग्स, भाषा और विद्यालय कॉन्फ़िगरेशन',
      ),
      summary: LocalizedText(
        en: 'Switch English / Hindi display language, inspect school academic year details, and (for Principals) configure attendance cut-off & campus geofence.',
        hi: 'अंग्रेजी / हिंदी भाषा बदलें, विद्यालय व शैक्षणिक वर्ष विवरण देखें, और (प्रधानाचार्य हेतु) उपस्थिति कट-ऑफ व कैंपस जियोफेंस सेट करें।',
      ),
      steps: [
        HelpStep(
          title: LocalizedText(en: 'Change App Language', hi: 'ऐप की भाषा बदलें'),
          description: LocalizedText(
            en: 'Select English or हिन्दी under App Display Language (or use the हिं / EN toggle in the top bar).',
            hi: 'App Display Language के अंतर्गत English या हिन्दी चुनें (या शीर्ष बार में हिं / EN दबाएँ)।',
          ),
        ),
        HelpStep(
          title: LocalizedText(en: 'Configure Geofence & Cut-Off (Principal)', hi: 'जियोफेंस व कट-ऑफ सेट करें (प्रधानाचार्य)'),
          description: LocalizedText(
            en: 'Principals can set Daily Attendance Cut-Off Time and Campus Geofence (Use Current GPS, Radius) for staff check-in.',
            hi: 'प्रधानाचार्य स्टाफ चेक-इन के लिए दैनिक उपस्थिति कट-ऑफ समय और कैंपस जियोफेंस सेट कर सकते हैं।',
          ),
        ),
      ],
      route: '/settings',
      keywords: ['settings', 'language', 'hindi', 'english', 'geofence', 'सेटिंग्स', 'भाषा', 'हिंदी'],
      screenshotAsset: 'assets/help/principal_settings.jpg',
      icon: Icons.settings_outlined,
    ),
  ];
}
