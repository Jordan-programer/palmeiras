import type { ReactNode } from "react";
import { Link } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import {
  BarChart3,
  BedDouble,
  CalendarCheck,
  CalendarSearch,
  CreditCard,
  Grid2x2,
  Inbox,
  LayoutDashboard,
  LogIn,
  LogOut,
  QrCode,
  Settings,
  ShieldCheck,
  Users,
} from "lucide-react";
import { apiFetch } from "../../shared/api/client";
import { useAuth } from "../../shared/auth/AuthContext";
import type { PainelM1 } from "../../shared/types";
import { AppShell, type AppShellMenuItem } from "../../shared/components/AppShell";

const MENU_M1_BASE: AppShellMenuItem[] = [
  { label: "Painel", to: "/reservas", icon: <LayoutDashboard className="w-4 h-4" />, end: true },
  { label: "Mapa de Quartos", to: "/reservas/mapa", icon: <Grid2x2 className="w-4 h-4" /> },
  {
    label: "Disponibilidade",
    to: "/reservas/disponibilidade",
    icon: <CalendarSearch className="w-4 h-4" />,
  },
  { label: "Reservas", to: "/reservas/lista", icon: <CalendarCheck className="w-4 h-4" /> },
  { label: "Check-in", to: "/reservas/checkin", icon: <LogIn className="w-4 h-4" /> },
  { label: "Check-out", to: "/reservas/checkout", icon: <LogOut className="w-4 h-4" /> },
  { label: "Scanner QR", to: "/reservas/scanner", icon: <QrCode className="w-4 h-4" /> },
  { label: "Clientes", to: "/reservas/clientes", icon: <Users className="w-4 h-4" /> },
  {
    label: "Quartos e Tarifas",
    to: "/reservas/quartos-tarifas",
    icon: <BedDouble className="w-4 h-4" />,
  },
  { label: "Pagamentos", to: "/reservas/pagamentos", icon: <CreditCard className="w-4 h-4" /> },
  {
    label: "Caixa e Fecho de Dia",
    to: "/reservas/caixa-auditoria",
    icon: <ShieldCheck className="w-4 h-4" />,
  },
  { label: "Relatórios", to: "/reservas/relatorios", icon: <BarChart3 className="w-4 h-4" /> },
  { label: "Pedidos do site", to: "/reservas/pedidos-site", icon: <Inbox className="w-4 h-4" /> },
];

export function ReservasShell({
  pageTitle,
  children,
}: {
  pageTitle: string;
  children: ReactNode;
}) {
  const { user } = useAuth();
  const isGestorOuAdmin = user?.perfil === "gestor" || user?.perfil === "administrador";
  const menuItems: AppShellMenuItem[] = isGestorOuAdmin
    ? [
        ...MENU_M1_BASE,
        {
          label: "Configurações",
          to: "/reservas/configuracoes",
          icon: <Settings className="w-4 h-4" />,
        },
      ]
    : MENU_M1_BASE;

  const { data: painel } = useQuery({
    queryKey: ["m1-painel-resumo"],
    queryFn: () => apiFetch<PainelM1>("/api/reservas/painel"),
    refetchInterval: 30000,
  });

  const { data: inboxResumo } = useQuery({
    queryKey: ["m1-inbox-resumo"],
    queryFn: () => apiFetch<{ total_por_tratar: number }>("/api/reservas/site-inbox/resumo"),
    refetchInterval: 30000,
  });

  const menuComBadge = menuItems.map((m) =>
    m.to === "/reservas/pedidos-site" && (inboxResumo?.total_por_tratar ?? 0) > 0
      ? { ...m, label: `Pedidos do site (${inboxResumo?.total_por_tratar})` }
      : m
  );

  const rightPanel = (
    <div className="space-y-6">
      <div>
        <h2 className="text-xs uppercase tracking-[0.2em] text-gold-dark font-semibold mb-3">
          Alertas do Dia
        </h2>
        <div className="space-y-2.5 text-sm">
          <div className="p-3 bg-ivory border border-amber-800/25 rounded-sm">
            <p className="font-medium text-charcoal">
              {painel?.reservas_pendentes ?? 0} reserva(s) pendente(s)
            </p>
            <p className="text-xs text-charcoal-muted mt-0.5">
              Aguardar confirmação da recepção.
            </p>
          </div>
          <div className="p-3 bg-ivory border border-charcoal/15 rounded-sm">
            <p className="font-medium text-charcoal">
              {painel?.por_limpar ?? 0} quarto(s) por limpar
            </p>
            <p className="text-xs text-charcoal-muted mt-0.5">
              Estado actualizado pelo Housekeeping.
            </p>
          </div>
          <div className="p-3 bg-ivory border border-charcoal/15 rounded-sm">
            <p className="font-medium text-charcoal">
              {painel?.chegadas_hoje.length ?? 0} chegada(s) · {painel?.partidas_hoje.length ?? 0}{" "}
              partida(s)
            </p>
            <p className="text-xs text-charcoal-muted mt-0.5">Movimento previsto para hoje.</p>
          </div>
        </div>
      </div>

      <div>
        <h2 className="text-xs uppercase tracking-[0.2em] text-gold-dark font-semibold mb-3">
          Atalhos Rápidos
        </h2>
        <div className="space-y-2 text-xs uppercase tracking-wider">
          <Link
            to="/reservas/checkin"
            className="block w-full text-center py-2 px-3 bg-forest text-ivory hover:bg-forest-light rounded-sm transition-colors"
          >
            Novo Check-in
          </Link>
          <Link
            to="/reservas/checkout"
            className="block w-full text-center py-2 px-3 border border-forest text-forest hover:bg-forest hover:text-ivory rounded-sm transition-colors"
          >
            Realizar Check-out
          </Link>
          <Link
            to="/reservas/lista"
            className="block w-full text-center py-2 px-3 border border-charcoal/25 text-charcoal hover:bg-ivory-warm rounded-sm transition-colors"
          >
            Nova Reserva
          </Link>
        </div>
      </div>
    </div>
  );

  return (
    <AppShell pageTitle={pageTitle} menuItems={menuComBadge} rightPanel={rightPanel}>
      {children}
    </AppShell>
  );
}
