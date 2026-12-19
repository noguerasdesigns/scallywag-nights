#!/usr/bin/env python3
"""Pack regional cells into bounded shards for random-access streaming."""

import argparse
import gzip
import hashlib
import json
from pathlib import Path

SHARD_LIMIT = 32 * 1024 * 1024


def pack(source, output):
    if source.resolve() == output.resolve():
        raise ValueError('Choose a separate output directory')
    output.mkdir(parents=True, exist_ok=True)
    region = json.loads((source / 'regions.json').read_text())
    shard_number = -1
    shard, digest, size = None, None, 0
    shards = []
    try:
        for cell in region['cells']:
            raw = (source / 'cells' / (cell['key'] + '.json')).read_bytes()
            compressed = gzip.compress(raw, compresslevel=6, mtime=0)
            if len(compressed) > SHARD_LIMIT:
                raise ValueError(f"Cell {cell['key']} exceeds shard limit")
            if shard is None or size + len(compressed) > SHARD_LIMIT:
                if shard is not None:
                    shard.close()
                    shards[-1].update(bytes=size, sha256=digest.hexdigest())
                shard_number += 1
                path = output / f'cells-{shard_number:02}.bin'
                shard = path.open('wb')
                shards.append({'file': path.name})
                size = 0
                digest = hashlib.sha256()
            cell.update(shard=shard_number, offset=size, length=len(compressed), rawLength=len(raw))
            shard.write(compressed)
            digest.update(compressed)
            size += len(compressed)
        if shard is not None:
            shards[-1].update(bytes=size, sha256=digest.hexdigest())
    finally:
        if shard is not None:
            shard.close()

    region['cellEncoding'] = 'gzip-json-slices'
    region['shards'] = shards
    header = output / 'regions.json'
    header.write_text(json.dumps(region, ensure_ascii=False, separators=(',', ':')) + '\n')
    print(f"Packed {len(region['cells']):,} cells into {len(shards)} shards "
          f"({sum(item['bytes'] for item in shards) / 1024**2:.1f} MiB).")


def verify(source, output):
    chart = json.loads((output / 'regions.json').read_text())
    chunks = {index: (output / shard['file']).read_bytes() for index, shard in enumerate(chart['shards'])}
    for index, shard in enumerate(chart['shards']):
        data = chunks[index]
        assert len(data) == shard['bytes']
        assert hashlib.sha256(data).hexdigest() == shard['sha256']
    for cell in chart['cells']:
        start = cell['offset']
        raw = gzip.decompress(chunks[cell['shard']][start:start + cell['length']])
        assert len(raw) == cell['rawLength']
        assert raw == (source / 'cells' / (cell['key'] + '.json')).read_bytes()
    print(f"Verified {len(chart['cells']):,} packed cells against the source files.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('source', type=Path)
    parser.add_argument('output', type=Path)
    parser.add_argument('--verify-only', action='store_true')
    args = parser.parse_args()
    if not args.verify_only:
        pack(args.source, args.output)
    verify(args.source, args.output)


if __name__ == '__main__':
    main()
