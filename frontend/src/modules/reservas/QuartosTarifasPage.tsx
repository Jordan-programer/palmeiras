import { useState, type ChangeEvent, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { apiFetch } from "../../shared/api/client";
import { useAuth } from "../../shared/auth/AuthContext";
import type { Comodidade, Quarto, Tarifa, TipoQuarto } from "../../shared/types";
import { formatarData, formatarKz } from "../../shared/utils/format";
import { StatusBadge } from "../../shared/components/StatusBadge";
import { GaleriaQuarto } from "../../shared/ui/SuitePhotoCarousel";
import { ReservasShell } from "./ReservasShell";

interface QuartoDormirForm {
  quarto: number;
  camas: Array<{ tipo: "twin" | "queen" | "king" | "sofa_cama"; qtd: number }>;
}

export function QuartosTarifasPage() {
  const { user } = useAuth();
  const queryClient = useQueryClient();
  const podeEditarTarifas = user?.perfil === "gestor" || user?.perfil === "administrador";

  const [editTarifa, setEditTarifa] = useState<Tarifa | null>(null);
  const [novoPreco, setNovoPreco] = useState<number>(0);

  const [editTipo, setEditTipo] = useState<TipoQuarto | null>(null);
  const [areaM2, setAreaM2] = useState<number>(30);
  const [nCasasBanho, setNCasasBanho] = useState<number>(1);
  const [capacidade, setCapacidade] = useState<number>(2);
  const [camasSofa, setCamasSofa] = useState<number>(0);
  const [maxHospedes, setMaxHospedes] = useState<number>(2);
  const [vista, setVista] = useState<string>("piscina");
  const [descricaoTipo, setDescricaoTipo] = useState<string>("");
  const [camasEditor, setCamasEditor] = useState<QuartoDormirForm[]>([]);
  const [comodCodigos, setComodCodigos] = useState<string[]>([]);

  const [mensagem, setMensagem] = useState<string | null>(null);
  const [erro, setErro] = useState<string | null>(null);

  const { data: tipos = [] } = useQuery({
    queryKey: ["m1-tipos-quarto"],
    queryFn: () => apiFetch<TipoQuarto[]>("/api/reservas/tipos-quarto"),
  });

  const { data: comodidades = [] } = useQuery({
    queryKey: ["m1-comodidades"],
    queryFn: () => apiFetch<Comodidade[]>("/api/reservas/comodidades"),
  });

  const { data: quartos = [] } = useQuery({
    queryKey: ["m1-quartos"],
    queryFn: () => apiFetch<Quarto[]>("/api/reservas/quartos"),
  });

  const tarifaMutation = useMutation({
    mutationFn: ({ id, preco }: { id: number; preco: number }) =>
      apiFetch<Tarifa>(`/api/reservas/tarifas/${id}`, {
        method: "PUT",
        body: { preco_noite: preco },
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["m1-tipos-quarto"] });
      setEditTarifa(null);
      setMensagem("Tarifa actualizada com sucesso.");
      setErro(null);
    },
    onError: (err) => setErro(err instanceof Error ? err.message : "Erro ao actualizar tarifa."),
  });

  const tipoMutation = useMutation({
    mutationFn: (payload: { id: number; body: Record<string, unknown> }) =>
      apiFetch<TipoQuarto>(`/api/reservas/tipos-quarto/${payload.id}`, {
        method: "PUT",
        body: payload.body,
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["m1-tipos-quarto"] });
      setEditTipo(null);
      setMensagem("Tipologia actualizada com sucesso.");
      setErro(null);
    },
    onError: (err) => setErro(err instanceof Error ? err.message : "Erro ao actualizar tipologia."),
  });

  const abrirEdicaoTipo = (t: TipoQuarto) => {
    setEditTipo(t);
    setAreaM2(t.area_m2);
    setNCasasBanho(t.n_casas_banho);
    setCapacidade(t.capacidade);
    setCamasSofa(t.camas_sofa);
    setMaxHospedes(t.max_hospedes);
    setVista(t.vista);
    setDescricaoTipo(t.descricao);
    setComodCodigos(t.comodidades_codigos ?? []);
    try {
      const parsed = JSON.parse(t.camas_json) as QuartoDormirForm[];
      setCamasEditor(parsed.length > 0 ? parsed : [{ quarto: 1, camas: [{ tipo: "queen", qtd: 1 }] }]);
    } catch {
      setCamasEditor([{ quarto: 1, camas: [{ tipo: "queen", qtd: 1 }] }]);
    }
  };

  const [dragFoto, setDragFoto] = useState<{ idTipo: number; idFoto: number } | null>(null);

  const handleUploadFoto = async (idTipo: number, e: ChangeEvent<HTMLInputElement>) => {
    const files = e.target.files;
    if (!files || files.length === 0) return;
    const fd = new FormData();
    Array.from(files).forEach((f) => fd.append("ficheiros", f));
    const token = localStorage.getItem("hotelgest_token") ?? "";
    const res = await fetch(`/api/reservas/tipos-quarto/${idTipo}/fotos`, {
      method: "POST",
      headers: token ? { Authorization: `Bearer ${token}` } : {},
      body: fd,
    });
    e.target.value = "";
    if (!res.ok) {
      let msg = "Não foi possível carregar a fotografia.";
      try {
        const errData = (await res.json()) as { detail?: string; message?: string };
        msg = errData.detail ?? errData.message ?? msg;
      } catch {
        // ignore JSON parse failure
      }
      setErro(msg);
      setMensagem(null);
      return;
    }
    queryClient.invalidateQueries({ queryKey: ["m1-tipos-quarto"] });
    setErro(null);
    setMensagem(
      files.length > 1
        ? `${files.length} fotografias adicionadas à galeria da tipologia.`
        : "Fotografia adicionada à galeria da tipologia."
    );
  };

  const handleDefinirPrincipal = async (idTipo: number, idFoto: number) => {
    try {
      await apiFetch(`/api/reservas/tipos-quarto/${idTipo}/fotos/${idFoto}/principal`, {
        method: "PATCH",
      });
      queryClient.invalidateQueries({ queryKey: ["m1-tipos-quarto"] });
      setErro(null);
      setMensagem("Foto principal actualizada.");
    } catch (err) {
      setErro(err instanceof Error ? err.message : "Erro ao definir foto principal.");
    }
  };

  const handleApagarFoto = async (idTipo: number, idFoto: number) => {
    try {
      await apiFetch(`/api/reservas/tipos-quarto/${idTipo}/fotos/${idFoto}`, {
        method: "DELETE",
      });
      queryClient.invalidateQueries({ queryKey: ["m1-tipos-quarto"] });
      setErro(null);
      setMensagem("Fotografia removida da tipologia.");
    } catch (err) {
      setErro(err instanceof Error ? err.message : "Erro ao apagar fotografia.");
    }
  };

  const handleDropFoto = async (t: TipoQuarto, targetIdFoto: number) => {
    if (!dragFoto || dragFoto.idTipo !== t.id_tipo || dragFoto.idFoto === targetIdFoto) {
      setDragFoto(null);
      return;
    }
    const currentFotos = [...(t.fotos ?? [])];
    const fromIdx = currentFotos.findIndex((f) => f.id_foto === dragFoto.idFoto);
    const toIdx = currentFotos.findIndex((f) => f.id_foto === targetIdFoto);
    if (fromIdx < 0 || toIdx < 0) {
      setDragFoto(null);
      return;
    }
    const [moved] = currentFotos.splice(fromIdx, 1);
    currentFotos.splice(toIdx, 0, moved);
    setDragFoto(null);

    try {
      await apiFetch(`/api/reservas/tipos-quarto/${t.id_tipo}/fotos/reordenar`, {
        method: "PATCH",
        body: { ids_fotos: currentFotos.map((f) => f.id_foto) },
      });
      queryClient.invalidateQueries({ queryKey: ["m1-tipos-quarto"] });
      setErro(null);
      setMensagem("Ordem das fotografias actualizada.");
    } catch (err) {
      setErro(err instanceof Error ? err.message : "Erro ao reordenar fotografias.");
    }
  };

  const handleSalvarTarifa = (e: FormEvent) => {
    e.preventDefault();
    if (!editTarifa) return;
    tarifaMutation.mutate({ id: editTarifa.id_tarifa, preco: novoPreco });
  };

  const handleSalvarTipo = (e: FormEvent) => {
    e.preventDefault();
    if (!editTipo) return;
    tipoMutation.mutate({
      id: editTipo.id_tipo,
      body: {
        descricao: descricaoTipo,
        area_m2: areaM2,
        n_quartos_dormir: camasEditor.length,
        n_casas_banho: nCasasBanho,
        capacidade,
        camas_sofa: camasSofa,
        max_hospedes: Math.max(capacidade, maxHospedes),
        vista,
        camas_json: JSON.stringify(camasEditor),
        comodidades_codigos: comodCodigos,
      },
    });
  };

  return (
    <ReservasShell pageTitle="Quartos e Tarifas">
      <div className="space-y-8">
        <div>
          <h2 className="font-display text-3xl text-charcoal">Tipologias, Tarifas e Quartos</h2>
          <p className="text-sm text-charcoal-muted">
            Consulte e gira as tipologias de suíte, camas por quarto de dormir, comodidades e tarifas por época.
          </p>
        </div>

        {mensagem && (
          <div className="p-3 text-sm bg-emerald-900/10 border border-emerald-900/25 text-emerald-900 rounded-sm">
            {mensagem}
          </div>
        )}
        {erro && (
          <div className="p-3 text-sm bg-red-900/10 border border-red-900/25 text-red-900 rounded-sm">
            {erro}
          </div>
        )}

        {/* Tipologias e Tarifas */}
        <div className="space-y-4">
          <h3 className="font-display text-2xl text-charcoal">Tipologias e Preçário</h3>
          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            {tipos.map((t) => (
              <div
                key={t.id_tipo}
                className="bg-ivory-paper border border-charcoal/15 p-5 rounded-sm space-y-3"
              >
                <GaleriaQuarto
                  tipoId={t.id_tipo}
                  fotos={t.fotos}
                  images={t.galeria && t.galeria.length > 0 ? t.galeria : [t.imagem]}
                  alt={t.designacao}
                  className="h-44"
                />
                <div className="flex justify-between items-baseline gap-2">
                  <h4 className="font-display text-2xl text-charcoal">{t.designacao}</h4>
                  <span className="text-xs uppercase tracking-widest text-gold-dark">
                    {t.area_m2} m² · Cap. {t.capacidade} (máx. {t.max_hospedes})
                  </span>
                </div>
                <p className="text-xs text-forest font-medium">
                  {t.n_quartos_dormir} quarto(s) · {t.n_casas_banho} WC · {t.camas_resumo}
                </p>
                <p className="text-xs text-charcoal-muted">{t.descricao}</p>

                {podeEditarTarifas && (
                  <div className="flex flex-wrap items-center gap-3 pt-1">
                    <button
                      type="button"
                      onClick={() => abrirEdicaoTipo(t)}
                      className="text-xs text-forest underline"
                    >
                      Editar tipologia / camas / comodidades
                    </button>
                    <label className="text-xs text-gold-dark underline cursor-pointer">
                      + Carregar fotos
                      <input
                        type="file"
                        multiple
                        accept="image/*"
                        onChange={(e) => handleUploadFoto(t.id_tipo, e)}
                        className="hidden"
                      />
                    </label>
                  </div>
                )}

                {podeEditarTarifas && t.fotos && t.fotos.length > 0 && (
                  <div className="space-y-1.5 pt-1">
                    <p className="text-[11px] uppercase tracking-wider text-charcoal-subtle">
                      Fotos ({t.fotos.length}) — arraste para reordenar
                    </p>
                    <div className="flex flex-wrap gap-2">
                      {t.fotos.map((f) => (
                        <div
                          key={f.id_foto}
                          draggable
                          onDragStart={() => setDragFoto({ idTipo: t.id_tipo, idFoto: f.id_foto })}
                          onDragOver={(e) => e.preventDefault()}
                          onDrop={() => handleDropFoto(t, f.id_foto)}
                          className={`group relative w-16 h-12 rounded-xs overflow-hidden border cursor-move ${
                            f.principal ? "border-gold ring-1 ring-gold" : "border-charcoal/20"
                          }`}
                        >
                          <img src={f.caminho} alt={f.legenda_pt} className="w-full h-full object-cover" />
                          <div className="absolute inset-x-0 bottom-0 flex justify-between bg-charcoal/75 px-1 py-0.5 text-[9px] text-ivory opacity-0 group-hover:opacity-100 transition-opacity">
                            <button
                              type="button"
                              onClick={() => handleDefinirPrincipal(t.id_tipo, f.id_foto)}
                              title="Definir como principal"
                              className={f.principal ? "text-gold-light font-bold" : "hover:text-gold-light"}
                            >
                              ★
                            </button>
                            <button
                              type="button"
                              onClick={() => handleApagarFoto(t.id_tipo, f.id_foto)}
                              title="Apagar foto"
                              className="hover:text-red-300"
                            >
                              ×
                            </button>
                          </div>
                        </div>
                      ))}
                    </div>
                  </div>
                )}

                <div className="border-t border-charcoal/10 pt-3 space-y-1.5">
                  {t.tarifas.map((tar) => (
                    <div key={tar.id_tarifa} className="flex items-center justify-between text-xs">
                      <span className="text-charcoal-muted">
                        Época <strong className="uppercase">{tar.epoca}</strong> ({formatarData(tar.data_inicio)} a{" "}
                        {formatarData(tar.data_fim)})
                      </span>
                      <div className="flex items-center gap-3">
                        <strong className="text-forest text-sm">{formatarKz(tar.preco_noite)}</strong>
                        {podeEditarTarifas && (
                          <button
                            type="button"
                            onClick={() => {
                              setEditTarifa(tar);
                              setNovoPreco(tar.preco_noite);
                            }}
                            className="text-xs text-forest underline"
                          >
                            Editar
                          </button>
                        )}
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            ))}
          </div>
        </div>

        {/* Lista de Quartos */}
        <div className="space-y-4">
          <h3 className="font-display text-2xl text-charcoal">
            Inventário de Quartos ({quartos.length})
          </h3>
          <div className="bg-ivory-paper border border-charcoal/15 rounded-sm overflow-x-auto">
            <table className="w-full text-sm">
              <thead className="bg-ivory-warm border-b border-charcoal/10 text-left text-[11px] uppercase tracking-wider text-charcoal-muted">
                <tr>
                  <th className="px-4 py-3">Número</th>
                  <th className="px-4 py-3">Andar</th>
                  <th className="px-4 py-3">Tipologia</th>
                  <th className="px-4 py-3">Área / Camas</th>
                  <th className="px-4 py-3">Capacidade</th>
                  <th className="px-4 py-3">Estado</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-charcoal/10">
                {quartos.map((q) => (
                  <tr key={q.id_quarto}>
                    <td className="px-4 py-2.5 font-semibold">{q.numero}</td>
                    <td className="px-4 py-2.5">{q.andar}º</td>
                    <td className="px-4 py-2.5">{q.tipo_designacao}</td>
                    <td className="px-4 py-2.5 text-xs text-charcoal-muted">
                      {q.area_m2 ? `${q.area_m2} m² · ` : ""}
                      {q.camas_resumo ?? ""}
                    </td>
                    <td className="px-4 py-2.5">
                      {q.capacidade} {q.max_hospedes && q.max_hospedes > (q.capacidade ?? 0) ? `(máx. ${q.max_hospedes})` : ""} hósp.
                    </td>
                    <td className="px-4 py-2.5">
                      <StatusBadge estado={q.estado} />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>

        {/* Modal Editar Tarifa */}
        {editTarifa && (
          <div className="fixed inset-0 z-50 bg-charcoal/50 flex items-center justify-center p-4">
            <form
              onSubmit={handleSalvarTarifa}
              className="w-full max-w-sm bg-ivory-paper border border-gold/40 p-6 rounded-sm space-y-4"
            >
              <h3 className="font-display text-2xl text-charcoal">
                Editar Tarifa (Época {editTarifa.epoca})
              </h3>
              <div>
                <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                  Preço por noite (Kz)
                </label>
                <input
                  type="number"
                  min={1000}
                  step={500}
                  value={novoPreco}
                  onChange={(e) => setNovoPreco(Number(e.target.value))}
                  required
                  className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                />
              </div>
              <div className="flex justify-end gap-2">
                <button
                  type="button"
                  onClick={() => setEditTarifa(null)}
                  className="px-4 py-2 text-xs border border-charcoal/20 rounded-sm"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  className="px-4 py-2 text-xs uppercase tracking-wider bg-forest text-ivory rounded-sm"
                >
                  Guardar
                </button>
              </div>
            </form>
          </div>
        )}

        {/* Modal Editar Tipologia */}
        {editTipo && (
          <div className="fixed inset-0 z-50 bg-charcoal/50 flex items-center justify-center p-4 overflow-y-auto">
            <form
              onSubmit={handleSalvarTipo}
              className="w-full max-w-2xl bg-ivory-paper border border-gold/40 p-6 rounded-sm space-y-4 my-8"
            >
              <h3 className="font-display text-2xl text-charcoal">
                Editar Tipologia: {editTipo.designacao}
              </h3>

              <div className="grid grid-cols-2 sm:grid-cols-4 gap-3 text-sm">
                <div>
                  <label className="block text-xs text-charcoal-muted mb-1">Área (m²)</label>
                  <input type="number" step="0.5" min={10} value={areaM2} onChange={(e) => setAreaM2(Number(e.target.value))} className="w-full px-2.5 py-1.5 bg-ivory border border-charcoal/20 rounded-sm" />
                </div>
                <div>
                  <label className="block text-xs text-charcoal-muted mb-1">Casas de banho</label>
                  <input type="number" min={1} value={nCasasBanho} onChange={(e) => setNCasasBanho(Number(e.target.value))} className="w-full px-2.5 py-1.5 bg-ivory border border-charcoal/20 rounded-sm" />
                </div>
                <div>
                  <label className="block text-xs text-charcoal-muted mb-1">Capacidade base</label>
                  <input type="number" min={1} value={capacidade} onChange={(e) => setCapacidade(Number(e.target.value))} className="w-full px-2.5 py-1.5 bg-ivory border border-charcoal/20 rounded-sm" />
                </div>
                <div>
                  <label className="block text-xs text-charcoal-muted mb-1">Sofás-cama</label>
                  <input type="number" min={0} value={camasSofa} onChange={(e) => {
                    const v = Number(e.target.value);
                    setCamasSofa(v);
                    setMaxHospedes(capacidade + v);
                  }} className="w-full px-2.5 py-1.5 bg-ivory border border-charcoal/20 rounded-sm" />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3 text-sm">
                <div>
                  <label className="block text-xs text-charcoal-muted mb-1">Máx. hóspedes</label>
                  <input type="number" min={capacidade} value={maxHospedes} onChange={(e) => setMaxHospedes(Number(e.target.value))} className="w-full px-2.5 py-1.5 bg-ivory border border-charcoal/20 rounded-sm" />
                </div>
                <div>
                  <label className="block text-xs text-charcoal-muted mb-1">Vista</label>
                  <select value={vista} onChange={(e) => setVista(e.target.value)} className="w-full px-2.5 py-1.5 bg-ivory border border-charcoal/20 rounded-sm">
                    <option value="piscina">Piscina</option>
                    <option value="jardim">Jardim</option>
                    <option value="cidade">Cidade</option>
                    <option value="atlantico">Atlântico</option>
                  </select>
                </div>
              </div>

              <div>
                <label className="block text-xs text-charcoal-muted mb-1">Descrição</label>
                <textarea rows={2} value={descricaoTipo} onChange={(e) => setDescricaoTipo(e.target.value)} className="w-full px-2.5 py-1.5 text-sm bg-ivory border border-charcoal/20 rounded-sm" />
              </div>

              {/* Editor de camas por quarto de dormir */}
              <div className="space-y-2 border-t border-charcoal/10 pt-3">
                <div className="flex items-center justify-between">
                  <span className="text-xs uppercase tracking-wider text-charcoal-muted">
                    Camas por quarto de dormir ({camasEditor.length})
                  </span>
                  <button
                    type="button"
                    onClick={() =>
                      setCamasEditor((prev) => [
                        ...prev,
                        { quarto: prev.length + 1, camas: [{ tipo: "twin", qtd: 1 }] },
                      ])
                    }
                    className="text-xs text-forest underline"
                  >
                    + Adicionar quarto
                  </button>
                </div>
                {camasEditor.map((q, qi) => (
                  <div key={q.quarto} className="flex flex-wrap items-center gap-2 p-2 bg-ivory border border-charcoal/10 rounded-sm text-xs">
                    <strong>Quarto {q.quarto}:</strong>
                    <select
                      value={q.camas[0]?.tipo ?? "twin"}
                      onChange={(e) => {
                        const next = [...camasEditor];
                        next[qi] = { ...q, camas: [{ tipo: e.target.value as "twin" | "queen" | "king" | "sofa_cama", qtd: q.camas[0]?.qtd ?? 1 }] };
                        setCamasEditor(next);
                      }}
                      className="px-2 py-1 bg-ivory-paper border border-charcoal/20 rounded-sm"
                    >
                      <option value="twin">Twin</option>
                      <option value="queen">Queen</option>
                      <option value="king">King</option>
                      <option value="sofa_cama">Sofá-cama</option>
                    </select>
                    <input
                      type="number"
                      min={1}
                      max={4}
                      value={q.camas[0]?.qtd ?? 1}
                      onChange={(e) => {
                        const next = [...camasEditor];
                        next[qi] = { ...q, camas: [{ tipo: q.camas[0]?.tipo ?? "twin", qtd: Number(e.target.value) }] };
                        setCamasEditor(next);
                      }}
                      className="w-16 px-2 py-1 bg-ivory-paper border border-charcoal/20 rounded-sm"
                    />
                    {camasEditor.length > 1 && (
                      <button
                        type="button"
                        onClick={() => setCamasEditor((prev) => prev.filter((_, idx) => idx !== qi).map((item, idx) => ({ ...item, quarto: idx + 1 })))}
                        className="text-red-800 underline ml-auto"
                      >
                        Remover
                      </button>
                    )}
                  </div>
                ))}
              </div>

              {/* Comodidades */}
              <div className="space-y-2 border-t border-charcoal/10 pt-3">
                <span className="text-xs uppercase tracking-wider text-charcoal-muted block">
                  Comodidades
                </span>
                <div className="grid grid-cols-2 sm:grid-cols-3 gap-1.5 text-xs">
                  {comodidades.map((c) => (
                    <label key={c.codigo} className="flex items-center gap-1.5 cursor-pointer">
                      <input
                        type="checkbox"
                        checked={comodCodigos.includes(c.codigo)}
                        onChange={() =>
                          setComodCodigos((prev) =>
                            prev.includes(c.codigo) ? prev.filter((x) => x !== c.codigo) : [...prev, c.codigo]
                          )
                        }
                      />
                      <span>{c.nome_pt}</span>
                    </label>
                  ))}
                </div>
              </div>

              <div className="flex justify-end gap-2 pt-2 border-t border-charcoal/10">
                <button
                  type="button"
                  onClick={() => setEditTipo(null)}
                  className="px-4 py-2 text-xs border border-charcoal/20 rounded-sm"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  className="px-4 py-2 text-xs uppercase tracking-wider bg-forest text-ivory rounded-sm"
                >
                  Guardar Tipologia
                </button>
              </div>
            </form>
          </div>
        )}
      </div>
    </ReservasShell>
  );
}
