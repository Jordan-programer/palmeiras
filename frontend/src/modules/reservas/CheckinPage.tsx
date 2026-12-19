import { useState, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { apiFetch } from "../../shared/api/client";
import type {
  Cliente,
  Hospedagem,
  PaginatedResponse,
  Quarto,
  Reserva,
} from "../../shared/types";
import { adicionarDiasISO, formatarData, hojeISO } from "../../shared/utils/format";
import { StatusBadge } from "../../shared/components/StatusBadge";
import { ReservasShell } from "./ReservasShell";

export function CheckinPage() {
  const queryClient = useQueryClient();
  const [modo, setModo] = useState<"reserva" | "walkin">("reserva");
  const [mensagem, setMensagem] = useState<string | null>(null);
  const [erro, setErro] = useState<string | null>(null);

  // Walk-in state
  const [idCliente, setIdCliente] = useState<number>(0);
  const [idQuarto, setIdQuarto] = useState<number>(0);
  const [dataSaida, setDataSaida] = useState(() => adicionarDiasISO(hojeISO(), 1));
  const [nHospedes, setNHospedes] = useState(1);

  const { data: reservasResp } = useQuery({
    queryKey: ["m1-reservas-checkin"],
    queryFn: () =>
      apiFetch<PaginatedResponse<Reserva>>("/api/reservas/reservas?estado=confirmada&page_size=50"),
  });

  const { data: pendentesResp } = useQuery({
    queryKey: ["m1-reservas-pendentes-checkin"],
    queryFn: () =>
      apiFetch<PaginatedResponse<Reserva>>("/api/reservas/reservas?estado=pendente&page_size=50"),
  });

  const { data: clientesResp } = useQuery({
    queryKey: ["m1-clientes-select"],
    queryFn: () => apiFetch<PaginatedResponse<Cliente>>("/api/reservas/clientes?page_size=100"),
  });

  const { data: quartos = [] } = useQuery({
    queryKey: ["m1-quartos-livres"],
    queryFn: () => apiFetch<Quarto[]>("/api/reservas/quartos?estado=livre"),
  });

  const checkinMutation = useMutation({
    mutationFn: (payload: {
      id_reserva?: number;
      id_cliente?: number;
      id_quarto?: number;
      data_saida_prevista?: string;
      n_hospedes?: number;
    }) =>
      apiFetch<Hospedagem>("/api/reservas/hospedagens/checkin", {
        method: "POST",
        body: payload,
      }),
    onSuccess: (hosp) => {
      queryClient.invalidateQueries({ queryKey: ["m1-reservas-checkin"] });
      queryClient.invalidateQueries({ queryKey: ["m1-reservas-pendentes-checkin"] });
      queryClient.invalidateQueries({ queryKey: ["m1-quartos-livres"] });
      queryClient.invalidateQueries({ queryKey: ["m1-painel-resumo"] });
      setErro(null);
      setMensagem(
        `Check-in realizado com sucesso (Hospedagem #${hosp.id_hospedagem}, Quarto ${hosp.quarto_numero}).`
      );
    },
    onError: (err) => setErro(err instanceof Error ? err.message : "Erro ao efectuar check-in."),
  });

  const candidatas = [
    ...(reservasResp?.items ?? []),
    ...(pendentesResp?.items ?? []),
  ];

  const handleWalkin = (e: FormEvent) => {
    e.preventDefault();
    setErro(null);
    if (!idCliente || !idQuarto) {
      setErro("Seleccione o cliente e um quarto livre.");
      return;
    }
    checkinMutation.mutate({
      id_cliente: idCliente,
      id_quarto: idQuarto,
      data_saida_prevista: dataSaida,
      n_hospedes: nHospedes,
    });
  };

  return (
    <ReservasShell pageTitle="Check-in">
      <div className="space-y-6">
        <div className="flex flex-wrap items-end justify-between gap-4">
          <div>
            <h2 className="font-display text-3xl text-charcoal">Registo de Check-in</h2>
            <p className="text-sm text-charcoal-muted">
              Efectue a entrada de hóspedes a partir de reserva ou sem reserva prévia (walk-in).
            </p>
          </div>
          <div className="flex border border-charcoal/20 rounded-sm overflow-hidden text-xs uppercase tracking-wider">
            <button
              type="button"
              onClick={() => setModo("reserva")}
              className={`px-4 py-2 ${
                modo === "reserva" ? "bg-forest text-ivory" : "bg-ivory-paper text-charcoal"
              }`}
            >
              Com Reserva
            </button>
            <button
              type="button"
              onClick={() => setModo("walkin")}
              className={`px-4 py-2 ${
                modo === "walkin" ? "bg-forest text-ivory" : "bg-ivory-paper text-charcoal"
              }`}
            >
              Walk-in
            </button>
          </div>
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

        {modo === "reserva" ? (
          <div className="bg-ivory-paper border border-charcoal/15 rounded-sm overflow-x-auto">
            <table className="w-full text-sm text-left">
              <thead className="bg-ivory-warm text-xs uppercase tracking-wider text-charcoal-muted border-b border-charcoal/10">
                <tr>
                  <th className="px-4 py-3">Código</th>
                  <th className="px-4 py-3">Hóspede</th>
                  <th className="px-4 py-3">Quarto</th>
                  <th className="px-4 py-3">Entrada / Saída</th>
                  <th className="px-4 py-3">Estado</th>
                  <th className="px-4 py-3 text-right">Acção</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-charcoal/10">
                {candidatas.length === 0 ? (
                  <tr>
                    <td colSpan={6} className="px-4 py-6 text-center text-charcoal-muted">
                      Não existem reservas elegíveis para check-in.
                    </td>
                  </tr>
                ) : (
                  candidatas.map((r) => (
                    <tr key={r.id_reserva}>
                      <td className="px-4 py-3 font-medium">{r.codigo}</td>
                      <td className="px-4 py-3">{r.cliente_nome}</td>
                      <td className="px-4 py-3">
                        {r.quarto_numero} ({r.tipo_designacao})
                      </td>
                      <td className="px-4 py-3 text-xs">
                        {formatarData(r.data_entrada)} → {formatarData(r.data_saida)}
                      </td>
                      <td className="px-4 py-3">
                        <StatusBadge estado={r.estado} />
                      </td>
                      <td className="px-4 py-3 text-right">
                        <button
                          type="button"
                          disabled={checkinMutation.isPending}
                          onClick={() => checkinMutation.mutate({ id_reserva: r.id_reserva })}
                          className="px-3 py-1.5 text-xs uppercase tracking-wider bg-forest text-ivory hover:bg-forest-light rounded-sm"
                        >
                          Realizar Check-in
                        </button>
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        ) : (
          <form
            onSubmit={handleWalkin}
            className="max-w-xl bg-ivory-paper border border-charcoal/15 p-6 rounded-sm space-y-4"
          >
            <h3 className="font-display text-2xl text-charcoal">Check-in Walk-in (Sem Reserva)</h3>
            <div>
              <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                Cliente
              </label>
              <select
                required
                value={idCliente}
                onChange={(e) => setIdCliente(Number(e.target.value))}
                className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
              >
                <option value={0}>Seleccione o cliente...</option>
                {clientesResp?.items.map((c) => (
                  <option key={c.id_cliente} value={c.id_cliente}>
                    {c.nome} ({c.bi_passaporte})
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                Quarto Livre
              </label>
              <select
                required
                value={idQuarto}
                onChange={(e) => setIdQuarto(Number(e.target.value))}
                className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
              >
                <option value={0}>Seleccione um quarto livre...</option>
                {quartos.map((q) => (
                  <option key={q.id_quarto} value={q.id_quarto}>
                    Quarto {q.numero} — {q.tipo_designacao} (cap. {q.capacidade})
                  </option>
                ))}
              </select>
            </div>
            <div className="grid grid-cols-2 gap-4">
              <div>
                <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                  Saída Prevista
                </label>
                <input
                  type="date"
                  required
                  min={adicionarDiasISO(hojeISO(), 1)}
                  value={dataSaida}
                  onChange={(e) => setDataSaida(e.target.value)}
                  className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                />
              </div>
              <div>
                <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                  Nº de Hóspedes
                </label>
                <input
                  type="number"
                  min={1}
                  max={6}
                  value={nHospedes}
                  onChange={(e) => setNHospedes(Number(e.target.value))}
                  className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                />
              </div>
            </div>
            <button
              type="submit"
              disabled={checkinMutation.isPending}
              className="px-5 py-2.5 text-xs uppercase tracking-[0.16em] bg-forest text-ivory hover:bg-forest-light rounded-sm"
            >
              Confirmar Check-in Walk-in
            </button>
          </form>
        )}
      </div>
    </ReservasShell>
  );
}
