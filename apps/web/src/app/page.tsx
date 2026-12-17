"use client";

import React from "react";
import Link from "next/link";
import { motion, useReducedMotion } from "motion/react";
import {
  ArrowRight,
  Sparkles,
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
import {
  ProblemsStorySection,
  RolesSection,
  MigrationTimelineSection,
  RoiSpotlightSection,
} from "@/components/home/HomeSectionsMotion";
import { FadeInUp } from "@/components/motion/Reveal";
import { SplitText } from "@/components/motion/SplitText";
import { MagneticButton } from "@/components/motion/MagneticButton";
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
  const prefersReduced = useReducedMotion();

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
      {/* HERO SECTION (Warm Cream + Notebook-Ruled Motif + Soft Aurora) */}
      <section className="relative overflow-hidden bg-background bg-notebook-ruled border-b border-border/80">
        {/* Subtle Grain Overlay */}
        <div aria-hidden="true" className="bg-grain pointer-events-none absolute inset-0" />

        {/* Soft Aurora Glow (static on reduced motion / mobile) */}
        <motion.div
          aria-hidden="true"
          animate={
            prefersReduced
              ? undefined
              : { opacity: [0.5, 0.78, 0.5], scale: [1, 1.04, 1] }
          }
          transition={{ duration: 8, repeat: Infinity, ease: "easeInOut" }}
          className="pointer-events-none absolute inset-x-0 -top-28 h-[28rem] bg-[radial-gradient(ellipse_70%_60%_at_50%_15%,rgba(224,109,27,0.16),rgba(30,58,138,0.12)_48%,transparent_80%)] blur-2xl"
        />

        {/* Decorative Devanagari Watermark */}
        <div
          aria-hidden="true"
          className="pointer-events-none absolute right-[-4%] top-8 select-none font-devanagari-display text-[10rem] leading-none text-primary/[0.035] sm:text-[15rem] lg:text-[19rem]"
        >
          विद्यालय
        </div>

        <div className="relative mx-auto max-w-7xl px-4 pb-16 pt-12 sm:px-6 sm:pt-16 lg:px-8 lg:pb-24">
          <div className="mx-auto max-w-4xl text-center">
            <motion.span
              initial={prefersReduced ? false : { opacity: 0, y: 12 }}
              animate={{ opacity: 1, y: 0 }}
              transition={{ duration: 0.45, ease: [0.16, 1, 0.3, 1] }}
              className="inline-flex items-center gap-2 rounded-full border border-secondary/25 bg-white/90 px-4 py-1.5 text-xs font-bold text-primary shadow-xs backdrop-blur-sm"
            >
              <Sparkles className="h-3.5 w-3.5 text-secondary" />
              {t.hero.badge}
            </motion.span>

            <h1 className="mt-6 font-display text-[clamp(2.35rem,5.4vw,4.75rem)] font-semibold tracking-[-0.03em] text-foreground leading-[1.06]">
              <SplitText text={t.hero.titleStart} delay={0.05} />{" "}
              <span className="relative inline-block">
                <span className="text-shiny-saffron italic font-semibold">
                  {t.hero.titleHighlight}
                </span>
                {/* Subtle Chalk-Stroke Underline */}
                <svg
                  aria-hidden="true"
                  viewBox="0 0 220 14"
                  fill="none"
                  className="pointer-events-none absolute -bottom-1.5 left-0 h-3 w-full text-secondary/70"
                  preserveAspectRatio="none"
                >
                  <path
                    d="M3 9.5C58 3.2 142 2.4 217 8.5"
                    stroke="currentColor"
                    strokeWidth="3.5"
                    strokeLinecap="round"
                  />
                </svg>
              </span>
            </h1>

            <motion.p
              initial={prefersReduced ? false : { opacity: 0, y: 14 }}
              animate={{ opacity: 1, y: 0 }}
              transition={{ duration: 0.55, delay: 0.25, ease: [0.16, 1, 0.3, 1] }}
              className="mx-auto mt-6 max-w-2xl text-base leading-relaxed text-muted sm:text-lg"
            >
              {t.hero.subtitle}
            </motion.p>

            <motion.div
              initial={prefersReduced ? false : { opacity: 0, y: 14 }}
              animate={{ opacity: 1, y: 0 }}
              transition={{ duration: 0.55, delay: 0.36, ease: [0.16, 1, 0.3, 1] }}
              className="mt-8 flex flex-col items-center justify-center gap-3.5 sm:flex-row"
            >
              <MagneticButton className="w-full sm:w-auto">
                <Link
                  href="/contact"
                  className="group inline-flex min-h-[50px] w-full items-center justify-center gap-2 rounded-2xl bg-ink-navy px-7 text-base font-bold text-white shadow-[0_14px_32px_-10px_rgba(11,19,43,0.45)] transition-all hover:bg-primary sm:w-auto"
                >
                  {t.hero.primaryCta}
                  <ArrowRight className="h-4 w-4 transition-transform duration-300 group-hover:translate-x-1" />
                </Link>
              </MagneticButton>

              <a
                href="#how-it-works"
                className="inline-flex min-h-[50px] w-full items-center justify-center gap-2 rounded-2xl border border-border bg-white/90 px-7 text-base font-bold text-foreground transition-colors hover:border-primary/40 hover:bg-white sm:w-auto"
              >
                {t.hero.secondaryCta}
              </a>
            </motion.div>

            <motion.p
              initial={prefersReduced ? false : { opacity: 0 }}
              animate={{ opacity: 1 }}
              transition={{ duration: 0.5, delay: 0.45 }}
              className="mt-5 inline-flex items-center justify-center gap-2 text-xs font-semibold text-muted"
            >
              <span aria-hidden="true" className="h-1.5 w-1.5 rounded-full bg-emerald-500" />
              {t.hero.trustNote}
            </motion.p>
          </div>

          {/* 3D Scroll-Driven Real Dashboard Preview */}
          <HeroPreview />

          {/* Continuous Metrics Band with Thin Dividers */}
          <FadeInUp delay={0.12} className="mx-auto mt-14 max-w-5xl">
            <div className="grid grid-cols-2 divide-y divide-border overflow-hidden rounded-3xl border border-border bg-white/95 shadow-[var(--shadow-card)] backdrop-blur-sm sm:grid-cols-4 sm:divide-x sm:divide-y-0">
              {countMetrics.map((metric) => (
                <div key={metric.label} className="px-5 py-7 text-center">
                  <div className="font-display text-3xl font-bold tracking-tight text-primary sm:text-4xl">
                    <CountUp target={metric.target} prefix={metric.prefix} suffix={metric.suffix} />
                  </div>
                  <div className="mt-1.5 text-xs font-semibold leading-snug text-muted sm:text-sm">
                    {metric.label}
                  </div>
                </div>
              ))}
            </div>
          </FadeInUp>
        </div>
      </section>

      {/* INTERACTIVE PRODUCT SHOWCASE (Dark Ink-Navy Pinned Section) */}
      <section className="relative overflow-hidden bg-ink-navy py-20 text-white lg:py-28">
        <div
          aria-hidden="true"
          className="pointer-events-none absolute inset-x-0 top-0 h-72 bg-[radial-gradient(ellipse_60%_50%_at_50%_0%,rgba(224,109,27,0.16),transparent_70%)]"
        />
        <div className="relative mx-auto max-w-7xl px-4 sm:px-6 lg:px-8">
          <FadeInUp className="mb-10 text-center">
            <h2 className="font-display text-3xl font-semibold tracking-tight text-white sm:text-4xl lg:text-5xl leading-[1.15]">
              {t.showcase.heading}
            </h2>
            <p className="mt-3 text-sm text-slate-300 sm:text-base">{t.showcase.subheading}</p>
          </FadeInUp>
          <InteractiveShowcase />
        </div>
      </section>

      {/* CONTINUOUS CAPABILITY MARQUEE */}
      <MarqueeTicker items={TICKER_ITEMS[locale]} />

      {/* LIVE INTERFACE SCREENSHOT GALLERY (Asymmetric Bento) */}
      <ScreenshotGallery />

      {/* GROUND REALITY VS VIDYALAYA (Sticky Storytelling + Green Chip Wipe) */}
      <ProblemsStorySection
        badge={t.reality.badge}
        title={t.reality.title}
        subtitle={t.reality.subtitle}
        items={t.reality.items}
      />

      {/* 3 PERSONA PILLARS (Accented Cards + Animated Checklists) */}
      <RolesSection
        badge={t.pillars.badge}
        title={t.pillars.title}
        cards={t.pillars.cards}
        icons={pillarIcons}
      />

      {/* 48-HOUR ONBOARDING (Vertical Timeline with Drawing SVG Line) */}
      <MigrationTimelineSection
        badge={t.onboarding.badge}
        title={t.onboarding.title}
        steps={t.onboarding.steps}
      />

      {/* MEASURABLE ROI BAND (Dark Section + Cursor Spotlight + Oversized Numerals) */}
      <RoiSpotlightSection
        title={t.roi.title}
        subtitle={t.roi.subtitle}
        stats={t.roi.stats}
      />

      {/* ABOUT VIDYALAYA & DIRECT CONTACT (Editorial + Devanagari Watermark) */}
      <section
        id="about"
        className="relative overflow-hidden border-b border-border bg-white py-20 lg:py-28"
      >
        <div
          aria-hidden="true"
          className="pointer-events-none absolute -left-8 top-1/2 -translate-y-1/2 select-none font-devanagari-display text-[11rem] leading-none text-primary/[0.03] sm:text-[16rem]"
        >
          विद्यालय
        </div>

        <div className="relative mx-auto max-w-7xl px-4 sm:px-6 lg:px-8">
          <div className="grid items-center gap-12 lg:grid-cols-12">
            <FadeInUp className="lg:col-span-7">
              <span className="inline-flex items-center gap-1.5 rounded-full border border-blue-200 bg-blue-50 px-3.5 py-1 text-xs font-bold text-primary">
                <HeartHandshake className="h-3.5 w-3.5" />
                {about.badge}
              </span>
              <h2 className="mt-4 font-display text-3xl font-semibold tracking-tight text-foreground sm:text-4xl lg:text-[2.75rem] leading-[1.15]">
                {about.title}
              </h2>
              <p className="mt-5 text-base leading-relaxed text-muted sm:text-lg">{about.p1}</p>
              <p className="mt-4 text-base leading-relaxed text-muted sm:text-lg">{about.p2}</p>
            </FadeInUp>

            <FadeInUp delay={0.1} className="lg:col-span-5">
              <div className="rounded-3xl border border-border bg-background p-7 shadow-[var(--shadow-card)] sm:p-8">
                <h3 className="font-display text-xl font-semibold text-foreground sm:text-2xl">
                  {about.contactHeading}
                </h3>
                <p className="mt-1.5 text-sm leading-relaxed text-muted">{about.contactSub}</p>

                <div className="mt-6 space-y-3.5">
                  <motion.a
                    whileHover={prefersReduced ? undefined : { x: 4 }}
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
                    whileHover={prefersReduced ? undefined : { x: 4 }}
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
                    whileHover={prefersReduced ? undefined : { x: 4 }}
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
                      <div className="break-all text-sm font-extrabold text-foreground sm:text-base">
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

      {/* FINAL CTA BANNER (Full-Bleed Navy-to-Saffron Gradient) */}
      <section className="relative overflow-hidden bg-gradient-to-br from-ink-navy via-primary-dark to-secondary/90 py-20 text-white lg:py-24">
        <div aria-hidden="true" className="bg-grain pointer-events-none absolute inset-0 opacity-60" />
        <div className="relative mx-auto max-w-7xl px-4 sm:px-6 lg:px-8">
          <FadeInUp>
            <div className="flex flex-col items-center justify-between gap-8 text-center lg:flex-row lg:text-left">
              <div className="max-w-2xl">
                <h2 className="font-display text-3xl font-semibold text-white sm:text-4xl leading-[1.15]">
                  {t.ctaBanner.title}
                </h2>
                <p className="mt-3 text-base leading-relaxed text-blue-100/90 sm:text-lg">
                  {t.ctaBanner.subtitle}
                </p>
              </div>
              <MagneticButton>
                <Link
                  href="/contact"
                  className="group inline-flex min-h-[54px] shrink-0 items-center gap-2.5 rounded-2xl bg-white px-8 py-3.5 text-base font-extrabold text-ink-navy shadow-[0_20px_45px_-12px_rgba(0,0,0,0.4)] transition-all hover:bg-amber-50"
                >
                  {t.ctaBanner.button}
                  <ArrowRight className="h-4 w-4 transition-transform duration-300 group-hover:translate-x-1" />
                </Link>
              </MagneticButton>
            </div>
          </FadeInUp>
        </div>
      </section>
    </div>
  );
}
