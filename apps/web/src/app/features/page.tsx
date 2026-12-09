"use client";

import React, { useState } from "react";
import Link from "next/link";
import Image from "next/image";
import { motion, AnimatePresence } from "motion/react";
import {
  WifiOff,
  FileCheck2,
  Users,
  BellRing,
  CalendarClock,
  ShieldCheck,
  IndianRupee,
  LayoutDashboard,
  ArrowRight,
  Maximize2,
  X,
  HeartHandshake,
  IdCard,
  MapPinCheck,
  Wallet,
  TrendingUp,
  MessageSquareHeart,
  FileBadge2,
  CalendarDays,
} from "lucide-react";
import { useLocale } from "@/lib/i18n/LocaleContext";
import { assetUrl } from "@/lib/assetUrl";
import { FadeInUp, StaggerGrid, StaggerItem } from "@/components/motion/Reveal";

const FEATURES = {
  en: {
    badge: "Complete K-12 Platform",
    title: "Every Module Built for Indian School Realities",
    subtitle:
      "Explore every module with real screenshots from the live Vidyalaya Windows, Web, and Android apps.",
    cta: "Book a Live Demo",
    enlarge: "Enlarge",
    cards: [
      {
        icon: WifiOff,
        tag: "Attendance",
        image: "/images/real/teacher-mobile-attendance.png",
        isMobile: true,
        title: "Offline-First 90-Second Roll Call",
        desc: "All students default to Present. Teachers mark only Absent or Late in 2 taps—stored in encrypted local SQLite and synced via UUIDv7 outbox.",
      },
      {
        icon: FileCheck2,
        tag: "Academics",
        image: "/images/real/marks-entry.png",
        isMobile: false,
        title: "Marks Entry Hub & CBSE 9-Point Grading",
        desc: "Automated A1–E grade calculation, draft-to-approval workflow, and pixel-perfect bilingual English + Hindi QuestPDF report cards.",
      },
      {
        icon: Users,
        tag: "Admissions & 360°",
        image: "/images/real/students-directory.png",
        isMobile: false,
        title: "Student Directory & 360° Profiles",
        desc: "Search 500+ students instantly by name, admission ID, or roll number, with 48-hour CSV onboarding and full academic & guardian profiles.",
      },
      {
        icon: CalendarClock,
        tag: "Timetable",
        image: "/images/real/principal-timetable.png",
        isMobile: false,
        title: "Conflict-Free Schedules & Proxy Substitution",
        desc: "Weekly Monday–Saturday timetable matrix with explicit break bands, today's highlight, and 1-click daily proxy assignment.",
      },
      {
        icon: IndianRupee,
        tag: "Fees & UPI",
        image: "/images/real/fees-payments.png",
        isMobile: false,
        title: "Fees, Invoices & Class Collection Rates",
        desc: "Track total billed vs. collected revenue, class-wise recovery percentages, and pending dues in real time.",
      },
      {
        icon: ShieldCheck,
        tag: "Governance",
        image: "/images/real/principal-dashboard.png",
        isMobile: false,
        title: "Principal Command Center & RLS Security",
        desc: "Executive KPIs, weekly attendance trends, and fail-closed PostgreSQL Row-Level Security with immutable audit logs.",
      },
      {
        icon: LayoutDashboard,
        tag: "Teacher Workspace",
        image: "/images/real/teacher-dashboard.png",
        isMobile: false,
        title: "Teacher Daily Schedule & Classroom Actions",
        desc: "Today's periods, proxy duties, and 1-tap shortcuts to Take Attendance, Enter Marks, and Post Homework.",
      },
      {
        icon: BellRing,
        tag: "Messaging",
        image: "/images/real/notices-inbox.png",
        isMobile: false,
        title: "Official Circulars, Notices & Inbox",
        desc: "Targeted school announcements with Unread and Action Required filters—replacing chaotic WhatsApp groups.",
      },
      {
        icon: HeartHandshake,
        tag: "Parent Portal",
        image: "/images/real/parent-portal.png",
        isMobile: false,
        title: "Dedicated Parent Portal & Multi-Child View",
        desc: "Parents track today's attendance, overall %, report cards, admit cards, homework diary, and UPI fee receipts with Mobile + PIN login.",
      },
      {
        icon: IdCard,
        tag: "Cards & PDFs",
        image: "/images/real/admit-cards-hub.png",
        isMobile: false,
        title: "Exam Admit Cards, ID Cards & Report Cards Hub",
        desc: "Preview and bulk-download CBSE exam hall tickets, student identity cards, and bilingual QuestPDF report cards in one click.",
      },
      {
        icon: MapPinCheck,
        tag: "Staff GPS",
        image: "/images/real/staff-board.png",
        isMobile: false,
        title: "Geofenced Staff Check-In & Leave Board",
        desc: "Teachers check in via campus GPS geofencing while principals manage daily staff attendance, overrides, and leave approvals.",
      },
      {
        icon: Wallet,
        tag: "Payroll",
        image: "/images/real/payroll.png",
        isMobile: false,
        title: "Monthly Payroll & Salary Structures",
        desc: "Configure staff Basic, HRA, and deductions, generate monthly payroll runs, finalize payslips, and export bank-ready CSVs.",
      },
      {
        icon: TrendingUp,
        tag: "Analytics",
        image: "/images/real/financial-growth.png",
        isMobile: false,
        title: "Financial Growth, Expenses & Profit Charts",
        desc: "Record school expenses and visualize Fee Inflow vs. Salaries & Net Profit margin across 6M, 12M, and Current FY.",
      },
      {
        icon: MessageSquareHeart,
        tag: "Support",
        image: "/images/real/concerns-support.png",
        isMobile: false,
        title: "Parent Concerns, Callbacks & Ticket Resolution",
        desc: "Parents raise concerns (even anonymously or offline) and request callbacks; staff track, escalate, and resolve tickets.",
      },
      {
        icon: FileBadge2,
        tag: "Certificates",
        image: "/images/real/certificates.png",
        isMobile: false,
        title: "Transfer, Bonafide & Character Certificates",
        desc: "Generate official PDF certificates for students in seconds with a complete Issuance History audit trail.",
      },
      {
        icon: CalendarDays,
        tag: "Calendar",
        image: "/images/real/school-calendar.png",
        isMobile: false,
        title: "School Calendar, Holidays & Agenda View",
        desc: "Color-coded monthly calendar and agenda view for school holidays, exam datesheets, PTMs, and events.",
      },
    ],
  },
  hi: {
    badge: "संपूर्ण K-12 प्लेटफ़ॉर्म",
    title: "भारतीय स्कूलों की वास्तविक ज़रूरतों के लिए हर मॉड्यूल",
    subtitle:
      "लाइव विद्यालय Windows, वेब और Android ऐप के वास्तविक स्क्रीनशॉट के साथ हर मॉड्यूल देखें।",
    cta: "लाइव डेमो बुक करें",
    enlarge: "बड़ा देखें",
    cards: [
      {
        icon: WifiOff,
        tag: "अटेंडेंस",
        image: "/images/real/teacher-mobile-attendance.png",
        isMobile: true,
        title: "ऑफ़लाइन-फ़र्स्ट 90-सेकंड रोल कॉल",
        desc: "सभी छात्र डिफ़ॉल्ट Present रहते हैं। शिक्षक केवल Absent/Late पर 2 टैप करते हैं—डेटा ऑफ़लाइन सुरक्षित रहकर अपने-आप सिंक होता है।",
      },
      {
        icon: FileCheck2,
        tag: "अकादमिक",
        image: "/images/real/marks-entry.png",
        isMobile: false,
        title: "मार्क्स एंट्री हब और CBSE 9-पॉइंट ग्रेडिंग",
        desc: "स्वचालित A1–E ग्रेड गणना, ड्राफ़्ट-टू-अप्रूवल वर्कफ़्लो और हिंदी + अंग्रेज़ी QuestPDF रिपोर्ट कार्ड।",
      },
      {
        icon: Users,
        tag: "एडमिशन और 360°",
        image: "/images/real/students-directory.png",
        isMobile: false,
        title: "छात्र निर्देशिका और 360° प्रोफ़ाइल",
        desc: "नाम, एडमिशन ID या रोल नंबर से तुरंत खोजें—48-घंटे की CSV ऑनबोर्डिंग और संपूर्ण छात्र प्रोफ़ाइल के साथ।",
      },
      {
        icon: CalendarClock,
        tag: "टाइमटेबल",
        image: "/images/real/principal-timetable.png",
        isMobile: false,
        title: "कॉन्फ़्लिक्ट-फ़्री शेड्यूल और प्रॉक्सी असाइनमेंट",
        desc: "सोमवार–शनिवार साप्ताहिक टाइमटेबल मैट्रिक्स, स्पष्ट ब्रेक बैंड और 1-क्लिक दैनिक प्रॉक्सी बदलाव।",
      },
      {
        icon: IndianRupee,
        tag: "फ़ीस और UPI",
        image: "/images/real/fees-payments.png",
        isMobile: false,
        title: "फ़ीस, चालान और कक्षा संग्रह दर",
        desc: "कुल बिल, संग्रहित राशि, कक्षा-वार रिकवरी प्रतिशत और बकाया शुल्क को रियल-टाइम में ट्रैक करें।",
      },
      {
        icon: ShieldCheck,
        tag: "गवर्नेंस",
        image: "/images/real/principal-dashboard.png",
        isMobile: false,
        title: "प्रिंसिपल कमांड सेंटर और RLS सुरक्षा",
        desc: "एग्ज़ीक्यूटिव KPI, साप्ताहिक उपस्थिति ट्रेंड और PostgreSQL Row-Level Security के साथ स्थायी ऑडिट लॉग।",
      },
      {
        icon: LayoutDashboard,
        tag: "टीचर वर्कस्पेस",
        image: "/images/real/teacher-dashboard.png",
        isMobile: false,
        title: "टीचर दैनिक शेड्यूल और त्वरित कार्य",
        desc: "आज के पीरियड, प्रॉक्सी ड्यूटी और हाज़िरी, अंक प्रविष्टि व होमवर्क के लिए 1-टैप शॉर्टकट।",
      },
      {
        icon: BellRing,
        tag: "संदेश",
        image: "/images/real/notices-inbox.png",
        isMobile: false,
        title: "आधिकारिक सर्कुलर, नोटिस और इनबॉक्स",
        desc: "Unread और Action Required फ़िल्टर के साथ आधिकारिक स्कूल संदेश—WhatsApp की अव्यवस्था से आज़ादी।",
      },
      {
        icon: HeartHandshake,
        tag: "अभिभावक पोर्टल",
        image: "/images/real/parent-portal.png",
        isMobile: false,
        title: "समर्पित अभिभावक पोर्टल और बहु-बच्चा दृश्य",
        desc: "अभिभावक मोबाइल + पिन से लॉगिन कर आज की उपस्थिति, रिपोर्ट कार्ड, प्रवेश पत्र, गृहकार्य और UPI शुल्क रसीद देख सकते हैं।",
      },
      {
        icon: IdCard,
        tag: "कार्ड व PDF",
        image: "/images/real/admit-cards-hub.png",
        isMobile: false,
        title: "प्रवेश पत्र, पहचान पत्र और रिपोर्ट कार्ड केंद्र",
        desc: "एक क्लिक में CBSE परीक्षा प्रवेश पत्र, छात्र पहचान पत्र और द्विभाषी QuestPDF रिपोर्ट कार्ड देखें और बल्क डाउनलोड करें।",
      },
      {
        icon: MapPinCheck,
        tag: "स्टाफ GPS",
        image: "/images/real/staff-board.png",
        isMobile: false,
        title: "जियोफ़ेंस स्टाफ चेक-इन और अवकाश बोर्ड",
        desc: "शिक्षक कैंपस GPS से चेक-इन करते हैं और प्रधानाचार्य दैनिक स्टाफ उपस्थिति, सुधार व अवकाश स्वीकृत करते हैं।",
      },
      {
        icon: Wallet,
        tag: "वेतन (Payroll)",
        image: "/images/real/payroll.png",
        isMobile: false,
        title: "मासिक वेतन और सैलरी संरचना",
        desc: "स्टाफ के बेसिक, HRA व कटौती सेट करें, मासिक पेरोल तैयार करें, पेस्लिप अंतिम रूप दें और CSV निर्यात करें।",
      },
      {
        icon: TrendingUp,
        tag: "वित्तीय विश्लेषण",
        image: "/images/real/financial-growth.png",
        isMobile: false,
        title: "वित्तीय विकास, व्यय और लाभ चार्ट",
        desc: "स्कूल के खर्च दर्ज करें और 6 माह, 12 माह या चालू वित्त वर्ष में शुल्क आय बनाम वेतन व शुद्ध लाभ ग्राफ़ देखें।",
      },
      {
        icon: MessageSquareHeart,
        tag: "सहायता",
        image: "/images/real/concerns-support.png",
        isMobile: false,
        title: "अभिभावक शिकायतें, कॉलबैक और समाधान",
        desc: "अभिभावक ऑनलाइन या ऑफ़लाइन शिकायत दर्ज कर कॉलबैक माँग सकते हैं; स्टाफ टिकट ट्रैक कर समाधान कर सकता है।",
      },
      {
        icon: FileBadge2,
        tag: "प्रमाण पत्र",
        image: "/images/real/certificates.png",
        isMobile: false,
        title: "स्थानांतरण (TC), बोनाफ़ाइड व चरित्र प्रमाण पत्र",
        desc: "कुछ ही सेकंड में आधिकारिक PDF प्रमाण पत्र जारी करें और संपूर्ण जारी इतिहास (Issuance History) देखें।",
      },
      {
        icon: CalendarDays,
        tag: "कैलेंडर",
        image: "/images/real/school-calendar.png",
        isMobile: false,
        title: "विद्यालय कैलेंडर, अवकाश और एजेंडा दृश्य",
        desc: "स्कूल की छुट्टियों, परीक्षा तिथियों, PTM और कार्यक्रमों के लिए रंग-कोडित मासिक कैलेंडर और एजेंडा दृश्य।",
      },
    ],
  },
} as const;

export default function FeaturesPage() {
  const { locale } = useLocale();
  const copy = FEATURES[locale];
  const [zoomed, setZoomed] = useState<{ src: string; title: string } | null>(null);

  return (
    <div className="mx-auto max-w-7xl px-4 py-14 sm:px-6 lg:px-8 lg:py-20">
      <FadeInUp className="mx-auto max-w-3xl text-center">
        <span className="inline-flex rounded-full border border-blue-200 bg-blue-50 px-3.5 py-1 text-xs font-bold text-primary">
          {copy.badge}
        </span>
        <h1 className="mt-4 text-3xl font-extrabold tracking-tight text-foreground sm:text-5xl leading-tight">
          {copy.title}
        </h1>
        <p className="mt-4 text-base leading-relaxed text-slate-600 sm:text-lg">{copy.subtitle}</p>
      </FadeInUp>

      <StaggerGrid className="mt-12 grid gap-7 md:grid-cols-2 lg:grid-cols-2">
        {copy.cards.map((card) => {
          const Icon = card.icon;
          return (
            <StaggerItem
              key={card.title}
              className="group flex flex-col overflow-hidden rounded-3xl border border-border bg-white shadow-sm transition-shadow hover:border-primary/35 hover:shadow-xl hover:shadow-slate-200/70"
            >
              {/* Feature Screenshot Preview */}
              <div
                onClick={() => setZoomed({ src: card.image, title: card.title })}
                className="relative aspect-[16/10] w-full cursor-pointer overflow-hidden border-b border-border bg-slate-100"
              >
                <Image
                  src={assetUrl(card.image)}
                  alt={card.title}
                  fill
                  className={`transition-transform duration-500 group-hover:scale-[1.03] ${
                    card.isMobile ? "object-contain p-3" : "object-cover object-top"
                  }`}
                  sizes="(max-width: 1024px) 100vw, 600px"
                />
                <div className="absolute right-3 top-3 inline-flex items-center gap-1.5 rounded-lg border border-border bg-white/90 px-2.5 py-1 text-xs font-bold text-slate-700 shadow-xs backdrop-blur-sm opacity-90 transition-opacity group-hover:opacity-100">
                  <Maximize2 className="h-3.5 w-3.5 text-primary" />
                  {copy.enlarge}
                </div>
              </div>

              {/* Card Body */}
              <div className="flex flex-1 flex-col p-6">
                <div className="flex items-center justify-between">
                  <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-blue-50 text-primary">
                    <Icon className="h-5 w-5" />
                  </div>
                  <span className="rounded-md bg-slate-100 px-2.5 py-1 text-[11px] font-bold uppercase tracking-wide text-slate-600">
                    {card.tag}
                  </span>
                </div>
                <h2 className="mt-4 text-xl font-extrabold text-foreground leading-snug">
                  {card.title}
                </h2>
                <p className="mt-2 text-sm leading-relaxed text-slate-600">{card.desc}</p>
              </div>
            </StaggerItem>
          );
        })}
      </StaggerGrid>

      <FadeInUp className="mt-14 text-center">
        <Link
          href="/contact"
          className="inline-flex min-h-[48px] items-center gap-2 rounded-xl bg-primary px-6 py-3 text-base font-bold text-white shadow-md shadow-primary/20 transition-all hover:bg-primary-dark"
        >
          {copy.cta}
          <ArrowRight className="h-4 w-4" />
        </Link>
      </FadeInUp>

      {/* Animated Lightbox Modal */}
      <AnimatePresence>
        {zoomed && (
          <motion.div
            initial={{ opacity: 0 }}
            animate={{ opacity: 1 }}
            exit={{ opacity: 0 }}
            className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/80 p-4 backdrop-blur-sm"
            onClick={() => setZoomed(null)}
          >
            <motion.div
              initial={{ opacity: 0, scale: 0.94, y: 12 }}
              animate={{ opacity: 1, scale: 1, y: 0 }}
              exit={{ opacity: 0, scale: 0.95, y: 10 }}
              transition={{ duration: 0.2 }}
              className="relative max-h-[90vh] w-full max-w-5xl overflow-hidden rounded-2xl bg-white shadow-2xl"
              onClick={(e) => e.stopPropagation()}
            >
              <div className="flex items-center justify-between border-b border-border px-5 py-3">
                <span className="text-sm font-bold text-foreground">{zoomed.title}</span>
                <button
                  type="button"
                  onClick={() => setZoomed(null)}
                  aria-label="Close preview"
                  className="inline-flex h-9 w-9 items-center justify-center rounded-lg text-slate-500 hover:bg-slate-100"
                >
                  <X className="h-5 w-5" />
                </button>
              </div>
              <div className="relative h-[78vh] w-full bg-slate-100">
                <Image
                  src={assetUrl(zoomed.src)}
                  alt={zoomed.title}
                  fill
                  className="object-contain p-2"
                  sizes="100vw"
                />
              </div>
            </motion.div>
          </motion.div>
        )}
      </AnimatePresence>
    </div>
  );
}
