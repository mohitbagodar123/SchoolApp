"use client";

import React, { useEffect, useRef } from "react";
import gsap from "gsap";
import { ScrollTrigger } from "gsap/ScrollTrigger";

gsap.registerPlugin(ScrollTrigger);

interface SplitTextProps {
  text: string;
  className?: string;
  delay?: number;
  stagger?: number;
  triggerOnScroll?: boolean;
  as?: "span" | "div" | "h1" | "h2" | "h3" | "p";
}

/**
 * Manual word-level split reveal using GSAP (no paid SplitText plugin required).
 * Keeps full string accessible via aria-label while animating words cleanly.
 */
export function SplitText({
  text,
  className = "",
  delay = 0,
  stagger = 0.045,
  triggerOnScroll = false,
  as: Tag = "span",
}: SplitTextProps) {
  const containerRef = useRef<HTMLElement>(null);
  const words = text.split(" ");

  useEffect(() => {
    const el = containerRef.current;
    if (!el) return;

    const reduced = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const wordEls = el.querySelectorAll<HTMLElement>("[data-split-word]");
    if (!wordEls.length) return;

    if (reduced) {
      gsap.set(wordEls, { yPercent: 0, opacity: 1 });
      return;
    }

    const ctx = gsap.context(() => {
      const animVars: gsap.TweenVars = {
        yPercent: 0,
        opacity: 1,
        duration: 0.72,
        stagger,
        delay,
        ease: "power3.out",
      };

      if (triggerOnScroll) {
        animVars.scrollTrigger = {
          trigger: el,
          start: "top 88%",
          once: true,
        };
      }

      gsap.fromTo(
        wordEls,
        { yPercent: 105, opacity: 0 },
        animVars
      );
    }, el);

    return () => ctx.revert();
  }, [text, delay, stagger, triggerOnScroll]);

  return (
    <Tag
      ref={containerRef as React.RefObject<never>}
      className={className}
      aria-label={text}
    >
      {words.map((word, idx) => (
        <span
          key={`${idx}-${word}`}
          className="inline-block overflow-hidden align-bottom pb-[0.08em] -mb-[0.08em]"
          aria-hidden="true"
        >
          <span data-split-word className="inline-block will-change-transform">
            {word}
          </span>
          {idx < words.length - 1 ? "\u00A0" : ""}
        </span>
      ))}
    </Tag>
  );
}
