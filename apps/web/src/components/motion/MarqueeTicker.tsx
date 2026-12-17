"use client";

import React, { useEffect, useRef } from "react";
import gsap from "gsap";
import { ScrollTrigger } from "gsap/ScrollTrigger";

gsap.registerPlugin(ScrollTrigger);

export function MarqueeTicker({ items }: { items: readonly string[] }) {
  const containerRef = useRef<HTMLDivElement>(null);
  const trackRef = useRef<HTMLDivElement>(null);
  const tweenRef = useRef<gsap.core.Tween | null>(null);
  const doubled = [...items, ...items, ...items];

  useEffect(() => {
    const container = containerRef.current;
    const track = trackRef.current;
    if (!container || !track) return;

    const reduced = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    if (reduced) return;

    let direction = 1;
    let resetTimer: number | undefined;

    const ctx = gsap.context(() => {
      const tween = gsap.to(track, {
        xPercent: -33.3333,
        duration: 24,
        ease: "none",
        repeat: -1,
      });
      tweenRef.current = tween;

      // Pause when off-screen for mobile battery & performance
      ScrollTrigger.create({
        trigger: container,
        start: "top bottom",
        end: "bottom top",
        onEnter: () => tween.play(),
        onLeave: () => tween.pause(),
        onEnterBack: () => tween.play(),
        onLeaveBack: () => tween.pause(),
      });

      // Scroll-velocity reactive speed & direction
      ScrollTrigger.create({
        onUpdate: (self) => {
          const velocity = self.getVelocity();
          if (Math.abs(velocity) < 30) return;
          direction = velocity >= 0 ? 1 : -1;
          const speedBoost = Math.min(Math.abs(velocity) / 450, 3.2);
          tween.timeScale(direction * (1 + speedBoost));

          window.clearTimeout(resetTimer);
          resetTimer = window.setTimeout(() => {
            gsap.to(tween, { timeScale: direction, duration: 0.6, ease: "power2.out" });
          }, 180);
        },
      });
    }, container);

    return () => {
      window.clearTimeout(resetTimer);
      ctx.revert();
      tweenRef.current = null;
    };
  }, [items]);

  return (
    <div
      ref={containerRef}
      onMouseEnter={() => tweenRef.current?.pause()}
      onMouseLeave={() => tweenRef.current?.play()}
      className="relative overflow-hidden border-y border-white/10 bg-ink-navy py-4 text-white"
    >
      <div className="pointer-events-none absolute inset-y-0 left-0 z-10 w-20 bg-gradient-to-r from-ink-navy to-transparent" />
      <div className="pointer-events-none absolute inset-y-0 right-0 z-10 w-20 bg-gradient-to-l from-ink-navy to-transparent" />

      <div ref={trackRef} className="flex w-max items-center gap-10 will-change-transform">
        {doubled.map((item, idx) => (
          <div
            key={`${item}-${idx}`}
            className="flex items-center gap-3.5 whitespace-nowrap text-xs font-bold uppercase tracking-[0.16em] text-slate-200"
          >
            <span
              aria-hidden="true"
              className="h-1.5 w-1.5 rounded-full bg-secondary shadow-[0_0_8px_rgba(224,109,27,0.8)]"
            />
            <span>{item}</span>
          </div>
        ))}
      </div>
    </div>
  );
}
