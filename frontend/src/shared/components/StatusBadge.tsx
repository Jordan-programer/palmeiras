interface StatusBadgeProps {
  estado: string;
}

const BADGE_STYLES: Record<string, { label: string; classes: string }> = {
  // Estados de quarto
  livre: { label: "Livre", classes: "bg-emerald-900/10 text-emerald-900 border-emerald-900/25" },
  ocupado: { label: "Ocupado", classes: "bg-red-900/10 text-red-900 border-red-900/25" },
  por_limpar: {
    label: "Por limpar",
    classes: "bg-amber-800/10 text-amber-900 border-amber-800/30",
  },
  manutencao: {
    label: "Manutenção",
    classes: "bg-charcoal/10 text-charcoal border-charcoal/25",
  },
  // Estados de reserva
  pendente: {
    label: "Pendente",
    classes: "bg-amber-800/10 text-amber-900 border-amber-800/30",
  },
  confirmada: {
    label: "Confirmada",
    classes: "bg-emerald-900/10 text-emerald-900 border-emerald-900/25",
  },
  em_curso: { label: "Em curso", classes: "bg-forest/15 text-forest border-forest/30" },
  concluida: {
    label: "Concluída",
    classes: "bg-charcoal/10 text-charcoal-muted border-charcoal/20",
  },
  cancelada: { label: "Cancelada", classes: "bg-red-900/10 text-red-900 border-red-900/25" },
  no_show: { label: "No-show", classes: "bg-red-900/10 text-red-900 border-red-900/25" },
  // Estados de hospedagem
  activa: { label: "Activa", classes: "bg-emerald-900/10 text-emerald-900 border-emerald-900/25" },
  encerrada: {
    label: "Encerrada",
    classes: "bg-charcoal/10 text-charcoal-muted border-charcoal/20",
  },
};

export function StatusBadge({ estado }: StatusBadgeProps) {
  const cfg = BADGE_STYLES[estado] ?? {
    label: estado,
    classes: "bg-charcoal/10 text-charcoal border-charcoal/20",
  };
  return (
    <span
      className={`inline-block px-2 py-0.5 text-xs font-medium border rounded-sm whitespace-nowrap ${cfg.classes}`}
    >
      {cfg.label}
    </span>
  );
}
