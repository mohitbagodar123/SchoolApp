"use client";

import React, { useState } from "react";
import Link from "next/link";
import Image from "next/image";
import { usePathname } from "next/navigation";
import { Menu, X, ArrowRight, Languages } from "lucide-react";
import { useLocale } from "@/lib/i18n/LocaleContext";
import { dictionary } from "@/lib/i18n/dictionary";
import { assetUrl } from "@/lib/assetUrl";

export function Navbar() {
  const pathname = usePathname();
  const { locale, toggleLocale } = useLocale();
  const t = dictionary[locale];
  const [mobileOpen, setMobileOpen] = useState(false);

  const navLinks = [
    { href: "/", label: t.nav.home },
    { href: "/features", label: t.nav.features },
    { href: "/pricing", label: t.nav.pricing },
    { href: "/#about", label: locale === "en" ? "About" : "हमारे बारे में" },
  ];

  return (
    <header className="sticky top-0 z-50 border-b border-border/80 bg-white/85 backdrop-blur-md">
      <div className="mx-auto flex h-16 max-w-7xl items-center justify-between px-4 sm:px-6 lg:px-8">
        {/* Brand */}
        <Link
          href="/"
          className="flex items-center gap-2.5 focus:outline-none focus-visible:ring-2 focus-visible:ring-primary rounded-lg"
        >
          <div className="relative flex h-10 w-10 items-center justify-center overflow-hidden rounded-xl border border-border bg-white p-1 shadow-xs">
            <Image
              src={assetUrl("/logo.png")}
              alt="Vidyalaya logo"
              width={32}
              height={32}
              className="object-contain"
              priority
            />
          </div>
          <div className="flex flex-col leading-tight">
            <span className="text-lg font-extrabold tracking-tight text-foreground">
              {t.brand.name}
              <span className="ml-1.5 text-sm font-semibold text-secondary">
                {t.brand.hindiName}
              </span>
            </span>
          </div>
        </Link>

        {/* Desktop Nav */}
        <nav className="hidden md:flex items-center gap-1">
          {navLinks.map((link) => {
            const active = pathname === link.href;
            return (
              <Link
                key={link.href}
                href={link.href}
                className={`rounded-lg px-3.5 py-2 text-sm font-semibold transition-colors ${
                  active
                    ? "bg-primary/8 text-primary"
                    : "text-slate-600 hover:bg-slate-100 hover:text-foreground"
                }`}
              >
                {link.label}
              </Link>
            );
          })}
        </nav>

        {/* Desktop Actions */}
        <div className="hidden md:flex items-center gap-3">
          <button
            type="button"
            onClick={toggleLocale}
            aria-label="Switch language between English and Hindi"
            className="inline-flex h-10 items-center gap-1.5 rounded-lg border border-border bg-slate-50 px-3 text-xs font-bold text-slate-700 transition-colors hover:border-primary/40 hover:bg-white"
          >
            <Languages className="h-3.5 w-3.5 text-primary" />
            <span className={locale === "en" ? "text-primary" : "text-slate-400"}>EN</span>
            <span className="text-slate-300">|</span>
            <span className={locale === "hi" ? "text-secondary" : "text-slate-400"}>हिं</span>
          </button>

          <Link
            href="/contact"
            className="inline-flex h-10 items-center gap-1.5 rounded-xl bg-primary px-4 text-sm font-semibold text-white shadow-sm transition-all hover:bg-primary-dark hover:shadow"
          >
            {t.nav.bookDemo}
            <ArrowRight className="h-4 w-4" />
          </Link>
        </div>

        {/* Mobile Controls */}
        <div className="flex items-center gap-2 md:hidden">
          <button
            type="button"
            onClick={toggleLocale}
            aria-label="Switch language"
            className="inline-flex h-11 items-center gap-1 rounded-lg border border-border bg-slate-50 px-2.5 text-xs font-bold text-slate-700"
          >
            <span className={locale === "en" ? "text-primary" : "text-slate-400"}>EN</span>
            <span className="text-slate-300">/</span>
            <span className={locale === "hi" ? "text-secondary" : "text-slate-400"}>हिं</span>
          </button>
          <button
            type="button"
            onClick={() => setMobileOpen((prev) => !prev)}
            aria-label="Toggle navigation menu"
            className="inline-flex h-11 w-11 items-center justify-center rounded-lg border border-border text-slate-700 hover:bg-slate-50"
          >
            {mobileOpen ? <X className="h-5 w-5" /> : <Menu className="h-5 w-5" />}
          </button>
        </div>
      </div>

      {/* Mobile Drawer */}
      {mobileOpen && (
        <div className="border-t border-border bg-white px-4 py-4 md:hidden">
          <div className="flex flex-col gap-1.5">
            {navLinks.map((link) => {
              const active = pathname === link.href;
              return (
                <Link
                  key={link.href}
                  href={link.href}
                  onClick={() => setMobileOpen(false)}
                  className={`flex min-h-[44px] items-center rounded-lg px-3.5 text-sm font-semibold ${
                    active ? "bg-primary/8 text-primary" : "text-slate-700 hover:bg-slate-50"
                  }`}
                >
                  {link.label}
                </Link>
              );
            })}
            <Link
              href="/contact"
              onClick={() => setMobileOpen(false)}
              className="mt-2 flex min-h-[44px] items-center justify-center gap-2 rounded-xl bg-primary px-4 text-sm font-semibold text-white"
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
