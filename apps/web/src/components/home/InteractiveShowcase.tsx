"use client";

import React, { useEffect, useRef, useState } from "react";
import { motion, AnimatePresence } from "motion/react";
import gsap from "gsap";
import { ScrollTrigger } from "gsap/ScrollTrigger";
import {
  WifiOff,
  CheckCircle2,
  AlertTriangle,
  ShieldCheck,
  FileText,
  Smartphone,
  Monitor,
  Clock,
  Users,
} from "lucide-react";
import { useLocale } from "@/lib/i18n/LocaleContext";
import { dictionary } from "@/lib/i18n/dictionary";
import { useSmoothScroll } from "@/components/motion/SmoothScroll";

gsap.registerPlugin(ScrollTrigger);

type TabKey = "attendance" | "compliance" | "parent";
type AttendanceState = "P" | "A" | "L";

const TAB_ORDER: TabKey[] = ["attendance", "compliance", "parent"];

const INITIAL_ROSTER: { roll: string; name: string; status: AttendanceState }[] = [
  { roll: "01", name: "Aarav Sharma", status: "P" },
  { roll: "02", name: "Ananya Verma", status: "P" },
  { roll: "03", name: "Kabir Patel", status: "A" },
  { roll: "04", name: "Diya Nair", status: "P" },
  { roll: "05", name: "Rohan Gupta", status: "L" },
  { roll: "06", name: "Meera Iyer", status: "P" },
];

export function InteractiveShowcase() {
  const { locale } = useLocale();
  const t = dictionary[locale];
  const { scrollTo } = useSmoothScroll();
  const [activeTab, setActiveTab] = useState<TabKey>("attendance");
  const [roster, setRoster] = useState(INITIAL_ROSTER);
  const [selectedChild, setSelectedChild] = useState<"aarav" | "ananya">("aarav");

  const pinSectionRef = useRef<HTMLDivElement>(null);
  const triggerRef = useRef<ScrollTrigger | null>(null);
  const progressBarRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const el = pinSectionRef.current;
    if (!el) return;

    const reduced = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const isCoarse = window.matchMedia("(pointer: coarse)").matches;

    if (reduced || isCoarse) return;

    const mm = gsap.matchMedia();
    mm.add("(min-width: 1024px)", () => {
      const st = ScrollTrigger.create({
        trigger: el,
        start: "top 88px",
        end: "+=1100",
        pin: true,
        pinSpacing: true,
        scrub: 0.4,
        onUpdate: (self) => {
          const p = self.progress;
          if (progressBarRef.current) {
            progressBarRef.current.style.transform = `scaleX(${p})`;
          }
          const nextTab: TabKey =
            p < 0.34 ? "attendance" : p < 0.68 ? "compliance" : "parent";
          setActiveTab((prev) => (prev === nextTab ? prev : nextTab));
        },
      });
      triggerRef.current = st;
      return () => {
        st.kill();
        triggerRef.current = null;
      };
    });

    return () => {
      mm.revert();
    };
  }, []);

  const handleTabClick = (key: TabKey) => {
    setActiveTab(key);
    const st = triggerRef.current;
    if (st && st.isActive) {
      const idx = TAB_ORDER.indexOf(key);
      const targetProgress = idx === 0 ? 0.12 : idx === 1 ? 0.5 : 0.85;
      const targetY = st.start + (st.end - st.start) * targetProgress;
      scrollTo(targetY);
    }
  };

  const cycleStatus = (index: number) => {
    setRoster((prev) =>
      prev.map((student, i) => {
        if (i !== index) return student;
        const next: AttendanceState =
          student.status === "P" ? "A" : student.status === "A" ? "L" : "P";
        return { ...student, status: next };
      })
    );
  };

  const absentCount = roster.filter((s) => s.status === "A").length;
  const lateCount = roster.filter((s) => s.status === "L").length;
  const presentCount = 40 - absentCount - lateCount;

  const tabs: { key: TabKey; label: string; icon: React.ReactNode }[] = [
    { key: "attendance", label: t.showcase.tabs.attendance.label, icon: <Smartphone className="h-4 w-4" /> },
    { key: "compliance", label: t.showcase.tabs.compliance.label, icon: <Monitor className="h-4 w-4" /> },
    { key: "parent", label: t.showcase.tabs.parent.label, icon: <FileText className="h-4 w-4" /> },
  ];

  const activeCopy = t.showcase.tabs[activeTab];

  return (
    <div ref={pinSectionRef} id="how-it-works" className="mx-auto max-w-6xl">
      {/* Tab Switcher with sliding layoutId pill */}
      <div className="flex flex-wrap justify-center gap-2.5" role="tablist" aria-label={t.showcase.heading}>
        {tabs.map((tab) => {
          const isActive = activeTab === tab.key;
          return (
            <button
              key={tab.key}
              type="button"
              role="tab"
              aria-selected={isActive}
              onClick={() => handleTabClick(tab.key)}
              className={`relative inline-flex min-h-[44px] items-center gap-2 rounded-xl px-4 py-2.5 text-sm font-semibold transition-colors ${
                isActive
                  ? "text-white"
                  : "border border-white/15 bg-white/5 text-slate-300 hover:border-secondary/50 hover:text-white"
              }`}
            >
              {isActive && (
                <motion.span
                  layoutId="showcase-tab-pill"
                  transition={{ type: "spring", stiffness: 360, damping: 30 }}
                  className="absolute inset-0 rounded-xl bg-secondary shadow-[0_8px_24px_-6px_rgba(224,109,27,0.55)]"
                />
              )}
              <span className="relative z-10 flex items-center gap-2">
                {tab.icon}
                {tab.label}
              </span>
            </button>
          );
        })}
      </div>

      {/* Main Glass Preview Card */}
      <div className="glass-dark relative mt-6 overflow-hidden rounded-3xl">
        {/* Subtle Scroll Scrub Progress Line (Desktop) */}
        <div className="hidden h-0.5 w-full bg-white/10 lg:block" aria-hidden="true">
          <div
            ref={progressBarRef}
            className="h-full w-full origin-left scale-x-0 bg-gradient-to-r from-secondary via-amber-400 to-emerald-400 will-change-transform"
          />
        </div>

        <div className="grid items-center gap-8 p-6 sm:p-10 lg:grid-cols-12">
          {/* Left Explanation */}
          <div className="lg:col-span-5">
            <AnimatePresence mode="wait">
              <motion.div
                key={`copy-${activeTab}`}
                initial={{ opacity: 0, y: 12 }}
                animate={{ opacity: 1, y: 0 }}
                exit={{ opacity: 0, y: -12 }}
                transition={{ duration: 0.25, ease: [0.16, 1, 0.3, 1] }}
              >
                <span className="inline-flex items-center gap-1.5 rounded-full border border-secondary/40 bg-secondary/15 px-3 py-1 text-xs font-bold text-amber-300">
                  {activeCopy.badge}
                </span>
                <h3 className="mt-4 font-display text-2xl font-semibold tracking-tight text-white sm:text-3xl leading-snug">
                  {activeCopy.title}
                </h3>
                <p className="mt-3 text-base leading-relaxed text-slate-300">
                  {activeCopy.description}
                </p>

                {activeTab === "attendance" && (
                  <p className="mt-4 text-xs font-semibold text-amber-300">
                    {locale === "en"
                      ? "Tip: Tap any student card on the right to test 2-tap exception marking."
                      : "सुझाव: 2-टैप हाज़िरी आज़माने के लिए दाईं ओर किसी भी छात्र कार्ड पर टैप करें।"}
                  </p>
                )}
              </motion.div>
            </AnimatePresence>
          </div>

          {/* Right Interactive Mockup in Glass Device Frame */}
          <div className="lg:col-span-7">
            <AnimatePresence mode="wait">
              {activeTab === "attendance" && (
                <motion.div
                  key="attendance"
                  initial={{ opacity: 0, y: 14, scale: 0.98 }}
                  animate={{ opacity: 1, y: 0, scale: 1 }}
                  exit={{ opacity: 0, y: -12, scale: 0.98 }}
                  transition={{ duration: 0.26, ease: [0.16, 1, 0.3, 1] }}
                  className="mx-auto max-w-md rounded-3xl border border-white/15 bg-slate-950/60 p-4 shadow-2xl"
                >
                  {/* App Header */}
                  <div className="flex items-center justify-between rounded-2xl bg-primary px-4 py-3 text-white">
                    <div>
                      <div className="text-xs font-medium text-blue-200">Class 8-A • Roll Call</div>
                      <div className="text-sm font-bold">
                        {presentCount} P • {absentCount} A • {lateCount} L
                      </div>
                    </div>
                    <span className="inline-flex items-center gap-1 rounded-full border border-rose-300/30 bg-rose-500/20 px-2.5 py-1 text-[11px] font-bold text-rose-100">
                      <WifiOff className="h-3 w-3" />
                      Offline Queue
                    </span>
                  </div>

                  {/* Student Tiles */}
                  <div className="mt-3 grid grid-cols-1 gap-2 sm:grid-cols-2">
                    {roster.map((student, idx) => {
                      const badgeStyle =
                        student.status === "P"
                          ? "bg-emerald-100 text-emerald-800 border-emerald-200"
                          : student.status === "A"
                          ? "bg-rose-100 text-rose-800 border-rose-200"
                          : "bg-amber-100 text-amber-800 border-amber-200";
                      const label =
                        student.status === "P"
                          ? "Present"
                          : student.status === "A"
                          ? "Absent"
                          : "Late";

                      return (
                        <button
                          key={student.roll}
                          type="button"
                          onClick={() => cycleStatus(idx)}
                          className="flex items-center justify-between rounded-xl border border-white/10 bg-white px-3 py-2.5 text-left transition-all hover:border-secondary/60 hover:shadow-md active:scale-[0.98]"
                        >
                          <div>
                            <div className="text-[11px] font-bold text-slate-400">
                              Roll #{student.roll}
                            </div>
                            <div className="text-sm font-semibold text-foreground">
                              {student.name}
                            </div>
                          </div>
                          <span
                            className={`rounded-lg border px-2 py-1 text-xs font-bold ${badgeStyle}`}
                          >
                            {label}
                          </span>
                        </button>
                      );
                    })}
                  </div>

                  <div className="mt-3 flex items-center justify-between rounded-xl border border-emerald-400/30 bg-emerald-500/15 px-3.5 py-2 text-xs font-semibold text-emerald-200">
                    <span className="inline-flex items-center gap-1.5">
                      <CheckCircle2 className="h-4 w-4 text-emerald-400" />
                      Saved with UUIDv7 op_id • Syncs automatically
                    </span>
                    <span className="font-bold text-emerald-300">42s</span>
                  </div>
                </motion.div>
              )}

              {activeTab === "compliance" && (
                <motion.div
                  key="compliance"
                  initial={{ opacity: 0, y: 14, scale: 0.98 }}
                  animate={{ opacity: 1, y: 0, scale: 1 }}
                  exit={{ opacity: 0, y: -12, scale: 0.98 }}
                  transition={{ duration: 0.26, ease: [0.16, 1, 0.3, 1] }}
                  className="rounded-3xl border border-white/15 bg-slate-950/60 p-4 shadow-2xl"
                >
                  <div className="flex flex-wrap items-center justify-between gap-2 rounded-2xl bg-primary-dark px-4 py-3 text-white">
                    <div className="flex items-center gap-2">
                      <Clock className="h-4 w-4 text-secondary-light" />
                      <span className="text-sm font-bold">11:00 AM Cut-Off Monitor</span>
                    </div>
                    <span className="rounded-full bg-emerald-500/20 px-2.5 py-0.5 text-xs font-bold text-emerald-200">
                      24 / 26 Classes Submitted
                    </span>
                  </div>

                  <div className="mt-3 space-y-2.5">
                    {[
                      {
                        name: "Raghavendra K. • Class 10-B",
                        pct: 68,
                        status: "Below 75% CBSE Limit",
                        tone: "bg-rose-500",
                        badge: "bg-rose-100 text-rose-800",
                      },
                      {
                        name: "Sneha Joshi • Class 12-A",
                        pct: 73,
                        status: "Borderline (Warning)",
                        tone: "bg-amber-500",
                        badge: "bg-amber-100 text-amber-800",
                      },
                      {
                        name: "Class 9-A • Overall Average",
                        pct: 92,
                        status: "Compliant",
                        tone: "bg-emerald-500",
                        badge: "bg-emerald-100 text-emerald-800",
                      },
                    ].map((row) => (
                      <div
                        key={row.name}
                        className="rounded-xl border border-white/10 bg-white p-3.5"
                      >
                        <div className="flex items-center justify-between gap-2">
                          <span className="text-sm font-bold text-foreground">{row.name}</span>
                          <span className={`rounded-md px-2 py-0.5 text-xs font-bold ${row.badge}`}>
                            {row.pct}% • {row.status}
                          </span>
                        </div>
                        <div className="mt-2 h-2 w-full overflow-hidden rounded-full bg-slate-100">
                          <div
                            className={`h-full rounded-full ${row.tone}`}
                            style={{ width: `${row.pct}%` }}
                          />
                        </div>
                      </div>
                    ))}
                  </div>

                  <div className="mt-3 flex items-center justify-between rounded-xl border border-amber-400/30 bg-amber-500/15 px-3.5 py-2 text-xs font-semibold text-amber-200">
                    <span className="inline-flex items-center gap-1.5">
                      <AlertTriangle className="h-4 w-4 text-amber-300" />
                      Auto-drafted warning notices ready for Principal sign-off
                    </span>
                  </div>
                </motion.div>
              )}

              {activeTab === "parent" && (
                <motion.div
                  key="parent"
                  initial={{ opacity: 0, y: 14, scale: 0.98 }}
                  animate={{ opacity: 1, y: 0, scale: 1 }}
                  exit={{ opacity: 0, y: -12, scale: 0.98 }}
                  transition={{ duration: 0.26, ease: [0.16, 1, 0.3, 1] }}
                  className="mx-auto max-w-md rounded-3xl border border-white/15 bg-slate-950/60 p-4 shadow-2xl"
                >
                  {/* Sibling Switcher */}
                  <div className="flex items-center justify-between rounded-xl border border-border bg-white p-2">
                    <span className="inline-flex items-center gap-1.5 pl-2 text-xs font-bold text-slate-500">
                      <Users className="h-3.5 w-3.5 text-primary" />
                      Siblings
                    </span>
                    <div className="flex gap-1.5">
                      <button
                        type="button"
                        onClick={() => setSelectedChild("aarav")}
                        className={`rounded-lg px-3 py-1.5 text-xs font-bold transition-colors ${
                          selectedChild === "aarav"
                            ? "bg-primary text-white"
                            : "bg-slate-100 text-slate-600"
                        }`}
                      >
                        Aarav (10-A)
                      </button>
                      <button
                        type="button"
                        onClick={() => setSelectedChild("ananya")}
                        className={`rounded-lg px-3 py-1.5 text-xs font-bold transition-colors ${
                          selectedChild === "ananya"
                            ? "bg-primary text-white"
                            : "bg-slate-100 text-slate-600"
                        }`}
                      >
                        Ananya (6-B)
                      </button>
                    </div>
                  </div>

                  {/* QuestPDF Card */}
                  <div className="mt-3 rounded-xl border border-border bg-white p-4 shadow-sm">
                    <div className="flex items-start justify-between border-b border-border pb-3">
                      <div>
                        <div className="text-xs font-bold uppercase tracking-wider text-secondary">
                          प्रगति पत्र • CBSE Report Card
                        </div>
                        <div className="mt-0.5 text-base font-extrabold text-foreground">
                          {selectedChild === "aarav"
                            ? "Aarav Sharma • Class 10-A"
                            : "Ananya Sharma • Class 6-B"}
                        </div>
                      </div>
                      <span className="inline-flex items-center gap-1 rounded-full border border-emerald-200 bg-emerald-50 px-2.5 py-1 text-xs font-bold text-emerald-700">
                        <ShieldCheck className="h-3.5 w-3.5" />
                        Verified PDF
                      </span>
                    </div>

                    <div className="mt-3 grid grid-cols-3 gap-2 text-center">
                      <div className="rounded-lg bg-slate-50 p-2.5">
                        <div className="text-[11px] font-semibold text-slate-500">Mathematics</div>
                        <div className="text-sm font-extrabold text-primary">
                          {selectedChild === "aarav" ? "94 / A1" : "91 / A1"}
                        </div>
                      </div>
                      <div className="rounded-lg bg-slate-50 p-2.5">
                        <div className="text-[11px] font-semibold text-slate-500">Science</div>
                        <div className="text-sm font-extrabold text-primary">
                          {selectedChild === "aarav" ? "89 / A2" : "95 / A1"}
                        </div>
                      </div>
                      <div className="rounded-lg bg-slate-50 p-2.5">
                        <div className="text-[11px] font-semibold text-slate-500">Attendance</div>
                        <div className="text-sm font-extrabold text-emerald-700">
                          {selectedChild === "aarav" ? "96%" : "98%"}
                        </div>
                      </div>
                    </div>
                  </div>
                </motion.div>
              )}
            </AnimatePresence>
          </div>
        </div>
      </div>
    </div>
  );
}
