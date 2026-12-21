import { Wrench } from "lucide-react";
import { ESTADOS_MAP } from "../status";

export interface StatusBadgeProps {
  estado: string;
  lang?: "pt" | "en";
}

/**
 * Rótulo de estado reutilizável (Secção 12.6):
 * Pílula pequena, texto em maiúsculas espaçadas, ponto de cor à esquerda e contraste AA.
 */
export function StatusBadge({ estado, lang = "pt" }: StatusBadgeProps) {
  const cfg = ESTADOS_MAP[estado];
  const label = cfg ? (lang === "en" ? cfg.en : cfg.pt) : estado;
  const pillClass = cfg?.pillClass ?? "bg-stone-200 text-stone-800 border-stone-400";
  const dotClass = cfg?.dotClass ?? "bg-stone-500";

  return (
    <span
      className={`inline-flex items-center gap-1.5 px-2.5 py-0.5 text-[10px] font-semibold uppercase tracking-[0.12em] border rounded-sm whitespace-nowrap ${pillClass}`}
    >
      <span className={`w-1.5 h-1.5 rounded-full shrink-0 ${dotClass}`} aria-hidden="true" />
      {cfg?.hasWrenchIcon && <Wrench className="w-3 h-3 shrink-0" strokeWidth={1.75} aria-hidden="true" />}
      <span>{label}</span>
    </span>
  );
}
