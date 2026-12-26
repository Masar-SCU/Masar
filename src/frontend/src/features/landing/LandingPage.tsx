import { useEffect, useRef, useState } from "react";
import { ChevronLeft, ChevronRight } from "lucide-react";
import { useNavigate } from "react-router-dom";
import { Button, Mascot, ThemeToggle } from "../../components/ui";

const tracks = [
  "BACKEND .NET",
  "FRONTEND / FULL-STACK",
  "DATA ENG",
  "AI / ML",
  "DEVOPS / CLOUD",
  "CYBERSECURITY",
] as const;

type Language = "en" | "ar";

export function LandingPage() {
  const navigate = useNavigate();
  const trackRef = useRef<HTMLDivElement>(null);
  const [language, setLanguage] = useState<Language>(() => {
    const saved = localStorage.getItem("masar-language");
    return saved === "ar" || saved === "العربية (RTL)" ? "ar" : "en";
  });

  const isArabic = language === "ar";

  useEffect(() => {
    document.documentElement.lang = language;
    document.documentElement.dir = language === "ar" ? "rtl" : "ltr";
  }, [language]);

  const setAppLanguage = (next: Language) => {
    setLanguage(next);
    document.documentElement.lang = next;
    document.documentElement.dir = next === "ar" ? "rtl" : "ltr";
    localStorage.setItem("masar-language", next === "ar" ? "ar" : "en");
  };

  const scrollTracks = (direction: "previous" | "next") => {
    const element = trackRef.current;
    if (!element) return;
    const isRtl = document.documentElement.dir === "rtl";
    const sign = (direction === "next") !== isRtl ? 1 : -1;
    element.scrollBy({ left: sign * 220, behavior: "smooth" });
  };

  const content = isArabic
    ? {
        headline: ["الطريق الواضح، والمختصر،", "لبناء مسارك في علوم الحاسب."],
        subtitle: [
          "حدّد مهاراتك، وتجاوز فجواتك الحقيقية، وصل إلى جاهزية السوق",
          "— 5 دقائق يوميًا.",
        ],
        primary: "ابدأ الآن",
        secondary: "لدي حساب بالفعل",
      }
    : {
        headline: ["The clear, bite-sized way", "to build your CS career."],
        subtitle: [
          "Map your skills, close real gaps, and reach market readiness — 5",
          "minutes a day.",
        ],
        primary: "GET STARTED",
        secondary: "I ALREADY HAVE AN ACCOUNT",
      };

  return (
    <main
      className="flex min-h-dvh flex-col overflow-hidden bg-neutral-background text-neutral-text"
      lang={language}
    >
      <header className="relative z-10 flex h-[88px] shrink-0 items-center justify-between px-[70px] md:px-[70px] max-md:h-[82px] max-md:px-7">
        <button
          type="button"
          onClick={() => navigate("/")}
          className="inline-flex items-center gap-3 rounded-md text-neutral-text focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-600 focus-visible:ring-offset-2 dark:focus-visible:ring-offset-neutral-900"
          aria-label="Masar home"
        >
          <img
            src="/favicon.svg"
            alt=""
            className="h-6 w-6"
            aria-hidden="true"
          />
          <span className="text-[24px] font-black leading-none text-brand-700 dark:text-brand-400">
            masar
          </span>
        </button>

        <div className="flex items-center gap-5 text-[12px] font-bold text-neutral-muted max-md:gap-3">
          <ThemeToggle className="h-auto border-0 bg-transparent px-0 py-0 text-[12px] shadow-none rounded-none hover:border-0 dark:hover:border-0" />
          <button
            type="button"
            onClick={() => setAppLanguage(isArabic ? "en" : "ar")}
            className="rounded-md px-1 py-1 text-neutral-muted transition-colors hover:text-neutral-text focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-600"
            aria-label={isArabic ? "Switch to English" : "Switch to Arabic"}
            aria-pressed={isArabic}
          >
            {isArabic ? "AR / EN" : "LANGUAGE: EN"}
            {!isArabic && (
              <span className="ms-1" aria-hidden="true">
                ▾
              </span>
            )}
          </button>
        </div>
      </header>

      <section className="flex flex-1 items-center justify-center px-5 pb-[52px] md:pb-[24px] max-md:h-[calc(100dvh-146px)] max-md:flex-none max-md:p-0 max-md:relative">
        <div className="grid w-full max-w-[800px] items-center gap-[86px] md:grid-cols-[296px_420px] max-md:absolute max-md:inset-0 max-md:block max-md:w-full">
          <div
            className="flex h-[296px] w-[296px] items-center justify-center rounded-full border-2 border-[#67E8F9] bg-white md:translate-x-[8px] dark:border-[#334155] dark:bg-[rgba(226,232,240,0.12)] max-md:absolute max-md:left-1/2 max-md:top-[127px] max-md:h-[200px] max-md:w-[200px] max-md:-translate-x-1/2"
            aria-label="Masar celebrating"
          >
            <Mascot pose="celebration" size={174} halo={false} />
          </div>

          <div className="flex min-w-0 flex-col items-center text-center md:translate-x-[28px] max-md:absolute max-md:left-1/2 max-md:top-[358px] max-md:w-[375px] max-md:-translate-x-1/2">
            <h1 className="w-full text-[32px] font-black leading-[40px] tracking-[-0.4px] text-neutral-text max-md:max-w-[343px] max-md:text-[24px] max-md:leading-[32px]">
              <span className="block">{content.headline[0]}</span>
              <span className="block">{content.headline[1]}</span>
            </h1>
            <p className="mt-[20px] max-w-[420px] text-[14px] leading-[20px] text-neutral-muted max-md:-mt-[12px] max-md:max-w-[315px] max-md:text-[13px] max-md:leading-[20px]">
              <span className="block max-md:hidden">{content.subtitle[0]}</span>
              <span className="block max-md:hidden">{content.subtitle[1]}</span>
              {isArabic ? (
                <>
                  <span className="hidden max-md:block">
                    حدّد مهاراتك، وتجاوز فجواتك الحقيقية، وصل إلى جاهزية السوق
                  </span>
                  <span className="hidden max-md:block">— 5 دقائق يوميًا.</span>
                </>
              ) : (
                <>
                  <span className="hidden max-md:block">
                    Map your skills, close real gaps, and reach market
                  </span>
                  <span className="hidden max-md:block">
                    readiness — 5 minutes a day.
                  </span>
                </>
              )}
            </p>

            <div className="mt-[22px] flex w-[340px] flex-col gap-[12px] max-md:mt-[16px] max-md:w-[313px]">
              <Button
                type="button"
                size="lg"
                variant="primary"
                onClick={() => navigate("/register")}
                className="h-[52px] w-full rounded-[12px] border-2 px-0 text-[13px] tracking-[0.2px] dark:bg-[#0D9488] dark:border-[#115E59] dark:text-white dark:shadow-[0_4px_0_#115E59] max-md:h-[54px]"
              >
                {content.primary}
              </Button>
              <Button
                type="button"
                size="lg"
                variant="outline"
                onClick={() => navigate("/login")}
                className="h-[52px] w-full rounded-[12px] border-2 px-0 text-[13px] tracking-[0.2px] dark:border-[#334155] max-md:h-[54px]"
              >
                {content.secondary}
              </Button>
            </div>
          </div>
        </div>
      </section>

      <nav
        className="flex h-[52px] shrink-0 items-center border-t border-[#CBD5E1] bg-neutral-background dark:border-neutral-700 max-md:h-[64px]"
        aria-label="Career tracks"
      >
        <div className="mx-auto flex w-full max-w-[700px] items-center max-md:max-w-[375px]">
          <button
            type="button"
            onClick={() => scrollTracks("previous")}
            className="flex h-full w-[44px] shrink-0 items-center justify-center text-neutral-muted transition-colors hover:text-neutral-text focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-brand-600 max-md:hidden"
            aria-label="Previous career tracks"
          >
            <ChevronLeft size={14} aria-hidden="true" />
          </button>

          <div
            ref={trackRef}
            className="flex min-w-0 flex-1 items-center gap-[30px] overflow-x-auto scroll-smooth px-0 [-ms-overflow-style:none] [scrollbar-width:none] [&::-webkit-scrollbar]:hidden md:justify-center md:gap-[30px] max-md:justify-start max-md:gap-[16px] max-md:px-[105px]"
          >
            {tracks.map((track) => (
              <span
                key={track}
                className={[
                  "shrink-0 whitespace-nowrap text-[12px] font-bold leading-[18px]",
                  track === "BACKEND .NET"
                    ? "text-brand-700 dark:text-brand-400"
                    : "text-neutral-600 dark:text-neutral-200",
                ].join(" ")}
              >
                {track}
              </span>
            ))}
          </div>

          <button
            type="button"
            onClick={() => scrollTracks("next")}
            className="flex h-full w-[44px] shrink-0 items-center justify-center text-neutral-muted transition-colors hover:text-neutral-text focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-brand-600 max-md:hidden"
            aria-label="Next career tracks"
          >
            <ChevronRight size={14} aria-hidden="true" />
          </button>
        </div>
      </nav>
    </main>
  );
}
