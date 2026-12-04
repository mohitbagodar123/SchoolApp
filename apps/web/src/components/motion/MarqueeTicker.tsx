"use client";

import React from "react";
import { motion } from "motion/react";
import { Sparkles } from "lucide-react";

export function MarqueeTicker({ items }: { items: readonly string[] }) {
  const doubled = [...items, ...items];

  return (
    <div className="relative overflow-hidden border-y border-border bg-white py-3.5">
      <div className="pointer-events-none absolute inset-y-0 left-0 z-10 w-16 bg-gradient-to-r from-white to-transparent" />
      <div className="pointer-events-none absolute inset-y-0 right-0 z-10 w-16 bg-gradient-to-l from-white to-transparent" />

      <motion.div
        animate={{ x: ["0%", "-50%"] }}
        transition={{ duration: 28, repeat: Infinity, ease: "linear" }}
        className="flex w-max items-center gap-8"
      >
        {doubled.map((item, idx) => (
          <div
            key={`${item}-${idx}`}
            className="flex items-center gap-2.5 whitespace-nowrap text-xs font-bold uppercase tracking-wider text-slate-600"
          >
            <Sparkles className="h-3.5 w-3.5 text-secondary" />
            <span>{item}</span>
          </div>
        ))}
      </motion.div>
    </div>
  );
}
