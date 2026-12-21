/**
 * Mapa único de estados do Sistema HotelGest (Secção 12.6).
 * Partilhado entre todos os módulos (M1–M4).
 */
export interface EstadoConfig {
  pt: string;
  en: string;
  pillClass: string;
  dotClass: string;
  hasWrenchIcon?: boolean;
}

export const ESTADOS_MAP: Record<string, EstadoConfig> = {
  // Reserva
  pendente: {
    pt: "Pendente",
    en: "Pending",
    pillClass: "bg-amber-100 text-amber-950 border-amber-400",
    dotClass: "bg-amber-600",
  },
  confirmada: {
    pt: "Confirmada",
    en: "Confirmed",
    pillClass: "bg-emerald-100 text-emerald-950 border-emerald-400",
    dotClass: "bg-emerald-600",
  },
  em_curso: {
    pt: "Em curso",
    en: "Checked in",
    pillClass: "bg-forest text-ivory border-forest",
    dotClass: "bg-gold-light",
  },
  concluida: {
    pt: "Concluída",
    en: "Completed",
    pillClass: "bg-stone-200 text-stone-800 border-stone-400",
    dotClass: "bg-stone-500",
  },
  cancelada: {
    pt: "Cancelada",
    en: "Cancelled",
    pillClass: "bg-red-100 text-red-900 border-red-300",
    dotClass: "bg-red-500",
  },
  no_show: {
    pt: "Não compareceu",
    en: "No-show",
    pillClass: "bg-red-900 text-ivory border-red-950",
    dotClass: "bg-red-300",
  },

  // Quarto
  livre: {
    pt: "Livre",
    en: "Available",
    pillClass: "bg-emerald-100 text-emerald-950 border-emerald-400",
    dotClass: "bg-emerald-600",
  },
  ocupado: {
    pt: "Ocupado",
    en: "Occupied",
    pillClass: "bg-red-100 text-red-900 border-red-300",
    dotClass: "bg-red-500",
  },
  por_limpar: {
    pt: "Por limpar",
    en: "To clean",
    pillClass: "bg-amber-100 text-amber-950 border-amber-400",
    dotClass: "bg-amber-600",
  },
  manutencao: {
    pt: "Manutenção",
    en: "Maintenance",
    pillClass: "bg-stone-800 text-ivory border-stone-900",
    dotClass: "bg-gold-light",
    hasWrenchIcon: true,
  },

  // Pagamento / Hospedagem
  sinal: {
    pt: "Sinal",
    en: "Deposit",
    pillClass: "bg-amber-100 text-amber-950 border-amber-400",
    dotClass: "bg-amber-600",
  },
  final: {
    pt: "Pagamento final",
    en: "Final payment",
    pillClass: "bg-emerald-100 text-emerald-950 border-emerald-400",
    dotClass: "bg-emerald-600",
  },
  reembolso: {
    pt: "Reembolso",
    en: "Refund",
    pillClass: "bg-stone-200 text-stone-800 border-stone-400",
    dotClass: "bg-stone-500",
  },
  penalizacao: {
    pt: "Penalização",
    en: "Penalty",
    pillClass: "bg-red-100 text-red-900 border-red-300",
    dotClass: "bg-red-500",
  },
  por_validar: {
    pt: "Por validar",
    en: "Pending validation",
    pillClass: "bg-amber-100 text-amber-950 border-amber-400",
    dotClass: "bg-amber-600",
  },
  confirmado: {
    pt: "Confirmado",
    en: "Confirmed",
    pillClass: "bg-emerald-100 text-emerald-950 border-emerald-400",
    dotClass: "bg-emerald-600",
  },
  estornado: {
    pt: "Estornado",
    en: "Voided",
    pillClass: "bg-red-100 text-red-900 border-red-300",
    dotClass: "bg-red-500",
  },
  activa: {
    pt: "Activa",
    en: "Active",
    pillClass: "bg-emerald-100 text-emerald-950 border-emerald-400",
    dotClass: "bg-emerald-600",
  },
  encerrada: {
    pt: "Encerrada",
    en: "Closed",
    pillClass: "bg-stone-200 text-stone-800 border-stone-400",
    dotClass: "bg-stone-500",
  },
  nova: { pt: "Nova", en: "New", pillClass: "bg-amber-100 text-amber-950 border-amber-400", dotClass: "bg-amber-600" },
  novo: { pt: "Novo", en: "New", pillClass: "bg-amber-100 text-amber-950 border-amber-400", dotClass: "bg-amber-600" },
  lida: { pt: "Lida", en: "Read", pillClass: "bg-stone-200 text-stone-800 border-stone-400", dotClass: "bg-stone-500" },
  em_preparacao: { pt: "Em preparação", en: "Preparing", pillClass: "bg-amber-100 text-amber-950 border-amber-400", dotClass: "bg-amber-600" },
  pronta: { pt: "Pronta", en: "Ready", pillClass: "bg-emerald-100 text-emerald-950 border-emerald-400", dotClass: "bg-emerald-600" },
  entregue: { pt: "Entregue", en: "Delivered", pillClass: "bg-stone-200 text-stone-800 border-stone-400", dotClass: "bg-stone-500" },
  realizada: { pt: "Realizada", en: "Completed", pillClass: "bg-stone-200 text-stone-800 border-stone-400", dotClass: "bg-stone-500" },
  nao_compareceu: { pt: "Não compareceu", en: "No-show", pillClass: "bg-red-900 text-ivory border-red-950", dotClass: "bg-red-300" },
  em_contacto: { pt: "Em contacto", en: "In contact", pillClass: "bg-amber-100 text-amber-950 border-amber-400", dotClass: "bg-amber-600" },
  em_analise: { pt: "Em análise", en: "In review", pillClass: "bg-amber-100 text-amber-950 border-amber-400", dotClass: "bg-amber-600" },
  proposta_enviada: { pt: "Proposta enviada", en: "Proposal sent", pillClass: "bg-forest text-ivory border-forest", dotClass: "bg-gold-light" },
  fechado: { pt: "Fechado", en: "Closed", pillClass: "bg-emerald-100 text-emerald-950 border-emerald-400", dotClass: "bg-emerald-600" },
  cancelado: { pt: "Cancelado", en: "Cancelled", pillClass: "bg-red-100 text-red-900 border-red-300", dotClass: "bg-red-500" },
};
