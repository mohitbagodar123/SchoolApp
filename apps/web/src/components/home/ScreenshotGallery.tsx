"use client";

import React, { useEffect, useRef, useState } from "react";
import Image from "next/image";
import { motion, AnimatePresence } from "motion/react";
import gsap from "gsap";
import { ScrollTrigger } from "gsap/ScrollTrigger";
import { Monitor, Smartphone, Maximize2, X } from "lucide-react";
import { useLocale } from "@/lib/i18n/LocaleContext";
import { assetUrl } from "@/lib/assetUrl";
import { FadeInUp } from "@/components/motion/Reveal";
import { TiltCard } from "@/components/motion/TiltCard";
import { useSmoothScroll } from "@/components/motion/SmoothScroll";

gsap.registerPlugin(ScrollTrigger);

const GALLERY_COPY = {
  en: {
    badge: "Real Product Screenshots",
    title: "Inside the Actual Vidyalaya App",
    subtitle:
      "Unedited screenshots captured directly from the live Vidyalaya Windows/Web and Android mobile interfaces.",
    items: [
      {
        id: "principal-dashboard",
        src: "/images/real/principal-dashboard.png",
        alt: "Vidyalaya Principal Overview Dashboard showing attendance KPIs, weekly trends, and fee collection",
        platform: "Principal Command Center • Desktop / Web",
        title: "Executive Principal Dashboard",
        desc: "Real-time attendance %, pending mark sheets, circular delivery tracking, fee collection status, and weekly trends at a glance.",
        type: "desktop",
      },
      {
        id: "principal-timetable",
        src: "/images/real/principal-timetable.png",
        alt: "Vidyalaya Weekly Timetable Matrix and Proxy Substitution screen",
        platform: "Timetable & Proxy • Desktop / Web",
        title: "Weekly Timetable Matrix & Proxy Substitution",
        desc: "Color-coded subject cards, explicit break bands, today's highlighted column, and 1-click daily proxy assignment.",
        type: "desktop",
      },
      {
        id: "teacher-dashboard",
        src: "/images/real/teacher-dashboard.png",
        alt: "Vidyalaya Teacher Workspace showing today's periods and quick classroom actions",
        platform: "Teacher Workspace • Desktop / Web",
        title: "Teacher Daily Schedule & Quick Actions",
        desc: "Today's periods, proxy duties, and 1-tap shortcuts to Take Attendance, Enter Marks, and Post Homework.",
        type: "desktop",
      },
      {
        id: "teacher-mobile",
        src: "/images/real/teacher-mobile-attendance.png",
        alt: "Vidyalaya Mobile App Attendance Roll Call screen on Android",
        platform: "Teacher Mobile App • Android",
        title: "Mobile Classroom Roll Call",
        desc: "Responsive mobile layout with All Present quick toggle, offline roster caching, and bottom navigation.",
        type: "mobile",
      },
      {
        id: "parent-portal",
        src: "/images/real/parent-portal.png",
        alt: "Vidyalaya Parent Portal showing child attendance, report card grade, and quick links",
        platform: "Parent Portal • Web / Mobile",
        title: "Parent Portal & Child 360°",
        desc: "Live attendance status, report cards, exam admit cards, homework diary, and UPI fee payments in one place.",
        type: "desktop",
      },
      {
        id: "financial-growth",
        src: "/images/real/financial-growth.png",
        alt: "Vidyalaya Financial Growth and Expenses chart comparing fee inflow, salaries, and net profit",
        platform: "Finance Analytics • Desktop / Web",
        title: "Financial Growth & Expense Analytics",
        desc: "Track Fee Inflow vs. Salaries & Expenses with monthly profit margin charts across 6M, 12M, and Current FY.",
        type: "desktop",
      },
    ],
  },
  hi: {
    badge: "वास्तविक ऐप स्क्रीनशॉट",
    title: "असली विद्यालय ऐप के अंदर की झलक",
    subtitle:
      "लाइव विद्यालय Windows/वेब और Android मोबाइल इंटरफ़ेस से सीधे लिए गए वास्तविक स्क्रीनशॉट।",
    items: [
      {
        id: "principal-dashboard",
        src: "/images/real/principal-dashboard.png",
        alt: "विद्यालय प्रिंसिपल डैशबोर्ड—उपस्थिति, साप्ताहिक ट्रेंड और शुल्क संग्रह",
        platform: "प्रिंसिपल कमांड सेंटर • डेस्कटॉप / वेब",
        title: "एग्ज़ीक्यूटिव प्रिंसिपल डैशबोर्ड",
        desc: "रियल-टाइम उपस्थिति %, लंबित मार्कशीट, सर्कुलर डिलीवरी, शुल्क संग्रह स्थिति और साप्ताहिक ट्रेंड एक नज़र में।",
        type: "desktop",
      },
      {
        id: "principal-timetable",
        src: "/images/real/principal-timetable.png",
        alt: "विद्यालय साप्ताहिक टाइमटेबल मैट्रिक्स और प्रॉक्सी असाइनमेंट",
        platform: "टाइमटेबल और प्रॉक्सी • डेस्कटॉप / वेब",
        title: "साप्ताहिक टाइमटेबल और प्रॉक्सी प्रबंधन",
        desc: "रंग-कोडित विषय कार्ड, स्पष्ट ब्रेक बैंड, आज का हाइलाइटेड कॉलम और 1-क्लिक प्रॉक्सी असाइनमेंट।",
        type: "desktop",
      },
      {
        id: "teacher-dashboard",
        src: "/images/real/teacher-dashboard.png",
        alt: "विद्यालय टीचर वर्कस्पेस—आज के पीरियड और त्वरित कार्य",
        platform: "टीचर वर्कस्पेस • डेस्कटॉप / वेब",
        title: "टीचर दैनिक शेड्यूल और त्वरित कार्य",
        desc: "आज के पीरियड, प्रॉक्सी ड्यूटी और हाज़िरी लेने, अंक दर्ज करने व होमवर्क पोस्ट करने के त्वरित शॉर्टकट।",
        type: "desktop",
      },
      {
        id: "teacher-mobile",
        src: "/images/real/teacher-mobile-attendance.png",
        alt: "विद्यालय Android मोबाइल ऐप क्लासरूम हाज़िरी स्क्रीन",
        platform: "टीचर मोबाइल ऐप • Android",
        title: "मोबाइल क्लासरूम रोल कॉल",
        desc: "All Present क्विक बटन, ऑफ़लाइन रोस्टर कैशिंग और सरल बॉटम नेविगेशन के साथ रिस्पॉन्सिव मोबाइल लेआउट।",
        type: "mobile",
      },
      {
        id: "parent-portal",
        src: "/images/real/parent-portal.png",
        alt: "विद्यालय अभिभावक पोर्टल—उपस्थिति, रिपोर्ट कार्ड और त्वरित लिंक",
        platform: "अभिभावक पोर्टल • वेब / मोबाइल",
        title: "अभिभावक पोर्टल और छात्र 360°",
        desc: "दैनिक उपस्थिति स्थिति, रिपोर्ट कार्ड, परीक्षा प्रवेश पत्र, गृहकार्य डायरी और UPI शुल्क भुगतान एक ही स्थान पर।",
        type: "desktop",
      },
      {
        id: "financial-growth",
        src: "/images/real/financial-growth.png",
        alt: "विद्यालय वित्तीय विकास और व्यय चार्ट—शुल्क आय बनाम वेतन और शुद्ध लाभ",
        platform: "वित्तीय विश्लेषण • डेस्कटॉप / वेब",
        title: "वित्तीय विकास और व्यय विश्लेषण",
        desc: "6 माह, 12 माह और चालू वित्त वर्ष में शुल्क आय बनाम वेतन, खर्च और शुद्ध लाभ मार्जिन चार्ट देखें।",
        type: "desktop",
      },
    ],
  },
} as const;

const BENTO_SPANS = [
  "lg:col-span-12",
  "lg:col-span-7",
  "lg:col-span-5",
  "lg:col-span-4",
  "lg:col-span-4",
  "lg:col-span-4",
] as const;

export function ScreenshotGallery() {
  const { locale } = useLocale();
  const copy = GALLERY_COPY[locale];
  const { stop, start } = useSmoothScroll();
  const [zoomed, setZoomed] = useState<{ src: string; alt: string; title: string } | null>(null);
  const gridRef = useRef<HTMLDivElement>(null);

  // Lock Lenis + body scroll and listen for Escape when lightbox is open
  useEffect(() => {
    if (!zoomed) {
      start();
      document.body.style.overflow = "";
      return;
    }

    stop();
    document.body.style.overflow = "hidden";
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === "Escape") setZoomed(null);
    };
    window.addEventListener("keydown", onKeyDown);
    return () => {
      window.removeEventListener("keydown", onKeyDown);
      document.body.style.overflow = "";
      start();
    };
  }, [zoomed, stop, start]);

  // Subtle staggered reveal + per-card parallax on desktop
  useEffect(() => {
    const grid = gridRef.current;
    if (!grid) return;

    const reduced = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const isCoarse = window.matchMedia("(pointer: coarse)").matches;
    if (reduced) return;

    const cards = grid.querySelectorAll<HTMLElement>("[data-bento-card]");
    const ctx = gsap.context(() => {
      gsap.fromTo(
        cards,
        { opacity: 0, y: 28 },
        {
          opacity: 1,
          y: 0,
          duration: 0.65,
          stagger: 0.08,
          ease: "power3.out",
          scrollTrigger: {
            trigger: grid,
            start: "top 82%",
            once: true,
          },
        }
      );

      if (!isCoarse) {
        cards.forEach((card, idx) => {
          if (idx === 0) return;
          const offset = idx % 2 === 0 ? -12 : 12;
          gsap.to(card, {
            y: offset,
            ease: "none",
            scrollTrigger: {
              trigger: card,
              start: "top bottom",
              end: "bottom top",
              scrub: 0.5,
            },
          });
        });
      }
    }, grid);

    return () => ctx.revert();
  }, []);

  return (
    <section className="relative border-b border-border bg-surface-warm/50 py-20 lg:py-28">
      <div className="mx-auto max-w-7xl px-4 sm:px-6 lg:px-8">
        <FadeInUp className="mx-auto max-w-2xl text-center">
          <span className="inline-flex items-center gap-1.5 rounded-full border border-primary/20 bg-white px-3.5 py-1 text-xs font-bold text-primary shadow-xs">
            {copy.badge}
          </span>
          <h2 className="mt-4 font-display text-3xl font-semibold tracking-tight text-foreground sm:text-4xl lg:text-5xl leading-[1.15]">
            {copy.title}
          </h2>
          <p className="mt-3 text-base leading-relaxed text-muted">{copy.subtitle}</p>
        </FadeInUp>

        <div ref={gridRef} className="mt-12 grid gap-6 lg:grid-cols-12">
          {copy.items.map((item, idx) => {
            const isMobile = item.type === "mobile";
            const isFeature = idx === 0;
            const spanClass = BENTO_SPANS[idx] ?? "lg:col-span-4";

            return (
              <div key={item.id} data-bento-card className={`${spanClass} will-change-transform`}>
                <TiltCard maxTilt={3.5} className="h-full rounded-3xl">
                  <div
                    className={`group flex h-full flex-col overflow-hidden rounded-3xl border border-border bg-white shadow-[var(--shadow-card)] transition-shadow duration-300 hover:border-primary/35 hover:shadow-[var(--shadow-elevated)] ${
                      isFeature ? "lg:grid lg:grid-cols-12" : ""
                    }`}
                  >
                    {/* Device Frame + Image */}
                    <div
                      className={`flex flex-col ${
                        isFeature ? "lg:col-span-8 lg:border-r lg:border-border" : ""
                      }`}
                    >
                      {/* Device Top Bar */}
                      <div className="flex items-center justify-between border-b border-border bg-slate-50/90 px-4 py-3">
                        <div className="flex items-center gap-2">
                          <span className="flex items-center gap-1" aria-hidden="true">
                            <span className="h-2 w-2 rounded-full bg-rose-400/80" />
                            <span className="h-2 w-2 rounded-full bg-amber-400/80" />
                            <span className="h-2 w-2 rounded-full bg-emerald-400/80" />
                          </span>
                          {isMobile ? (
                            <Smartphone className="ml-1 h-3.5 w-3.5 text-secondary" />
                          ) : (
                            <Monitor className="ml-1 h-3.5 w-3.5 text-primary" />
                          )}
                          <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500">
                            {item.platform}
                          </span>
                        </div>
                        <button
                          type="button"
                          onClick={() =>
                            setZoomed({ src: item.src, alt: item.alt, title: item.title })
                          }
                          className="inline-flex items-center gap-1.5 rounded-lg border border-border bg-white px-2.5 py-1 text-xs font-bold text-slate-700 transition-colors hover:border-primary/40 hover:bg-slate-50"
                        >
                          <Maximize2 className="h-3 w-3" />
                          {locale === "en" ? "Enlarge" : "बड़ा देखें"}
                        </button>
                      </div>

                      {/* Screenshot Viewport */}
                      <div
                        className={`relative w-full cursor-pointer overflow-hidden bg-slate-100 ${
                          isFeature
                            ? "aspect-[16/9]"
                            : isMobile
                            ? "aspect-[4/3] bg-gradient-to-b from-slate-100 to-slate-200/70"
                            : "aspect-[16/10]"
                        }`}
                        onClick={() =>
                          setZoomed({ src: item.src, alt: item.alt, title: item.title })
                        }
                      >
                        <Image
                          src={assetUrl(item.src)}
                          alt={item.alt}
                          fill
                          className={`transition-transform duration-500 ease-[cubic-bezier(0.16,1,0.3,1)] group-hover:scale-[1.03] ${
                            isMobile ? "object-contain p-3 drop-shadow-md" : "object-cover object-top"
                          }`}
                          sizes={
                            isFeature
                              ? "(max-width: 1024px) 100vw, 800px"
                              : "(max-width: 1024px) 100vw, 480px"
                          }
                        />
                      </div>
                    </div>

                    {/* Caption */}
                    <div
                      className={`flex flex-col justify-center bg-white px-6 py-5 ${
                        isFeature ? "lg:col-span-4 lg:p-8" : "mt-auto border-t border-border"
                      }`}
                    >
                      <h3
                        className={`font-extrabold text-foreground ${
                          isFeature ? "font-display text-2xl sm:text-3xl leading-tight" : "text-lg"
                        }`}
                      >
                        {item.title}
                      </h3>
                      <p className="mt-2 text-sm leading-relaxed text-muted">{item.desc}</p>
                    </div>
                  </div>
                </TiltCard>
              </div>
            );
          })}
        </div>
      </div>

      {/* Animated Lightbox Modal */}
      <AnimatePresence>
        {zoomed && (
          <motion.div
            initial={{ opacity: 0 }}
            animate={{ opacity: 1 }}
            exit={{ opacity: 0 }}
            transition={{ duration: 0.2 }}
            className="fixed inset-0 z-[80] flex items-center justify-center bg-ink-navy/85 p-4 backdrop-blur-md"
            onClick={() => setZoomed(null)}
            role="dialog"
            aria-modal="true"
            aria-label={zoomed.title}
          >
            <motion.div
              initial={{ opacity: 0, scale: 0.92, y: 16 }}
              animate={{ opacity: 1, scale: 1, y: 0 }}
              exit={{ opacity: 0, scale: 0.94, y: 12 }}
              transition={{ duration: 0.28, ease: [0.16, 1, 0.3, 1] }}
              className="relative max-h-[90vh] w-full max-w-5xl overflow-hidden rounded-3xl border border-white/15 bg-white shadow-2xl"
              onClick={(e) => e.stopPropagation()}
            >
              <div className="flex items-center justify-between border-b border-border bg-slate-50 px-5 py-3.5">
                <span className="text-sm font-bold text-foreground">{zoomed.title}</span>
                <button
                  type="button"
                  onClick={() => setZoomed(null)}
                  aria-label="Close preview"
                  className="inline-flex h-9 w-9 items-center justify-center rounded-lg text-slate-500 transition-colors hover:bg-slate-200/70 hover:text-foreground"
                >
                  <X className="h-5 w-5" />
                </button>
              </div>
              <div className="relative h-[78vh] w-full bg-slate-900">
                <Image
                  src={assetUrl(zoomed.src)}
                  alt={zoomed.alt}
                  fill
                  className="object-contain p-3"
                  sizes="100vw"
                />
              </div>
            </motion.div>
          </motion.div>
        )}
      </AnimatePresence>
    </section>
  );
}
