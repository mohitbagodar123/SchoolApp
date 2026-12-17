"use client";

import React, { useEffect, useRef, useState } from "react";
import gsap from "gsap";
import { ScrollTrigger } from "gsap/ScrollTrigger";
import { CheckCircle2, Clock, ShieldAlert, TrendingUp } from "lucide-react";
import { FadeInUp } from "@/components/motion/Reveal";
import { SpotlightCard } from "@/components/motion/SpotlightCard";

gsap.registerPlugin(ScrollTrigger);

interface RealityItem {
  readonly problem: string;
  readonly pain: string;
  readonly solution: string;
}

export function ProblemsStorySection({
  badge,
  title,
  subtitle,
  items,
}: {
  badge: string;
  title: string;
  subtitle: string;
  items: readonly RealityItem[];
}) {
  const containerRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const el = containerRef.current;
    if (!el) return;

    const reduced = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    if (reduced) return;

    const chips = el.querySelectorAll<HTMLElement>("[data-solution-wipe]");
    const ctx = gsap.context(() => {
      chips.forEach((chip) => {
        gsap.fromTo(
          chip,
          { clipPath: "inset(0 100% 0 0)", opacity: 0.4 },
          {
            clipPath: "inset(0 0% 0 0)",
            opacity: 1,
            duration: 0.75,
            ease: "power3.out",
            scrollTrigger: {
              trigger: chip,
              start: "top 86%",
              once: true,
            },
          }
        );
      });
    }, el);

    return () => ctx.revert();
  }, [items]);

  return (
    <section className="mx-auto max-w-7xl px-4 py-20 sm:px-6 lg:px-8 lg:py-28">
      <div className="grid gap-12 lg:grid-cols-12 lg:items-start">
        {/* Sticky Editorial Header on Desktop */}
        <FadeInUp className="lg:sticky lg:top-28 lg:col-span-5">
          <span className="inline-flex items-center gap-1.5 rounded-full border border-rose-200 bg-rose-50 px-3.5 py-1 text-xs font-bold text-error">
            <ShieldAlert className="h-3.5 w-3.5" />
            {badge}
          </span>
          <h2 className="mt-4 font-display text-3xl font-semibold tracking-tight text-foreground sm:text-4xl lg:text-[2.75rem] leading-[1.15]">
            {title}
          </h2>
          <p className="mt-4 text-base leading-relaxed text-muted">{subtitle}</p>
        </FadeInUp>

        {/* Stacked Problem -> Solution Cards */}
        <div ref={containerRef} className="space-y-5 lg:col-span-7">
          {items.map((item, idx) => (
            <div
              key={item.problem}
              className="lg:sticky rounded-3xl border border-border bg-white p-6 shadow-[var(--shadow-card)] transition-shadow hover:shadow-[var(--shadow-elevated)] sm:p-8"
              style={{ top: `calc(6.5rem + ${idx * 18}px)` }}
            >
              <div className="flex items-start justify-between gap-4">
                <h3 className="text-lg font-extrabold text-foreground sm:text-xl">
                  {item.problem}
                </h3>
                <span
                  aria-hidden="true"
                  className="shrink-0 font-display text-xs font-bold text-slate-400"
                >
                  0{idx + 1}
                </span>
              </div>
              <p className="mt-2.5 text-sm leading-relaxed text-muted sm:text-base">
                {item.pain}
              </p>

              <div
                data-solution-wipe
                className="mt-5 flex items-start gap-2.5 rounded-2xl border border-emerald-200 bg-emerald-50/90 p-4 text-sm font-semibold text-emerald-950"
              >
                <CheckCircle2 className="mt-0.5 h-4 w-4 shrink-0 text-emerald-600" />
                <span>{item.solution}</span>
              </div>
            </div>
          ))}
        </div>
      </div>
    </section>
  );
}

interface PillarCard {
  readonly role: string;
  readonly headline: string;
  readonly points: readonly string[];
}

const ROLE_THEMES = [
  {
    border: "border-t-primary",
    iconBg: "bg-blue-50 border-blue-200",
    roleText: "text-primary",
    checkColor: "text-primary",
    spotlight: "rgba(30, 58, 138, 0.08)",
  },
  {
    border: "border-t-secondary",
    iconBg: "bg-amber-50 border-amber-200",
    roleText: "text-secondary",
    checkColor: "text-secondary",
    spotlight: "rgba(224, 109, 27, 0.10)",
  },
  {
    border: "border-t-emerald-600",
    iconBg: "bg-emerald-50 border-emerald-200",
    roleText: "text-emerald-700",
    checkColor: "text-emerald-600",
    spotlight: "rgba(5, 150, 105, 0.09)",
  },
] as const;

export function RolesSection({
  badge,
  title,
  cards,
  icons,
}: {
  badge: string;
  title: string;
  cards: readonly PillarCard[];
  icons: React.ReactNode[];
}) {
  const gridRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const el = gridRef.current;
    if (!el) return;

    const reduced = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    if (reduced) return;

    const ctx = gsap.context(() => {
      const cardEls = el.querySelectorAll<HTMLElement>("[data-role-card]");
      cardEls.forEach((card) => {
        const ticks = card.querySelectorAll<HTMLElement>("[data-role-tick]");
        gsap.fromTo(
          ticks,
          { opacity: 0, x: -10 },
          {
            opacity: 1,
            x: 0,
            duration: 0.45,
            stagger: 0.09,
            ease: "power2.out",
            scrollTrigger: {
              trigger: card,
              start: "top 82%",
              once: true,
            },
          }
        );
      });
    }, el);

    return () => ctx.revert();
  }, [cards]);

  return (
    <section className="border-y border-border bg-white py-20 lg:py-28">
      <div className="mx-auto max-w-7xl px-4 sm:px-6 lg:px-8">
        <FadeInUp className="mx-auto max-w-2xl text-center">
          <span className="inline-flex items-center gap-1.5 rounded-full border border-blue-200 bg-blue-50 px-3.5 py-1 text-xs font-bold text-primary">
            {badge}
          </span>
          <h2 className="mt-4 font-display text-3xl font-semibold tracking-tight text-foreground sm:text-4xl lg:text-5xl leading-[1.15]">
            {title}
          </h2>
        </FadeInUp>

        <div ref={gridRef} className="mt-14 grid gap-6 lg:grid-cols-3">
          {cards.map((card, index) => {
            const theme = ROLE_THEMES[index % ROLE_THEMES.length];
            return (
              <SpotlightCard
                key={card.role}
                data-role-card
                spotlightColor={theme.spotlight}
                className={`flex flex-col rounded-3xl border border-border border-t-4 ${theme.border} bg-background/70 p-7 shadow-[var(--shadow-card)] transition-transform duration-300 hover:-translate-y-1`}
              >
                <div
                  className={`flex h-12 w-12 items-center justify-center rounded-2xl border shadow-xs ${theme.iconBg}`}
                >
                  {icons[index]}
                </div>
                <div
                  className={`mt-5 text-xs font-bold uppercase tracking-[0.14em] ${theme.roleText}`}
                >
                  {card.role}
                </div>
                <h3 className="mt-2 font-display text-xl font-semibold text-foreground sm:text-2xl leading-snug">
                  {card.headline}
                </h3>
                <ul className="mt-6 space-y-3.5">
                  {card.points.map((pt) => (
                    <li
                      key={pt}
                      data-role-tick
                      className="flex items-start gap-2.5 text-sm leading-relaxed text-muted"
                    >
                      <CheckCircle2
                        className={`mt-0.5 h-4 w-4 shrink-0 ${theme.checkColor}`}
                      />
                      <span>{pt}</span>
                    </li>
                  ))}
                </ul>
              </SpotlightCard>
            );
          })}
        </div>
      </div>
    </section>
  );
}

interface OnboardingStep {
  readonly step: string;
  readonly title: string;
  readonly desc: string;
}

export function MigrationTimelineSection({
  badge,
  title,
  steps,
}: {
  badge: string;
  title: string;
  steps: readonly OnboardingStep[];
}) {
  const sectionRef = useRef<HTMLDivElement>(null);
  const pathRef = useRef<SVGLineElement>(null);

  useEffect(() => {
    const section = sectionRef.current;
    const line = pathRef.current;
    if (!section || !line) return;

    const reduced = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    if (reduced) {
      gsap.set(line, { strokeDashoffset: 0 });
      return;
    }

    const ctx = gsap.context(() => {
      const length = line.getTotalLength();
      gsap.set(line, { strokeDasharray: length, strokeDashoffset: length });

      gsap.to(line, {
        strokeDashoffset: 0,
        ease: "none",
        scrollTrigger: {
          trigger: section,
          start: "top 75%",
          end: "bottom 65%",
          scrub: 0.5,
        },
      });
    }, section);

    return () => ctx.revert();
  }, [steps]);

  return (
    <section className="mx-auto max-w-5xl px-4 py-20 sm:px-6 lg:px-8 lg:py-28">
      <FadeInUp className="mx-auto max-w-2xl text-center">
        <span className="inline-flex items-center gap-1.5 rounded-full border border-amber-200 bg-amber-50 px-3.5 py-1 text-xs font-bold text-secondary">
          <Clock className="h-3.5 w-3.5" />
          {badge}
        </span>
        <h2 className="mt-4 font-display text-3xl font-semibold tracking-tight text-foreground sm:text-4xl lg:text-5xl leading-[1.15]">
          {title}
        </h2>
      </FadeInUp>

      <div ref={sectionRef} className="relative mt-14">
        {/* Vertical Drawing SVG Line */}
        <svg
          aria-hidden="true"
          className="pointer-events-none absolute left-6 top-4 bottom-4 h-[calc(100%-2rem)] w-1 sm:left-10"
          preserveAspectRatio="none"
        >
          <line
            x1="2"
            y1="0"
            x2="2"
            y2="100%"
            stroke="rgba(30, 58, 138, 0.14)"
            strokeWidth="2"
          />
          <line
            ref={pathRef}
            x1="2"
            y1="0"
            x2="2"
            y2="100%"
            stroke="#E06D1B"
            strokeWidth="2.5"
            strokeLinecap="round"
          />
        </svg>

        <div className="space-y-8">
          {steps.map((s) => (
            <div
              key={s.step}
              className="relative flex items-start gap-6 pl-14 sm:gap-10 sm:pl-24"
            >
              {/* Timeline Node */}
              <div
                aria-hidden="true"
                className="absolute left-3.5 top-6 flex h-5 w-5 items-center justify-center rounded-full border-2 border-secondary bg-background shadow-xs sm:left-[1.9rem]"
              >
                <span className="h-2 w-2 rounded-full bg-secondary" />
              </div>

              <div className="flex-1 rounded-3xl border border-border bg-white p-6 shadow-[var(--shadow-card)] sm:p-8">
                <div className="flex flex-col gap-2 sm:flex-row sm:items-baseline sm:gap-6">
                  <span className="font-display text-4xl font-bold text-primary/20 sm:text-5xl">
                    {s.step}
                  </span>
                  <div>
                    <h3 className="text-lg font-extrabold text-foreground sm:text-xl">
                      {s.title}
                    </h3>
                    <p className="mt-2 text-sm leading-relaxed text-muted sm:text-base">
                      {s.desc}
                    </p>
                  </div>
                </div>
              </div>
            </div>
          ))}
        </div>
      </div>
    </section>
  );
}

interface RoiStat {
  readonly value: string;
  readonly label: string;
}

export function RoiSpotlightSection({
  title,
  subtitle,
  stats,
}: {
  title: string;
  subtitle: string;
  stats: readonly RoiStat[];
}) {
  const sectionRef = useRef<HTMLElement>(null);
  const [cursor, setCursor] = useState({ x: 50, y: 50, active: false });

  const handleMouseMove = (e: React.MouseEvent<HTMLElement>) => {
    const el = sectionRef.current;
    if (!el) return;
    if (window.matchMedia("(pointer: coarse)").matches) return;
    const rect = el.getBoundingClientRect();
    setCursor({
      x: ((e.clientX - rect.left) / rect.width) * 100,
      y: ((e.clientY - rect.top) / rect.height) * 100,
      active: true,
    });
  };

  return (
    <section
      ref={sectionRef}
      onMouseMove={handleMouseMove}
      onMouseLeave={() => setCursor((prev) => ({ ...prev, active: false }))}
      className="relative overflow-hidden bg-ink-navy py-20 text-white lg:py-28"
    >
      {/* Cursor-following gradient glow */}
      <div
        aria-hidden="true"
        className="pointer-events-none absolute inset-0 transition-opacity duration-500"
        style={{
          opacity: cursor.active ? 1 : 0.45,
          background: `radial-gradient(640px circle at ${cursor.x}% ${cursor.y}%, rgba(224, 109, 27, 0.16), rgba(30, 58, 138, 0.12) 45%, transparent 72%)`,
        }}
      />

      <div className="relative mx-auto max-w-7xl px-4 sm:px-6 lg:px-8">
        <FadeInUp className="mx-auto max-w-2xl text-center">
          <div className="inline-flex items-center gap-1.5 rounded-full border border-white/15 bg-white/10 px-3.5 py-1 text-xs font-bold text-amber-300">
            <TrendingUp className="h-3.5 w-3.5" />
            ROI
          </div>
          <h2 className="mt-4 font-display text-3xl font-semibold sm:text-4xl lg:text-5xl leading-[1.15]">
            {title}
          </h2>
          <p className="mt-3 text-sm text-blue-100/85 sm:text-base">{subtitle}</p>
        </FadeInUp>

        <div className="mt-14 grid grid-cols-2 gap-5 lg:grid-cols-4">
          {stats.map((st, idx) => (
            <FadeInUp key={st.label} delay={idx * 0.06}>
              <div className="glass-dark flex h-full flex-col justify-between rounded-3xl p-6 text-center transition-transform duration-300 hover:-translate-y-1 sm:p-8">
                <div className="font-display text-[clamp(2.25rem,4vw,3.5rem)] font-bold leading-none tracking-tight text-amber-300">
                  {st.value}
                </div>
                <div className="mt-4 text-xs font-medium leading-relaxed text-slate-300 sm:text-sm">
                  {st.label}
                </div>
              </div>
            </FadeInUp>
          ))}
        </div>
      </div>
    </section>
  );
}
