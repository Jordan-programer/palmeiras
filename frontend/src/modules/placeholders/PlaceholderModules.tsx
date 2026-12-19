import { Link } from "react-router-dom";
import { Building2, ClipboardList, Utensils, Wrench, Users } from "lucide-react";
import { AppShell, type AppShellMenuItem } from "../../shared/components/AppShell";

function ModuloPlaceholder({
  titulo,
  descricao,
  menu,
}: {
  titulo: string;
  descricao: string;
  menu: AppShellMenuItem[];
}) {
  return (
    <AppShell pageTitle={titulo} menuItems={menu}>
      <div className="max-w-2xl bg-ivory-paper border border-gold/40 p-8 rounded-sm space-y-4">
        <span className="inline-block px-2.5 py-0.5 text-[11px] uppercase tracking-widest bg-gold/20 text-gold-dark border border-gold/40 rounded-sm">
          Integração Modular
        </span>
        <h2 className="font-display text-3xl text-charcoal">{titulo}</h2>
        <p className="text-sm text-charcoal-muted leading-relaxed">
          Módulo em desenvolvimento por outro membro do grupo. A autenticação comum, o controlo
          de perfis e o layout padrão (AppShell) já se encontram activos para este módulo.
        </p>
        <p className="text-xs text-charcoal-subtle">{descricao}</p>
      </div>
    </AppShell>
  );
}

export function RestaurantePlaceholderPage() {
  return (
    <ModuloPlaceholder
      titulo="Módulo 2 — Restaurante e Serviços"
      descricao="Responsável pela gestão de mesas, pedidos, cozinha e lançamento de consumos na hospedagem."
      menu={[{ label: "Visão Geral", to: "/restaurante", icon: <Utensils className="w-4 h-4" />, end: true }]}
    />
  );
}

export function HousekeepingPlaceholderPage() {
  return (
    <ModuloPlaceholder
      titulo="Módulo 3 — Housekeeping e Manutenção"
      descricao="Responsável pela limpeza de quartos após check-out e gestão de ordens de manutenção."
      menu={[{ label: "Visão Geral", to: "/housekeeping", icon: <Wrench className="w-4 h-4" />, end: true }]}
    />
  );
}

export function RhFinanceiroPlaceholderPage() {
  return (
    <ModuloPlaceholder
      titulo="Módulo 4 — Recursos Humanos e Financeiro"
      descricao="Responsável pela gestão de funcionários, folhas salariais e facturação consolidada."
      menu={[{ label: "Visão Geral", to: "/rh-financeiro", icon: <Users className="w-4 h-4" />, end: true }]}
    />
  );
}

export function AdminOverviewPage() {
  const menu: AppShellMenuItem[] = [
    { label: "Visão Global", to: "/admin", icon: <Building2 className="w-4 h-4" />, end: true },
    { label: "M1 · Reservas (leitura)", to: "/reservas", icon: <ClipboardList className="w-4 h-4" /> },
    { label: "M2 · Restaurante", to: "/restaurante", icon: <Utensils className="w-4 h-4" /> },
    { label: "M3 · Housekeeping", to: "/housekeeping", icon: <Wrench className="w-4 h-4" /> },
    { label: "M4 · RH e Financeiro", to: "/rh-financeiro", icon: <Users className="w-4 h-4" /> },
  ];

  return (
    <AppShell pageTitle="Administração Geral" menuItems={menu}>
      <div className="space-y-6">
        <div>
          <h2 className="font-display text-3xl text-charcoal">Administração do Sistema HotelGest</h2>
          <p className="text-sm text-charcoal-muted mt-1">
            O perfil Administrador possui acesso de consulta transversal aos quatro módulos.
          </p>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
          <Link
            to="/reservas"
            className="p-6 bg-ivory-paper border border-charcoal/15 hover:border-gold rounded-sm transition-colors space-y-2"
          >
            <p className="text-[11px] uppercase tracking-widest text-gold-dark">Módulo 1 (Activo)</p>
            <h3 className="font-display text-2xl text-charcoal">Reservas e Recepção</h3>
            <p className="text-sm text-charcoal-muted">
              Consultar ocupação, mapa de quartos, reservas, tarifas e relatórios.
            </p>
          </Link>

          <Link
            to="/restaurante"
            className="p-6 bg-ivory-paper border border-charcoal/15 hover:border-gold rounded-sm transition-colors space-y-2"
          >
            <p className="text-[11px] uppercase tracking-widest text-charcoal-subtle">Módulo 2</p>
            <h3 className="font-display text-2xl text-charcoal">Restaurante e Serviços</h3>
            <p className="text-sm text-charcoal-muted">Módulo em desenvolvimento por outro membro do grupo.</p>
          </Link>

          <Link
            to="/housekeeping"
            className="p-6 bg-ivory-paper border border-charcoal/15 hover:border-gold rounded-sm transition-colors space-y-2"
          >
            <p className="text-[11px] uppercase tracking-widest text-charcoal-subtle">Módulo 3</p>
            <h3 className="font-display text-2xl text-charcoal">Housekeeping e Manutenção</h3>
            <p className="text-sm text-charcoal-muted">Módulo em desenvolvimento por outro membro do grupo.</p>
          </Link>

          <Link
            to="/rh-financeiro"
            className="p-6 bg-ivory-paper border border-charcoal/15 hover:border-gold rounded-sm transition-colors space-y-2"
          >
            <p className="text-[11px] uppercase tracking-widest text-charcoal-subtle">Módulo 4</p>
            <h3 className="font-display text-2xl text-charcoal">Recursos Humanos e Financeiro</h3>
            <p className="text-sm text-charcoal-muted">Módulo em desenvolvimento por outro membro do grupo.</p>
          </Link>
        </div>
      </div>
    </AppShell>
  );
}
