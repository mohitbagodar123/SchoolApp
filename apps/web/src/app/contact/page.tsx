"use client";

import React, { useState } from "react";
import { motion } from "motion/react";
import { CheckCircle2, Calendar, ShieldCheck, Clock, Send, Phone, Mail, Loader2, AlertCircle } from "lucide-react";
import { useLocale } from "@/lib/i18n/LocaleContext";
import { FadeInUp } from "@/components/motion/Reveal";

const CONTACT = {
  en: {
    badge: "20-Minute Live Walkthrough",
    title: "Book a Demo for Your School",
    subtitle:
      "See how Vidyalaya handles your school's attendance, CBSE report cards, and parent alerts—plus a 48-hour CSV onboarding plan.",
    highlights: [
      {
        icon: Clock,
        title: "Tailored 20-Min Session",
        desc: "We walk through Teacher Android, Principal Windows, and Parent OTP flows live.",
      },
      {
        icon: Calendar,
        title: "48-Hour Pilot Readiness",
        desc: "Bring a sample student CSV and leave with a clear launch timeline.",
      },
      {
        icon: ShieldCheck,
        title: "Cloud or Self-Hosted Options",
        desc: "Compare managed hosting vs. running Vidyalaya on your own school server.",
      },
    ],
    form: {
      name: "Your Name (Principal / Coordinator)",
      school: "School Name",
      city: "City & State",
      phone: "Mobile / WhatsApp Number",
      email: "Work Email",
      board: "Affiliation Board",
      students: "Approximate Student Strength",
      submit: "Request Live Demo",
      submitting: "Sending Request...",
      errorMsg: "Could not send automatically. Please try again or email us directly:",
      emailFallback: "Open in Email App",
      successTitle: "Demo Request Received!",
      successDesc:
        "Thank you. Our onboarding team will reach out on WhatsApp / phone within 4 business hours to schedule your walkthrough.",
      another: "Submit another request",
    },
  },
  hi: {
    badge: "20-मिनट का लाइव डेमो",
    title: "अपने स्कूल के लिए डेमो बुक करें",
    subtitle:
      "देखें कि विद्यालय आपके स्कूल की हाज़िरी, CBSE रिपोर्ट कार्ड और अभिभावक अलर्ट को कैसे सरल बनाता है—साथ ही 48-घंटे का ऑनबोर्डिंग प्लान।",
    highlights: [
      {
        icon: Clock,
        title: "20-मिनट का कस्टम सत्र",
        desc: "टीचर Android ऐप, प्रिंसिपल Windows डैशबोर्ड और पैरेंट OTP पोर्टल का लाइव प्रदर्शन।",
      },
      {
        icon: Calendar,
        title: "48-घंटे में पायलट तैयारी",
        desc: "अपने स्कूल की छात्र सूची के अनुसार स्पष्ट लॉन्च टाइमलाइन प्राप्त करें।",
      },
      {
        icon: ShieldCheck,
        title: "क्लाउड या सेल्फ़-होस्टेड विकल्प",
        desc: "मैनेज्ड क्लाउड होस्टिंग और अपने स्कूल सर्वर पर डिप्लॉयमेंट की तुलना करें।",
      },
    ],
    form: {
      name: "आपका नाम (प्रिंसिपल / कोऑर्डिनेटर)",
      school: "स्कूल का नाम",
      city: "शहर और राज्य",
      phone: "मोबाइल / WhatsApp नंबर",
      email: "ईमेल पता",
      board: "बोर्ड संबद्धता",
      students: "अनुमानित छात्र संख्या",
      submit: "लाइव डेमो का अनुरोध करें",
      submitting: "अनुरोध भेजा जा रहा है...",
      errorMsg: "स्वचालित रूप से भेजा नहीं जा सका। कृपया पुनः प्रयास करें या सीधे ईमेल करें:",
      emailFallback: "ईमेल ऐप में खोलें",
      successTitle: "डेमो अनुरोध प्राप्त हुआ!",
      successDesc:
        "धन्यवाद। हमारी ऑनबोर्डिंग टीम 4 कार्य घंटों के भीतर WhatsApp / फ़ोन द्वारा आपसे संपर्क करेगी।",
      another: "एक और अनुरोध भेजें",
    },
  },
} as const;

const DEMO_RECIPIENT_EMAIL = "vidyalayaa.edu@gmail.com";
const FORMSUBMIT_ENDPOINT = "https://formsubmit.co/ajax/d86d6c807649d9598a4aa81d9fabe134";

export default function ContactPage() {
  const { locale } = useLocale();
  const copy = CONTACT[locale];
  const [submitted, setSubmitted] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);
  const [mailtoFallback, setMailtoFallback] = useState<string | null>(null);

  const handleSubmit = async (e: React.FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    if (submitting) return;

    const formData = new FormData(e.currentTarget);
    const payload = {
      name: String(formData.get("name") ?? "").trim(),
      school: String(formData.get("school") ?? "").trim(),
      city: String(formData.get("city") ?? "").trim(),
      phone: String(formData.get("phone") ?? "").trim(),
      email: String(formData.get("email") ?? "").trim(),
      board: String(formData.get("board") ?? "CBSE"),
      students: String(formData.get("students") ?? "<500"),
    };

    const subject = `Vidyalaya Demo Request — ${payload.school || payload.name}`;
    const bodyText = [
      `Name: ${payload.name}`,
      `School: ${payload.school}`,
      `City & State: ${payload.city}`,
      `Phone / WhatsApp: ${payload.phone}`,
      `Email: ${payload.email}`,
      `Board: ${payload.board}`,
      `Student Strength: ${payload.students}`,
    ].join("\n");
    const fallbackHref = `mailto:${DEMO_RECIPIENT_EMAIL}?subject=${encodeURIComponent(subject)}&body=${encodeURIComponent(bodyText)}`;

    setSubmitting(true);
    setErrorMsg(null);
    setMailtoFallback(fallbackHref);

    try {
      const response = await fetch(FORMSUBMIT_ENDPOINT, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          Accept: "application/json",
        },
        body: JSON.stringify({
          ...payload,
          _subject: subject,
          _replyto: payload.email,
          _template: "table",
        }),
      });

      if (!response.ok) {
        throw new Error(`HTTP ${response.status}`);
      }
      setSubmitted(true);
    } catch {
      setErrorMsg(copy.form.errorMsg);
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="mx-auto max-w-7xl px-4 py-14 sm:px-6 lg:px-8 lg:py-20">
      <div className="grid gap-12 lg:grid-cols-12 lg:items-start">
        {/* Left Info */}
        <FadeInUp className="lg:col-span-5">
          <span className="inline-flex rounded-full border border-blue-200 bg-blue-50 px-3.5 py-1 text-xs font-bold text-primary">
            {copy.badge}
          </span>
          <h1 className="mt-4 text-3xl font-extrabold tracking-tight text-foreground sm:text-4xl leading-tight">
            {copy.title}
          </h1>
          <p className="mt-4 text-base leading-relaxed text-slate-600">{copy.subtitle}</p>

          <div className="mt-8 space-y-5">
            {copy.highlights.map((item) => {
              const Icon = item.icon;
              return (
                <div key={item.title} className="flex items-start gap-3.5">
                  <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-white border border-border text-primary shadow-xs">
                    <Icon className="h-5 w-5" />
                  </div>
                  <div>
                    <h2 className="text-sm font-extrabold text-foreground">{item.title}</h2>
                    <p className="mt-1 text-sm leading-relaxed text-slate-600">{item.desc}</p>
                  </div>
                </div>
              );
            })}
          </div>

          <div className="mt-8 rounded-2xl border border-border bg-white p-5 shadow-xs space-y-3">
            <div className="text-xs font-bold uppercase tracking-wider text-slate-400">
              {locale === "en" ? "Direct Contact" : "सीधा संपर्क"}
            </div>
            <a
              href="tel:+918789484610"
              className="flex items-center gap-3 text-sm font-bold text-foreground hover:text-primary transition-colors"
            >
              <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-blue-50 text-primary">
                <Phone className="h-4 w-4" />
              </span>
              +91 8789484610
            </a>
            <a
              href="tel:+919835402241"
              className="flex items-center gap-3 text-sm font-bold text-foreground hover:text-primary transition-colors"
            >
              <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-blue-50 text-primary">
                <Phone className="h-4 w-4" />
              </span>
              +91 98354 02241
            </a>
            <a
              href="mailto:vidyalayaa.edu@gmail.com"
              className="flex items-center gap-3 text-sm font-bold text-foreground hover:text-primary transition-colors"
            >
              <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-amber-50 text-secondary">
                <Mail className="h-4 w-4" />
              </span>
              vidyalayaa.edu@gmail.com
            </a>
          </div>
        </FadeInUp>

        {/* Right Form */}
        <FadeInUp delay={0.1} className="lg:col-span-7">
          <div className="rounded-3xl border border-border bg-white p-6 shadow-lg shadow-slate-200/50 sm:p-8">
            {submitted ? (
              <motion.div
                initial={{ opacity: 0, scale: 0.96 }}
                animate={{ opacity: 1, scale: 1 }}
                transition={{ duration: 0.25 }}
                className="py-10 text-center"
              >
                <div className="mx-auto flex h-14 w-14 items-center justify-center rounded-full bg-emerald-100 text-emerald-700">
                  <CheckCircle2 className="h-8 w-8" />
                </div>
                <h2 className="mt-4 text-2xl font-extrabold text-foreground">
                  {copy.form.successTitle}
                </h2>
                <p className="mx-auto mt-2 max-w-md text-sm leading-relaxed text-slate-600">
                  {copy.form.successDesc}
                </p>
                <button
                  type="button"
                  onClick={() => setSubmitted(false)}
                  className="mt-6 rounded-xl border border-border px-4 py-2 text-sm font-bold text-primary hover:bg-slate-50"
                >
                  {copy.form.another}
                </button>
              </motion.div>
            ) : (
              <form onSubmit={handleSubmit} className="grid gap-5 sm:grid-cols-2">
                <div className="sm:col-span-2">
                  <label className="block text-xs font-bold uppercase tracking-wide text-slate-600">
                    {copy.form.name} *
                  </label>
                  <input
                    required
                    name="name"
                    type="text"
                    placeholder="Dr. Rajesh Sharma"
                    className="mt-1.5 w-full rounded-xl border border-border bg-slate-50 px-4 py-3 text-sm text-foreground outline-none transition-colors focus:border-primary focus:bg-white"
                  />
                </div>

                <div className="sm:col-span-2">
                  <label className="block text-xs font-bold uppercase tracking-wide text-slate-600">
                    {copy.form.school} *
                  </label>
                  <input
                    required
                    name="school"
                    type="text"
                    placeholder="Saraswati Vidya Mandir Senior Secondary School"
                    className="mt-1.5 w-full rounded-xl border border-border bg-slate-50 px-4 py-3 text-sm text-foreground outline-none transition-colors focus:border-primary focus:bg-white"
                  />
                </div>

                <div>
                  <label className="block text-xs font-bold uppercase tracking-wide text-slate-600">
                    {copy.form.city} *
                  </label>
                  <input
                    required
                    name="city"
                    type="text"
                    placeholder="Jaipur, Rajasthan"
                    className="mt-1.5 w-full rounded-xl border border-border bg-slate-50 px-4 py-3 text-sm text-foreground outline-none transition-colors focus:border-primary focus:bg-white"
                  />
                </div>

                <div>
                  <label className="block text-xs font-bold uppercase tracking-wide text-slate-600">
                    {copy.form.phone} *
                  </label>
                  <input
                    required
                    name="phone"
                    type="tel"
                    pattern="[0-9+\-\s]{10,15}"
                    placeholder="+91 98765 43210"
                    className="mt-1.5 w-full rounded-xl border border-border bg-slate-50 px-4 py-3 text-sm text-foreground outline-none transition-colors focus:border-primary focus:bg-white"
                  />
                </div>

                <div>
                  <label className="block text-xs font-bold uppercase tracking-wide text-slate-600">
                    {copy.form.email} *
                  </label>
                  <input
                    required
                    name="email"
                    type="email"
                    placeholder="principal@school.edu.in"
                    className="mt-1.5 w-full rounded-xl border border-border bg-slate-50 px-4 py-3 text-sm text-foreground outline-none transition-colors focus:border-primary focus:bg-white"
                  />
                </div>

                <div>
                  <label className="block text-xs font-bold uppercase tracking-wide text-slate-600">
                    {copy.form.board}
                  </label>
                  <select
                    name="board"
                    className="mt-1.5 w-full rounded-xl border border-border bg-slate-50 px-4 py-3 text-sm text-foreground outline-none transition-colors focus:border-primary focus:bg-white"
                  >
                    <option value="CBSE">CBSE</option>
                    <option value="ICSE">ICSE / ISC</option>
                    <option value="State">State Board</option>
                    <option value="Other">Other</option>
                  </select>
                </div>

                <div className="sm:col-span-2">
                  <label className="block text-xs font-bold uppercase tracking-wide text-slate-600">
                    {copy.form.students}
                  </label>
                  <select
                    name="students"
                    className="mt-1.5 w-full rounded-xl border border-border bg-slate-50 px-4 py-3 text-sm text-foreground outline-none transition-colors focus:border-primary focus:bg-white"
                  >
                    <option value="<500">Under 500 students</option>
                    <option value="500-1500">500 – 1,500 students</option>
                    <option value="1500-3000">1,500 – 3,000 students</option>
                    <option value="3000+">3,000+ / Multi-campus</option>
                  </select>
                </div>

                {errorMsg && (
                  <div className="sm:col-span-2 rounded-xl border border-rose-200 bg-rose-50 p-3.5 text-sm text-rose-800">
                    <div className="flex items-start gap-2">
                      <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" />
                      <div>
                        <p>{errorMsg}</p>
                        {mailtoFallback && (
                          <a
                            href={mailtoFallback}
                            className="mt-1.5 inline-flex items-center gap-1.5 font-bold text-primary underline"
                          >
                            <Mail className="h-3.5 w-3.5" />
                            {copy.form.emailFallback} ({DEMO_RECIPIENT_EMAIL})
                          </a>
                        )}
                      </div>
                    </div>
                  </div>
                )}

                <div className="sm:col-span-2 pt-2">
                  <motion.button
                    whileHover={submitting ? undefined : { scale: 1.01 }}
                    whileTap={submitting ? undefined : { scale: 0.99 }}
                    disabled={submitting}
                    type="submit"
                    className="inline-flex min-h-[48px] w-full items-center justify-center gap-2 rounded-xl bg-primary px-6 py-3 text-base font-bold text-white shadow-md shadow-primary/20 transition-all hover:bg-primary-dark disabled:cursor-not-allowed disabled:opacity-70"
                  >
                    {submitting ? (
                      <>
                        <Loader2 className="h-4 w-4 animate-spin" />
                        {copy.form.submitting}
                      </>
                    ) : (
                      <>
                        <Send className="h-4 w-4" />
                        {copy.form.submit}
                      </>
                    )}
                  </motion.button>
                </div>
              </form>
            )}
          </div>
        </FadeInUp>
      </div>
    </div>
  );
}
