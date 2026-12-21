import crypto from "node:crypto";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const publicImgDir = path.resolve(__dirname, "../public/img");
const outPath = path.resolve(__dirname, "../src/shared/media-manifest.ts");

const FOLDERS = ["jool", "travel", "meeting"];
const IMAGE_EXTS = new Set([".jpg", ".jpeg", ".png", ".webp"]);
const VIDEO_EXTS = new Set([".mp4", ".webm"]);

function readPngSize(buf) {
  if (buf.length >= 24 && buf.toString("ascii", 1, 4) === "PNG") {
    return { width: buf.readUInt32BE(16), height: buf.readUInt32BE(20) };
  }
  return null;
}

function readJpegSize(buf) {
  let i = 2;
  while (i + 9 < buf.length) {
    if (buf[i] !== 0xff) break;
    const marker = buf[i + 1];
    const len = buf.readUInt16BE(i + 2);
    if ((marker >= 0xc0 && marker <= 0xc3) || (marker >= 0xc5 && marker <= 0xc7)) {
      return { height: buf.readUInt16BE(i + 5), width: buf.readUInt16BE(i + 7) };
    }
    i += 2 + len;
  }
  return null;
}

function readWebpSize(buf) {
  if (buf.length >= 30 && buf.toString("ascii", 0, 4) === "RIFF" && buf.toString("ascii", 8, 12) === "WEBP") {
    const chunk = buf.toString("ascii", 12, 16);
    if (chunk === "VP8 " && buf.length >= 30) {
      return { width: buf.readUInt16LE(26) & 0x3fff, height: buf.readUInt16LE(28) & 0x3fff };
    }
    if (chunk === "VP8L" && buf.length >= 25) {
      const b = buf.readUInt32LE(21);
      return { width: (b & 0x3fff) + 1, height: ((b >> 14) & 0x3fff) + 1 };
    }
    if (chunk === "VP8X" && buf.length >= 30) {
      const w = (buf[24] | (buf[25] << 8) | (buf[26] << 16)) + 1;
      const h = (buf[27] | (buf[28] << 8) | (buf[29] << 16)) + 1;
      return { width: w, height: h };
    }
  }
  return null;
}

function getDimensions(filePath, ext) {
  try {
    const fd = fs.openSync(filePath, "r");
    const buf = Buffer.alloc(65536);
    const bytes = fs.readSync(fd, buf, 0, buf.length, 0);
    fs.closeSync(fd);
    const slice = buf.subarray(0, bytes);
    if (ext === ".png") return readPngSize(slice);
    if (ext === ".jpg" || ext === ".jpeg") return readJpegSize(slice);
    if (ext === ".webp") return readWebpSize(slice);
  } catch {
    return null;
  }
  return null;
}

function getSha256(filePath) {
  const hash = crypto.createHash("sha256");
  hash.update(fs.readFileSync(filePath));
  return hash.digest("hex");
}

const manifest = {};

for (const folder of FOLDERS) {
  const dir = path.join(publicImgDir, folder);
  if (!fs.existsSync(dir)) {
    manifest[folder] = [];
    continue;
  }
  const files = fs
    .readdirSync(dir, { withFileTypes: true })
    .filter((d) => d.isFile())
    .map((d) => d.name)
    .sort((a, b) => a.localeCompare(b));

  manifest[folder] = files
    .map((name) => {
      const ext = path.extname(name).toLowerCase();
      const isVideo = VIDEO_EXTS.has(ext);
      const isImage = IMAGE_EXTS.has(ext);
      if (!isVideo && !isImage) return null;
      const fullPath = path.join(dir, name);
      const dims = isImage ? getDimensions(fullPath, ext) : null;
      return {
        name,
        path: encodeURI(`/img/${folder}/${name}`),
        type: isVideo ? "video" : "image",
        width: dims?.width ?? null,
        height: dims?.height ?? null,
        hash: getSha256(fullPath),
      };
    })
    .filter(Boolean);
}

// Verificação RoomCapacity / RoomMap em meeting (insensível a maiúsculas e extensão)
const meetingNames = new Set(
  (manifest.meeting ?? [])
    .filter((m) => m.type === "image")
    .map((m) => path.parse(m.name).name.toLowerCase())
);
if (!meetingNames.has("roomcapacity")) {
  console.warn("[gen:media] AVISO: imagem RoomCapacity.* em falta em public/img/meeting");
}
if (!meetingNames.has("roommap")) {
  console.warn("[gen:media] AVISO: imagem RoomMap.* em falta em public/img/meeting");
}

// Subpastas de quartos com SHA-256 e detecção de duplicados intra-tipo
const quartosDir = path.join(publicImgDir, "quartos");
const roomsManifest = {};
const duplicateReport = {};

if (fs.existsSync(quartosDir)) {
  const subfolders = fs
    .readdirSync(quartosDir, { withFileTypes: true })
    .filter((d) => d.isDirectory())
    .map((d) => d.name)
    .sort((a, b) => a.localeCompare(b));

  for (const sub of subfolders) {
    const subDir = path.join(quartosDir, sub);
    const files = fs
      .readdirSync(subDir, { withFileTypes: true })
      .filter((d) => d.isFile())
      .map((d) => d.name)
      .sort((a, b) => a.localeCompare(b));

    const seenHashes = new Map();
    const items = [];
    const dupes = [];

    for (const name of files) {
      const ext = path.extname(name).toLowerCase();
      if (!IMAGE_EXTS.has(ext)) continue;
      const fullPath = path.join(subDir, name);
      const dims = getDimensions(fullPath, ext);
      const hash = getSha256(fullPath);
      const itemPath = encodeURI(`/img/quartos/${sub}/${name}`);

      if (seenHashes.has(hash)) {
        dupes.push({ file: itemPath, duplicateOf: seenHashes.get(hash), hash });
        console.warn(`[gen:media] DUPLICADO em quartos/${sub}: ${name} == ${seenHashes.get(hash)}`);
        continue;
      }

      seenHashes.set(hash, itemPath);
      items.push({
        name,
        path: itemPath,
        type: "image",
        width: dims?.width ?? null,
        height: dims?.height ?? null,
        hash,
      });
    }

    roomsManifest[sub] = items;
    if (dupes.length > 0) {
      duplicateReport[sub] = dupes;
    }
  }
}

const content = `// Gerado automaticamente por scripts/gen-media.mjs (npm run gen:media)
export interface MediaManifestItem {
  name: string;
  path: string;
  type: "image" | "video";
  width: number | null;
  height: number | null;
  hash: string;
}

export type MediaFolder = "jool" | "travel" | "meeting";

export const MEDIA_MANIFEST: Record<MediaFolder, MediaManifestItem[]> = ${JSON.stringify(manifest, null, 2)};

export const ROOMS_MANIFEST: Record<string, MediaManifestItem[]> = ${JSON.stringify(roomsManifest, null, 2)};

export interface RoomDuplicateEntry {
  file: string;
  duplicateOf: string;
  hash: string;
}

export const ROOM_DUPLICATES_REPORT: Record<string, RoomDuplicateEntry[]> = ${JSON.stringify(duplicateReport, null, 2)};
`;

fs.writeFileSync(outPath, content, "utf8");
console.log(
  `media-manifest.ts gerado: jool=${manifest.jool.length}, travel=${manifest.travel.length}, meeting=${manifest.meeting.length}, quartos=${Object.keys(roomsManifest).length} pastas`
);
