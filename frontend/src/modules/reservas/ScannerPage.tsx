import { useEffect, useRef, useState, type FormEvent } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useNavigate } from "react-router-dom";
import { Html5Qrcode } from "html5-qrcode";
import { Camera, CameraOff, QrCode } from "lucide-react";
import { apiFetch } from "../../shared/api/client";
import type { Reserva } from "../../shared/types";
import { formatarData, formatarKz } from "../../shared/utils/format";
import { StatusBadge } from "../../shared/ui/StatusBadge";
import { ReservasShell } from "./ReservasShell";

interface ScannerResult {
  reserva: Reserva;
  total_pago: number;
  saldo_divida: number;
  aviso: string | null;
  qr_url: string;
}

export function ScannerPage() {
  const queryClient = useQueryClient();
  const navigate = useNavigate();

  const [codigoInput, setCodigoInput] = useState("");
  const [resultado, setResultado] = useState<ScannerResult | null>(null);
  const [erro, setErro] = useState<string | null>(null);
  const [camaraActiva, setCamaraActiva] = useState(false);
  const [mensagemAcao, setMensagemAcao] = useState<string | null>(null);
  const scannerRef = useRef<Html5Qrcode | null>(null);

  const verificar = async (rawText: string) => {
    setErro(null);
    setMensagemAcao(null);
    let codigo = rawText.trim();
    let token: string | null = null;

    // Suporta URL completo (/r/PSH-2026-0001?t=...) ou apenas o código
    if (codigo.includes("/r/")) {
      try {
        const parsed = new URL(codigo.startsWith("http") ? codigo : `http://local${codigo}`);
        codigo = parsed.pathname.split("/r/")[1] ?? codigo;
        token = parsed.searchParams.get("t");
      } catch {
        // fallback para código simples
      }
    }

    try {
      const qs = new URLSearchParams({ codigo: codigo.toUpperCase() });
      if (token) qs.set("t", token);
      const data = await apiFetch<ScannerResult>(`/api/reservas/verificar-codigo?${qs.toString()}`);
      setResultado(data);
    } catch (err) {
      setResultado(null);
      setErro(err instanceof Error ? err.message : "Código inválido ou não encontrado.");
    }
  };

  const pararCamara = async () => {
    if (scannerRef.current) {
      try {
        await scannerRef.current.stop();
        scannerRef.current.clear();
      } catch {
        // ignora se já parado
      }
      scannerRef.current = null;
    }
    setCamaraActiva(false);
  };

  const iniciarCamara = async () => {
    setErro(null);
    setCamaraActiva(true);
    window.setTimeout(async () => {
      try {
        const qr = new Html5Qrcode("qr-reader-container");
        scannerRef.current = qr;
        await qr.start(
          { facingMode: "environment" },
          { fps: 10, qrbox: { width: 220, height: 220 } },
          (decodedText) => {
            pararCamara();
            verificar(decodedText);
          },
          () => {
            // frame sem QR
          }
        );
      } catch {
        setErro("Não foi possível aceder à câmara. Utilize o campo manual abaixo.");
        setCamaraActiva(false);
      }
    }, 100);
  };

  useEffect(() => {
    return () => {
      if (scannerRef.current) {
        scannerRef.current.stop().catch(() => {});
      }
    };
  }, []);

  const confirmarMutation = useMutation({
    mutationFn: (id: number) =>
      apiFetch<Reserva>(`/api/reservas/reservas/${id}/confirmar`, { method: "POST" }),
    onSuccess: (r) => {
      queryClient.invalidateQueries({ queryKey: ["m1-reservas"] });
      setMensagemAcao(`Reserva ${r.codigo} confirmada.`);
      verificar(r.codigo);
    },
    onError: (err) => setErro(err instanceof Error ? err.message : "Erro ao confirmar."),
  });

  const checkinMutation = useMutation({
    mutationFn: (idReserva: number) =>
      apiFetch("/api/reservas/hospedagens/checkin", {
        method: "POST",
        body: { id_reserva: idReserva },
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["m1-painel-resumo"] });
      setMensagemAcao("Check-in realizado com sucesso!");
      if (resultado) verificar(resultado.reserva.codigo);
    },
    onError: (err) => setErro(err instanceof Error ? err.message : "Erro ao fazer check-in."),
  });

  const handleManual = (e: FormEvent) => {
    e.preventDefault();
    if (!codigoInput.trim()) return;
    verificar(codigoInput);
  };

  return (
    <ReservasShell pageTitle="Scanner de Rótulo / QR">
      <div className="space-y-6 max-w-4xl">
        <div>
          <h2 className="font-display text-3xl text-charcoal">Leitor de Reserva (QR e Código)</h2>
          <p className="text-sm text-charcoal-muted">
            Leia o QR Code do rótulo do hóspede através da câmara ou introduza o código manualmente.
          </p>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
          {/* Câmara */}
          <div className="bg-ivory-paper border border-charcoal/15 p-5 rounded-sm space-y-4">
            <div className="flex items-center justify-between">
              <span className="text-xs uppercase tracking-widest text-gold-dark font-semibold">
                Leitura por Câmara
              </span>
              {!camaraActiva ? (
                <button
                  type="button"
                  onClick={iniciarCamara}
                  className="inline-flex items-center gap-1.5 px-3 py-1.5 text-xs bg-forest text-ivory rounded-sm"
                >
                  <Camera className="w-3.5 h-3.5" />
                  <span>Activar Câmara</span>
                </button>
              ) : (
                <button
                  type="button"
                  onClick={pararCamara}
                  className="inline-flex items-center gap-1.5 px-3 py-1.5 text-xs bg-red-900 text-ivory rounded-sm"
                >
                  <CameraOff className="w-3.5 h-3.5" />
                  <span>Parar Câmara</span>
                </button>
              )}
            </div>
            <div
              id="qr-reader-container"
              className="w-full min-h-[200px] bg-ivory-warm border border-charcoal/10 rounded-sm flex items-center justify-center text-xs text-charcoal-muted"
            >
              {!camaraActiva && (
                <div className="text-center p-4 space-y-2">
                  <QrCode className="w-8 h-8 mx-auto opacity-40" />
                  <p>Clique em "Activar Câmara" para ler o QR Code.</p>
                </div>
              )}
            </div>
          </div>

          {/* Entrada Manual */}
          <form
            onSubmit={handleManual}
            className="bg-ivory-paper border border-charcoal/15 p-5 rounded-sm space-y-4 self-start"
          >
            <span className="block text-xs uppercase tracking-widest text-gold-dark font-semibold">
              Código Manual
            </span>
            <div>
              <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                Código (ex: PSH-2026-0001)
              </label>
              <input
                type="text"
                value={codigoInput}
                onChange={(e) => setCodigoInput(e.target.value)}
                placeholder="PSH-2026-0001"
                className="w-full px-3 py-2 font-mono text-sm bg-ivory border border-charcoal/20 rounded-sm uppercase"
              />
            </div>
            <button
              type="submit"
              className="w-full py-2.5 px-4 text-xs uppercase tracking-[0.16em] bg-forest text-ivory hover:bg-forest-light rounded-sm"
            >
              Verificar Reserva
            </button>
          </form>
        </div>

        {erro && (
          <div className="p-4 text-sm bg-red-900/10 border border-red-900/30 text-red-900 rounded-sm">
            {erro}
          </div>
        )}
        {mensagemAcao && (
          <div className="p-4 text-sm bg-emerald-900/10 border border-emerald-900/30 text-emerald-900 rounded-sm">
            {mensagemAcao}
          </div>
        )}

        {resultado && (
          <div className="bg-ivory-paper border border-gold/50 p-6 rounded-sm space-y-5">
            <div className="flex flex-wrap items-center justify-between gap-4 border-b border-charcoal/10 pb-4">
              <div>
                <p className="text-[11px] uppercase tracking-widest text-gold-dark">
                  Ficha da Reserva
                </p>
                <h3 className="font-mono text-2xl font-bold text-forest">
                  {resultado.reserva.codigo}
                </h3>
              </div>
              <StatusBadge estado={resultado.reserva.estado} />
            </div>

            {resultado.aviso && (
              <div className="p-3 text-sm bg-amber-100 border border-amber-400 text-amber-950 rounded-sm font-medium">
                {resultado.aviso}
              </div>
            )}

            <dl className="grid grid-cols-1 sm:grid-cols-2 gap-4 text-sm">
              <div>
                <dt className="text-charcoal-muted">Hóspede</dt>
                <dd className="font-medium text-charcoal">{resultado.reserva.cliente_nome}</dd>
              </div>
              <div>
                <dt className="text-charcoal-muted">Suíte / Quarto</dt>
                <dd className="font-medium text-charcoal">
                  {resultado.reserva.tipo_designacao} · Quarto {resultado.reserva.quarto_numero}
                </dd>
              </div>
              <div>
                <dt className="text-charcoal-muted">Estadia</dt>
                <dd className="font-medium text-charcoal">
                  {formatarData(resultado.reserva.data_entrada)} →{" "}
                  {formatarData(resultado.reserva.data_saida)}
                </dd>
              </div>
              <div>
                <dt className="text-charcoal-muted">Saldo em Dívida</dt>
                <dd className="font-semibold text-forest">
                  {formatarKz(resultado.saldo_divida)} (de {formatarKz(resultado.reserva.valor_total)})
                </dd>
              </div>
            </dl>

            <div className="flex flex-wrap gap-3 pt-2 border-t border-charcoal/10">
              {resultado.reserva.estado === "pendente" && (
                <button
                  type="button"
                  onClick={() => confirmarMutation.mutate(resultado.reserva.id_reserva)}
                  className="px-4 py-2 text-xs uppercase tracking-wider bg-forest text-ivory rounded-sm"
                >
                  Confirmar Reserva
                </button>
              )}
              {(resultado.reserva.estado === "confirmada" ||
                resultado.reserva.estado === "pendente") &&
                !resultado.aviso?.includes("EXPIRADO") && (
                  <button
                    type="button"
                    onClick={() => checkinMutation.mutate(resultado.reserva.id_reserva)}
                    className="px-4 py-2 text-xs uppercase tracking-wider bg-gold text-forest font-semibold rounded-sm"
                  >
                    Fazer Check-in Agora
                  </button>
                )}
              {resultado.reserva.estado === "em_curso" && (
                <button
                  type="button"
                  onClick={() => navigate("/reservas/checkout")}
                  className="px-4 py-2 text-xs uppercase tracking-wider border border-forest text-forest rounded-sm"
                >
                  Ver Conta / Check-out
                </button>
              )}
            </div>
          </div>
        )}
      </div>
    </ReservasShell>
  );
}
