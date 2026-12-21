import { MEDIA_MANIFEST, type MediaFolder, type MediaManifestItem } from "./media-manifest";
import altPt from "./media-alt.pt.json";
import altEn from "./media-alt.en.json";

const ALT_PT = altPt as Record<string, string>;
const ALT_EN = altEn as Record<string, string>;

export function getMediaAlt(path: string, lang: string, fallback: string): string {
  const dict = lang === "en" ? ALT_EN : ALT_PT;
  return dict[path] ?? dict[decodeURI(path)] ?? fallback;
}

export function getFirstHorizontalImage(folder: MediaFolder, preferredName?: string): MediaManifestItem | undefined {
  const items = MEDIA_MANIFEST[folder].filter((i) => i.type === "image");
  if (preferredName) {
    const exact = items.find((i) => i.name.toLowerCase().includes(preferredName.toLowerCase()));
    if (exact) return exact;
  }
  return items.find((i) => (i.width ?? 0) >= (i.height ?? 0)) ?? items[0];
}

export function getFirstVideo(folder: MediaFolder): MediaManifestItem | undefined {
  return MEDIA_MANIFEST[folder].find((i) => i.type === "video");
}
