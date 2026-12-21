import { useEffect, useState, type FormEvent, type ReactNode } from "react";
import { Link, NavLink } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { Menu, X } from "lucide-react";
import { apiFetch } from "../../shared/api/client";
import type { HotelInfo } from "../../shared/types";
import { Logo } from "../../shared/components/Logo";

export function PublicLayout({ children }: { children: ReactNode }) {
  const { t, i18n } = useTranslation();
  const [scrolled, setScrolled] = useState(false);
  const [mobileOpen, setMobileOpen] = useState(false);

  const [newsEmail, setNewsEmail] = useState("");
  const [newsConsent, setNewsConsent] = useState(false);
  const [newsStatus, setNewsStatus] = useState<string | null>(null);
  const [newsError, setNewsError] = useState<string | null>(null);

  const { data: hotel } = useQuery({
    queryKey: ["public-hotel-info"],
    queryFn: () => apiFetch<HotelInfo>("/api/public/hotel-info", { auth: false }),
    staleTime: 1000 * 60 * 10,
  });

  useEffect(() => {
    const onScroll = () => setScrolled(window.scrollY > 36);
    window.addEventListener("scroll", onScroll, { passive: true });
    return () => window.removeEventListener("scroll", onScroll);
  }, []);

  const navLinks = [
    { to: "/", label: t("nav.home"), end: true },
    { to: "/quartos", label: t("nav.rooms") },
    { to: "/restaurantes", label: t("nav.dining") },
    { to: "/jool", label: "Jool Chocolate" },
    { to: "/viagens", label: t("nav.travel") },
    { to: "/eventos", label: t("nav.events") },
    { to: "/spa", label: t("nav.spa") },
    { to: "/contacto", label: t("nav.contact") },
  ];

  const changeLang = (lng: "pt" | "en") => {
    i18n.changeLanguage(lng);
  };

  const handleNewsletter = async (e: FormEvent) => {
    e.preventDefault();
    setNewsStatus(null);
    setNewsError(null);
    if (!newsEmail.trim()) {
      setNewsError("Indique o seu endereço de e-mail.");
      return;
    }
    if (!newsConsent) {
      setNewsError("É necessário aceitar o consentimento.");
      return;
    }
    try {
      const res = await apiFetch<{ mensagem: string }>("/api/public/newsletter", {
        method: "POST",
        auth: false,
        body: { email: newsEmail.trim(), consentimento: true },
      });
      setNewsStatus(res.mensagem);
      setNewsEmail("");
      setNewsConsent(false);
    } catch (err) {
      setNewsError(err instanceof Error ? err.message : "Erro ao subscrever.");
    }
  };

  return (
    <div className="min-h-screen flex flex-col bg-ivory text-charcoal">
      {/* Cabeçalho fixo no topo */}
      <header
        className={`fixed top-0 inset-x-0 z-40 bg-forest text-ivory border-b border-gold/25 transition-all duration-300 ${
          scrolled ? "py-2.5 shadow-sm" : "py-4"
        }`}
      >
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 flex items-center justify-between gap-4">
          <Link to="/" aria-label="Palmeiras Suite Hotel">
            <Logo compact={scrolled} variant="light" />
          </Link>

          <nav className="hidden xl:flex items-center gap-6" aria-label="Navegação principal">
            {navLinks.map((item) => (
              <NavLink
                key={item.to}
                to={item.to}
                end={item.end}
                className={({ isActive }) =>
                  `text-xs uppercase tracking-[0.14em] transition-colors whitespace-nowrap ${
                    isActive ? "text-gold-light" : "text-ivory/85 hover:text-ivory"
                  }`
                }
              >
                {item.label}
              </NavLink>
            ))}
          </nav>

          <div className="flex items-center gap-3">
            <div
              className="hidden sm:flex items-center border border-ivory/25 rounded-sm text-[11px] tracking-widest"
              role="group"
              aria-label="Idioma"
            >
              <button
                type="button"
                onClick={() => changeLang("pt")}
                className={`px-2 py-1 transition-colors ${
                  i18n.language === "pt" ? "bg-ivory text-forest font-semibold" : "text-ivory/80"
                }`}
              >
                PT
              </button>
              <button
                type="button"
                onClick={() => changeLang("en")}
                className={`px-2 py-1 transition-colors ${
                  i18n.language === "en" ? "bg-ivory text-forest font-semibold" : "text-ivory/80"
                }`}
              >
                EN
              </button>
            </div>

            <Link
              to="/reservar"
              className="px-4 py-1.5 text-xs uppercase tracking-[0.16em] border border-ivory/75 text-ivory hover:bg-ivory hover:text-forest rounded-sm transition-colors whitespace-nowrap"
            >
              {t("nav.book")}
            </Link>

            <button
              type="button"
              onClick={() => setMobileOpen((prev) => !prev)}
              className="xl:hidden p-1.5 text-ivory border border-ivory/25 rounded-sm"
              aria-label="Abrir navegação"
            >
              {mobileOpen ? <X className="w-5 h-5" /> : <Menu className="w-5 h-5" />}
            </button>
          </div>
        </div>

        {/* Menu móvel */}
        {mobileOpen && (
          <div className="xl:hidden bg-forest-dark border-t border-gold/20 px-4 py-4 space-y-2">
            {navLinks.map((item) => (
              <NavLink
                key={item.to}
                to={item.to}
                end={item.end}
                onClick={() => setMobileOpen(false)}
                className={({ isActive }) =>
                  `block py-2 text-xs uppercase tracking-[0.16em] ${
                    isActive ? "text-gold-light" : "text-ivory/90"
                  }`
                }
              >
                {item.label}
              </NavLink>
            ))}
            <div className="pt-2 border-t border-ivory/15 flex items-center justify-between">
              <div className="flex items-center gap-2 text-xs">
                <button
                  type="button"
                  onClick={() => changeLang("pt")}
                  className={i18n.language === "pt" ? "text-gold-light font-semibold" : "text-ivory/75"}
                >
                  PT
                </button>
                <span className="text-ivory/30">|</span>
                <button
                  type="button"
                  onClick={() => changeLang("en")}
                  className={i18n.language === "en" ? "text-gold-light font-semibold" : "text-ivory/75"}
                >
                  EN
                </button>
              </div>
              <Link
                to="/consultar-reserva"
                onClick={() => setMobileOpen(false)}
                className="text-xs text-gold-light underline"
              >
                {t("nav.checkReservation")}
              </Link>
            </div>
          </div>
        )}
      </header>

      {/* Conteúdo principal */}
      <main className="flex-1 pt-[68px]">{children}</main>

      {/* Rodapé editorial */}
      <footer className="bg-forest text-ivory border-t border-gold/30">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-14 grid grid-cols-1 md:grid-cols-12 gap-10">
          {/* Coluna Marca & Contactos fictícios */}
          <div className="md:col-span-4 space-y-4">
            <Logo variant="light" />
            <p className="text-sm text-ivory/80 leading-relaxed pt-2">
              {hotel?.morada ??
                "Avenida Pedro de Castro Van-Dúnem Loy, Lote 14, Talatona, Luanda Sul, Angola"}
            </p>
            <div className="text-sm space-y-1 text-ivory/90">
              <p>
                <span className="text-gold-light uppercase text-[11px] tracking-widest mr-2">
                  Tel
                </span>
                <a href={`tel:${hotel?.telefone ?? "+244222000100"}`} className="hover:underline">
                  {hotel?.telefone ?? "+244 222 000 100"}
                </a>
              </p>
              <p>
                <span className="text-gold-light uppercase text-[11px] tracking-widest mr-2">
                  E-mail
                </span>
                <a
                  href={`mailto:${hotel?.email ?? "reservas@palmeirassuite.ao"}`}
                  className="hover:underline"
                >
                  {hotel?.email ?? "reservas@palmeirassuite.ao"}
                </a>
              </p>
            </div>
            <div className="flex items-center gap-4 pt-2 text-xs uppercase tracking-widest text-gold-light">
              <a
                href={hotel?.redes_sociais.instagram ?? "#"}
                target="_blank"
                rel="noreferrer"
                className="hover:text-ivory"
              >
                Instagram
              </a>
              <a
                href={hotel?.redes_sociais.linkedin ?? "#"}
                target="_blank"
                rel="noreferrer"
                className="hover:text-ivory"
              >
                LinkedIn
              </a>
              <a
                href={hotel?.redes_sociais.facebook ?? "#"}
                target="_blank"
                rel="noreferrer"
                className="hover:text-ivory"
              >
                Facebook
              </a>
            </div>
          </div>

          {/* Coluna Atalhos secundários */}
          <div className="md:col-span-4 space-y-3">
            <h3 className="text-xs uppercase tracking-[0.2em] text-gold-light">
              {t("footer.links")}
            </h3>
            <ul className="grid grid-cols-2 gap-y-2 gap-x-4 text-sm text-ivory/85">
              <li>
                <Link to="/sobre" className="hover:text-gold-light">
                  {t("nav.about")}
                </Link>
              </li>
              <li>
                <Link to="/servicos" className="hover:text-gold-light">
                  {t("nav.services")}
                </Link>
              </li>
              <li>
                <Link to="/novidades" className="hover:text-gold-light">
                  {t("nav.news")}
                </Link>
              </li>
              <li>
                <Link to="/consultar-reserva" className="hover:text-gold-light">
                  {t("nav.checkReservation")}
                </Link>
              </li>
              <li>
                <Link to="/contacto" className="hover:text-gold-light">
                  {t("nav.viewMap")}
                </Link>
              </li>
              <li>
                <a
                  href={`tel:${hotel?.telefone ?? "+244222000100"}`}
                  className="hover:text-gold-light"
                >
                  {t("nav.call")}
                </a>
              </li>
            </ul>

            <div className="pt-4 flex items-center gap-3 text-xs">
              <span className="text-ivory/60 uppercase tracking-widest">Idioma:</span>
              <button
                type="button"
                onClick={() => changeLang("pt")}
                className={i18n.language === "pt" ? "text-gold-light font-semibold" : "text-ivory/75"}
              >
                PT
              </button>
              <span className="text-ivory/30">|</span>
              <button
                type="button"
                onClick={() => changeLang("en")}
                className={i18n.language === "en" ? "text-gold-light font-semibold" : "text-ivory/75"}
              >
                EN
              </button>
            </div>
          </div>

          {/* Coluna Newsletter */}
          <div className="md:col-span-4 space-y-3">
            <h3 className="text-xs uppercase tracking-[0.2em] text-gold-light">
              {t("footer.newsletterTitle")}
            </h3>
            <p className="text-sm text-ivory/80">{t("footer.newsletterDesc")}</p>
            <form onSubmit={handleNewsletter} className="space-y-3">
              <input
                type="email"
                value={newsEmail}
                onChange={(e) => setNewsEmail(e.target.value)}
                placeholder={t("footer.newsletterPlaceholder")}
                className="w-full px-3 py-2 text-sm bg-forest-dark border border-ivory/25 text-ivory placeholder:text-ivory/45 rounded-sm focus:border-gold"
              />
              <label className="flex items-start gap-2 text-xs text-ivory/80 cursor-pointer">
                <input
                  type="checkbox"
                  checked={newsConsent}
                  onChange={(e) => setNewsConsent(e.target.checked)}
                  className="mt-0.5 accent-gold"
                />
                <span>{t("footer.newsletterConsent")}</span>
              </label>
              <button
                type="submit"
                className="px-5 py-2 text-xs uppercase tracking-[0.18em] border border-gold text-gold-light hover:bg-gold hover:text-forest transition-colors rounded-sm"
              >
                {t("footer.subscribe")}
              </button>
              {newsStatus && <p className="text-xs text-emerald-300">{newsStatus}</p>}
              {newsError && <p className="text-xs text-amber-300">{newsError}</p>}
            </form>
          </div>
        </div>

        {/* Barra inferior com botão discreto Área do colaborador */}
        <div className="border-t border-ivory/15">
          <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-4 flex flex-col sm:flex-row items-center justify-between gap-2 text-xs text-ivory/65">
            <p>{t("footer.rights", { year: new Date().getFullYear() })}</p>
            <Link
              to="/login"
              className="text-ivory/70 hover:text-gold-light underline-offset-4 hover:underline transition-colors"
            >
              {t("footer.staffArea")}
            </Link>
          </div>
        </div>
      </footer>
    </div>
  );
}
