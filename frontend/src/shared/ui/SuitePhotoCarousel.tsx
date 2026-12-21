import { useEffect, useMemo, useRef, useState } from "react";
import { ChevronLeft, ChevronRight, Maximize2 } from "lucide-react";
import type { TipoQuartoFoto } from "../types";
import { ImageLightbox } from "./ImageLightbox";

export interface GaleriaQuartoProps {
  fotos?: TipoQuartoFoto[];
  images?: string[];
  tipoId?: number | string;
  alt: string;
  lang?: "pt" | "en";
  className?: string;
  showThumbnails?: boolean;
}

interface NormalizedPhoto {
  id_foto: number | string;
  caminho: string;
  legenda: string;
  hash: string;
}

export function GaleriaQuarto({
  fotos,
  images,
  tipoId,
  alt,
  lang = "pt",
  className = "h-72 sm:h-80",
  showThumbnails = false,
}: GaleriaQuartoProps) {
  const uniquePhotos = useMemo<NormalizedPhoto[]>(() => {
    const seenHash = new Set<string>();
    const seenPath = new Set<string>();
    const result: NormalizedPhoto[] = [];

    if (fotos && fotos.length > 0) {
      for (const f of fotos) {
        if (!f.caminho) continue;
        const hashKey = f.hash_conteudo || f.caminho;
        if (seenHash.has(hashKey) || seenPath.has(f.caminho)) continue;
        seenHash.add(hashKey);
        seenPath.add(f.caminho);
        const cap = lang === "en" ? f.legenda_en : f.legenda_pt;
        result.push({
          id_foto: f.id_foto,
          caminho: f.caminho,
          legenda: cap || alt,
          hash: hashKey,
        });
      }
    } else if (images && images.length > 0) {
      for (let i = 0; i < images.length; i++) {
        const src = images[i];
        if (!src || seenPath.has(src)) continue;
        seenPath.add(src);
        result.push({
          id_foto: src,
          caminho: src,
          legenda: alt,
          hash: src,
        });
      }
    }

    if (result.length === 0) {
      result.push({
        id_foto: "fallback-room",
        caminho: "/img/quartos/StandardSuite/1761220268.5211.jpg",
        legenda: alt,
        hash: "fallback",
      });
    }
    return result;
  }, [fotos, images, alt, lang]);

  const [index, setIndex] = useState(0);
  const [lightboxOpen, setLightboxOpen] = useState(false);
  const touchStartX = useRef<number | null>(null);

  // Repõe o índice na primeira foto sempre que muda o tipo de quarto
  useEffect(() => {
    setIndex(0);
  }, [tipoId, uniquePhotos.length]);

  const safeIdx = index < uniquePhotos.length ? index : 0;
  const current = uniquePhotos[safeIdx];
  const hasMultiple = uniquePhotos.length > 1;

  // Pré-carrega apenas a foto seguinte
  useEffect(() => {
    if (!hasMultiple) return;
    const nextPhoto = uniquePhotos[(safeIdx + 1) % uniquePhotos.length];
    if (!nextPhoto) return;
    const img = new Image();
    img.src = nextPhoto.caminho;
  }, [safeIdx, hasMultiple, uniquePhotos]);

  const prev = () => setIndex((i) => (i - 1 + uniquePhotos.length) % uniquePhotos.length);
  const next = () => setIndex((i) => (i + 1) % uniquePhotos.length);

  return (
    <div className="space-y-2">
      <div
        tabIndex={hasMultiple ? 0 : undefined}
        onKeyDown={(e) => {
          if (!hasMultiple) return;
          if (e.key === "ArrowLeft") {
            e.preventDefault();
            prev();
          } else if (e.key === "ArrowRight") {
            e.preventDefault();
            next();
          }
        }}
        onTouchStart={(e) => {
          if (hasMultiple && e.touches.length === 1) {
            touchStartX.current = e.touches[0].clientX;
          }
        }}
        onTouchEnd={(e) => {
          if (!hasMultiple || touchStartX.current === null) return;
          const dx = e.changedTouches[0].clientX - touchStartX.current;
          touchStartX.current = null;
          if (Math.abs(dx) > 40) {
            if (dx < 0) next();
            else prev();
          }
        }}
        className={`relative group overflow-hidden rounded-sm border border-gold/25 bg-ivory-paper focus:outline-none focus-visible:ring-2 focus-visible:ring-gold ${className}`}
      >
        <img
          key={current.id_foto}
          src={current.caminho}
          alt={hasMultiple ? `${current.legenda} (${safeIdx + 1}/${uniquePhotos.length})` : current.legenda}
          onClick={() => setLightboxOpen(true)}
          className="w-full h-full object-cover cursor-zoom-in transition-opacity duration-300"
          loading="lazy"
        />

        <button
          type="button"
          onClick={() => setLightboxOpen(true)}
          aria-label={lang === "en" ? "Expand photo" : "Ampliar fotografia"}
          className="absolute left-2.5 top-2.5 rounded-full bg-charcoal/55 p-1.5 text-ivory opacity-0 group-hover:opacity-100 focus:opacity-100 transition-opacity hover:bg-forest"
        >
          <Maximize2 className="w-3.5 h-3.5" />
        </button>

        {hasMultiple && (
          <>
            <span
              aria-live="polite"
              className="absolute right-2.5 top-2.5 rounded-full bg-charcoal/65 px-2.5 py-0.5 text-[11px] font-medium tabular-nums text-ivory"
            >
              {safeIdx + 1} / {uniquePhotos.length}
            </span>

            <button
              type="button"
              onClick={prev}
              aria-label={lang === "en" ? "Previous photo" : "Foto anterior"}
              className="absolute left-2.5 top-1/2 -translate-y-1/2 w-8 h-8 flex items-center justify-center rounded-full bg-charcoal/60 text-ivory opacity-0 group-hover:opacity-100 focus:opacity-100 transition-opacity hover:bg-forest"
            >
              <ChevronLeft className="w-4 h-4" />
            </button>
            <button
              type="button"
              onClick={next}
              aria-label={lang === "en" ? "Next photo" : "Próxima foto"}
              className="absolute right-2.5 top-1/2 -translate-y-1/2 w-8 h-8 flex items-center justify-center rounded-full bg-charcoal/60 text-ivory opacity-0 group-hover:opacity-100 focus:opacity-100 transition-opacity hover:bg-forest"
            >
              <ChevronRight className="w-4 h-4" />
            </button>

            <div
              className="absolute bottom-3 left-1/2 -translate-x-1/2 flex items-center gap-1.5 px-2.5 py-1 rounded-full bg-charcoal/55 backdrop-blur-[2px]"
              role="tablist"
              aria-label={lang === "en" ? "Photo navigation" : "Navegação de fotos"}
            >
              {uniquePhotos.map((foto, i) => (
                <button
                  key={foto.id_foto}
                  type="button"
                  onClick={() => setIndex(i)}
                  aria-label={lang === "en" ? `View photo ${i + 1}` : `Ver foto ${i + 1}`}
                  aria-selected={i === safeIdx}
                  className={`h-2 rounded-full transition-all ${
                    i === safeIdx ? "w-4 bg-gold-light" : "w-2 bg-ivory/65 hover:bg-ivory"
                  }`}
                />
              ))}
            </div>
          </>
        )}
      </div>

      {hasMultiple && showThumbnails && (
        <div className="flex gap-1.5 overflow-x-auto pb-1">
          {uniquePhotos.map((foto, i) => (
            <button
              key={foto.id_foto}
              type="button"
              onClick={() => setIndex(i)}
              aria-label={lang === "en" ? `Select photo ${i + 1}` : `Seleccionar foto ${i + 1}`}
              className={`shrink-0 h-12 w-16 overflow-hidden rounded-xs border transition-all ${
                i === safeIdx ? "border-gold ring-1 ring-gold" : "border-charcoal/15 opacity-70 hover:opacity-100"
              }`}
            >
              <img src={foto.caminho} alt="" className="h-full w-full object-cover" loading="lazy" />
            </button>
          ))}
        </div>
      )}

      <ImageLightbox
        open={lightboxOpen}
        onClose={() => setLightboxOpen(false)}
        initialIndex={safeIdx}
        images={uniquePhotos.map((p) => ({
          src: p.caminho,
          alt: p.legenda,
          title: alt,
        }))}
      />
    </div>
  );
}

export const SuitePhotoCarousel = GaleriaQuarto;
