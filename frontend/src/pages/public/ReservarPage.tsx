import { useState, type FormEvent } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { useMutation, useQuery } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { CheckCircle2 } from "lucide-react";
import { apiFetch } from "../../shared/api/client";
import type { PublicDisponibilidadeItem, PublicReservaOut } from "../../shared/types";
import {
  adicionarDiasISO,
  formatarData,
  formatarKz,
  hojeISO,
} from "../../shared/utils/format";
import { PublicLayout } from "./PublicLayout";

export function ReservarPage() {
  const { t } = useTranslation();
  const [searchParams] = useSearchParams();

  const tipoPreferido = searchParams.get("tipo");
  const [passo, setPasso] = useState<1 | 2 | 3>(1);

  const [entrada, setEntrada] = useState(() => searchParams.get("entrada") || hojeISO());
  const [saida, setSaida] = useState(
    () => searchParams.get("saida") || adicionarDiasISO(searchParams.get("entrada") || hojeISO(), 2)
  );
  const [hospedes, setHospedes] = useState(() => Number(searchParams.get("hospedes") || 2));
  const [suiteEscolhida, setSuiteEscolhida] = useState<PublicDisponibilidadeItem | null>(null);

  // Dados do hóspede
  const [nome, setNome] = useState("");
  const [biPassaporte, setBiPassaporte] = useState("");
  const [nacionalidade, setNacionalidade] = useState("Angolana");
  const [telefone, setTelefone] = useState("");
  const [email, setEmail] = useState("");
  const [formErro, setFormErro] = useState<string | null>(null);

  const [confirmada, setConfirmada] = useState<PublicReservaOut | null>(null);

  const {
    data: disponiveis = [],
    isFetching,
    error: erroDisp,
    refetch,
  } = useQuery({
    queryKey: ["public-disponibilidade", entrada, saida, hospedes],
    queryFn: () =>
      apiFetch<PublicDisponibilidadeItem[]>(
        `/api/public/disponibilidade?data_entrada=${entrada}&data_saida=${saida}&n_hospedes=${hospedes}`,
        { auth: false }
      ),
    enabled: Boolean(entrada && saida && saida > entrada),
  });

  const criarMutation = useMutation({
    mutationFn: (payload: {
      id_tipo: number;
      data_entrada: string;
      data_saida: string;
      n_hospedes: number;
      nome: string;
      bi_passaporte: string;
      nacionalidade: string;
      telefone: string;
      email: string;
    }) =>
      apiFetch<PublicReservaOut>("/api/public/reservas", {
        method: "POST",
        auth: false,
        body: payload,
      }),
    onSuccess: (res) => {
      setConfirmada(res);
      setPasso(3);
    },
    onError: (err) => {
      setFormErro(err instanceof Error ? err.message : "Erro ao registar reserva.");
    },
  });

  const handlePasso2Submit = (e: FormEvent) => {
    e.preventDefault();
    setFormErro(null);
    if (!suiteEscolhida) {
      setPasso(1);
      return;
    }
    if (nome.trim().length < 2 || biPassaporte.trim().length < 4 || telefone.trim().length < 6) {
      setFormErro("Preencha todos os campos obrigatórios com dados válidos.");
      return;
    }
    criarMutation.mutate({
      id_tipo: suiteEscolhida.id_tipo,
      data_entrada: entrada,
      data_saida: saida,
      n_hospedes: hospedes,
      nome: nome.trim(),
      bi_passaporte: biPassaporte.trim(),
      nacionalidade: nacionalidade.trim(),
      telefone: telefone.trim(),
      email: email.trim(),
    });
  };

  return (
    <PublicLayout>
      <section className="bg-forest text-ivory py-14 border-b border-gold/25">
        <div className="max-w-5xl mx-auto px-4 sm:px-6 lg:px-8">
          <p className="text-xs uppercase tracking-[0.24em] text-gold-light">
            Palmeiras Suite Hotel
          </p>
          <h1 className="font-display text-4xl mt-1">{t("booking.title")}</h1>

          {/* Indicador de 3 passos */}
          <div className="mt-8 flex flex-wrap gap-6 text-xs uppercase tracking-[0.16em]">
            {[
              { num: 1, label: t("booking.step1") },
              { num: 2, label: t("booking.step2") },
              { num: 3, label: t("booking.step3") },
            ].map((s) => (
              <span
                key={s.num}
                className={`pb-1 border-b-2 ${
                  passo === s.num
                    ? "border-gold text-gold-light font-semibold"
                    : "border-transparent text-ivory/55"
                }`}
              >
                {s.label}
              </span>
            ))}
          </div>
        </div>
      </section>

      <section className="py-12">
        <div className="max-w-5xl mx-auto px-4 sm:px-6 lg:px-8">
          {/* PASSO 1 */}
          {passo === 1 && (
            <div className="space-y-8">
              <div className="bg-ivory-paper border border-charcoal/15 p-5 rounded-sm grid grid-cols-1 sm:grid-cols-4 gap-4 items-end">
                <div>
                  <label className="block text-[11px] uppercase tracking-widest text-charcoal-muted mb-1">
                    {t("home.search.checkin")}
                  </label>
                  <input
                    type="date"
                    value={entrada}
                    min={hojeISO()}
                    onChange={(e) => {
                      setEntrada(e.target.value);
                      if (e.target.value >= saida) setSaida(adicionarDiasISO(e.target.value, 1));
                    }}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                </div>
                <div>
                  <label className="block text-[11px] uppercase tracking-widest text-charcoal-muted mb-1">
                    {t("home.search.checkout")}
                  </label>
                  <input
                    type="date"
                    value={saida}
                    min={adicionarDiasISO(entrada, 1)}
                    onChange={(e) => setSaida(e.target.value)}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                </div>
                <div>
                  <label className="block text-[11px] uppercase tracking-widest text-charcoal-muted mb-1">
                    {t("home.search.guests")}
                  </label>
                  <select
                    value={hospedes}
                    onChange={(e) => setHospedes(Number(e.target.value))}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  >
                    {[1, 2, 3, 4, 5].map((n) => (
                      <option key={n} value={n}>
                        {n}
                      </option>
                    ))}
                  </select>
                </div>
                <button
                  type="button"
                  onClick={() => refetch()}
                  className="py-2.5 px-4 text-xs uppercase tracking-[0.16em] bg-forest text-ivory hover:bg-forest-light rounded-sm"
                >
                  {t("booking.search")}
                </button>
              </div>

              {isFetching && (
                <p className="text-sm text-charcoal-muted">A verificar disponibilidade...</p>
              )}
              {erroDisp && (
                <p className="text-sm text-red-800">
                  {erroDisp instanceof Error ? erroDisp.message : "Erro ao consultar disponibilidade."}
                </p>
              )}

              {!isFetching && disponiveis.length === 0 && (
                <div className="p-6 border border-charcoal/15 bg-ivory-paper rounded-sm text-sm text-charcoal-muted">
                  Não existem suítes disponíveis para as datas e número de hóspedes seleccionados.
                </div>
              )}

              <div className="space-y-4">
                {disponiveis.map((item) => {
                  const destacada = tipoPreferido && Number(tipoPreferido) === item.id_tipo;
                  return (
                    <div
                      key={item.id_tipo}
                      className={`grid grid-cols-1 md:grid-cols-12 gap-6 p-5 bg-ivory-paper border rounded-sm items-center ${
                        destacada ? "border-gold" : "border-charcoal/15"
                      }`}
                    >
                      <div className="md:col-span-4">
                        <img
                          src={item.imagem}
                          alt={item.designacao}
                          className="w-full h-44 object-cover rounded-sm"
                        />
                      </div>
                      <div className="md:col-span-5 space-y-2">
                        <p className="text-[11px] uppercase tracking-widest text-gold-dark">
                          {t("booking.availableCount", { count: item.quartos_disponiveis })} ·{" "}
                          {t("home.suites.capacity", { count: item.capacidade })}
                        </p>
                        <h2 className="font-display text-2xl text-charcoal">{item.designacao}</h2>
                        <p className="text-sm text-charcoal-muted">{item.descricao}</p>
                      </div>
                      <div className="md:col-span-3 md:text-right space-y-3">
                        <div>
                          <span className="block text-xs text-charcoal-muted">
                            {t("booking.nights", { count: item.noites })}
                          </span>
                          <span className="font-display text-2xl text-forest">
                            {formatarKz(item.valor_total)}
                          </span>
                        </div>
                        <button
                          type="button"
                          onClick={() => {
                            setSuiteEscolhida(item);
                            setPasso(2);
                          }}
                          className="w-full md:w-auto px-5 py-2 text-xs uppercase tracking-[0.16em] bg-forest text-ivory hover:bg-forest-light rounded-sm"
                        >
                          {t("booking.selectSuite")}
                        </button>
                      </div>
                    </div>
                  );
                })}
              </div>
            </div>
          )}

          {/* PASSO 2 */}
          {passo === 2 && suiteEscolhida && (
            <div className="grid grid-cols-1 lg:grid-cols-12 gap-8">
              <form
                onSubmit={handlePasso2Submit}
                className="lg:col-span-7 bg-ivory-paper border border-charcoal/15 p-6 sm:p-8 rounded-sm space-y-5"
              >
                <h2 className="font-display text-2xl text-charcoal">{t("booking.step2")}</h2>

                {formErro && (
                  <div className="p-3 text-sm bg-red-900/10 border border-red-900/30 text-red-900 rounded-sm">
                    {formErro}
                  </div>
                )}

                <div>
                  <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                    {t("booking.fullName")} *
                  </label>
                  <input
                    type="text"
                    required
                    value={nome}
                    onChange={(e) => setNome(e.target.value)}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                </div>

                <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                  <div>
                    <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                      {t("booking.idDoc")} *
                    </label>
                    <input
                      type="text"
                      required
                      value={biPassaporte}
                      onChange={(e) => setBiPassaporte(e.target.value)}
                      className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                    />
                  </div>
                  <div>
                    <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                      {t("booking.nationality")} *
                    </label>
                    <input
                      type="text"
                      required
                      value={nacionalidade}
                      onChange={(e) => setNacionalidade(e.target.value)}
                      className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                    />
                  </div>
                </div>

                <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                  <div>
                    <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                      {t("booking.phone")} *
                    </label>
                    <input
                      type="tel"
                      required
                      value={telefone}
                      onChange={(e) => setTelefone(e.target.value)}
                      placeholder="+244 923 000 000"
                      className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                    />
                  </div>
                  <div>
                    <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                      {t("booking.email")} *
                    </label>
                    <input
                      type="email"
                      required
                      value={email}
                      onChange={(e) => setEmail(e.target.value)}
                      className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                    />
                  </div>
                </div>

                <div className="pt-3 flex items-center justify-between gap-4">
                  <button
                    type="button"
                    onClick={() => setPasso(1)}
                    className="px-4 py-2 text-xs uppercase tracking-wider border border-charcoal/30 text-charcoal rounded-sm"
                  >
                    {t("booking.back")}
                  </button>
                  <button
                    type="submit"
                    disabled={criarMutation.isPending}
                    className="px-6 py-2.5 text-xs uppercase tracking-[0.18em] bg-forest text-ivory hover:bg-forest-light rounded-sm disabled:opacity-60"
                  >
                    {criarMutation.isPending ? "A registar..." : t("booking.confirm")}
                  </button>
                </div>
              </form>

              <aside className="lg:col-span-5 bg-ivory-paper border border-gold/40 p-6 rounded-sm space-y-4 self-start">
                <p className="text-xs uppercase tracking-[0.2em] text-gold-dark">Resumo</p>
                <h3 className="font-display text-2xl text-charcoal">{suiteEscolhida.designacao}</h3>
                <dl className="text-sm space-y-2 border-t border-b border-charcoal/10 py-4">
                  <div className="flex justify-between">
                    <dt className="text-charcoal-muted">{t("home.search.checkin")}</dt>
                    <dd className="font-medium">{formatarData(entrada)}</dd>
                  </div>
                  <div className="flex justify-between">
                    <dt className="text-charcoal-muted">{t("home.search.checkout")}</dt>
                    <dd className="font-medium">{formatarData(saida)}</dd>
                  </div>
                  <div className="flex justify-between">
                    <dt className="text-charcoal-muted">{t("home.search.guests")}</dt>
                    <dd className="font-medium">{hospedes}</dd>
                  </div>
                  <div className="flex justify-between">
                    <dt className="text-charcoal-muted">Estadia</dt>
                    <dd className="font-medium">
                      {t("booking.nights", { count: suiteEscolhida.noites })}
                    </dd>
                  </div>
                </dl>
                <div className="flex justify-between items-baseline">
                  <span className="text-xs uppercase tracking-widest text-charcoal-muted">Total</span>
                  <span className="font-display text-3xl text-forest">
                    {formatarKz(suiteEscolhida.valor_total)}
                  </span>
                </div>
              </aside>
            </div>
          )}

          {/* PASSO 3: CONFIRMAÇÃO */}
          {passo === 3 && confirmada && (
            <div className="max-w-2xl mx-auto bg-ivory-paper border border-gold/50 p-8 sm:p-10 rounded-sm text-center space-y-5">
              <CheckCircle2 className="w-10 h-10 text-forest mx-auto" strokeWidth={1.5} />
              <h2 className="font-display text-3xl text-charcoal">{t("booking.successTitle")}</h2>
              <p className="text-sm text-charcoal-muted leading-relaxed">
                {t("booking.successDesc")}
              </p>

              <div className="py-4 px-6 bg-forest text-ivory rounded-sm inline-block">
                <span className="block text-[10px] uppercase tracking-[0.24em] text-gold-light">
                  {t("booking.codeLabel")}
                </span>
                <span className="font-display text-3xl tracking-widest">{confirmada.codigo}</span>
              </div>

              <dl className="text-sm text-left border-t border-b border-charcoal/10 py-4 space-y-2">
                <div className="flex justify-between">
                  <dt className="text-charcoal-muted">Hóspede</dt>
                  <dd className="font-medium">{confirmada.cliente_nome}</dd>
                </div>
                <div className="flex justify-between">
                  <dt className="text-charcoal-muted">Suíte</dt>
                  <dd className="font-medium">
                    {confirmada.tipo_designacao} (Quarto {confirmada.quarto_numero})
                  </dd>
                </div>
                <div className="flex justify-between">
                  <dt className="text-charcoal-muted">Datas</dt>
                  <dd className="font-medium">
                    {formatarData(confirmada.data_entrada)} — {formatarData(confirmada.data_saida)}
                  </dd>
                </div>
                <div className="flex justify-between">
                  <dt className="text-charcoal-muted">Total</dt>
                  <dd className="font-semibold text-forest">{formatarKz(confirmada.valor_total)}</dd>
                </div>
              </dl>

              <div className="pt-2 flex flex-wrap justify-center gap-4">
                <Link
                  to="/consultar-reserva"
                  className="px-5 py-2 text-xs uppercase tracking-wider border border-forest text-forest rounded-sm hover:bg-forest hover:text-ivory"
                >
                  {t("nav.checkReservation")}
                </Link>
                <Link
                  to="/"
                  className="px-5 py-2 text-xs uppercase tracking-wider bg-forest text-ivory rounded-sm hover:bg-forest-light"
                >
                  {t("nav.home")}
                </Link>
              </div>
            </div>
          )}
        </div>
      </section>
    </PublicLayout>
  );
}
