"use client";

import React from "react";
import Link from "next/link";
import { motion } from "motion/react";
import {
  ArrowRight,
  CheckCircle2,
  Sparkles,
  Clock,
  ShieldAlert,
  TrendingUp,
  UserCheck,
  GraduationCap,
  Building2,
  Phone,
  Mail,
  HeartHandshake,
} from "lucide-react";
import { useLocale } from "@/lib/i18n/LocaleContext";
import { dictionary } from "@/lib/i18n/dictionary";
import { InteractiveShowcase } from "@/components/home/InteractiveShowcase";
import { ScreenshotGallery } from "@/components/home/ScreenshotGallery";
import { HeroPreview } from "@/components/home/HeroPreview";
import { FadeInUp, StaggerGrid, StaggerItem } from "@/components/motion/Reveal";
import { MarqueeTicker } from "@/components/motion/MarqueeTicker";
import { CountUp } from "@/components/motion/CountUp";

const TICKER_ITEMS = {
  en: [
    "90-Second Offline Attendance",
    "CBSE 9-Point Report Cards",
    "Zero-Password SMS OTP",
    "PostgreSQL 16 Row-Level Security",
    "48-Hour CSV Onboarding",
    "Bilingual EN / हिन्दी UI",
    "2 GB RAM Budget Android Ready",
    "Self-Hosted or Managed Cloud",
  ],
  hi: [
    "90-सेकंड ऑफ़लाइन हाज़िरी",
    "CBSE 9-पॉइंट रिपोर्ट कार्ड",
    "बिना पासवर्ड SMS OTP",
    "PostgreSQL 16 Row-Level Security",
    "48-घंटे CSV ऑनबोर्डिंग",
    "द्विभाषी अंग्रेज़ी / हिन्दी",
    "2 GB RAM Android के अनुकूल",
    "सेल्फ़-होस्टेड या मैनेज्ड क्लाउड",
  ],
} as const;

const ABOUT_COPY = {
  en: {
    badge: "About Vidyalaya",
    title: "Built for Indian Schools, Engineered for Real Classrooms",
    p1: "Vidyalaya (विद्यालय) was created with a simple mission: give every K-12 school—from growing town academies to multi-campus trusts—the speed, reliability, and data ownership of modern software without expensive hardware or internet dependency.",
    p2: "Powered by an offline-first mobile app for budget Android phones & Windows desktops and enterprise-grade multi-tenant security, Vidyalaya returns 200+ teaching hours a year back to classrooms.",
    contactHeading: "Talk Directly With Us",
    contactSub: "Have questions about onboarding, pricing, or self-hosting? Reach out anytime.",
  },
  hi: {
    badge: "विद्यालय के बारे में",
    title: "भारतीय स्कूलों और वास्तविक कक्षाओं के लिए निर्मित",
    p1: "विद्यालय का उद्देश्य सरल है: हर K-12 स्कूल को बिना महंगे हार्डवेयर या लगातार इंटरनेट के आधुनिक सॉफ़्टवेयर की गति, विश्वसनीयता और डेटा स्वामित्व देना।",
    p2: "बजट Android फ़ोन और Windows डेस्कटॉप के लिए ऑफ़लाइन-फ़र्स्ट ऐप और एंटरप्राइज़-ग्रेड डेटा सुरक्षा के साथ, विद्यालय हर साल शिक्षकों के 200+ शिक्षण घंटे बचाता है।",
    contactHeading: "सीधे संपर्क करें",
    contactSub: "ऑनबोर्डिंग, मूल्य निर्धारण या सेल्फ़-होस्टिंग के बारे में कोई भी प्रश्न हो, बेझिझक संपर्क करें।",
  },
} as const;

export default function HomePage() {
  const { locale } = useLocale();
  const t = dictionary[locale];
  const about = ABOUT_COPY[locale];

  const pillarIcons = [
    <UserCheck key="teacher" className="h-6 w-6 text-primary" />,
    <GraduationCap key="parent" className="h-6 w-6 text-secondary" />,
    <Building2 key="principal" className="h-6 w-6 text-emerald-700" />,
  ];

  const countMetrics = [
    { prefix: "< ", target: 90, suffix: "s", label: t.metrics[0].label },
    { prefix: "", target: 100, suffix: "%", label: t.metrics[1].label },
    { prefix: "", target: 48, suffix: locale === "en" ? " Hrs" : " घंटे", label: t.metrics[2].label },
    { prefix: "", target: 2, suffix: " GB", label: t.metrics[3].label },
  ];

  return (
    <div className="flex flex-col">
      {/* HERO SECTION */}
      <section className="relative overflow-hidden bg-grid-slate border-b border-border/70">
        <motion.div
          animate={{ opacity: [0.45, 0.75, 0.45], scale: [1, 1.05, 1] }}
          transition={{ duration: 7, repeat: Infinity, ease: "easeInOut" }}
          className="pointer-events-none absolute inset-x-0 -top-24 h-80 bg-gradient-to-b from-blue-100/70 via-amber-50/40 to-transparent blur-2xl"
        />

        <div className="relative mx-auto max-w-7xl px-4 pb-16 pt-12 sm:px-6 sm:pt-16 lg:px-8 lg:pb-24">
          <motion.div
            initial={{ opacity: 0, y: 18 }}
            animate={{ opacity: 1, y: 0 }}
            transition={{ duration: 0.45, ease: [0.22, 1, 0.36, 1] }}
            className="mx-auto max-w-3xl text-center"
          >
            <motion.span
              animate={{ y: [0, -3, 0] }}
              transition={{ duration: 3.2, repeat: Infinity, ease: "easeInOut" }}
              className="inline-flex items-center gap-2 rounded-full border border-blue-200 bg-white/95 px-4 py-1.5 text-xs font-bold text-primary shadow-sm"
            >
              <Sparkles className="h-3.5 w-3.5 text-secondary" />
              {t.hero.badge}
            </motion.span>

            <h1 className="mt-6 text-4xl font-extrabold tracking-tight text-foreground sm:text-5xl lg:text-6xl leading-[1.15]">
              {t.hero.titleStart}{" "}
              <span className="bg-gradient-to-r from-primary via-primary-light to-secondary bg-clip-text text-transparent">
                {t.hero.titleHighlight}
              </span>
            </h1>

            <p className="mt-6 text-base leading-relaxed text-slate-600 sm:text-lg">
              {t.hero.subtitle}
            </p>

            <div className="mt-8 flex flex-col items-center justify-center gap-3 sm:flex-row">
              <motion.div whileHover={{ scale: 1.03 }} whileTap={{ scale: 0.98 }} className="w-full sm:w-auto">
                <Link
                  href="/contact"
                  className="inline-flex min-h-[48px] w-full items-center justify-center gap-2 rounded-xl bg-primary px-6 text-base font-bold text-white shadow-lg shadow-primary/20 transition-all hover:bg-primary-dark sm:w-auto"
                >
                  {t.hero.primaryCta}
                  <ArrowRight className="h-4 w-4" />
                </Link>
              </motion.div>
              <motion.div whileHover={{ scale: 1.03 }} whileTap={{ scale: 0.98 }} className="w-full sm:w-auto">
                <a
                  href="#how-it-works"
                  className="inline-flex min-h-[48px] w-full items-center justify-center gap-2 rounded-xl border border-border bg-white px-6 text-base font-bold text-foreground transition-colors hover:border-primary/40 hover:bg-slate-50 sm:w-auto"
                >
                  {t.hero.secondaryCta}
                </a>
              </motion.div>
            </div>

            <p className="mt-5 text-xs font-semibold text-slate-500">{t.hero.trustNote}</p>
          </motion.div>

          {/* 3D Scroll-Driven Real Dashboard Preview */}
          <HeroPreview />

          {/* Animated CountUp Metrics Strip */}
          <StaggerGrid className="mx-auto mt-12 grid max-w-5xl grid-cols-2 gap-4 sm:grid-cols-4">
            {countMetrics.map((metric) => (
              <StaggerItem
                key={metric.label}
                className="rounded-2xl border border-border bg-white/95 p-5 text-center shadow-sm"
              >
                <div className="text-2xl font-extrabold text-primary sm:text-3xl">
                  <CountUp target={metric.target} prefix={metric.prefix} suffix={metric.suffix} />
                </div>
                <div className="mt-1 text-xs font-semibold text-slate-600 sm:text-sm leading-snug">
                  {metric.label}
                </div>
              </StaggerItem>
            ))}
          </StaggerGrid>

          {/* Interactive Product Showcase */}
          <FadeInUp className="mt-16" delay={0.1}>
            <div className="mb-6 text-center">
              <h2 className="text-2xl font-extrabold text-foreground sm:text-3xl">
                {t.showcase.heading}
              </h2>
              <p className="mt-2 text-sm text-slate-600 sm:text-base">{t.showcase.subheading}</p>
            </div>
            <InteractiveShowcase />
          </FadeInUp>
        </div>
      </section>

      {/* CONTINUOUS CAPABILITY MARQUEE */}
      <MarqueeTicker items={TICKER_ITEMS[locale]} />

      {/* LIVE INTERFACE SCREENSHOT GALLERY */}
      <ScreenshotGallery />

      {/* GROUND REALITY VS VIDYALAYA */}
      <section className="mx-auto max-w-7xl px-4 py-16 sm:px-6 lg:px-8 lg:py-24">
        <FadeInUp className="mx-auto max-w-2xl text-center">
          <span className="inline-flex items-center gap-1.5 rounded-full bg-rose-50 px-3.5 py-1 text-xs font-bold text-error border border-rose-200">
            <ShieldAlert className="h-3.5 w-3.5" />
            {t.reality.badge}
          </span>
          <h2 className="mt-4 text-3xl font-extrabold tracking-tight text-foreground sm:text-4xl leading-snug">
            {t.reality.title}
          </h2>
          <p className="mt-3 text-base leading-relaxed text-slate-600">{t.reality.subtitle}</p>
        </FadeInUp>

        <StaggerGrid className="mt-12 grid gap-6 md:grid-cols-2">
          {t.reality.items.map((item) => (
            <StaggerItem
              key={item.problem}
              className="flex flex-col justify-between rounded-2xl border border-border bg-white p-6 shadow-sm transition-shadow hover:shadow-md"
            >
              <div>
                <h3 className="text-lg font-extrabold text-foreground">{item.problem}</h3>
                <p className="mt-2 text-sm leading-relaxed text-slate-600">{item.pain}</p>
              </div>
              <div className="mt-5 flex items-start gap-2 rounded-xl border border-emerald-200 bg-emerald-50/70 p-3.5 text-sm font-semibold text-emerald-900">
                <CheckCircle2 className="mt-0.5 h-4 w-4 shrink-0 text-emerald-600" />
                <span>{item.solution}</span>
              </div>
            </StaggerItem>
          ))}
        </StaggerGrid>
      </section>

      {/* 3 PERSONA PILLARS */}
      <section className="border-y border-border bg-white py-16 lg:py-24">
        <div className="mx-auto max-w-7xl px-4 sm:px-6 lg:px-8">
          <FadeInUp className="mx-auto max-w-2xl text-center">
            <span className="inline-flex items-center gap-1.5 rounded-full bg-blue-50 px-3.5 py-1 text-xs font-bold text-primary border border-blue-200">
              {t.pillars.badge}
            </span>
            <h2 className="mt-4 text-3xl font-extrabold tracking-tight text-foreground sm:text-4xl leading-snug">
              {t.pillars.title}
            </h2>
          </FadeInUp>

          <StaggerGrid className="mt-12 grid gap-6 lg:grid-cols-3">
            {t.pillars.cards.map((card, index) => (
              <StaggerItem
                key={card.role}
                className="flex flex-col rounded-2xl border border-border bg-background p-7 shadow-sm"
              >
                <div className="flex h-12 w-12 items-center justify-center rounded-xl bg-white border border-border shadow-xs">
                  {pillarIcons[index]}
                </div>
                <div className="mt-5 text-xs font-bold uppercase tracking-wider text-secondary">
                  {card.role}
                </div>
                <h3 className="mt-1.5 text-xl font-extrabold text-foreground leading-snug">
                  {card.headline}
                </h3>
                <ul className="mt-5 space-y-3">
                  {card.points.map((pt) => (
                    <li key={pt} className="flex items-start gap-2.5 text-sm text-slate-600 leading-relaxed">
                      <CheckCircle2 className="mt-0.5 h-4 w-4 shrink-0 text-primary" />
                      <span>{pt}</span>
                    </li>
                  ))}
                </ul>
              </StaggerItem>
            ))}
          </StaggerGrid>
        </div>
      </section>

      {/* 48-HOUR ONBOARDING */}
      <section className="mx-auto max-w-7xl px-4 py-16 sm:px-6 lg:px-8 lg:py-24">
        <FadeInUp className="mx-auto max-w-2xl text-center">
          <span className="inline-flex items-center gap-1.5 rounded-full bg-amber-50 px-3.5 py-1 text-xs font-bold text-secondary border border-amber-200">
            <Clock className="h-3.5 w-3.5" />
            {t.onboarding.badge}
          </span>
          <h2 className="mt-4 text-3xl font-extrabold tracking-tight text-foreground sm:text-4xl leading-snug">
            {t.onboarding.title}
          </h2>
        </FadeInUp>

        <StaggerGrid className="mt-12 grid gap-6 md:grid-cols-3">
          {t.onboarding.steps.map((s) => (
            <StaggerItem
              key={s.step}
              className="relative rounded-2xl border border-border bg-white p-7 shadow-sm"
            >
              <span className="text-4xl font-black text-primary/15">{s.step}</span>
              <h3 className="mt-2 text-lg font-extrabold text-foreground">{s.title}</h3>
              <p className="mt-2 text-sm leading-relaxed text-slate-600">{s.desc}</p>
            </StaggerItem>
          ))}
        </StaggerGrid>
      </section>

      {/* MEASURABLE ROI BAND */}
      <section className="bg-primary-dark py-16 text-white lg:py-20">
        <div className="mx-auto max-w-7xl px-4 sm:px-6 lg:px-8">
          <FadeInUp className="mx-auto max-w-2xl text-center">
            <div className="inline-flex items-center gap-1.5 rounded-full bg-white/10 px-3.5 py-1 text-xs font-bold text-amber-300">
              <TrendingUp className="h-3.5 w-3.5" />
              ROI
            </div>
            <h2 className="mt-4 text-3xl font-extrabold sm:text-4xl">{t.roi.title}</h2>
            <p className="mt-3 text-sm text-blue-100 sm:text-base">{t.roi.subtitle}</p>
          </FadeInUp>

          <StaggerGrid className="mt-10 grid grid-cols-2 gap-4 lg:grid-cols-4">
            {t.roi.stats.map((st) => (
              <StaggerItem
                key={st.label}
                className="rounded-2xl border border-white/10 bg-white/5 p-6 text-center backdrop-blur-sm"
              >
                <div className="text-2xl font-extrabold text-secondary-light sm:text-3xl">
                  {st.value}
                </div>
                <div className="mt-2 text-xs font-medium text-blue-100 sm:text-sm leading-relaxed">
                  {st.label}
                </div>
              </StaggerItem>
            ))}
          </StaggerGrid>
        </div>
      </section>

      {/* ABOUT VIDYALAYA & DIRECT CONTACT */}
      <section id="about" className="border-b border-border bg-white py-16 lg:py-24">
        <div className="mx-auto max-w-7xl px-4 sm:px-6 lg:px-8">
          <div className="grid items-center gap-10 lg:grid-cols-12">
            <FadeInUp className="lg:col-span-7">
              <span className="inline-flex items-center gap-1.5 rounded-full border border-blue-200 bg-blue-50 px-3.5 py-1 text-xs font-bold text-primary">
                <HeartHandshake className="h-3.5 w-3.5" />
                {about.badge}
              </span>
              <h2 className="mt-4 text-3xl font-extrabold tracking-tight text-foreground sm:text-4xl leading-snug">
                {about.title}
              </h2>
              <p className="mt-4 text-base leading-relaxed text-slate-600">{about.p1}</p>
              <p className="mt-3 text-base leading-relaxed text-slate-600">{about.p2}</p>
            </FadeInUp>

            <FadeInUp delay={0.1} className="lg:col-span-5">
              <div className="rounded-3xl border border-border bg-background p-7 shadow-sm">
                <h3 className="text-xl font-extrabold text-foreground">{about.contactHeading}</h3>
                <p className="mt-1.5 text-sm leading-relaxed text-slate-600">{about.contactSub}</p>

                <div className="mt-6 space-y-3.5">
                  <motion.a
                    whileHover={{ x: 4 }}
                    href="tel:+918789484610"
                    className="flex items-center gap-3.5 rounded-2xl border border-border bg-white p-4 shadow-xs transition-colors hover:border-primary/40"
                  >
                    <span className="flex h-11 w-11 shrink-0 items-center justify-center rounded-xl bg-blue-50 text-primary">
                      <Phone className="h-5 w-5" />
                    </span>
                    <div>
                      <div className="text-xs font-bold uppercase tracking-wider text-slate-400">
                        {locale === "en" ? "Phone / WhatsApp" : "फ़ोन / WhatsApp"}
                      </div>
                      <div className="text-base font-extrabold text-foreground">+91 8789484610</div>
                    </div>
                  </motion.a>

                  <motion.a
                    whileHover={{ x: 4 }}
                    href="tel:+919835402241"
                    className="flex items-center gap-3.5 rounded-2xl border border-border bg-white p-4 shadow-xs transition-colors hover:border-primary/40"
                  >
                    <span className="flex h-11 w-11 shrink-0 items-center justify-center rounded-xl bg-blue-50 text-primary">
                      <Phone className="h-5 w-5" />
                    </span>
                    <div>
                      <div className="text-xs font-bold uppercase tracking-wider text-slate-400">
                        {locale === "en" ? "Phone / WhatsApp" : "फ़ोन / WhatsApp"}
                      </div>
                      <div className="text-base font-extrabold text-foreground">+91 98354 02241</div>
                    </div>
                  </motion.a>

                  <motion.a
                    whileHover={{ x: 4 }}
                    href="mailto:vidyalayaa.edu@gmail.com"
                    className="flex items-center gap-3.5 rounded-2xl border border-border bg-white p-4 shadow-xs transition-colors hover:border-secondary/50"
                  >
                    <span className="flex h-11 w-11 shrink-0 items-center justify-center rounded-xl bg-amber-50 text-secondary">
                      <Mail className="h-5 w-5" />
                    </span>
                    <div>
                      <div className="text-xs font-bold uppercase tracking-wider text-slate-400">
                        {locale === "en" ? "Email" : "ईमेल"}
                      </div>
                      <div className="text-sm font-extrabold text-foreground sm:text-base break-all">
                        vidyalayaa.edu@gmail.com
                      </div>
                    </div>
                  </motion.a>
                </div>
              </div>
            </FadeInUp>
          </div>
        </div>
      </section>

      {/* FINAL CTA BANNER */}
      <section className="mx-auto max-w-7xl px-4 py-16 sm:px-6 lg:px-8">
        <FadeInUp>
          <div className="flex flex-col items-center justify-between gap-6 rounded-3xl border border-blue-200 bg-gradient-to-r from-blue-50 via-white to-amber-50 p-8 text-center shadow-sm lg:flex-row lg:p-12 lg:text-left">
            <div className="max-w-2xl">
              <h2 className="text-2xl font-extrabold text-foreground sm:text-3xl leading-snug">
                {t.ctaBanner.title}
              </h2>
              <p className="mt-2 text-base text-slate-600 leading-relaxed">
                {t.ctaBanner.subtitle}
              </p>
            </div>
            <motion.div whileHover={{ scale: 1.03 }} whileTap={{ scale: 0.98 }}>
              <Link
                href="/contact"
                className="inline-flex min-h-[48px] shrink-0 items-center gap-2 rounded-xl bg-primary px-6 py-3 text-base font-bold text-white shadow-md shadow-primary/20 transition-all hover:bg-primary-dark"
              >
                {t.ctaBanner.button}
                <ArrowRight className="h-4 w-4" />
              </Link>
            </motion.div>
          </div>
        </FadeInUp>
      </section>
    </div>
  );
}
