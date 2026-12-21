import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const publicImgDir = path.resolve(__dirname, "../public/img");
const optDir = path.join(publicImgDir, "_opt");

let sharp;
try {
  sharp = (await import("sharp")).default;
} catch {
  console.log("Pacote opcional 'sharp' não instalado. Para optimizar imagens, execute: npm i -D sharp");
  process.exit(0);
}

const folders = ["jool", "travel", "meeting"];
fs.mkdirSync(optDir, { recursive: true });

for (const folder of folders) {
  const srcDir = path.join(publicImgDir, folder);
  if (!fs.existsSync(srcDir)) continue;
  const outSub = path.join(optDir, folder);
  fs.mkdirSync(outSub, { recursive: true });

  for (const file of fs.readdirSync(srcDir)) {
    const ext = path.extname(file).toLowerCase();
    if (![".jpg", ".jpeg", ".png", ".webp"].includes(ext)) continue;
    const target = path.join(outSub, `${path.basename(file, ext)}.webp`);
    await sharp(path.join(srcDir, file)).webp({ quality: 82 }).toFile(target);
  }
}
console.log("Versões WebP geradas em public/img/_opt sem apagar os originais.");
