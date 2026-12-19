import { useState, type FormEvent } from "react";
import { Link, Navigate, useNavigate } from "react-router-dom";
import { Eye, EyeOff, ArrowLeft } from "lucide-react";
import { useAuth } from "../shared/auth/AuthContext";
import { obterRotaInicial } from "../shared/auth/rotas";
import { Logo } from "../shared/components/Logo";

export function LoginPage() {
  const { user, login } = useAuth();
  const navigate = useNavigate();

  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [mostrarPass, setMostrarPass] = useState(false);
  const [erro, setErro] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  if (user) {
    return <Navigate to={obterRotaInicial(user.perfil)} replace />;
  }

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setErro(null);
    if (!username.trim() || !password) {
      setErro("Introduza o nome de utilizador e a palavra-passe.");
      return;
    }
    setSubmitting(true);
    try {
      const info = await login(username.trim(), password);
      navigate(obterRotaInicial(info.perfil), { replace: true });
    } catch (err) {
      setErro(err instanceof Error ? err.message : "Não foi possível iniciar sessão.");
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="min-h-screen bg-ivory flex flex-col justify-between">
      <header className="bg-forest text-ivory py-4 px-6 border-b border-gold/25 flex items-center justify-between">
        <Logo compact variant="light" />
        <Link
          to="/"
          className="inline-flex items-center gap-1.5 text-xs uppercase tracking-wider text-ivory/80 hover:text-gold-light"
        >
          <ArrowLeft className="w-3.5 h-3.5" />
          <span>Voltar ao site</span>
        </Link>
      </header>

      <main className="flex-1 flex items-center justify-center p-4">
        <div className="w-full max-w-md bg-ivory-paper border border-charcoal/15 p-8 rounded-sm space-y-6">
          <div className="space-y-1">
            <p className="text-[11px] uppercase tracking-[0.22em] text-gold-dark">
              Sistema HotelGest
            </p>
            <h1 className="font-display text-3xl text-charcoal">Área do Colaborador</h1>
            <p className="text-sm text-charcoal-muted">
              Acesso reservado à equipa do Palmeiras Suite Hotel.
            </p>
          </div>

          {erro && (
            <div
              role="alert"
              className="p-3 text-sm bg-red-900/10 border border-red-900/30 text-red-900 rounded-sm"
            >
              {erro}
            </div>
          )}

          <form onSubmit={handleSubmit} className="space-y-4">
            <div>
              <label
                htmlFor="login-username"
                className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1"
              >
                Utilizador
              </label>
              <input
                id="login-username"
                type="text"
                autoComplete="username"
                required
                value={username}
                onChange={(e) => setUsername(e.target.value)}
                className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
              />
            </div>

            <div>
              <label
                htmlFor="login-password"
                className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1"
              >
                Palavra-passe
              </label>
              <div className="relative">
                <input
                  id="login-password"
                  type={mostrarPass ? "text" : "password"}
                  autoComplete="current-password"
                  required
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                  className="w-full px-3 py-2 pr-10 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                />
                <button
                  type="button"
                  onClick={() => setMostrarPass((prev) => !prev)}
                  className="absolute inset-y-0 right-0 px-3 text-charcoal-muted hover:text-charcoal"
                  aria-label={mostrarPass ? "Ocultar palavra-passe" : "Mostrar palavra-passe"}
                >
                  {mostrarPass ? (
                    <EyeOff className="w-4 h-4" strokeWidth={1.5} />
                  ) : (
                    <Eye className="w-4 h-4" strokeWidth={1.5} />
                  )}
                </button>
              </div>
            </div>

            <button
              type="submit"
              disabled={submitting}
              className="w-full py-2.5 px-4 text-xs uppercase tracking-[0.18em] bg-forest text-ivory hover:bg-forest-light rounded-sm transition-colors disabled:opacity-60"
            >
              {submitting ? "A autenticar..." : "Entrar"}
            </button>
          </form>
        </div>
      </main>

      <footer className="py-4 text-center text-xs text-charcoal-subtle">
        HotelGest · Palmeiras Suite Hotel — Talatona, Luanda Sul
      </footer>
    </div>
  );
}
