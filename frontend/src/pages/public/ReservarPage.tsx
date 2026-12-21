import { useEffect, useState, type FormEvent } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { CheckCircle2, ChevronDown, ChevronUp } from "lucide-react";
import { apiFetch } from "../../shared/api/client";
import type {
  MetodoPagamento,
  PublicDisponibilidadeItem,
  PublicReservaOut,
} from "../../shared/types";
import { adicionarDiasISO, formatarData, formatarKz, hojeISO } from "../../shared/utils/format";
import { SuitePhotoCarousel } from "../../shared/ui/SuitePhotoCarousel";
import {
  estadiaPreferenciasSchema,
  hospedeTitularSchema,
  PAISES_LISTA,
} from "../../shared/validation/reservaSchema";
import { ReservaRotulo } from "../../modules/reservas/ReservaRotulo";
import { PublicLayout } from "./PublicLayout";

const DRAFT_KEY = "hotelgest_online_draft";

export function ReservarPage() {
  const { t, i18n } = useTranslation();
  const [searchParams] = useSearchParams();
  const tipoPreferido = searchParams.get("tipo");

  const [passo, setPasso] = useState<1 | 2 | 3>(1);
  const [idempotencyKey, setIdempotencyKey] = useState<string>(() => crypto.randomUUID());

  // Bloco 1: Estadia
  const [entrada, setEntrada] = useState(() => searchParams.get("entrada") || hojeISO());
  const [saida, setSaida] = useState(
    () => searchParams.get("saida") || adicionarDiasISO(searchParams.get("entrada") || hojeISO(), 2)
  );
  const [nAdultos, setNAdultos] = useState(() => Number(searchParams.get("hospedes") || 2));
  const [nCriancas, setNCriancas] = useState(0);
  const [criancasIdades, setCriancasIdades] = useState<number[]>([]);
  const [suiteEscolhida, setSuiteEscolhida] = useState<PublicDisponibilidadeItem | null>(null);
  const [detalheExpandido, setDetalheExpandido] = useState<number | null>(null);

  // Bloco 3: Preferências
  const [horaChegada, setHoraChegada] = useState("15:00");
  const [camaExtra, setCamaExtra] = useState(false);
  const [berco, setBerco] = useState(false);
  const [andarPref, setAndarPref] = useState<"alto" | "baixo" | "indiferente">("indiferente");
  const [naoFumador, setNaoFumador] = useState(true);
  const [transferAeroporto, setTransferAeroporto] = useState(false);
  const [vooNumero, setVooNumero] = useState("");
  const [vooHora, setVooHora] = useState("");
  const [pedidosEspeciais, setPedidosEspeciais] = useState("");

  // Bloco 2: Hóspede Titular + Bloco 4: Condições
  const [nome, setNome] = useState("");
  const [tipoDoc, setTipoDoc] = useState<"BI" | "passaporte" | "outro">("BI");
  const [biPassaporte, setBiPassaporte] = useState("");
  const [nacionalidade, setNacionalidade] = useState("Angolana");
  const [dataNascimento, setDataNascimento] = useState("1990-01-01");
  const [telefone, setTelefone] = useState("+244 ");
  const [email, setEmail] = useState("");
  const [cidadeResidencia, setCidadeResidencia] = useState("");
  const [paisResidencia, setPaisResidencia] = useState("Angola");
  const [empresa, setEmpresa] = useState("");
  const [nif, setNif] = useState("");
  const [aceitePolitica, setAceitePolitica] = useState(false);
  const [aceiteDados, setAceiteDados] = useState(false);

  // Pagamento do sinal
  const [metodoSinal, setMetodoSinal] = useState<MetodoPagamento>("tpa");
  const [comprovativoFile, setComprovativoFile] = useState<File | null>(null);
  const [websiteHoneypot, setWebsiteHoneypot] = useState("");

  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});
  const [formErro, setFormErro] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [confirmada, setConfirmada] = useState<PublicReservaOut | null>(null);

  // Carrega rascunho de sessionStorage (nunca localStorage)
  useEffect(() => {
    try {
      const raw = sessionStorage.getItem(DRAFT_KEY);
      if (raw) {
        const d = JSON.parse(raw) as Record<string, unknown>;
        if (typeof d.nome === "string") setNome(d.nome);
        if (typeof d.biPassaporte === "string") setBiPassaporte(d.biPassaporte);
        if (typeof d.telefone === "string") setTelefone(d.telefone);
        if (typeof d.email === "string") setEmail(d.email);
      }
    } catch {
      // ignora
    }
  }, []);

  useEffect(() => {
    try {
      sessionStorage.setItem(
        DRAFT_KEY,
        JSON.stringify({ nome, biPassaporte, telefone, email })
      );
    } catch {
      // ignora
    }
  }, [nome, biPassaporte, telefone, email]);

  const totalHospedes = nAdultos + nCriancas;

  const { data: disponiveis = [], isFetching, error: erroDisp, refetch } = useQuery({
    queryKey: ["public-disponibilidade", entrada, saida, totalHospedes],
    queryFn: () =>
      apiFetch<PublicDisponibilidadeItem[]>(
        `/api/public/disponibilidade?data_entrada=${entrada}&data_saida=${saida}&n_hospedes=${totalHospedes}`,
        { auth: false }
      ),
    enabled: Boolean(entrada && saida && saida > entrada),
  });

  const handleCriancasChange = (qtd: number) => {
    setNCriancas(qtd);
    setCriancasIdades((prev) => {
      const next = [...prev];
      while (next.length < qtd) next.push(6);
      return next.slice(0, qtd);
    });
  };

  const handleAvancarPasso1 = (item: PublicDisponibilidadeItem) => {
    setFieldErrors({});
    setFormErro(null);
    const parsed = estadiaPreferenciasSchema.safeParse({
      data_entrada: entrada,
      data_saida: saida,
      n_adultos: nAdultos,
      n_criancas: nCriancas,
      criancas_idades: criancasIdades,
      hora_chegada_prevista: horaChegada,
      cama_extra: camaExtra,
      berco,
      andar: andarPref,
      nao_fumador: naoFumador,
      transfer_aeroporto: transferAeroporto,
      voo_numero: vooNumero,
      voo_hora_chegada: vooHora,
      pedidos_especiais: pedidosEspeciais,
    });
    if (!parsed.success) {
      const errs: Record<string, string> = {};
      for (const issue of parsed.error.issues) {
        const key = String(issue.path[0] ?? "geral");
        if (!errs[key]) errs[key] = issue.message;
      }
      setFieldErrors(errs);
      setFormErro("Corrija os campos assinalados antes de avançar.");
      return;
    }
    setSuiteEscolhida(item);
    setPasso(2);
  };

  const handleAvancarPasso2 = (e: FormEvent) => {
    e.preventDefault();
    setFieldErrors({});
    setFormErro(null);
    const parsed = hospedeTitularSchema.safeParse({
      nome,
      tipo_documento: tipoDoc,
      bi_passaporte: biPassaporte,
      nacionalidade,
      data_nascimento: dataNascimento,
      telefone,
      email,
      cidade_residencia: cidadeResidencia,
      pais_residencia: paisResidencia,
      empresa,
      nif,
      aceite_politica: aceitePolitica,
      aceite_dados: aceiteDados,
    });
    if (!parsed.success) {
      const errs: Record<string, string> = {};
      for (const issue of parsed.error.issues) {
        const key = String(issue.path[0] ?? "geral");
        if (!errs[key]) errs[key] = issue.message;
      }
      setFieldErrors(errs);
      setFormErro("Verifique os dados do hóspede e as declarações obrigatórias.");
      return;
    }
    setPasso(3);
  };

  const handleConfirmarFinal = async (e: FormEvent) => {
    e.preventDefault();
    if (!suiteEscolhida || submitting) return;
    setFormErro(null);

    if (metodoSinal === "transferencia" && comprovativoFile && comprovativoFile.size > 5 * 1024 * 1024) {
      setFormErro("O comprovativo excede o tamanho máximo de 5 MB.");
      return;
    }

    setSubmitting(true);
    try {
      const res = await fetch("/api/public/reservas", {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "Idempotency-Key": idempotencyKey,
        },
        body: JSON.stringify({
          id_tipo: suiteEscolhida.id_tipo,
          data_entrada: entrada,
          data_saida: saida,
          n_adultos: nAdultos,
          n_criancas: nCriancas,
          criancas_idades: criancasIdades,
          hora_chegada_prevista: horaChegada || null,
          preferencias: {
            cama_extra: camaExtra,
            berco,
            andar: andarPref,
            nao_fumador: naoFumador,
          },
          transfer_aeroporto: transferAeroporto,
          voo_numero: transferAeroporto ? vooNumero.trim() : null,
          voo_hora_chegada: transferAeroporto && vooHora ? `${vooHora}:00Z` : null,
          pedidos_especiais: pedidosEspeciais.trim() || null,
          nome: nome.trim(),
          tipo_documento: tipoDoc,
          bi_passaporte: biPassaporte.trim(),
          nacionalidade,
          data_nascimento: dataNascimento,
          telefone: telefone.trim(),
          email: email.trim(),
          cidade_residencia: cidadeResidencia.trim() || null,
          pais_residencia: paisResidencia.trim() || null,
          empresa: empresa.trim() || null,
          nif: nif.trim() || null,
          aceite_politica: true,
          aceite_dados: true,
          metodo_sinal: metodoSinal,
          idioma: i18n.language === "en" ? "en" : "pt",
          website: websiteHoneypot || null,
        }),
      });

      if (!res.ok) {
        const errData = (await res.json().catch(() => ({}))) as { detail?: string };
        if (res.status === 409) {
          setPasso(1);
          refetch();
        }
        throw new Error(errData.detail || "Não foi possível registar a reserva.");
      }

      const created = (await res.json()) as PublicReservaOut;

      if (metodoSinal === "transferencia" && comprovativoFile) {
        const fd = new FormData();
        fd.append("ficheiro", comprovativoFile);
        await fetch(`/api/public/reservas/${encodeURIComponent(created.codigo)}/comprovativo`, {
          method: "POST",
          body: fd,
        });
      }

      sessionStorage.removeItem(DRAFT_KEY);
      setIdempotencyKey(crypto.randomUUID());
      setConfirmada(created);
    } catch (err) {
      setFormErro(err instanceof Error ? err.message : "Erro ao confirmar reserva.");
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <PublicLayout>
      <section className="bg-forest text-ivory py-12 border-b border-gold/25">
        <div className="max-w-5xl mx-auto px-4 sm:px-6 lg:px-8">
          <p className="text-xs uppercase tracking-[0.24em] text-gold-light">
            Palmeiras Suite Hotel
          </p>
          <h1 className="font-display text-4xl mt-1">{t("booking.title")}</h1>
          <div className="mt-6 flex flex-wrap gap-6 text-xs uppercase tracking-[0.16em]">
            {[
              { num: 1, label: "1. Estadia e Preferências" },
              { num: 2, label: "2. Hóspede e Condições" },
              { num: 3, label: "3. Resumo e Sinal" },
            ].map((s) => (
              <span
                key={s.num}
                className={`pb-1 border-b-2 ${
                  passo === s.num && !confirmada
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

      <section className="py-10">
        <div className="max-w-5xl mx-auto px-4 sm:px-6 lg:px-8">
          {formErro && (
            <div className="mb-6 p-3.5 text-sm bg-red-900/10 border border-red-900/30 text-red-900 rounded-sm">
              {formErro}
            </div>
          )}

          {/* PASSO 1: ESTADIA + PREFERÊNCIAS + ESCOLHA DE SUÍTE */}
          {passo === 1 && !confirmada && (
            <div className="space-y-8">
              <div className="bg-ivory-paper border border-charcoal/15 p-5 rounded-sm space-y-5">
                <div className="grid grid-cols-1 sm:grid-cols-4 gap-4">
                  <div>
                    <label className="block text-[11px] uppercase tracking-widest text-charcoal-muted mb-1">
                      Entrada *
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
                      Saída *
                    </label>
                    <input
                      type="date"
                      value={saida}
                      min={adicionarDiasISO(entrada, 1)}
                      onChange={(e) => setSaida(e.target.value)}
                      className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                    />
                    {fieldErrors.data_saida && (
                      <p className="text-xs text-red-800 mt-1">{fieldErrors.data_saida}</p>
                    )}
                  </div>
                  <div>
                    <label className="block text-[11px] uppercase tracking-widest text-charcoal-muted mb-1">
                      Adultos *
                    </label>
                    <select
                      value={nAdultos}
                      onChange={(e) => setNAdultos(Number(e.target.value))}
                      className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                    >
                      {[1, 2, 3, 4, 5].map((n) => (
                        <option key={n} value={n}>
                          {n} adulto(s)
                        </option>
                      ))}
                    </select>
                  </div>
                  <div>
                    <label className="block text-[11px] uppercase tracking-widest text-charcoal-muted mb-1">
                      Crianças (0–17 anos)
                    </label>
                    <select
                      value={nCriancas}
                      onChange={(e) => handleCriancasChange(Number(e.target.value))}
                      className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                    >
                      {[0, 1, 2, 3].map((n) => (
                        <option key={n} value={n}>
                          {n} criança(s)
                        </option>
                      ))}
                    </select>
                  </div>
                </div>

                {nCriancas > 0 && (
                  <div className="flex flex-wrap gap-3 pt-2 border-t border-charcoal/10">
                    {criancasIdades.map((idade, idx) => (
                      <div key={idx} className="w-32">
                        <label className="block text-[11px] text-charcoal-muted mb-1">
                          Idade criança {idx + 1}
                        </label>
                        <input
                          type="number"
                          min={0}
                          max={17}
                          value={idade}
                          onChange={(e) => {
                            const next = [...criancasIdades];
                            next[idx] = Number(e.target.value);
                            setCriancasIdades(next);
                          }}
                          className="w-full px-2.5 py-1.5 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                        />
                      </div>
                    ))}
                  </div>
                )}

                {/* Preferências e Pedidos (Bloco 3) */}
                <details className="border-t border-charcoal/10 pt-4">
                  <summary className="text-xs uppercase tracking-[0.16em] text-forest cursor-pointer font-semibold">
                    Preferências de estadia e transfer do aeroporto (opcional)
                  </summary>
                  <div className="mt-4 grid grid-cols-1 sm:grid-cols-3 gap-4 text-sm">
                    <div>
                      <label className="block text-xs text-charcoal-muted mb-1">
                        Hora prevista de chegada
                      </label>
                      <input
                        type="time"
                        value={horaChegada}
                        onChange={(e) => setHoraChegada(e.target.value)}
                        className="w-full px-3 py-1.5 bg-ivory border border-charcoal/20 rounded-sm"
                      />
                    </div>
                    <div>
                      <label className="block text-xs text-charcoal-muted mb-1">
                        Preferência de andar
                      </label>
                      <select
                        value={andarPref}
                        onChange={(e) =>
                          setAndarPref(e.target.value as "alto" | "baixo" | "indiferente")
                        }
                        className="w-full px-3 py-1.5 bg-ivory border border-charcoal/20 rounded-sm"
                      >
                        <option value="indiferente">Indiferente</option>
                        <option value="alto">Andar alto</option>
                        <option value="baixo">Andar baixo</option>
                      </select>
                    </div>
                    <div className="flex flex-col justify-center gap-1.5 text-xs">
                      <label className="inline-flex items-center gap-2">
                        <input
                          type="checkbox"
                          checked={naoFumador}
                          onChange={(e) => setNaoFumador(e.target.checked)}
                        />
                        <span>Quarto não fumador</span>
                      </label>
                      <label className="inline-flex items-center gap-2">
                        <input
                          type="checkbox"
                          checked={camaExtra}
                          onChange={(e) => setCamaExtra(e.target.checked)}
                        />
                        <span>Solicitar cama extra (sujeito a disponibilidade)</span>
                      </label>
                      <label className="inline-flex items-center gap-2">
                        <input
                          type="checkbox"
                          checked={berco}
                          onChange={(e) => setBerco(e.target.checked)}
                        />
                        <span>Solicitar berço</span>
                      </label>
                    </div>
                  </div>

                  <div className="mt-4 space-y-3 text-sm">
                    <label className="inline-flex items-center gap-2 text-xs font-medium">
                      <input
                        type="checkbox"
                        checked={transferAeroporto}
                        onChange={(e) => setTransferAeroporto(e.target.checked)}
                      />
                      <span>Solicitar transfer privativo do aeroporto</span>
                    </label>
                    {transferAeroporto && (
                      <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                        <div>
                          <input
                            type="text"
                            placeholder="Nº do voo (ex: DT 651)"
                            value={vooNumero}
                            onChange={(e) => setVooNumero(e.target.value)}
                            className="w-full px-3 py-1.5 bg-ivory border border-charcoal/20 rounded-sm"
                          />
                          {fieldErrors.voo_numero && (
                            <p className="text-xs text-red-800 mt-1">{fieldErrors.voo_numero}</p>
                          )}
                        </div>
                        <div>
                          <input
                            type="datetime-local"
                            value={vooHora}
                            onChange={(e) => setVooHora(e.target.value)}
                            className="w-full px-3 py-1.5 bg-ivory border border-charcoal/20 rounded-sm"
                          />
                          {fieldErrors.voo_hora_chegada && (
                            <p className="text-xs text-red-800 mt-1">
                              {fieldErrors.voo_hora_chegada}
                            </p>
                          )}
                        </div>
                      </div>
                    )}
                    <div>
                      <textarea
                        rows={2}
                        maxLength={300}
                        placeholder="Pedidos especiais (máx. 300 caracteres)"
                        value={pedidosEspeciais}
                        onChange={(e) => setPedidosEspeciais(e.target.value)}
                        className="w-full px-3 py-1.5 bg-ivory border border-charcoal/20 rounded-sm"
                      />
                    </div>
                  </div>
                </details>
              </div>

              {isFetching && <p className="text-sm text-charcoal-muted">A consultar disponibilidade...</p>}
              {erroDisp && (
                <p className="text-sm text-red-800">
                  {erroDisp instanceof Error ? erroDisp.message : "Erro ao consultar disponibilidade."}
                </p>
              )}

              <div className="space-y-4">
                {disponiveis.map((item) => {
                  const destacada = tipoPreferido && Number(tipoPreferido) === item.id_tipo;
                  const aberto = detalheExpandido === item.id_tipo;
                  return (
                    <div
                      key={item.id_tipo}
                      className={`p-5 bg-ivory-paper border rounded-sm space-y-4 ${
                        destacada ? "border-gold" : "border-charcoal/15"
                      }`}
                    >
                      <div className="grid grid-cols-1 md:grid-cols-12 gap-6 items-center">
                        <div className="md:col-span-4">
                          <SuitePhotoCarousel
                            images={item.galeria && item.galeria.length > 0 ? item.galeria : [item.imagem]}
                            alt={item.designacao}
                            className="h-44"
                          />
                        </div>
                        <div className="md:col-span-5 space-y-2">
                          <p className="text-[11px] uppercase tracking-widest text-gold-dark">
                            {item.quartos_disponiveis} disponível(is) · {item.area_m2 ?? 30} m² ·{" "}
                            {item.max_hospedes && item.max_hospedes > item.capacidade
                              ? `para ${item.capacidade} hóspedes (mais ${item.camas_sofa ?? 0} com sofás-cama)`
                              : `para ${item.capacidade} hóspedes`}
                          </p>
                          <h2 className="font-display text-2xl text-charcoal">{item.designacao}</h2>
                          {item.camas_resumo && (
                            <p className="text-xs text-forest">{item.camas_resumo}</p>
                          )}
                          <p className="text-sm text-charcoal-muted">{item.descricao}</p>
                          {item.noites_detalhe && item.noites_detalhe.length > 0 && (
                            <button
                              type="button"
                              onClick={() => setDetalheExpandido(aberto ? null : item.id_tipo)}
                              className="inline-flex items-center gap-1 text-xs text-forest underline"
                            >
                              <span>Detalhe por noite</span>
                              {aberto ? (
                                <ChevronUp className="w-3.5 h-3.5" />
                              ) : (
                                <ChevronDown className="w-3.5 h-3.5" />
                              )}
                            </button>
                          )}
                        </div>
                        <div className="md:col-span-3 md:text-right space-y-3">
                          <div>
                            <span className="block text-xs text-charcoal-muted">
                              {item.noites} noite(s)
                            </span>
                            <span className="font-display text-2xl text-forest">
                              {formatarKz(item.valor_total)}
                            </span>
                          </div>
                          <button
                            type="button"
                            onClick={() => handleAvancarPasso1(item)}
                            className="w-full md:w-auto px-5 py-2 text-xs uppercase tracking-[0.16em] bg-forest text-ivory hover:bg-forest-light rounded-sm"
                          >
                            Seleccionar e continuar
                          </button>
                        </div>
                      </div>

                      {aberto && item.noites_detalhe && (
                        <div className="border-t border-charcoal/10 pt-3 grid grid-cols-2 sm:grid-cols-4 gap-2 text-xs">
                          {item.noites_detalhe.map((n) => (
                            <div
                              key={n.data}
                              className="p-2 bg-ivory border border-charcoal/10 rounded-sm flex justify-between"
                            >
                              <span>
                                {formatarData(n.data)} ({n.epoca})
                              </span>
                              <strong>{formatarKz(n.preco)}</strong>
                            </div>
                          ))}
                        </div>
                      )}
                    </div>
                  );
                })}
              </div>
            </div>
          )}

          {/* PASSO 2: HÓSPEDE TITULAR + CONDIÇÕES */}
          {passo === 2 && suiteEscolhida && !confirmada && (
            <form
              onSubmit={handleAvancarPasso2}
              className="bg-ivory-paper border border-charcoal/15 p-6 sm:p-8 rounded-sm space-y-5"
            >
              <h2 className="font-display text-2xl text-charcoal">Dados do Hóspede Titular</h2>

              {/* Honeypot anti-bot invisível */}
              <input
                type="text"
                tabIndex={-1}
                autoComplete="off"
                value={websiteHoneypot}
                onChange={(e) => setWebsiteHoneypot(e.target.value)}
                className="hidden"
                aria-hidden="true"
              />

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                  <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                    Nome completo *
                  </label>
                  <input
                    type="text"
                    value={nome}
                    onChange={(e) => setNome(e.target.value)}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                  {fieldErrors.nome && <p className="text-xs text-red-800 mt-1">{fieldErrors.nome}</p>}
                </div>
                <div>
                  <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                    Data de nascimento (18+ anos) *
                  </label>
                  <input
                    type="date"
                    value={dataNascimento}
                    onChange={(e) => setDataNascimento(e.target.value)}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                  {fieldErrors.data_nascimento && (
                    <p className="text-xs text-red-800 mt-1">{fieldErrors.data_nascimento}</p>
                  )}
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
                <div>
                  <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                    Tipo de Documento *
                  </label>
                  <select
                    value={tipoDoc}
                    onChange={(e) => setTipoDoc(e.target.value as "BI" | "passaporte" | "outro")}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  >
                    <option value="BI">Bilhete de Identidade (BI)</option>
                    <option value="passaporte">Passaporte</option>
                    <option value="outro">Outro</option>
                  </select>
                </div>
                <div>
                  <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                    Nº Documento *
                  </label>
                  <input
                    type="text"
                    value={biPassaporte}
                    onChange={(e) => setBiPassaporte(e.target.value)}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                  {fieldErrors.bi_passaporte && (
                    <p className="text-xs text-red-800 mt-1">{fieldErrors.bi_passaporte}</p>
                  )}
                </div>
                <div>
                  <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                    Nacionalidade *
                  </label>
                  <select
                    value={nacionalidade}
                    onChange={(e) => setNacionalidade(e.target.value)}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  >
                    {PAISES_LISTA.map((p) => (
                      <option key={p} value={p}>
                        {p}
                      </option>
                    ))}
                  </select>
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                  <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                    Telefone (formato internacional) *
                  </label>
                  <input
                    type="tel"
                    value={telefone}
                    onChange={(e) => setTelefone(e.target.value)}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                  {fieldErrors.telefone && (
                    <p className="text-xs text-red-800 mt-1">{fieldErrors.telefone}</p>
                  )}
                </div>
                <div>
                  <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                    E-mail *
                  </label>
                  <input
                    type="email"
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                  {fieldErrors.email && (
                    <p className="text-xs text-red-800 mt-1">{fieldErrors.email}</p>
                  )}
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-4 gap-4 text-sm">
                <input
                  type="text"
                  placeholder="Cidade (opcional)"
                  value={cidadeResidencia}
                  onChange={(e) => setCidadeResidencia(e.target.value)}
                  className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm"
                />
                <input
                  type="text"
                  placeholder="País residência (opcional)"
                  value={paisResidencia}
                  onChange={(e) => setPaisResidencia(e.target.value)}
                  className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm"
                />
                <input
                  type="text"
                  placeholder="Empresa (opcional)"
                  value={empresa}
                  onChange={(e) => setEmpresa(e.target.value)}
                  className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm"
                />
                <input
                  type="text"
                  placeholder="NIF (opcional)"
                  value={nif}
                  onChange={(e) => setNif(e.target.value)}
                  className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm"
                />
              </div>

              {/* Bloco 4: Aceitação */}
              <div className="border-t border-charcoal/10 pt-4 space-y-3 text-xs">
                <label className="flex items-start gap-2 cursor-pointer">
                  <input
                    type="checkbox"
                    checked={aceitePolitica}
                    onChange={(e) => setAceitePolitica(e.target.checked)}
                    className="mt-0.5"
                  />
                  <span>
                    Aceito a política de cancelamento:{" "}
                    <strong>{suiteEscolhida.politica_cancelamento}</strong>
                  </span>
                </label>
                {fieldErrors.aceite_politica && (
                  <p className="text-red-800">{fieldErrors.aceite_politica}</p>
                )}

                <label className="flex items-start gap-2 cursor-pointer">
                  <input
                    type="checkbox"
                    checked={aceiteDados}
                    onChange={(e) => setAceiteDados(e.target.checked)}
                    className="mt-0.5"
                  />
                  <span>
                    Autorizo o tratamento dos meus dados pessoais para fins de alojamento e
                    facturação (política de privacidade do Palmeiras Suite Hotel).
                  </span>
                </label>
                {fieldErrors.aceite_dados && (
                  <p className="text-red-800">{fieldErrors.aceite_dados}</p>
                )}
              </div>

              <div className="pt-2 flex items-center justify-between">
                <button
                  type="button"
                  onClick={() => setPasso(1)}
                  className="px-4 py-2 text-xs uppercase tracking-wider border border-charcoal/30 rounded-sm"
                >
                  Voltar
                </button>
                <button
                  type="submit"
                  className="px-6 py-2.5 text-xs uppercase tracking-[0.18em] bg-forest text-ivory hover:bg-forest-light rounded-sm"
                >
                  Seguinte
                </button>
              </div>
            </form>
          )}

          {/* PASSO 3: RESUMO E MÉTODO DE SINAL */}
          {passo === 3 && suiteEscolhida && !confirmada && (
            <form
              onSubmit={handleConfirmarFinal}
              className="bg-ivory-paper border border-gold/40 p-6 sm:p-8 rounded-sm space-y-6"
            >
              <h2 className="font-display text-2xl text-charcoal">Resumo e Pagamento do Sinal</h2>

              <dl className="grid grid-cols-1 sm:grid-cols-2 gap-4 text-sm border-t border-b border-charcoal/10 py-4">
                <div>
                  <dt className="text-charcoal-muted">Suíte</dt>
                  <dd className="font-medium">{suiteEscolhida.designacao}</dd>
                </div>
                <div>
                  <dt className="text-charcoal-muted">Estadia</dt>
                  <dd className="font-medium">
                    {formatarData(entrada)} — {formatarData(saida)} ({suiteEscolhida.noites} noites)
                  </dd>
                </div>
                <div>
                  <dt className="text-charcoal-muted">Hóspede Titular</dt>
                  <dd className="font-medium">
                    {nome} ({tipoDoc} {biPassaporte})
                  </dd>
                </div>
                <div>
                  <dt className="text-charcoal-muted">Total / Sinal Exigido (30%)</dt>
                  <dd className="font-semibold text-forest">
                    {formatarKz(suiteEscolhida.valor_total)} · Sinal:{" "}
                    {formatarKz(suiteEscolhida.sinal_valor ?? Math.round(suiteEscolhida.valor_total * 0.3))}
                  </dd>
                </div>
              </dl>

              <div className="space-y-3">
                <label className="block text-xs uppercase tracking-wider text-charcoal-muted">
                  Método de Pagamento do Sinal *
                </label>
                <div className="grid grid-cols-1 sm:grid-cols-3 gap-3 text-sm">
                  {(
                    [
                      { v: "tpa", label: "TPA / Multicaixa" },
                      { v: "transferencia", label: "Transferência Bancária" },
                      { v: "numerario", label: "Numerário no Hotel" },
                    ] as const
                  ).map((opt) => (
                    <label
                      key={opt.v}
                      className={`p-3 border rounded-sm cursor-pointer flex items-center gap-2 ${
                        metodoSinal === opt.v ? "border-forest bg-forest/5" : "border-charcoal/20"
                      }`}
                    >
                      <input
                        type="radio"
                        name="metodoSinal"
                        checked={metodoSinal === opt.v}
                        onChange={() => setMetodoSinal(opt.v)}
                      />
                      <span>{opt.label}</span>
                    </label>
                  ))}
                </div>

                {metodoSinal === "transferencia" && (
                  <div className="p-4 bg-ivory border border-charcoal/15 rounded-sm space-y-2 text-xs">
                    <label className="block font-medium text-charcoal">
                      Comprovativo de Transferência (PDF/JPG/PNG até 5 MB — opcional agora)
                    </label>
                    <input
                      type="file"
                      accept=".pdf,.jpg,.jpeg,.png"
                      onChange={(e) => setComprovativoFile(e.target.files?.[0] ?? null)}
                    />
                  </div>
                )}
              </div>

              <div className="flex items-center justify-between pt-2">
                <button
                  type="button"
                  onClick={() => setPasso(2)}
                  className="px-4 py-2 text-xs uppercase tracking-wider border border-charcoal/30 rounded-sm"
                >
                  Voltar
                </button>
                <button
                  type="submit"
                  disabled={submitting}
                  className="px-6 py-2.5 text-xs uppercase tracking-[0.18em] bg-forest text-ivory hover:bg-forest-light rounded-sm disabled:opacity-50"
                >
                  {submitting ? "A registar reserva..." : "Confirmar Reserva"}
                </button>
              </div>
            </form>
          )}

          {/* CONFIRMAÇÃO COM VOUCHER / RÓTULO */}
          {confirmada && (
            <div className="bg-ivory-paper border border-gold/50 p-6 sm:p-10 rounded-sm space-y-6">
              <div className="text-center space-y-3">
                <CheckCircle2 className="w-10 h-10 text-forest mx-auto" strokeWidth={1.5} />
                <h2 className="font-display text-3xl text-charcoal">{t("booking.successTitle")}</h2>
                <p className="text-sm text-charcoal-muted max-w-xl mx-auto">
                  {t("booking.successDesc")}
                </p>
                <div className="py-3 px-6 bg-forest text-ivory rounded-sm inline-block">
                  <span className="block text-[10px] uppercase tracking-[0.24em] text-gold-light">
                    {t("booking.codeLabel")}
                  </span>
                  <span className="font-mono text-3xl tracking-widest">
                    {confirmada.codigo.split("-").join(" · ")}
                  </span>
                </div>
              </div>

              <ReservaRotulo
                codigo={confirmada.codigo}
                apelidoPublico={nome.trim()}
                qrUrl={confirmada.qr_url}
                idiomaInicial={i18n.language === "en" ? "en" : "pt"}
                modoPublico
              />

              <div className="flex justify-center gap-4 pt-2">
                <Link
                  to="/consultar-reserva"
                  className="px-5 py-2 text-xs uppercase tracking-wider border border-forest text-forest rounded-sm"
                >
                  {t("nav.checkReservation")}
                </Link>
                <Link
                  to="/"
                  className="px-5 py-2 text-xs uppercase tracking-wider bg-forest text-ivory rounded-sm"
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
