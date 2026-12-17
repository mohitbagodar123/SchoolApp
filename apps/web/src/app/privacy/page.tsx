"use client";

import React from "react";
import { ShieldCheck, Mail } from "lucide-react";
import { useLocale } from "@/lib/i18n/LocaleContext";
import { FadeInUp } from "@/components/motion/Reveal";

interface PolicySection {
  heading: string;
  body: string[];
}

const PRIVACY_CONTENT: Record<
  "en" | "hi",
  {
    badge: string;
    title: string;
    effectiveDate: string;
    intro: string;
    sections: PolicySection[];
    contactHeading: string;
    contactDesc: string;
  }
> = {
  en: {
    badge: "Privacy Policy",
    title: "Vidyalaya Privacy Policy",
    effectiveDate: "Effective Date: December 17, 2026",
    intro:
      "This Privacy Policy explains how Vidyalaya (com.vidyalayaa.schoolapp) collects, uses, stores, and protects information when schools, teachers, administrators, parents, and students use our Android, Windows, and web applications.",
    sections: [
      {
        heading: "1. Who Controls School Data",
        body: [
          "Vidyalaya operates as a multi-tenant school management platform for K-12 schools. Each participating school manages and controls its own institutional records (such as student enrollment, attendance, academic marks, and staff profiles).",
          "User accounts are provisioned or authorized by the school administration. We do not sell, rent, or trade student, parent, or staff data to third parties or advertisers.",
        ],
      },
      {
        heading: "2. Information We Collect & Process",
        body: [
          "Account & Identity Information: Name, role (principal, teacher, staff, parent), phone number or email address, and school/tenant identifier used for authentication (including OTP/PIN verification).",
          "Academic & Operational Records: Classroom attendance entries, exam marks, report card data, timetables, and school notices entered by authorized school staff.",
          "Device & Notification Data: Firebase Cloud Messaging (FCM) device tokens for delivering school attendance alerts, announcements, and operational notifications, plus basic diagnostic/crash logs needed to maintain app reliability.",
        ],
      },
      {
        heading: "3. How We Use Information",
        body: [
          "To authenticate authorized users and enforce strict school-level (tenant) data isolation.",
          "To support offline-first classroom operations (such as attendance and marks entry) and synchronize records securely when internet connectivity is available.",
          "To generate school report cards, attendance summaries, and parent/staff notifications.",
          "To maintain security, audit trails, and technical support.",
        ],
      },
      {
        heading: "4. Offline Storage & Data Security",
        body: [
          "Data transmitted between the Vidyalaya app and our servers is encrypted in transit using HTTPS/TLS.",
          "On-device offline records are stored locally in an encrypted database (SQLCipher) and authentication tokens are stored in platform secure storage so teachers can work without interruption.",
          "Server-side records are isolated per school using PostgreSQL Row-Level Security (RLS).",
        ],
      },
      {
        heading: "5. Data Sharing & Third-Party Services",
        body: [
          "We do not display third-party ads or sell personal information. Data is shared only with infrastructure and notification services strictly required to operate the platform (such as cloud hosting and Firebase Cloud Messaging for push notifications), or when required by law.",
        ],
      },
      {
        heading: "6. Data Retention & Deletion Requests",
        body: [
          "School records are retained for as long as the school maintains an active account or as required by applicable educational record-keeping obligations.",
          "Parents, students, or staff wishing to review, correct, or request deletion of their account data should contact their school administrator or reach out to us directly at the email below.",
        ],
      },
      {
        heading: "7. Children's Privacy",
        body: [
          "Vidyalaya is designed for use by schools, teachers, and parents/guardians. Student academic and attendance records are entered and managed by authorized school personnel, and parent access is restricted to authenticated parent/guardian accounts.",
        ],
      },
      {
        heading: "8. Changes to This Policy",
        body: [
          "We may update this Privacy Policy from time to time. Updates will be posted on this page with a revised effective date.",
        ],
      },
    ],
    contactHeading: "9. Contact Us",
    contactDesc:
      "If you have any questions, privacy concerns, or data deletion requests regarding the Vidyalaya app (com.vidyalayaa.schoolapp), please contact us at:",
  },
  hi: {
    badge: "गोपनीयता नीति",
    title: "विद्यालय (Vidyalaya) गोपनीयता नीति",
    effectiveDate: "प्रभावी तिथि: 17 दिसंबर 2026",
    intro:
      "यह गोपनीयता नीति बताती है कि जब स्कूल, शिक्षक, प्रशासक, अभिभावक और छात्र हमारे Android, Windows और वेब एप्लिकेशन (com.vidyalayaa.schoolapp) का उपयोग करते हैं, तो विद्यालय जानकारी को कैसे एकत्र, उपयोग, संग्रहीत और सुरक्षित करता है।",
    sections: [
      {
        heading: "1. स्कूल डेटा का नियंत्रण",
        body: [
          "विद्यालय K-12 स्कूलों के लिए एक मल्टी-टेनेंट स्कूल प्रबंधन प्लेटफ़ॉर्म है। प्रत्येक स्कूल अपने संस्थान के रिकॉर्ड (जैसे छात्र नामांकन, उपस्थिति, परीक्षा अंक और स्टाफ़ विवरण) का प्रबंधन और नियंत्रण करता है।",
          "हम छात्र, अभिभावक या स्टाफ़ का डेटा किसी भी तीसरे पक्ष या विज्ञापनदाता को नहीं बेचते या किराए पर नहीं देते।",
        ],
      },
      {
        heading: "2. हम कौन सी जानकारी एकत्र करते हैं",
        body: [
          "खाता और पहचान जानकारी: नाम, भूमिका (प्रिंसिपल, शिक्षक, स्टाफ़, अभिभावक), मोबाइल नंबर या ईमेल पता, और प्रमाणीकरण (OTP/PIN) के लिए स्कूल पहचानकर्ता।",
          "शैक्षणिक और संचालन रिकॉर्ड: अधिकृत स्कूल स्टाफ़ द्वारा दर्ज की गई कक्षा उपस्थिति, परीक्षा अंक, रिपोर्ट कार्ड डेटा और स्कूल सूचनाएं।",
          "डिवाइस और नोटिफिकेशन डेटा: स्कूल अलर्ट और सूचनाएं भेजने के लिए Firebase Cloud Messaging (FCM) टोकन, तथा ऐप की स्थिरता के लिए आवश्यक बुनियादी तकनीकी लॉग।",
        ],
      },
      {
        heading: "3. जानकारी का उपयोग",
        body: [
          "अधिकृत उपयोगकर्ताओं के सुरक्षित लॉगिन और प्रत्येक स्कूल के डेटा को अलग (isolated) रखने के लिए।",
          "ऑफ़लाइन-फ़र्स्ट कक्षा संचालन (उपस्थिति और अंक प्रविष्टि) और इंटरनेट उपलब्ध होने पर सुरक्षित सिंक के लिए।",
          "रिपोर्ट कार्ड, उपस्थिति सारांश और अभिभावक/स्टाफ़ अलर्ट तैयार करने के लिए।",
        ],
      },
      {
        heading: "4. ऑफ़लाइन संग्रहण और डेटा सुरक्षा",
        body: [
          "ऐप और सर्वर के बीच सभी डेटा HTTPS/TLS के माध्यम से एन्क्रिप्टेड रूप में भेजा जाता है।",
          "डिवाइस पर ऑफ़लाइन डेटा एन्क्रिप्टेड लोकल डेटाबेस (SQLCipher) में और लॉगिन टोकन सुरक्षित स्टोरेज में रखे जाते हैं।",
        ],
      },
      {
        heading: "5. डेटा साझा करना",
        body: [
          "हम कोई तृतीय-पक्ष विज्ञापन नहीं दिखाते हैं। डेटा केवल प्लेटफ़ॉर्म के संचालन के लिए आवश्यक सेवाओं (जैसे होस्टिंग और पुश नोटिफिकेशन के लिए Firebase Cloud Messaging) या कानूनी आवश्यकता के अनुसार ही उपयोग किया जाता है।",
        ],
      },
      {
        heading: "6. डेटा प्रतिधारण और हटाने का अनुरोध",
        body: [
          "डेटा की समीक्षा, सुधार या हटाने के अनुरोध के लिए अभिभावक या स्टाफ़ अपने स्कूल प्रशासक से संपर्क कर सकते हैं या नीचे दिए गए ईमेल पर हमसे सीधे संपर्क कर सकते हैं।",
        ],
      },
    ],
    contactHeading: "7. संपर्क करें",
    contactDesc:
      "यदि आपके पास विद्यालय ऐप (com.vidyalayaa.schoolapp) की गोपनीयता नीति से संबंधित कोई प्रश्न या डेटा हटाने का अनुरोध है, तो कृपया हमसे संपर्क करें:",
  },
};

export default function PrivacyPolicyPage() {
  const { locale } = useLocale();
  const content = PRIVACY_CONTENT[locale];

  return (
    <section className="py-16 md:py-24 px-4 sm:px-6 lg:px-8 max-w-4xl mx-auto">
      <FadeInUp>
        <div className="inline-flex items-center gap-2 px-3 py-1 rounded-full bg-primary/10 text-primary text-xs font-semibold mb-4">
          <ShieldCheck className="w-4 h-4" />
          <span>{content.badge}</span>
        </div>

        <h1 className="text-3xl md:text-4xl font-bold tracking-tight text-foreground mb-3">
          {content.title}
        </h1>
        <p className="text-sm text-muted-foreground mb-6">{content.effectiveDate}</p>
        <p className="text-base md:text-lg text-muted-foreground leading-relaxed mb-10">
          {content.intro}
        </p>
      </FadeInUp>

      <div className="space-y-8">
        {content.sections.map((section) => (
          <div
            key={section.heading}
            className="rounded-2xl border border-border/60 bg-card/60 p-6 md:p-7"
          >
            <h2 className="text-lg md:text-xl font-semibold text-foreground mb-3">
              {section.heading}
            </h2>
            <div className="space-y-3 text-sm md:text-base text-muted-foreground leading-relaxed">
              {section.body.map((paragraph, idx) => (
                <p key={idx}>{paragraph}</p>
              ))}
            </div>
          </div>
        ))}

        <div className="rounded-2xl border border-primary/25 bg-primary/5 p-6 md:p-7">
          <h2 className="text-lg md:text-xl font-semibold text-foreground mb-2">
            {content.contactHeading}
          </h2>
          <p className="text-sm md:text-base text-muted-foreground mb-4">
            {content.contactDesc}
          </p>
          <a
            href="mailto:Vidyalayaa.edu@gmail.com"
            className="inline-flex items-center gap-2 font-semibold text-primary hover:underline"
          >
            <Mail className="w-4 h-4" />
            <span>Vidyalayaa.edu@gmail.com</span>
          </a>
        </div>
      </div>
    </section>
  );
}
