import { useState, type ReactNode } from "react";
import { NavLink, useNavigate } from "react-router-dom";
import { LogOut, Menu, X } from "lucide-react";
import { useAuth } from "../auth/AuthContext";
import { Logo } from "./Logo";

export interface AppShellMenuItem {
  label: string;
  to: string;
  icon?: ReactNode;
  end?: boolean;
}

export interface AppShellProps {
  pageTitle: string;
  menuItems: AppShellMenuItem[];
  rightPanel?: ReactNode;
  children: ReactNode;
}

const PERFIL_LABELS: Record<string, string> = {
  administrador: "Administrador",
  recepcionista: "Recepcionista",
  gestor: "Gestor de Alojamento",
  empregado_mesa: "Empregado de Mesa",
  cozinha: "Cozinha",
  governanta: "Governanta",
  limpeza: "Limpeza",
  tecnico_manutencao: "Técnico de Manutenção",
  gestor_rh: "Gestor de RH",
  contabilista: "Contabilista",
};

/**
 * Layout padrão reutilizável para todos os módulos do Sistema HotelGest (M1–M4).
 * Cabeçalho verde-floresta + menu principal à esquerda + conteúdo ao centro + painel direito.
 */
export function AppShell({ pageTitle, menuItems, rightPanel, children }: AppShellProps) {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const [menuAberto, setMenuAberto] = useState(false);

  const handleLogout = () => {
    logout();
    navigate("/login");
  };

  return (
    <div className="min-h-screen flex flex-col bg-ivory text-charcoal">
      {/* Cabeçalho padrão */}
      <header className="no-print sticky top-0 z-30 bg-forest text-ivory border-b border-gold/30">
        <div className="px-4 lg:px-6 h-16 flex items-center justify-between gap-4">
          <div className="flex items-center gap-4">
            <button
              type="button"
              onClick={() => setMenuAberto((prev) => !prev)}
              className="lg:hidden p-1.5 text-ivory hover:text-gold-light border border-ivory/20 rounded-sm"
              aria-label="Abrir menu"
            >
              {menuAberto ? <X className="w-5 h-5" /> : <Menu className="w-5 h-5" />}
            </button>
            <Logo compact variant="light" />
            <div className="hidden sm:block h-6 w-px bg-ivory/20" />
            <h1 className="hidden sm:block font-display text-lg tracking-wide text-ivory/95">
              {pageTitle}
            </h1>
          </div>

          <div className="flex items-center gap-4 text-sm">
            {user && (
              <div className="text-right leading-tight">
                <div className="font-medium text-ivory">
                  {user.nome_funcionario || user.username}
                </div>
                <div className="text-[11px] uppercase tracking-wider text-gold-light">
                  {PERFIL_LABELS[user.perfil] ?? user.perfil}
                </div>
              </div>
            )}
            <button
              type="button"
              onClick={handleLogout}
              className="inline-flex items-center gap-1.5 px-3 py-1.5 text-xs uppercase tracking-wider border border-ivory/40 text-ivory hover:border-gold-light hover:text-gold-light rounded-sm transition-colors"
            >
              <LogOut className="w-3.5 h-3.5" strokeWidth={1.5} />
              <span className="hidden sm:inline">Terminar sessão</span>
            </button>
          </div>
        </div>
      </header>

      {/* Corpo em 3 colunas (menu esquerdo | conteúdo | painel secundário) */}
      <div className="flex-1 flex flex-col lg:flex-row">
        {/* Menu principal à esquerda */}
        <aside
          className={`no-print lg:w-60 shrink-0 bg-ivory-paper border-b lg:border-b-0 lg:border-r border-charcoal/10 ${
            menuAberto ? "block" : "hidden lg:block"
          }`}
        >
          <div className="p-4 border-b border-charcoal/10 lg:hidden">
            <p className="text-xs uppercase tracking-widest text-charcoal-muted">{pageTitle}</p>
          </div>
          <nav className="p-3 space-y-1" aria-label="Menu do módulo">
            {menuItems.map((item) => (
              <NavLink
                key={item.to}
                to={item.to}
                end={item.end}
                onClick={() => setMenuAberto(false)}
                className={({ isActive }) =>
                  `flex items-center gap-2.5 px-3 py-2 text-sm rounded-sm transition-colors ${
                    isActive
                      ? "bg-forest text-ivory font-medium"
                      : "text-charcoal hover:bg-ivory-warm"
                  }`
                }
              >
                {item.icon && <span className="shrink-0 opacity-85">{item.icon}</span>}
                <span>{item.label}</span>
              </NavLink>
            ))}
          </nav>
        </aside>

        {/* Conteúdo principal ao centro */}
        <main className="flex-1 min-w-0 p-4 sm:p-6 lg:p-8">{children}</main>

        {/* Painel secundário à direita (alertas e atalhos) */}
        {rightPanel && (
          <aside className="no-print w-full lg:w-72 shrink-0 bg-ivory-paper border-t lg:border-t-0 lg:border-l border-charcoal/10 p-4 lg:p-5">
            {rightPanel}
          </aside>
        )}
      </div>
    </div>
  );
}
