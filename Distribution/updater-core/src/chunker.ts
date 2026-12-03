// Content-defined chunking (FastCDC with normalised chunking). Chunk boundaries depend on the content, not on byte
// offsets, so inserting or removing data in the middle of a large Unity data file only changes the chunks around the
// edit: everything else keeps the same hash and is not downloaded again.
import * as crypto from "crypto";
import * as fs from "fs";

export const MIN_CHUNK = 512 * 1024;
export const AVG_CHUNK = 2 * 1024 * 1024;
export const MAX_CHUNK = 8 * 1024 * 1024;

// 256 pseudo-random 32-bit values, derived deterministically so every build of the tools cuts identically.
const GEAR: Uint32Array = (() => {
  const g = new Uint32Array(256);
  for (let i = 0; i < 256; i++) g[i] = crypto.createHash("sha256").update("scallywag-gear-" + i).digest().readUInt32LE(0);
  return g;
})();
// masks over the high bits (the shifted hash keeps its history there): harder before the average size, easier after
const maskOf = (bits: number) => ((((1 << bits) >>> 0) - 1) << (32 - bits)) >>> 0;
const MASK_S = maskOf(23), MASK_L = maskOf(19);

/** Length of the next chunk starting at buf[start], looking at no more than `available` bytes. */
export function cutPoint(buf: Uint8Array, start: number, available: number): number {
  const n = Math.min(available, MAX_CHUNK);
  if (n <= MIN_CHUNK) return n;
  const normal = Math.min(n, AVG_CHUNK);
  let h = 0, i = MIN_CHUNK;
  for (; i < normal; i++) {
    h = ((h << 1) + GEAR[buf[start + i]]) >>> 0;
    if ((h & MASK_S) === 0) return i + 1;
  }
  for (; i < n; i++) {
    h = ((h << 1) + GEAR[buf[start + i]]) >>> 0;
    if ((h & MASK_L) === 0) return i + 1;
  }
  return n;
}

export interface ChunkInfo { offset: number; size: number; hash: string }

/**
 * Splits a file into content-defined chunks. Calls `onChunk` with each chunk's bytes (a view valid only during the
 * call) and returns the chunk list plus the SHA-256 of the whole file.
 */
export async function chunkFile(path: string, onChunk?: (info: ChunkInfo, data: Buffer) => void | Promise<void>): Promise<{ chunks: ChunkInfo[]; hash: string; size: number }> {
  const BUF = 32 * 1024 * 1024;
  const buf = Buffer.allocUnsafe(BUF + MAX_CHUNK);
  const fh = await fs.promises.open(path, "r");
  const whole = crypto.createHash("sha256");
  const chunks: ChunkInfo[] = [];
  let start = 0, filled = 0, eof = false, offset = 0;
  try {
    for (;;) {
      if (!eof && filled - start < MAX_CHUNK) {
        if (start > 0) { buf.copyWithin(0, start, filled); filled -= start; start = 0; }
        while (!eof && filled < buf.length) {
          const { bytesRead } = await fh.read(buf, filled, buf.length - filled, null);
          if (bytesRead === 0) eof = true; else filled += bytesRead;
        }
      }
      if (start >= filled) break;
      const len = cutPoint(buf, start, filled - start);
      const data = buf.subarray(start, start + len);
      whole.update(data);
      const info: ChunkInfo = { offset, size: len, hash: crypto.createHash("sha256").update(data).digest("hex") };
      chunks.push(info);
      if (onChunk) await onChunk(info, data);
      start += len; offset += len;
    }
  } finally { await fh.close(); }
  return { chunks, hash: whole.digest("hex"), size: offset };
}

export async function sha256File(path: string): Promise<string> {
  const h = crypto.createHash("sha256");
  await new Promise<void>((res, rej) => fs.createReadStream(path, { highWaterMark: 4 * 1024 * 1024 }).on("data", d => h.update(d)).on("end", () => res()).on("error", rej));
  return h.digest("hex");
}
