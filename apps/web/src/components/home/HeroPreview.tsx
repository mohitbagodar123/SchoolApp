"use client";

import React, { useRef } from "react";
import Image from "next/image";
import { motion, useScroll, useTransform } from "motion/react";
import { assetUrl } from "@/lib/assetUrl";

export function HeroPreview() {
  const containerRef = useRef<HTMLDivElement>(null);
  const { scrollYProgress } = useScroll({
    target: containerRef,
    offset: ["start end", "center center"],
  });

  const scale = useTransform(scrollYProgress, [0, 1], [0.93, 1]);
  const rotateX = useTransform(scrollYProgress, [0, 1], [8, 0]);

  return (
    <div ref={containerRef} className="mx-auto mt-12 max-w-5xl [perspective:1200px]">
      <motion.div
        style={{ scale, rotateX }}
        initial={{ opacity: 0, y: 24 }}
        animate={{ opacity: 1, y: 0 }}
        transition={{ duration: 0.55, delay: 0.15, ease: [0.22, 1, 0.36, 1] }}
        className="relative overflow-hidden rounded-3xl border border-blue-200/80 bg-white p-2 shadow-2xl shadow-primary/15"
      >
        {/* Browser Chrome Bar */}
        <div className="flex items-center justify-between rounded-t-2xl border-b border-border bg-slate-50 px-4 py-2.5">
          <div className="flex items-center gap-1.5">
            <span className="h-2.5 w-2.5 rounded-full bg-rose-400" />
            <span className="h-2.5 w-2.5 rounded-full bg-amber-400" />
            <span className="h-2.5 w-2.5 rounded-full bg-emerald-400" />
          </div>
          <span className="rounded-md bg-white px-3 py-0.5 text-[11px] font-semibold text-slate-500 border border-border">
            app.vidyalaya.school • Principal Command Center
          </span>
          <span className="text-[11px] font-bold text-emerald-700">Live</span>
        </div>

        <div className="relative aspect-[16/9] w-full overflow-hidden rounded-b-2xl bg-slate-100">
          <Image
            src={assetUrl("/images/real/principal-dashboard.png")}
            alt="Vidyalaya Principal Command Center live screenshot"
            fill
            priority
            className="object-cover object-top"
            sizes="(max-width: 1280px) 100vw, 1024px"
          />
        </div>
      </motion.div>
    </div>
  );
}
