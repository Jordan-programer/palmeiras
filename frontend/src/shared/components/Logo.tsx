interface LogoProps {
  compact?: boolean;
  variant?: "light" | "dark";
}

/**
 * Logótipo do Palmeiras Suite Hotel (imagem oficial em /img/logo.png)
 * acompanhado da tipografia institucional espaçada.
 */
export function Logo({ compact = false, variant = "light" }: LogoProps) {
  const textColor = variant === "light" ? "text-ivory" : "text-forest";
  const subColor = variant === "light" ? "text-gold-light" : "text-gold-dark";

  return (
    <div className="inline-flex items-center gap-3 select-none">
      <img
        src="/img/logo.png"
        alt="Palmeiras Suite Hotel"
        className={`w-auto object-contain shrink-0 transition-all duration-200 ${
          compact ? "h-7" : "h-9"
        }`}
      />
      <div className="leading-none">
        <span
          className={`block font-display tracking-[0.22em] uppercase ${
            compact ? "text-sm" : "text-base"
          } ${textColor}`}
        >
          Palmeiras Suite Hotel
        </span>
        {!compact && (
          <span className={`block text-[10px] tracking-[0.28em] uppercase mt-1 ${subColor}`}>
            Talatona · Luanda Sul
          </span>
        )}
      </div>
    </div>
  );
}
