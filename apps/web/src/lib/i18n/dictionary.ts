import type { Locale } from "./LocaleContext";

export const dictionary = {
  en: {
    brand: {
      name: "Vidyalaya",
      hindiName: "विद्यालय",
      tagline: "The Modern Operating System for Indian K-12 Schools",
    },
    nav: {
      home: "Home",
      features: "Features",
      pricing: "Pricing",
      bookDemo: "Book a Demo",
      seeHowItWorks: "See How It Works",
    },
    hero: {
      badge: "Built for CBSE, ICSE & State Board Schools",
      titleStart: "Run Your Entire School in",
      titleHighlight: "90 Seconds a Morning",
      subtitle:
        "Offline-first classroom attendance, automated CBSE 9-point report cards, and zero-password parent alerts—unified in one ultra-fast platform for Android & Windows.",
      primaryCta: "Book a Demo",
      secondaryCta: "See How It Works",
      trustNote: "48-hour CSV onboarding • Works on ₹8,000 Android phones • Self-host or Cloud",
    },
    metrics: [
      { value: "< 90s", label: "Morning Roll Call per Class" },
      { value: "100%", label: "Offline-First Sync Engine" },
      { value: "48 Hrs", label: "Zero-Friction Onboarding" },
      { value: "2 GB", label: "Budget Android RAM Ready" },
    ],
    showcase: {
      heading: "See Vidyalaya in Action",
      subheading: "Switch between real workflows designed for Teachers, Principals, and Parents.",
      tabs: {
        attendance: {
          label: "90s Offline Attendance",
          badge: "Teacher App • Offline Ready",
          title: "2-Tap Exception Roll Call",
          description:
            "All 40 students default to Present. Teachers tap only Absent or Late—even during staff-room network blackouts. Syncs automatically when signal returns.",
        },
        compliance: {
          label: "75% CBSE Compliance",
          badge: "Principal Dashboard • Windows",
          title: "Real-Time Defaulter Radar",
          description:
            "Spot classes missing the 11:00 AM roll-call cut-off and track every student against the mandatory 75% CBSE attendance rule months before board exams.",
        },
        parent: {
          label: "Parent OTP & Report Card",
          badge: "Parent Portal • EN & HI",
          title: "Zero-Password Trust & QuestPDF Cards",
          description:
            "Parents log in with mobile + SMS OTP, switch between siblings in one tap, receive 5-minute absence alerts, and download bilingual Hindi/English report cards.",
        },
      },
    },
    reality: {
      badge: "The Ground Reality",
      title: "Why Schools Outgrow Registers, Excel & WhatsApp Groups",
      subtitle:
        "Every morning, schools lose teaching hours and parent goodwill to fragmented manual tools.",
      items: [
        {
          problem: "15 Mins Lost per Period",
          pain: "Paper registers eat 10–15% of classroom teaching time and require painful end-of-month tallying.",
          solution: "90-second digital roll call with instant cumulative totals.",
        },
        {
          problem: "WhatsApp Group Chaos",
          pain: "Important circulars drown in chat noise while teachers' personal numbers are exposed late at night.",
          solution: "Official school circulars with real-time parent read receipts.",
        },
        {
          problem: "Exam Season Excel Hell",
          pain: "Copying Term 1 & Term 2 marks across spreadsheets risks broken formulas and weeks of manual checking.",
          solution: "Automated 9-point CBSE grading & 1-tap QuestPDF report cards.",
        },
        {
          problem: "75% Compliance Shocks",
          pain: "Discovering chronic absentees only when board admit cards arrive triggers parent & audit crises.",
          solution: "Proactive 75% defaulter radar with automated early warnings.",
        },
      ],
    },
    pillars: {
      badge: "Designed for Every Role",
      title: "One Connected System for Your Entire Campus",
      cards: [
        {
          role: "For Teachers",
          headline: "200+ Teaching Hours Reclaimed Yearly",
          points: [
            "All-Present default with 2-tap Absent/Late exceptions",
            "Works 100% offline with encrypted local SQLite storage",
            "Instant 30-day student history & 1-tap guardian call",
          ],
        },
        {
          role: "For Parents",
          headline: "Zero Passwords. Instant Peace of Mind.",
          points: [
            "6-digit SMS OTP login—zero password-reset calls to office",
            "Multi-child sibling switcher on a single family phone",
            "5-minute morning absence alerts & bilingual report cards",
          ],
        },
        {
          role: "For Principals & Trustees",
          headline: "Total Command & Audit Defense",
          points: [
            "11:00 AM attendance submission monitor across all sections",
            "Immutable audit logs for every grade & attendance edit",
            "Strict tenant isolation on PostgreSQL 16 (Cloud or On-Prem)",
          ],
        },
      ],
    },
    onboarding: {
      badge: "48-Hour Migration",
      title: "Switch Without Disrupting a Single School Day",
      steps: [
        {
          step: "01",
          title: "Download CSV Templates",
          desc: "Drop your existing student registers and teacher lists into our clean Excel/CSV templates.",
        },
        {
          step: "02",
          title: "Dry-Run Error Inspector",
          desc: "Vidyalaya validates mobile numbers, admission IDs, and class mappings before touching live data.",
        },
        {
          step: "03",
          title: "1-Click Atomic Launch",
          desc: "Commit all students, guardians, and teacher logins in one transaction. Your school goes live in 48 hours.",
        },
      ],
    },
    roi: {
      title: "Measurable Impact from Day One",
      subtitle: "Built for the real infrastructure and budget of Indian K-12 institutions.",
      stats: [
        { value: "200+ Hrs", label: "Saved per teacher every academic year" },
        { value: "85% Drop", label: "In parent office calls for absence & marks" },
        { value: "40% Saved", label: "On SMS bills via push-first smart fallback" },
        { value: "₹0 Extra", label: "Hardware upgrades needed for staff phones" },
      ],
    },
    ctaBanner: {
      title: "Ready to Modernize Your School in 48 Hours?",
      subtitle:
        "See a live 20-minute walkthrough tailored to your school's classes, board, and attendance workflow.",
      button: "Book a Free Live Demo",
    },
    footer: {
      description:
        "Offline-first K-12 School Operating System for Indian schools. Fast, reliable, and built for real classrooms.",
      product: "Product",
      company: "Get Started",
      rights: "All rights reserved.",
      bilingualNote: "Available in English & हिन्दी",
    },
  },
  hi: {
    brand: {
      name: "Vidyalaya",
      hindiName: "विद्यालय",
      tagline: "भारतीय K-12 स्कूलों के लिए आधुनिक ऑपरेटिंग सिस्टम",
    },
    nav: {
      home: "होम",
      features: "विशेषताएँ",
      pricing: "मूल्य निर्धारण",
      bookDemo: "डेमो बुक करें",
      seeHowItWorks: "कैसे काम करता है",
    },
    hero: {
      badge: "CBSE, ICSE और राज्य बोर्ड स्कूलों के लिए निर्मित",
      titleStart: "अपना पूरा स्कूल चलाएँ सिर्फ़",
      titleHighlight: "सुबह 90 सेकंड में",
      subtitle:
        "ऑफ़लाइन-फ़र्स्ट क्लासरूम अटेंडेंस, ऑटोमेटेड CBSE 9-पॉइंट रिपोर्ट कार्ड और बिना पासवर्ड अभिभावक अलर्ट—Android और Windows के लिए एक तेज़ प्लेटफ़ॉर्म।",
      primaryCta: "डेमो बुक करें",
      secondaryCta: "कैसे काम करता है",
      trustNote: "48-घंटे में CSV ऑनबोर्डिंग • ₹8,000 Android फ़ोन पर भी तेज़ • सेल्फ़-होस्ट या क्लाउड",
    },
    metrics: [
      { value: "< 90s", label: "प्रति कक्षा सुबह की हाज़िरी" },
      { value: "100%", label: "ऑफ़लाइन-फ़र्स्ट सिंक इंजन" },
      { value: "48 घंटे", label: "बिना झंझट ऑनबोर्डिंग" },
      { value: "2 GB", label: "बजट Android RAM के अनुकूल" },
    ],
    showcase: {
      heading: "विद्यालय को लाइव देखें",
      subheading: "शिक्षकों, प्रिंसिपल और अभिभावकों के लिए बनाए गए वास्तविक वर्कफ़्लो देखें।",
      tabs: {
        attendance: {
          label: "90 सेकंड ऑफ़लाइन हाज़िरी",
          badge: "टीचर ऐप • ऑफ़लाइन तैयार",
          title: "2-टैप एक्सेप्शन रोल कॉल",
          description:
            "सभी 40 छात्र डिफ़ॉल्ट रूप से Present रहते हैं। शिक्षक केवल अनुपस्थित या देर से आए छात्रों पर टैप करते हैं—नेटवर्क न होने पर भी डेटा सुरक्षित सिंक होता है।",
        },
        compliance: {
          label: "75% CBSE अनुपालन",
          badge: "प्रिंसिपल डैशबोर्ड • Windows",
          title: "रियल-टाइम डिफ़ॉल्टर रडार",
          description:
            "सुबह 11:00 बजे तक हाज़िरी न भेजने वाली कक्षाओं को तुरंत देखें और बोर्ड परीक्षाओं से महीनों पहले 75% अनिवार्य उपस्थिति ट्रैक करें।",
        },
        parent: {
          label: "पैरेंट OTP और रिपोर्ट कार्ड",
          badge: "पैरेंट पोर्टल • EN & HI",
          title: "बिना पासवर्ड लॉगिन और QuestPDF कार्ड",
          description:
            "अभिभावक मोबाइल + SMS OTP से लॉगिन करते हैं, एक टैप में बच्चों के प्रोफ़ाइल बदलते हैं और हिंदी/अंग्रेज़ी रिपोर्ट कार्ड डाउनलोड करते हैं।",
        },
      },
    },
    reality: {
      badge: "ज़मीनी हकीकत",
      title: "रजिस्टर, Excel और WhatsApp ग्रुप से आगे बढ़ना क्यों ज़रूरी है",
      subtitle:
        "हर सुबह स्कूल पुराने मैनुअल तरीकों के कारण शिक्षण समय और अभिभावकों का भरोसा खोते हैं।",
      items: [
        {
          problem: "हर पीरियड में 15 मिनट की बर्बादी",
          pain: "कागज़ी रजिस्टर कक्षा का 10–15% समय खाते हैं और महीने के अंत में जोड़-घटाव में गलती होती है।",
          solution: "90 सेकंड में डिजिटल हाज़िरी और तुरंत कुल गणना।",
        },
        {
          problem: "WhatsApp ग्रुप की अव्यवस्था",
          pain: "ज़रूरी परिपत्र चैट में खो जाते हैं और शिक्षकों के निजी मोबाइल नंबर देर रात तक सार्वजनिक रहते हैं।",
          solution: "रियल-टाइम रीड रसीद के साथ आधिकारिक स्कूल सर्कुलर।",
        },
        {
          problem: "परीक्षा के समय Excel की परेशानी",
          pain: "Term 1 और Term 2 के अंक अलग-अलग शीट में कॉपी करने से फ़ॉर्मूला टूटने का ख़तरा रहता है।",
          solution: "ऑटोमेटेड 9-पॉइंट CBSE ग्रेडिंग और 1-टैप QuestPDF रिपोर्ट कार्ड।",
        },
        {
          problem: "75% उपस्थिति अनुपालन संकट",
          pain: "बोर्ड एडमिट कार्ड के समय कम हाज़िरी पता चलने पर स्कूल और अभिभावकों में विवाद होता है।",
          solution: "स्वचालित पूर्व चेतावनी के साथ 75% डिफ़ॉल्टर रडार।",
        },
      ],
    },
    pillars: {
      badge: "हर भूमिका के लिए डिज़ाइन",
      title: "आपके पूरे कैंपस के लिए एक जुड़ा हुआ सिस्टम",
      cards: [
        {
          role: "शिक्षकों के लिए",
          headline: "सालाना 200+ शिक्षण घंटे बचाएँ",
          points: [
            "सभी छात्र Present डिफ़ॉल्ट—केवल Absent/Late पर 2 टैप",
            "एन्क्रिप्टेड लोकल स्टोरेज के साथ 100% ऑफ़लाइन कार्य",
            "30-दिन का छात्र इतिहास और 1-टैप अभिभावक कॉल",
          ],
        },
        {
          role: "अभिभावकों के लिए",
          headline: "बिना पासवर्ड। तुरंत मानसिक शांति।",
          points: [
            "6-अंकीय SMS OTP लॉगिन—ऑफ़िस में पासवर्ड रीसेट कॉल बंद",
            "एक ही फ़ोन पर सभी भाई-बहनों का आसान प्रोफ़ाइल स्विच",
            "अनुपस्थिति पर 5 मिनट में अलर्ट और द्विभाषी रिपोर्ट कार्ड",
          ],
        },
        {
          role: "प्रिंसिपल और ट्रस्टियों के लिए",
          headline: "पूर्ण नियंत्रण और ऑडिट सुरक्षा",
          points: [
            "सभी सेक्शन में सुबह 11:00 बजे की हाज़िरी मॉनिटरिंग",
            "हर ग्रेड और उपस्थिति सुधार का स्थायी ऑडिट लॉग",
            "PostgreSQL 16 पर सख्त मल्टी-टेनेंट डेटा सुरक्षा",
          ],
        },
      ],
    },
    onboarding: {
      badge: "48-घंटे में माइग्रेशन",
      title: "स्कूल के एक भी दिन को बाधित किए बिना शुरुआत करें",
      steps: [
        {
          step: "01",
          title: "CSV टेम्पलेट डाउनलोड करें",
          desc: "अपनी मौजूदा छात्र सूची और शिक्षक विवरण हमारे मानक Excel/CSV टेम्पलेट में डालें।",
        },
        {
          step: "02",
          title: "ड्राई-रन त्रुटि जांच",
          desc: "लाइव डेटाबेस से पहले सिस्टम मोबाइल नंबर, एडमिशन ID और कक्षा मैपिंग की जांच करता है।",
        },
        {
          step: "03",
          title: "1-क्लिक एटॉमिक लॉन्च",
          desc: "एक ही ट्रांज़ैक्शन में सभी छात्र, अभिभावक और शिक्षक लॉगिन तैयार—48 घंटे में लाइव।",
        },
      ],
    },
    roi: {
      title: "पहले दिन से मापने योग्य परिणाम",
      subtitle: "भारतीय K-12 स्कूलों के वास्तविक बुनियादी ढाँचे और बजट के लिए निर्मित।",
      stats: [
        { value: "200+ घंटे", label: "प्रति शिक्षक हर शैक्षणिक वर्ष की बचत" },
        { value: "85% कमी", label: "हाज़िरी और अंकों के लिए ऑफ़िस कॉल में" },
        { value: "40% बचत", label: "पुश-फ़र्स्ट स्मार्ट फ़ॉलबैक से SMS खर्च में" },
        { value: "₹0 अतिरिक्त", label: "स्टाफ़ फ़ोन के लिए कोई हार्डवेयर अपग्रेड नहीं" },
      ],
    },
    ctaBanner: {
      title: "क्या आप 48 घंटों में अपने स्कूल को आधुनिक बनाने के लिए तैयार हैं?",
      subtitle:
        "अपने स्कूल की कक्षाओं, बोर्ड और उपस्थिति प्रक्रिया के अनुसार 20 मिनट का लाइव डेमो देखें।",
      button: "मुफ़्त लाइव डेमो बुक करें",
    },
    footer: {
      description:
        "भारतीय स्कूलों के लिए ऑफ़लाइन-फ़र्स्ट K-12 स्कूल ऑपरेटिंग सिस्टम। तेज़, विश्वसनीय और वास्तविक कक्षाओं के लिए निर्मित।",
      product: "प्रोडक्ट",
      company: "शुरुआत करें",
      rights: "सर्वाधिकार सुरक्षित।",
      bilingualNote: "अंग्रेज़ी और हिन्दी में उपलब्ध",
    },
  },
} as const satisfies Record<Locale, unknown>;

export type Dictionary = (typeof dictionary)["en"];
