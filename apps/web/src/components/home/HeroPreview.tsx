"use client";

import React, { useEffect, useRef } from "react";
import Image from "next/image";
import gsap from "gsap";
import { ScrollTrigger } from "gsap/ScrollTrigger";
import { assetUrl } from "@/lib/assetUrl";

gsap.registerPlugin(ScrollTrigger);

export function HeroPreview() {
  const containerRef = useRef<HTMLDivElement>(null);
  const frameRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const container = containerRef.current;
    const frame = frameRef.current;
    if (!container || !frame) return;

    const reduced = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const isCoarse = window.matchMedia("(pointer: coarse)").matches;
    if (reduced) {
      gsap.set(frame, { opacity: 1, y: 0, rotateX: 0, scale: 1 });
      return;
    }

    const ctx = gsap.context(() => {
      // Initial entrance
      gsap.fromTo(
        frame,
        { opacity: 0, y: 34, rotateX: isCoarse ? 0 : 10, scale: 0.96 },
        {
          opacity: 1,
          y: 0,
          rotateX: isCoarse ? 0 : 6,
          scale: 1,
          duration: 0.9,
          delay: 0.2,
          ease: "power3.out",
        }
      );

      // Flatten 3D tilt & subtle parallax lift as user scrolls
      if (!isCoarse) {
        gsap.to(frame, {
          rotateX: 0,
          y: -18,
          ease: "none",
          scrollTrigger: {
            trigger: container,
            start: "top 85%",
            end: "center 35%",
            scrub: 0.6,
          },
        });
      }
    }, container);

    return () => ctx.revert();
  }, []);

  return (
    <div ref={containerRef} className="mx-auto mt-12 max-w-5xl [perspective:1400px]">
      <div
        ref={frameRef}
        className="relative overflow-hidden rounded-3xl border border-ink-navy/15 bg-ink-navy p-2 shadow-[0_32px_90px_-20px_rgba(11,19,43,0.35)] will-change-transform sm:p-2.5"
      >
        {/* Subtle top rim highlight */}
        <div
          aria-hidden="true"
          className="pointer-events-none absolute inset-x-10 top-0 h-px bg-gradient-to-r from-transparent via-amber-300/60 to-transparent"
        />

        {/* Browser Chrome Bar */}
        <div className="flex items-center justify-between rounded-t-2xl border-b border-white/10 bg-ink-navy-elevated px-4 py-2.5">
          <div className="flex items-center gap-1.5" aria-hidden="true">
            <span className="h-2.5 w-2.5 rounded-full bg-rose-400/90" />
            <span className="h-2.5 w-2.5 rounded-full bg-amber-400/90" />
            <span className="h-2.5 w-2.5 rounded-full bg-emerald-400/90" />
          </div>
          <span className="rounded-md border border-white/10 bg-white/5 px-3 py-0.5 text-[11px] font-semibold text-slate-300">
            app.vidyalaya.school • Principal Command Center
          </span>
          <span className="inline-flex items-center gap-1.5 text-[11px] font-bold text-emerald-400">
            <span className="relative flex h-2 w-2" aria-hidden="true">
              <span className="absolute inline-flex h-full w-full animate-ping rounded-full bg-emerald-400 opacity-75" />
              <span className="relative inline-flex h-2 w-2 rounded-full bg-emerald-400" />
            </span>
            Live
          </span>
        </div>

        <div className="relative aspect-[16/9] w-full overflow-hidden rounded-b-2xl bg-slate-900">
          <Image
            src={assetUrl("/images/real/principal-dashboard.png")}
            alt="Vidyalaya Principal Command Center live screenshot"
            fill
            priority
            className="object-cover object-top"
            sizes="(max-width: 1280px) 100vw, 1024px"
          />
        </div>
      </div>
    </div>
  );
}
