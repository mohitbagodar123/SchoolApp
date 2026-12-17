"use client";

import React, { useEffect, useRef, useState } from "react";
import Link from "next/link";
import Image from "next/image";
import { usePathname } from "next/navigation";
import { Menu, X, ArrowRight, Languages } from "lucide-react";
import { useLocale } from "@/lib/i18n/LocaleContext";
import { dictionary } from "@/lib/i18n/dictionary";
import { assetUrl } from "@/lib/assetUrl";
import { MagneticButton } from "@/components/motion/MagneticButton";

export function Navbar() {
  const pathname = usePathname();
  const { locale, toggleLocale } = useLocale();
  const t = dictionary[locale];
  const [mobileOpen, setMobileOpen] = useState(false);
  const [scrolled, setScrolled] = useState(false);
  const [hidden, setHidden] = useState(false);
  const lastScrollY = useRef(0);

  useEffect(() => {
    const reduced = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const onScroll = () => {
      const currentY = window.scrollY;
      setScrolled(currentY > 24);
      if (!reduced && !mobileOpen) {
        if (currentY > 120 && currentY > lastScrollY.current + 6) {
          setHidden(true);
        } else if (currentY < lastScrollY.current - 6 || currentY <= 40) {
          setHidden(false);
        }
      } else {
        setHidden(false);
      }
      lastScrollY.current = currentY;
    };

    window.addEventListener("scroll", onScroll, { passive: true });
    return () => window.removeEventListener("scroll", onScroll);
  }, [mobileOpen]);

  const navLinks = [
    { href: "/", label: t.nav.home },
    { href: "/features", label: t.nav.features },
    { href: "/pricing", label: t.nav.pricing },
    { href: "/#about", label: locale === "en" ? "About" : "हमारे बारे में" },
  ];

  return (
    <header
      className={`sticky top-0 z-50 transition-all duration-300 ease-[cubic-bezier(0.16,1,0.3,1)] ${
        hidden ? "-translate-y-full" : "translate-y-0"
      } ${
        scrolled
          ? "border-b border-border/90 bg-background/85 shadow-sm backdrop-blur-xl"
          : "border-b border-border/50 bg-background/70 backdrop-blur-md"
      }`}
    >
      <div
        className={`mx-auto flex max-w-7xl items-center justify-between px-4 transition-all duration-300 sm:px-6 lg:px-8 ${
          scrolled ? "h-14" : "h-[68px]"
        }`}
      >
        {/* Brand */}
        <Link
          href="/"
          className="flex items-center rounded-lg focus:outline-none focus-visible:ring-2 focus-visible:ring-secondary"
        >
          <Image
            src={assetUrl("/brand-logo.jpg")}
            alt="Vidyalayaa — Schooling Made Simple"
            width={360}
            height={96}
            className={`w-auto object-contain mix-blend-multiply transition-all duration-300 ${
              scrolled ? "h-10" : "h-12"
            }`}
            priority
          />
        </Link>

        {/* Desktop Nav */}
        <nav className="hidden items-center gap-1 md:flex" aria-label="Primary">
          {navLinks.map((link) => {
            const active = pathname === link.href;
            return (
              <Link
                key={link.href}
                href={link.href}
                className={`relative rounded-lg px-3.5 py-2 text-sm font-semibold transition-colors ${
                  active
                    ? "bg-primary/8 text-primary"
                    : "text-slate-600 hover:bg-surface-warm/80 hover:text-foreground"
                }`}
              >
                {link.label}
              </Link>
            );
          })}
        </nav>

        {/* Desktop Actions */}
        <div className="hidden items-center gap-3 md:flex">
          <button
            type="button"
            onClick={toggleLocale}
            aria-label="Switch language between English and Hindi"
            className="inline-flex h-9 items-center gap-1.5 rounded-lg border border-border bg-white/80 px-3 text-xs font-bold text-slate-700 transition-colors hover:border-primary/40 hover:bg-white"
          >
            <Languages className="h-3.5 w-3.5 text-primary" />
            <span className={locale === "en" ? "text-primary" : "text-slate-400"}>EN</span>
            <span className="text-slate-300">|</span>
            <span className={locale === "hi" ? "text-secondary" : "text-slate-400"}>हिं</span>
          </button>

          <MagneticButton>
            <Link
              href="/contact"
              className="group relative inline-flex h-9 items-center gap-1.5 overflow-hidden rounded-xl bg-ink-navy px-4 text-sm font-semibold text-white shadow-sm transition-all hover:bg-primary hover:shadow-md"
            >
              <span>{t.nav.bookDemo}</span>
              <ArrowRight className="h-3.5 w-3.5 transition-transform duration-300 group-hover:translate-x-0.5" />
            </Link>
          </MagneticButton>
        </div>

        {/* Mobile Controls */}
        <div className="flex items-center gap-2 md:hidden">
          <button
            type="button"
            onClick={toggleLocale}
            aria-label="Switch language"
            className="inline-flex h-10 items-center gap-1 rounded-lg border border-border bg-white/90 px-2.5 text-xs font-bold text-slate-700"
          >
            <span className={locale === "en" ? "text-primary" : "text-slate-400"}>EN</span>
            <span className="text-slate-300">/</span>
            <span className={locale === "hi" ? "text-secondary" : "text-slate-400"}>हिं</span>
          </button>
          <button
            type="button"
            onClick={() => setMobileOpen((prev) => !prev)}
            aria-label="Toggle navigation menu"
            aria-expanded={mobileOpen}
            className="inline-flex h-10 w-10 items-center justify-center rounded-lg border border-border bg-white/90 text-slate-700 hover:bg-white"
          >
            {mobileOpen ? <X className="h-5 w-5" /> : <Menu className="h-5 w-5" />}
          </button>
        </div>
      </div>

      {/* Mobile Drawer */}
      {mobileOpen && (
        <div className="border-t border-border bg-background/95 px-4 py-4 backdrop-blur-xl md:hidden">
          <div className="flex flex-col gap-1.5">
            {navLinks.map((link) => {
              const active = pathname === link.href;
              return (
                <Link
                  key={link.href}
                  href={link.href}
                  onClick={() => setMobileOpen(false)}
                  className={`flex min-h-[44px] items-center rounded-lg px-3.5 text-sm font-semibold ${
                    active ? "bg-primary/8 text-primary" : "text-slate-700 hover:bg-surface-warm"
                  }`}
                >
                  {link.label}
                </Link>
              );
            })}
            <Link
              href="/contact"
              onClick={() => setMobileOpen(false)}
              className="mt-2 flex min-h-[44px] items-center justify-center gap-2 rounded-xl bg-ink-navy px-4 text-sm font-semibold text-white"
            >
              {t.nav.bookDemo}
              <ArrowRight className="h-4 w-4" />
            </Link>
          </div>
        </div>
      )}
    </header>
  );
}
