"use client";

import React from "react";
import Link from "next/link";
import Image from "next/image";
import { ShieldCheck, Phone, Mail } from "lucide-react";
import { useLocale } from "@/lib/i18n/LocaleContext";
import { dictionary } from "@/lib/i18n/dictionary";
import { assetUrl } from "@/lib/assetUrl";

export function Footer() {
  const { locale } = useLocale();
  const t = dictionary[locale];

  return (
    <footer className="border-t border-border bg-white">
      <div className="mx-auto max-w-7xl px-4 py-12 sm:px-6 lg:px-8">
        <div className="grid gap-10 md:grid-cols-4">
          {/* Brand Column */}
          <div className="md:col-span-2">
            <Link href="/" className="inline-flex items-center gap-2.5">
              <div className="flex h-9 w-9 items-center justify-center overflow-hidden rounded-xl border border-border bg-white p-1 shadow-xs">
                <Image
                  src={assetUrl("/logo.png")}
                  alt="Vidyalaya logo"
                  width={28}
                  height={28}
                  className="object-contain"
                />
              </div>
              <span className="text-lg font-extrabold text-foreground">
                {t.brand.name}{" "}
                <span className="text-sm font-semibold text-secondary">{t.brand.hindiName}</span>
              </span>
            </Link>
            <p className="mt-3 max-w-md text-sm leading-relaxed text-slate-600">
              {t.footer.description}
            </p>
            <div className="mt-4 inline-flex items-center gap-2 rounded-full border border-emerald-200 bg-emerald-50 px-3 py-1 text-xs font-semibold text-emerald-800">
              <ShieldCheck className="h-3.5 w-3.5" />
              {t.footer.bilingualNote}
            </div>
            <div className="mt-4 flex flex-col gap-2 text-sm font-semibold text-slate-700">
              <a
                href="tel:+918789484610"
                className="inline-flex items-center gap-2 hover:text-primary transition-colors"
              >
                <Phone className="h-4 w-4 text-primary" />
                +91 8789484610
              </a>
              <a
                href="tel:+919835402241"
                className="inline-flex items-center gap-2 hover:text-primary transition-colors"
              >
                <Phone className="h-4 w-4 text-primary" />
                +91 98354 02241
              </a>
              <a
                href="mailto:vidyalayaa.edu@gmail.com"
                className="inline-flex items-center gap-2 hover:text-primary transition-colors"
              >
                <Mail className="h-4 w-4 text-secondary" />
                vidyalayaa.edu@gmail.com
              </a>
            </div>
          </div>

          {/* Product Links */}
          <div>
            <h3 className="text-xs font-bold uppercase tracking-wider text-slate-400">
              {t.footer.product}
            </h3>
            <ul className="mt-3 space-y-2.5 text-sm font-medium text-slate-600">
              <li>
                <Link href="/" className="hover:text-primary transition-colors">
                  {t.nav.home}
                </Link>
              </li>
              <li>
                <Link href="/features" className="hover:text-primary transition-colors">
                  {t.nav.features}
                </Link>
              </li>
              <li>
                <Link href="/pricing" className="hover:text-primary transition-colors">
                  {t.nav.pricing}
                </Link>
              </li>
            </ul>
          </div>

          {/* Get Started */}
          <div>
            <h3 className="text-xs font-bold uppercase tracking-wider text-slate-400">
              {t.footer.company}
            </h3>
            <ul className="mt-3 space-y-2.5 text-sm font-medium text-slate-600">
              <li>
                <Link href="/contact" className="hover:text-primary transition-colors">
                  {t.nav.bookDemo}
                </Link>
              </li>
              <li>
                <Link href="/features#onboarding" className="hover:text-primary transition-colors">
                  {t.onboarding.badge}
                </Link>
              </li>
              <li>
                <Link href="/pricing#faq" className="hover:text-primary transition-colors">
                  FAQ
                </Link>
              </li>
            </ul>
          </div>
        </div>

        <div className="mt-10 flex flex-col items-center justify-between gap-4 border-t border-border pt-6 text-xs text-slate-500 sm:flex-row">
          <p>
            © 2026 {t.brand.name} ({t.brand.hindiName}). {t.footer.rights}
          </p>
          <p className="font-medium text-slate-600">{t.brand.tagline}</p>
        </div>
      </div>
    </footer>
  );
}
