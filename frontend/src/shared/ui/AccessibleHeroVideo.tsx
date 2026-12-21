import { useEffect, useRef, useState } from "react";
import { Pause, Play } from "lucide-react";

interface AccessibleHeroVideoProps {
  src?: string;
  poster: string;
  alt: string;
  labelPause: string;
  labelPlay: string;
}

export function AccessibleHeroVideo({
  src,
  poster,
  alt,
  labelPause,
  labelPlay,
}: AccessibleHeroVideoProps) {
  const videoRef = useRef<HTMLVideoElement | null>(null);
  const [reducedMotion, setReducedMotion] = useState<boolean>(() =>
    typeof window !== "undefined" && window.matchMedia("(prefers-reduced-motion: reduce)").matches
  );
  const [smallOrSlow, setSmallOrSlow] = useState<boolean>(false);
  const [playing, setPlaying] = useState<boolean>(false);

  useEffect(() => {
    const mq = window.matchMedia("(prefers-reduced-motion: reduce)");
    const onChange = () => setReducedMotion(mq.matches);
    mq.addEventListener("change", onChange);

    const isSmall = window.innerWidth < 640;
    const conn = (navigator as unknown as { connection?: { saveData?: boolean; effectiveType?: string } }).connection;
    const isSlow = Boolean(conn?.saveData || conn?.effectiveType === "2g" || conn?.effectiveType === "slow-2g");
    setSmallOrSlow(isSmall || isSlow);

    return () => mq.removeEventListener("change", onChange);
  }, []);

  useEffect(() => {
    const v = videoRef.current;
    if (!v || !src || reducedMotion || smallOrSlow) return;
    v.play()
      .then(() => setPlaying(true))
      .catch(() => setPlaying(false));
  }, [src, reducedMotion, smallOrSlow]);

  const toggle = () => {
    const v = videoRef.current;
    if (!v) return;
    if (v.paused) {
      v.play().then(() => setPlaying(true)).catch(() => {});
    } else {
      v.pause();
      setPlaying(false);
    }
  };

  if (!src || reducedMotion || smallOrSlow) {
    return (
      <img
        src={poster}
        alt={alt}
        className="absolute inset-0 w-full h-full object-cover"
      />
    );
  }

  return (
    <>
      <video
        ref={videoRef}
        muted
        loop
        playsInline
        poster={poster}
        preload="metadata"
        aria-label={alt}
        className="absolute inset-0 w-full h-full object-cover"
      >
        <source src={src} type={src.endsWith(".webm") ? "video/webm" : "video/mp4"} />
      </video>
      <button
        type="button"
        onClick={toggle}
        aria-label={playing ? labelPause : labelPlay}
        className="absolute bottom-5 right-5 z-20 inline-flex items-center gap-2 px-3.5 py-2 text-xs uppercase tracking-[0.16em] bg-charcoal/70 text-ivory border border-gold/50 hover:bg-forest rounded-sm focus:outline-none focus:ring-2 focus:ring-gold"
      >
        {playing ? <Pause className="w-3.5 h-3.5" /> : <Play className="w-3.5 h-3.5" />}
        <span>{playing ? labelPause : labelPlay}</span>
      </button>
    </>
  );
}
