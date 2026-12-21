import { useState, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { apiFetch } from "../../shared/api/client";
import type {
  Cliente,
  MetodoPagamento,
  OrigemReserva,
  PaginatedResponse,
  Quarto,
  Reserva,
  TipoQuarto,
} from "../../shared/types";
import {
  adicionarDiasISO,
  formatarData,
  formatarKz,
  hojeISO,
} from "../../shared/utils/format";
import { StatusBadge } from "../../shared/ui/StatusBadge";
import { ReservaRotulo } from "./ReservaRotulo";
import { ReservasShell } from "./ReservasShell";

interface PrecoPreview {
  total: number;
  subtotal_alojamento: number;
  desconto_valor: number;
  noites: Array<{ data: string; epoca: string; preco: number }>;
}

export function ReservasPage() {
  const queryClient = useQueryClient();
  const [q, setQ] = useState("");
  const [estado, setEstado] = useState("");
  const [page, setPage] = useState(1);

  const [modalAberto, setModalAberto] = useState(false);
  const [editando, setEditando] = useState<Reserva | null>(null);
  const [rotuloReserva, setRotuloReserva] = useState<Reserva | null>(null);
  const [mensagem, setMensagem] = useState<string | null>(null);
  const [erro, setErro] = useState<string | null>(null);

  // Assistente Nova Reserva (Recepção)
  const [buscaCliente, setBuscaCliente] = useState("");
  const [idCliente, setIdCliente] = useState<number>(0);
  const [idTipo, setIdTipo] = useState<number>(0);
  const [idQuarto, setIdQuarto] = useState<number>(0);
  const [dataEntrada, setDataEntrada] = useState(() => hojeISO());
  const [dataSaida, setDataSaida] = useState(() => adicionarDiasISO(hojeISO(), 2));
  const [nAdultos, setNAdultos] = useState(1);
  const [nCriancas, setNCriancas] = useState(0);
  const [origem, setOrigem] = useState<OrigemReserva>("recepcao");
  const [descontoPct, setDescontoPct] = useState(0);
  const [descontoMotivo, setDescontoMotivo] = useState("");
  const [pedidosEspeciais, setPedidosEspeciais] = useState("");
  const [obsInternas, setObsInternas] = useState("");
  const [confirmarJa, setConfirmarJa] = useState(true);
  const [sinalImediato, setSinalImediato] = useState(0);
  const [metodoSinal, setMetodoSinal] = useState<MetodoPagamento>("tpa");
  const [idemKey, setIdemKey] = useState(() => crypto.randomUUID());

  // Edição de reserva existente
  const [editEntrada, setEditEntrada] = useState("");
  const [editSaida, setEditSaida] = useState("");
  const [editQuartoId, setEditQuartoId] = useState<number>(0);
  const [editHospedes, setEditHospedes] = useState<number>(1);
  const [editPedidos, setEditPedidos] = useState("");

  const { data, isLoading } = useQuery({
    queryKey: ["m1-reservas", q, estado, page],
    queryFn: () => {
      const qs = new URLSearchParams({ page: String(page), page_size: "10" });
      if (q.trim()) qs.set("q", q.trim());
      if (estado) qs.set("estado", estado);
      return apiFetch<PaginatedResponse<Reserva>>(`/api/reservas/reservas?${qs.toString()}`);
    },
  });

  const { data: clientesResp } = useQuery({
    queryKey: ["m1-clientes-select", buscaCliente],
    queryFn: () => {
      const qs = new URLSearchParams({ page_size: "50", mascarar: "false" });
      if (buscaCliente.trim()) qs.set("q", buscaCliente.trim());
      return apiFetch<PaginatedResponse<Cliente>>(`/api/reservas/clientes?${qs.toString()}`);
    },
  });

  const { data: tipos = [] } = useQuery({
    queryKey: ["m1-tipos-quarto"],
    queryFn: () => apiFetch<TipoQuarto[]>("/api/reservas/tipos-quarto"),
  });

  const { data: quartos = [] } = useQuery({
    queryKey: ["m1-quartos"],
    queryFn: () => apiFetch<Quarto[]>("/api/reservas/quartos"),
  });

  const tipoParaCalculo =
    idTipo || (idQuarto ? quartos.find((x) => x.id_quarto === idQuarto)?.id_tipo ?? 0 : 0);

  const { data: precoPreview } = useQuery({
    queryKey: ["m1-preco-preview", tipoParaCalculo, dataEntrada, dataSaida, descontoPct],
    queryFn: () =>
      apiFetch<PrecoPreview>(
        `/api/reservas/calcular-preco?id_tipo=${tipoParaCalculo}&data_entrada=${dataEntrada}&data_saida=${dataSaida}&desconto_percentagem=${descontoPct}`
      ),
    enabled: Boolean(modalAberto && tipoParaCalculo && dataEntrada && dataSaida > dataEntrada),
  });

  const editQuartoObj = quartos.find((x) => x.id_quarto === editQuartoId);
  const { data: editPrecoPreview } = useQuery({
    queryKey: ["m1-edit-preco-preview", editQuartoObj?.id_tipo, editEntrada, editSaida],
    queryFn: () =>
      apiFetch<PrecoPreview>(
        `/api/reservas/calcular-preco?id_tipo=${editQuartoObj?.id_tipo}&data_entrada=${editEntrada}&data_saida=${editSaida}`
      ),
    enabled: Boolean(editando && editQuartoObj?.id_tipo && editEntrada && editSaida > editEntrada),
  });

  const criarMutation = useMutation({
    mutationFn: (payload: Record<string, unknown>) =>
      apiFetch<Reserva>("/api/reservas/reservas", {
        method: "POST",
        headers: { "Idempotency-Key": idemKey },
        body: payload,
      }),
    onSuccess: (res) => {
      queryClient.invalidateQueries({ queryKey: ["m1-reservas"] });
      queryClient.invalidateQueries({ queryKey: ["m1-painel-resumo"] });
      setModalAberto(false);
      setIdemKey(crypto.randomUUID());
      setMensagem(`Reserva ${res.codigo} criada com sucesso.`);
      setErro(null);
    },
    onError: (err) => {
      setErro(err instanceof Error ? err.message : "Erro ao criar reserva.");
    },
  });

  const editarMutation = useMutation({
    mutationFn: ({ id, payload }: { id: number; payload: Record<string, unknown> }) =>
      apiFetch<Reserva>(`/api/reservas/reservas/${id}`, {
        method: "PUT",
        body: payload,
      }),
    onSuccess: (res) => {
      queryClient.invalidateQueries({ queryKey: ["m1-reservas"] });
      setEditando(null);
      setMensagem(`Reserva ${res.codigo} actualizada (novo total: ${formatarKz(res.valor_total)}).`);
      setErro(null);
    },
    onError: (err) => setErro(err instanceof Error ? err.message : "Erro ao alterar reserva."),
  });

  const confirmarMutation = useMutation({
    mutationFn: (id: number) =>
      apiFetch<Reserva>(`/api/reservas/reservas/${id}/confirmar`, { method: "POST" }),
    onSuccess: (res) => {
      queryClient.invalidateQueries({ queryKey: ["m1-reservas"] });
      queryClient.invalidateQueries({ queryKey: ["m1-painel-resumo"] });
      setMensagem(`Reserva ${res.codigo} confirmada.`);
      setErro(null);
    },
    onError: (err) => setErro(err instanceof Error ? err.message : "Erro ao confirmar."),
  });

  const cancelarMutation = useMutation({
    mutationFn: (id: number) =>
      apiFetch<{ mensagem: string }>(`/api/reservas/reservas/${id}/cancelar`, {
        method: "POST",
      }),
    onSuccess: (res) => {
      queryClient.invalidateQueries({ queryKey: ["m1-reservas"] });
      queryClient.invalidateQueries({ queryKey: ["m1-painel-resumo"] });
      setMensagem(res.mensagem);
      setErro(null);
    },
    onError: (err) => setErro(err instanceof Error ? err.message : "Erro ao cancelar."),
  });

  const handleCriar = (e: FormEvent) => {
    e.preventDefault();
    setErro(null);
    if (!idCliente || (!idQuarto && !idTipo)) {
      setErro("Seleccione o cliente e a suíte ou quarto.");
      return;
    }
    if (descontoPct > 0 && !descontoMotivo.trim()) {
      setErro("Indique o motivo do desconto.");
      return;
    }
    criarMutation.mutate({
      id_cliente: idCliente,
      id_quarto: idQuarto || null,
      id_tipo: idTipo || null,
      data_entrada: dataEntrada,
      data_saida: dataSaida,
      n_adultos: nAdultos,
      n_criancas: nCriancas,
      criancas_idades: Array.from({ length: nCriancas }, () => 6),
      estado: confirmarJa ? "confirmada" : "pendente",
      origem,
      desconto_percentagem: descontoPct,
      desconto_motivo: descontoMotivo.trim() || null,
      pedidos_especiais: pedidosEspeciais.trim() || null,
      observacoes_internas: obsInternas.trim() || null,
      sinal_imediato: sinalImediato,
      metodo_sinal: sinalImediato > 0 ? metodoSinal : null,
    });
  };

  const abrirEdicao = (r: Reserva) => {
    setEditando(r);
    setEditEntrada(r.data_entrada);
    setEditSaida(r.data_saida);
    setEditQuartoId(r.id_quarto);
    setEditHospedes(r.n_hospedes);
    setEditPedidos(r.pedidos_especiais ?? "");
    setErro(null);
  };

  const handleSalvarEdicao = (e: FormEvent) => {
    e.preventDefault();
    if (!editando) return;
    editarMutation.mutate({
      id: editando.id_reserva,
      payload: {
        id_quarto: editQuartoId,
        data_entrada: editEntrada,
        data_saida: editSaida,
        n_hospedes: editHospedes,
        pedidos_especiais: editPedidos || null,
      },
    });
  };

  const totalPages = data ? Math.max(1, Math.ceil(data.total / data.page_size)) : 1;

  return (
    <ReservasShell pageTitle="Gestão de Reservas">
      <div className="space-y-6">
        <div className="flex flex-wrap items-end justify-between gap-4">
          <div>
            <h2 className="font-display text-3xl text-charcoal">Reservas</h2>
            <p className="text-sm text-charcoal-muted">
              Pesquise, confirme reservas vindas do site, crie no assistente da recepção ou emita rótulos.
            </p>
          </div>
          <button
            type="button"
            onClick={() => {
              setErro(null);
              setModalAberto(true);
            }}
            className="px-4 py-2 text-xs uppercase tracking-[0.16em] bg-forest text-ivory hover:bg-forest-light rounded-sm"
          >
            + Nova Reserva (Assistente)
          </button>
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

        {/* Filtros */}
        <div className="flex flex-wrap gap-3">
          <input
            type="text"
            value={q}
            onChange={(e) => {
              setQ(e.target.value);
              setPage(1);
            }}
            placeholder="Pesquisar por código, nome ou BI..."
            className="flex-1 min-w-[220px] px-3 py-2 text-sm bg-ivory-paper border border-charcoal/20 rounded-sm"
          />
          <select
            value={estado}
            onChange={(e) => {
              setEstado(e.target.value);
              setPage(1);
            }}
            className="px-3 py-2 text-sm bg-ivory-paper border border-charcoal/20 rounded-sm"
          >
            <option value="">Todos os estados</option>
            <option value="pendente">Pendente</option>
            <option value="confirmada">Confirmada</option>
            <option value="em_curso">Em curso</option>
            <option value="concluida">Concluída</option>
            <option value="cancelada">Cancelada</option>
            <option value="no_show">No-show</option>
          </select>
        </div>

        {/* Tabela */}
        <div className="bg-ivory-paper border border-charcoal/15 rounded-sm overflow-x-auto">
          <table className="w-full text-sm text-left">
            <thead className="bg-ivory-warm text-xs uppercase tracking-wider text-charcoal-muted border-b border-charcoal/10">
              <tr>
                <th className="px-4 py-3">Código</th>
                <th className="px-4 py-3">Cliente</th>
                <th className="px-4 py-3">Quarto</th>
                <th className="px-4 py-3">Datas</th>
                <th className="px-4 py-3">Estado</th>
                <th className="px-4 py-3 text-right">Total</th>
                <th className="px-4 py-3 text-right">Acções</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-charcoal/10">
              {isLoading && (
                <tr>
                  <td colSpan={7} className="px-4 py-6 text-center text-charcoal-muted">
                    A carregar reservas...
                  </td>
                </tr>
              )}
              {!isLoading && data?.items.length === 0 && (
                <tr>
                  <td colSpan={7} className="px-4 py-6 text-center text-charcoal-muted">
                    Nenhuma reserva encontrada.
                  </td>
                </tr>
              )}
              {data?.items.map((r) => (
                <tr key={r.id_reserva} className="hover:bg-ivory/60">
                  <td className="px-4 py-3 font-mono text-xs font-semibold whitespace-nowrap">
                    {r.codigo}
                  </td>
                  <td className="px-4 py-3">
                    <div>{r.cliente_nome}</div>
                    <div className="text-xs text-charcoal-subtle">{r.cliente_bi}</div>
                  </td>
                  <td className="px-4 py-3">
                    {r.quarto_numero}{" "}
                    <span className="text-xs text-charcoal-muted">({r.tipo_designacao})</span>
                  </td>
                  <td className="px-4 py-3 whitespace-nowrap text-xs">
                    {formatarData(r.data_entrada)} → {formatarData(r.data_saida)}
                  </td>
                  <td className="px-4 py-3">
                    <StatusBadge estado={r.estado} />
                  </td>
                  <td className="px-4 py-3 text-right font-medium whitespace-nowrap">
                    {formatarKz(r.valor_total)}
                  </td>
                  <td className="px-4 py-3 text-right space-x-1.5 whitespace-nowrap">
                    <button
                      type="button"
                      onClick={() => setRotuloReserva(r)}
                      className="px-2 py-1 text-xs border border-gold/60 text-charcoal hover:bg-gold/15 rounded-sm"
                    >
                      Rótulo
                    </button>
                    {(r.estado === "pendente" || r.estado === "confirmada") && (
                      <button
                        type="button"
                        onClick={() => abrirEdicao(r)}
                        className="px-2 py-1 text-xs border border-charcoal/25 hover:border-forest rounded-sm"
                      >
                        Editar
                      </button>
                    )}
                    {r.estado === "pendente" && (
                      <button
                        type="button"
                        onClick={() => confirmarMutation.mutate(r.id_reserva)}
                        className="px-2 py-1 text-xs border border-emerald-900/40 text-emerald-900 hover:bg-emerald-900/10 rounded-sm"
                      >
                        Confirmar
                      </button>
                    )}
                    {(r.estado === "pendente" || r.estado === "confirmada") && (
                      <button
                        type="button"
                        onClick={() => cancelarMutation.mutate(r.id_reserva)}
                        className="px-2 py-1 text-xs border border-red-900/40 text-red-900 hover:bg-red-900/10 rounded-sm"
                      >
                        Cancelar
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        {/* Paginação */}
        <div className="flex items-center justify-between text-xs text-charcoal-muted">
          <span>Total: {data?.total ?? 0} reserva(s)</span>
          <div className="flex items-center gap-2">
            <button
              type="button"
              disabled={page <= 1}
              onClick={() => setPage((p) => p - 1)}
              className="px-3 py-1 border border-charcoal/20 rounded-sm disabled:opacity-40"
            >
              Anterior
            </button>
            <span>
              Página {page} de {totalPages}
            </span>
            <button
              type="button"
              disabled={page >= totalPages}
              onClick={() => setPage((p) => p + 1)}
              className="px-3 py-1 border border-charcoal/20 rounded-sm disabled:opacity-40"
            >
              Seguinte
            </button>
          </div>
        </div>

        {/* Modal Rótulo / Voucher */}
        {rotuloReserva && (
          <div className="fixed inset-0 z-50 bg-charcoal/50 flex items-center justify-center p-4">
            <div className="w-full max-w-3xl bg-ivory-paper border border-gold/40 p-6 rounded-sm space-y-4 max-h-[90vh] overflow-y-auto">
              <div className="flex items-center justify-between">
                <h3 className="font-display text-2xl text-charcoal">
                  Rótulo da Reserva {rotuloReserva.codigo}
                </h3>
                <button
                  type="button"
                  onClick={() => setRotuloReserva(null)}
                  className="px-3 py-1 text-xs uppercase tracking-wider border border-charcoal/25 rounded-sm"
                >
                  Fechar
                </button>
              </div>
              <ReservaRotulo idReserva={rotuloReserva.id_reserva} codigo={rotuloReserva.codigo} />
            </div>
          </div>
        )}

        {/* Modal Edição de Reserva */}
        {editando && (
          <div className="fixed inset-0 z-50 bg-charcoal/50 flex items-center justify-center p-4">
            <form
              onSubmit={handleSalvarEdicao}
              className="w-full max-w-lg bg-ivory-paper border border-gold/40 p-6 rounded-sm space-y-4"
            >
              <h3 className="font-display text-2xl text-charcoal">
                Alterar Reserva {editando.codigo}
              </h3>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                    Entrada
                  </label>
                  <input
                    type="date"
                    value={editEntrada}
                    onChange={(e) => setEditEntrada(e.target.value)}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                </div>
                <div>
                  <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                    Saída
                  </label>
                  <input
                    type="date"
                    value={editSaida}
                    onChange={(e) => setEditSaida(e.target.value)}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                </div>
              </div>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                    Quarto
                  </label>
                  <select
                    value={editQuartoId}
                    onChange={(e) => setEditQuartoId(Number(e.target.value))}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  >
                    {quartos.map((q) => (
                      <option key={q.id_quarto} value={q.id_quarto}>
                        {q.numero} — {q.tipo_designacao}
                      </option>
                    ))}
                  </select>
                </div>
                <div>
                  <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                    Hóspedes
                  </label>
                  <input
                    type="number"
                    min={1}
                    max={6}
                    value={editHospedes}
                    onChange={(e) => setEditHospedes(Number(e.target.value))}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                </div>
              </div>
              <div>
                <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                  Pedidos Especiais
                </label>
                <input
                  type="text"
                  maxLength={300}
                  value={editPedidos}
                  onChange={(e) => setEditPedidos(e.target.value)}
                  className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                />
              </div>

              {editPrecoPreview && (
                <div className="p-3 bg-ivory border border-gold/40 rounded-sm text-sm flex justify-between">
                  <span className="text-charcoal-muted">Novo total recalculado:</span>
                  <strong className="text-forest">{formatarKz(editPrecoPreview.total)}</strong>
                </div>
              )}

              <div className="flex justify-end gap-3 pt-2">
                <button
                  type="button"
                  onClick={() => setEditando(null)}
                  className="px-4 py-2 text-xs uppercase tracking-wider border border-charcoal/25 rounded-sm"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={editarMutation.isPending}
                  className="px-5 py-2 text-xs uppercase tracking-wider bg-forest text-ivory rounded-sm"
                >
                  Confirmar Novo Valor
                </button>
              </div>
            </form>
          </div>
        )}

        {/* Assistente Completo Nova Reserva (Recepção) */}
        {modalAberto && (
          <div className="fixed inset-0 z-50 bg-charcoal/50 flex items-center justify-center p-4">
            <form
              onSubmit={handleCriar}
              className="w-full max-w-2xl bg-ivory-paper border border-gold/40 p-6 rounded-sm space-y-4 max-h-[90vh] overflow-y-auto"
            >
              <h3 className="font-display text-2xl text-charcoal">
                Assistente de Reserva (Recepção)
              </h3>

              {/* Pesquisa de Cliente primeiro */}
              <div className="p-3 bg-ivory border border-charcoal/15 rounded-sm space-y-2">
                <label className="block text-xs uppercase tracking-wider text-charcoal-muted">
                  1. Pesquisar e Seleccionar Cliente
                </label>
                <input
                  type="text"
                  placeholder="Filtrar por nome, BI ou telefone..."
                  value={buscaCliente}
                  onChange={(e) => setBuscaCliente(e.target.value)}
                  className="w-full px-3 py-1.5 text-sm bg-ivory-paper border border-charcoal/20 rounded-sm"
                />
                <select
                  required
                  value={idCliente}
                  onChange={(e) => setIdCliente(Number(e.target.value))}
                  className="w-full px-3 py-2 text-sm bg-ivory-paper border border-charcoal/20 rounded-sm"
                >
                  <option value={0}>Seleccione o cliente...</option>
                  {clientesResp?.items.map((c) => (
                    <option key={c.id_cliente} value={c.id_cliente}>
                      {c.nome} ({c.bi_passaporte} · {c.telefone})
                    </option>
                  ))}
                </select>
              </div>

              {/* Estadia e Quarto */}
              <div className="grid grid-cols-2 sm:grid-cols-4 gap-3">
                <div>
                  <label className="block text-xs text-charcoal-muted mb-1">Entrada</label>
                  <input
                    type="date"
                    required
                    value={dataEntrada}
                    onChange={(e) => setDataEntrada(e.target.value)}
                    className="w-full px-2.5 py-1.5 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                </div>
                <div>
                  <label className="block text-xs text-charcoal-muted mb-1">Saída</label>
                  <input
                    type="date"
                    required
                    value={dataSaida}
                    onChange={(e) => setDataSaida(e.target.value)}
                    className="w-full px-2.5 py-1.5 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                </div>
                <div>
                  <label className="block text-xs text-charcoal-muted mb-1">Adultos</label>
                  <input
                    type="number"
                    min={1}
                    max={8}
                    value={nAdultos}
                    onChange={(e) => setNAdultos(Number(e.target.value))}
                    className="w-full px-2.5 py-1.5 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                </div>
                <div>
                  <label className="block text-xs text-charcoal-muted mb-1">Crianças</label>
                  <input
                    type="number"
                    min={0}
                    max={6}
                    value={nCriancas}
                    onChange={(e) => setNCriancas(Number(e.target.value))}
                    className="w-full px-2.5 py-1.5 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs text-charcoal-muted mb-1">
                    Tipologia (atribuição automática)
                  </label>
                  <select
                    value={idTipo}
                    onChange={(e) => setIdTipo(Number(e.target.value))}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  >
                    <option value={0}>Qualquer / Usar quarto específico</option>
                    {tipos.map((t) => (
                      <option key={t.id_tipo} value={t.id_tipo}>
                        {t.designacao} (cap. {t.capacidade})
                      </option>
                    ))}
                  </select>
                </div>
                <div>
                  <label className="block text-xs text-charcoal-muted mb-1">
                    Quarto específico (opcional)
                  </label>
                  <select
                    value={idQuarto}
                    onChange={(e) => setIdQuarto(Number(e.target.value))}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  >
                    <option value={0}>Atribuição automática</option>
                    {quartos
                      .filter((q) => !idTipo || q.id_tipo === idTipo)
                      .map((q) => (
                        <option key={q.id_quarto} value={q.id_quarto}>
                          Quarto {q.numero} — {q.tipo_designacao}
                        </option>
                      ))}
                  </select>
                </div>
              </div>

              {/* Origem, Desconto e Sinal imediato */}
              <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
                <div>
                  <label className="block text-xs text-charcoal-muted mb-1">Origem</label>
                  <select
                    value={origem}
                    onChange={(e) => setOrigem(e.target.value as OrigemReserva)}
                    className="w-full px-3 py-1.5 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  >
                    <option value="recepcao">Recepção (Balcão)</option>
                    <option value="telefone">Telefone</option>
                    <option value="empresa">Empresa / Corporativo</option>
                  </select>
                </div>
                <div>
                  <label className="block text-xs text-charcoal-muted mb-1">Desconto (%)</label>
                  <input
                    type="number"
                    min={0}
                    max={100}
                    value={descontoPct}
                    onChange={(e) => setDescontoPct(Number(e.target.value))}
                    className="w-full px-3 py-1.5 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                </div>
                <div>
                  <label className="block text-xs text-charcoal-muted mb-1">
                    Motivo do desconto
                  </label>
                  <input
                    type="text"
                    value={descontoMotivo}
                    onChange={(e) => setDescontoMotivo(e.target.value)}
                    placeholder={descontoPct > 0 ? "Obrigatório" : "Opcional"}
                    className="w-full px-3 py-1.5 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <input
                  type="text"
                  maxLength={300}
                  placeholder="Pedidos especiais do hóspede"
                  value={pedidosEspeciais}
                  onChange={(e) => setPedidosEspeciais(e.target.value)}
                  className="px-3 py-1.5 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                />
                <input
                  type="text"
                  placeholder="Observações internas (não sai no rótulo)"
                  value={obsInternas}
                  onChange={(e) => setObsInternas(e.target.value)}
                  className="px-3 py-1.5 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                />
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-3 gap-3 items-center pt-1">
                <div>
                  <label className="block text-xs text-charcoal-muted mb-1">
                    Sinal Imediato (Kz)
                  </label>
                  <input
                    type="number"
                    min={0}
                    value={sinalImediato}
                    onChange={(e) => setSinalImediato(Number(e.target.value))}
                    className="w-full px-3 py-1.5 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                </div>
                <div>
                  <label className="block text-xs text-charcoal-muted mb-1">Método Sinal</label>
                  <select
                    value={metodoSinal}
                    onChange={(e) => setMetodoSinal(e.target.value as MetodoPagamento)}
                    className="w-full px-3 py-1.5 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  >
                    <option value="tpa">TPA</option>
                    <option value="numerario">Numerário</option>
                    <option value="transferencia">Transferência</option>
                  </select>
                </div>
                <label className="inline-flex items-center gap-2 text-xs font-medium pt-4">
                  <input
                    type="checkbox"
                    checked={confirmarJa}
                    onChange={(e) => setConfirmarJa(e.target.checked)}
                  />
                  <span>Confirmar reserva já</span>
                </label>
              </div>

              {precoPreview && (
                <div className="p-3 bg-ivory border border-gold/40 rounded-sm text-sm flex justify-between">
                  <span className="text-charcoal-muted">Total calculado (servidor):</span>
                  <strong className="font-display text-xl text-forest">
                    {formatarKz(precoPreview.total)}
                  </strong>
                </div>
              )}

              <div className="flex justify-end gap-3 pt-2">
                <button
                  type="button"
                  onClick={() => setModalAberto(false)}
                  className="px-4 py-2 text-xs uppercase tracking-wider border border-charcoal/25 rounded-sm"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={criarMutation.isPending}
                  className="px-5 py-2 text-xs uppercase tracking-wider bg-forest text-ivory rounded-sm disabled:opacity-50"
                >
                  {criarMutation.isPending ? "A criar..." : "Criar Reserva"}
                </button>
              </div>
            </form>
          </div>
        )}
      </div>
    </ReservasShell>
  );
}
