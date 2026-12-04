"use client";

import React, { useState } from "react";
import Link from "next/link";
import { motion, AnimatePresence } from "motion/react";
import { CheckCircle2, ArrowRight, ChevronDown } from "lucide-react";
import { useLocale } from "@/lib/i18n/LocaleContext";
import { FadeInUp, StaggerGrid, StaggerItem } from "@/components/motion/Reveal";

const PRICING = {
  en: {
    badge: "Transparent Pricing",
    title: "Choose Self-Hosted Freedom or Managed Cloud",
    subtitle:
      "Start on your own school server or let us host, back up, and manage everything for your campus.",
    tiers: [
      {
        name: "Community Self-Hosted",
        price: "₹0",
        period: "Self-managed • Docker / Proxmox",
        desc: "Full core platform for schools with an in-house IT coordinator.",
        highlighted: false,
        cta: "Request Setup Guide",
        features: [
          "Offline-first Android & Windows apps",
          "PostgreSQL 16 Row-Level Security",
          "QuestPDF bilingual report cards",
          "48-hour CSV onboarding templates",
        ],
      },
      {
        name: "Cloud School",
        price: "Per Student",
        period: "Tailored by school strength",
        desc: "Zero server headaches. Managed hosting, daily backups, and priority onboarding.",
        highlighted: true,
        badge: "Most Popular",
        cta: "Book a Demo & Quote",
        features: [
          "Everything in Community Self-Hosted",
          "Managed Indian cloud hosting & SSL",
          "Automated daily encrypted backups",
          "DLT SMS + Push alert routing",
          "Dedicated 48-hour data migration support",
        ],
      },
      {
        name: "Enterprise Trust",
        price: "Custom",
        period: "Multi-campus / Society",
        desc: "For school trusts and chains needing cross-campus governance and SLAs.",
        highlighted: false,
        cta: "Contact for Custom Quote",
        features: [
          "Dedicated isolated database cluster",
          "Trustee multi-school command view",
          "Custom board / state report templates",
          "On-site staff training & SLA",
        ],
      },
    ],
    faqTitle: "Frequently Asked Questions",
    faqs: [
      {
        q: "Do teachers need high-end phones or constant Wi-Fi?",
        a: "No. Vidyalaya runs smoothly on budget ₹8,000 Android phones with 2 GB RAM and works 100% offline during roll call and marks entry.",
      },
      {
        q: "How long does it take to migrate from Excel or our old ERP?",
        a: "48 hours. You export your student and teacher lists into our CSV templates, run our dry-run validator, and launch in one atomic import.",
      },
      {
        q: "Can we switch between Self-Hosted and Cloud later?",
        a: "Yes. Vidyalaya uses standard PostgreSQL 16 schemas and Docker containers, so your school owns 100% of its data with zero lock-in.",
      },
    ],
  },
  hi: {
    badge: "पारदर्शी मूल्य निर्धारण",
    title: "सेल्फ़-होस्टेड आज़ादी या मैनेज्ड क्लाउड चुनें",
    subtitle:
      "अपने स्कूल सर्वर पर शुरू करें या होस्टिंग, बैकअप और ऑनबोर्डिंग की पूरी ज़िम्मेदारी हमें दें।",
    tiers: [
      {
        name: "कम्युनिटी सेल्फ़-होस्टेड",
        price: "₹0",
        period: "सेल्फ़-मैनेज्ड • Docker / Proxmox",
        desc: "इन-हाउस IT कोऑर्डिनेटर वाले स्कूलों के लिए संपूर्ण कोर प्लेटफ़ॉर्म।",
        highlighted: false,
        cta: "सेटअप गाइड माँगें",
        features: [
          "ऑफ़लाइन-फ़र्स्ट Android और Windows ऐप",
          "PostgreSQL 16 Row-Level Security",
          "QuestPDF द्विभाषी रिपोर्ट कार्ड",
          "48-घंटे CSV ऑनबोर्डिंग टेम्पलेट",
        ],
      },
      {
        name: "क्लाउड स्कूल",
        price: "प्रति छात्र",
        period: "छात्र संख्या के अनुसार",
        desc: "बिना सर्वर झंझट के मैनेज्ड होस्टिंग, दैनिक बैकअप और प्राथमिकता ऑनबोर्डिंग।",
        highlighted: true,
        badge: "सबसे लोकप्रिय",
        cta: "डेमो और कोट बुक करें",
        features: [
          "कम्युनिटी प्लान की सभी सुविधाएँ",
          "मैनेज्ड भारतीय क्लाउड होस्टिंग और SSL",
          "स्वचालित दैनिक एन्क्रिप्टेड बैकअप",
          "DLT SMS + पुश अलर्ट रूटिंग",
          "समर्पित 48-घंटे डेटा माइग्रेशन सहायता",
        ],
      },
      {
        name: "एंटरप्राइज़ ट्रस्ट",
        price: "कस्टम",
        period: "मल्टी-कैंपस / सोसाइटी",
        desc: "एक से अधिक स्कूलों का संचालन करने वाले ट्रस्ट और चेन के लिए।",
        highlighted: false,
        cta: "कस्टम कोट के लिए संपर्क करें",
        features: [
          "समर्पित आइसोलेटेड डेटाबेस क्लस्टर",
          "ट्रस्टी मल्टी-स्कूल कमांड डैशबोर्ड",
          "कस्टम बोर्ड / राज्य रिपोर्ट टेम्पलेट",
          "ऑन-साइट स्टाफ़ प्रशिक्षण और SLA",
        ],
      },
    ],
    faqTitle: "अक्सर पूछे जाने वाले प्रश्न",
    faqs: [
      {
        q: "क्या शिक्षकों को महंगे फ़ोन या लगातार इंटरनेट की ज़रूरत है?",
        a: "नहीं। विद्यालय ₹8,000 के 2 GB RAM वाले Android फ़ोन पर भी तेज़ चलता है और हाज़िरी व अंक प्रविष्टि के दौरान 100% ऑफ़लाइन काम करता है।",
      },
      {
        q: "Excel या पुराने ERP से माइग्रेशन में कितना समय लगता है?",
        a: "48 घंटे। आप अपने छात्र और शिक्षक विवरण हमारे CSV टेम्पलेट में डालते हैं, ड्राई-रन जांच करते हैं और एक क्लिक में लाइव हो जाते हैं।",
      },
      {
        q: "क्या हम बाद में सेल्फ़-होस्टेड और क्लाउड के बीच स्विच कर सकते हैं?",
        a: "हाँ। विद्यालय मानक PostgreSQL 16 और Docker कंटेनर का उपयोग करता है—आपके डेटा पर आपका 100% अधिकार रहता है।",
      },
    ],
  },
} as const;

export default function PricingPage() {
  const { locale } = useLocale();
  const copy = PRICING[locale];
  const [openFaq, setOpenFaq] = useState<number | null>(0);

  return (
    <div className="mx-auto max-w-7xl px-4 py-14 sm:px-6 lg:px-8 lg:py-20">
      <FadeInUp className="mx-auto max-w-2xl text-center">
        <span className="inline-flex rounded-full border border-amber-200 bg-amber-50 px-3.5 py-1 text-xs font-bold text-secondary">
          {copy.badge}
        </span>
        <h1 className="mt-4 text-3xl font-extrabold tracking-tight text-foreground sm:text-5xl leading-tight">
          {copy.title}
        </h1>
        <p className="mt-4 text-base leading-relaxed text-slate-600">{copy.subtitle}</p>
      </FadeInUp>

      {/* 3 Tiers */}
      <StaggerGrid className="mt-12 grid gap-6 lg:grid-cols-3">
        {copy.tiers.map((tier) => (
          <StaggerItem
            key={tier.name}
            className={`relative flex flex-col justify-between rounded-3xl p-7 ${
              tier.highlighted
                ? "border-2 border-primary bg-white shadow-xl shadow-primary/10"
                : "border border-border bg-white shadow-sm"
            }`}
          >
            <div>
              <div className="flex items-center justify-between gap-2">
                <h2 className="text-xl font-extrabold text-foreground">{tier.name}</h2>
                {"badge" in tier && tier.badge && (
                  <span className="rounded-full bg-secondary px-3 py-1 text-xs font-bold text-white">
                    {tier.badge}
                  </span>
                )}
              </div>

              <div className="mt-5 flex items-baseline gap-2">
                <span className="text-3xl font-black text-primary sm:text-4xl">{tier.price}</span>
              </div>
              <div className="mt-1 text-xs font-semibold text-slate-500">{tier.period}</div>
              <p className="mt-3 text-sm leading-relaxed text-slate-600">{tier.desc}</p>

              <ul className="mt-6 space-y-3 border-t border-border pt-6">
                {tier.features.map((feat) => (
                  <li key={feat} className="flex items-start gap-2.5 text-sm text-slate-700">
                    <CheckCircle2 className="mt-0.5 h-4 w-4 shrink-0 text-emerald-600" />
                    <span>{feat}</span>
                  </li>
                ))}
              </ul>
            </div>

            <Link
              href="/contact"
              className={`mt-8 inline-flex min-h-[46px] items-center justify-center gap-2 rounded-xl px-5 py-2.5 text-sm font-bold transition-all ${
                tier.highlighted
                  ? "bg-primary text-white shadow-md shadow-primary/20 hover:bg-primary-dark"
                  : "border border-border bg-slate-50 text-foreground hover:border-primary/40 hover:bg-white"
              }`}
            >
              {tier.cta}
              <ArrowRight className="h-4 w-4" />
            </Link>
          </StaggerItem>
        ))}
      </StaggerGrid>

      {/* FAQ Accordion */}
      <FadeInUp className="mx-auto mt-20 max-w-3xl">
        <div id="faq">
          <h2 className="text-center text-2xl font-extrabold text-foreground sm:text-3xl">
            {copy.faqTitle}
          </h2>
          <div className="mt-8 space-y-3">
            {copy.faqs.map((item, idx) => {
              const isOpen = openFaq === idx;
              return (
                <div
                  key={item.q}
                  className="overflow-hidden rounded-2xl border border-border bg-white"
                >
                  <button
                    type="button"
                    onClick={() => setOpenFaq(isOpen ? null : idx)}
                    className="flex w-full items-center justify-between gap-4 px-6 py-4 text-left text-base font-bold text-foreground"
                  >
                    <span>{item.q}</span>
                    <ChevronDown
                      className={`h-5 w-5 shrink-0 text-slate-400 transition-transform duration-200 ${
                        isOpen ? "rotate-180 text-primary" : ""
                      }`}
                    />
                  </button>
                  <AnimatePresence initial={false}>
                    {isOpen && (
                      <motion.div
                        initial={{ height: 0, opacity: 0 }}
                        animate={{ height: "auto", opacity: 1 }}
                        exit={{ height: 0, opacity: 0 }}
                        transition={{ duration: 0.22 }}
                        className="overflow-hidden"
                      >
                        <div className="border-t border-border px-6 py-4 text-sm leading-relaxed text-slate-600">
                          {item.a}
                        </div>
                      </motion.div>
                    )}
                  </AnimatePresence>
                </div>
              );
            })}
          </div>
        </div>
      </FadeInUp>
    </div>
  );
}
