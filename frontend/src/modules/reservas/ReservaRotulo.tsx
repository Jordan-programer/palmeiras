import { useEffect, useState } from "react";
import { Copy, Download, Mail, Printer } from "lucide-react";
import { apiFetch, getStoredToken } from "../../shared/api/client";

interface ReservaRotuloProps {
  idReserva?: number;
  codigo: string;
  apelidoPublico?: string;
  qrUrl?: string | null;
  idiomaInicial?: "pt" | "en";
  modoPublico?: boolean;
}

export function ReservaRotulo({
  idReserva,
  codigo,
  apelidoPublico,
  qrUrl,
  idiomaInicial = "pt",
  modoPublico = false,
}: ReservaRotuloProps) {
  const [lang, setLang] = useState<"pt" | "en">(idiomaInicial);
  const [formato, setFormato] = useState<"a5" | "a4">("a5");
  const [htmlContent, setHtmlContent] = useState<string>("");
  const [loading, setLoading] = useState<boolean>(true);
  const [feedback, setFeedback] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    setLoading(true);
    const url = modoPublico
      ? `/api/public/reservas/${encodeURIComponent(codigo)}/rotulo?apelido=${encodeURIComponent(
          apelidoPublico ?? ""
        )}&lang=${lang}&formato=${formato}`
      : `/api/reservas/${idReserva}/rotulo?lang=${lang}&formato=${formato}`;

    const token = getStoredToken();
    fetch(url, {
      headers: !modoPublico && token ? { Authorization: `Bearer ${token}` } : {},
    })
      .then((res) => (res.ok ? res.text() : Promise.reject(new Error("Erro ao carregar rótulo."))))
      .then((txt) => {
        if (active) setHtmlContent(txt);
      })
      .catch(() => {
        if (active) setHtmlContent("<p>Não foi possível carregar a pré-visualização do rótulo.</p>");
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    return () => {
      active = false;
    };
  }, [idReserva, codigo, apelidoPublico, lang, formato, modoPublico]);

  const handleDownloadPdf = async () => {
    const url = modoPublico
      ? `/api/public/reservas/${encodeURIComponent(codigo)}/rotulo.pdf?apelido=${encodeURIComponent(
          apelidoPublico ?? ""
        )}&lang=${lang}&formato=${formato}`
      : `/api/reservas/${idReserva}/rotulo.pdf?lang=${lang}&formato=${formato}`;

    const token = getStoredToken();
    const res = await fetch(url, {
      headers: !modoPublico && token ? { Authorization: `Bearer ${token}` } : {},
    });
    if (!res.ok) return;
    const blob = await res.blob();
    const objUrl = URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = objUrl;
    a.download = `rotulo_${codigo}.pdf`;
    a.click();
    URL.revokeObjectURL(objUrl);
  };

  const handleEnviarEmail = async () => {
    if (modoPublico || !idReserva) return;
    try {
      const res = await apiFetch<{ mensagem: string }>(
        `/api/reservas/${idReserva}/rotulo/enviar-email?lang=${lang}`,
        { method: "POST" }
      );
      setFeedback(res.mensagem);
    } catch (err) {
      setFeedback(err instanceof Error ? err.message : "Erro ao enviar e-mail.");
    }
  };

  const handleCopiarLink = async () => {
    const link = `${window.location.origin}${qrUrl ?? `/r/${codigo}`}`;
    await navigator.clipboard.writeText(link);
    setFeedback("Ligação copiada para a área de transferência.");
  };

  const handleImprimir = () => {
    const win = window.open("", "_blank", "width=760,height=900");
    if (!win) return;
    win.document.write(htmlContent);
    win.document.close();
    win.focus();
    win.print();
  };

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 bg-ivory-warm p-3 border border-charcoal/15 rounded-sm">
        <div className="flex items-center gap-2 text-xs">
          <select
            value={lang}
            onChange={(e) => setLang(e.target.value as "pt" | "en")}
            className="px-2 py-1 bg-ivory border border-charcoal/20 rounded-sm"
          >
            <option value="pt">Português (PT)</option>
            <option value="en">English (EN)</option>
          </select>
          <select
            value={formato}
            onChange={(e) => setFormato(e.target.value as "a5" | "a4")}
            className="px-2 py-1 bg-ivory border border-charcoal/20 rounded-sm"
          >
            <option value="a5">Formato A5</option>
            <option value="a4">Formato A4</option>
          </select>
        </div>

        <div className="flex flex-wrap items-center gap-2 text-xs">
          <button
            type="button"
            onClick={handleImprimir}
            className="inline-flex items-center gap-1 px-3 py-1.5 bg-forest text-ivory hover:bg-forest-light rounded-sm"
          >
            <Printer className="w-3.5 h-3.5" />
            <span>Imprimir</span>
          </button>
          <button
            type="button"
            onClick={handleDownloadPdf}
            className="inline-flex items-center gap-1 px-3 py-1.5 border border-forest text-forest hover:bg-forest hover:text-ivory rounded-sm"
          >
            <Download className="w-3.5 h-3.5" />
            <span>Descarregar PDF</span>
          </button>
          {!modoPublico && (
            <button
              type="button"
              onClick={handleEnviarEmail}
              className="inline-flex items-center gap-1 px-3 py-1.5 border border-charcoal/25 hover:border-forest rounded-sm"
            >
              <Mail className="w-3.5 h-3.5" />
              <span>Enviar por e-mail</span>
            </button>
          )}
          <button
            type="button"
            onClick={handleCopiarLink}
            className="inline-flex items-center gap-1 px-3 py-1.5 border border-charcoal/25 hover:border-forest rounded-sm"
          >
            <Copy className="w-3.5 h-3.5" />
            <span>Copiar link</span>
          </button>
        </div>
      </div>

      {feedback && (
        <p className="text-xs text-emerald-900 bg-emerald-900/10 border border-emerald-900/25 p-2 rounded-sm">
          {feedback}
        </p>
      )}

      {loading ? (
        <p className="text-sm text-charcoal-muted">A gerar pré-visualização do rótulo...</p>
      ) : (
        <iframe
          title={`Rótulo ${codigo}`}
          srcDoc={htmlContent}
          className="w-full h-[540px] border border-charcoal/15 rounded-sm bg-ivory"
        />
      )}
    </div>
  );
}
