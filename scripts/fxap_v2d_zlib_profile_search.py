#!/usr/bin/env python3
import argparse
import json
import math
import os
import statistics
import sys
import zlib
from dataclasses import dataclass, asdict
from pathlib import Path

FXAP_HEADER = 86
MAGIC_RSC7 = b"RSC7"
MAGIC_FXAP = b"FXAP"

STRATEGIES = {
    "default": zlib.Z_DEFAULT_STRATEGY,
    "filtered": zlib.Z_FILTERED,
    "huffman": zlib.Z_HUFFMAN_ONLY,
    "rle": zlib.Z_RLE,
    "fixed": zlib.Z_FIXED,
}

WBITS = {
    "raw": -15,
    "zlib": 15,
    "gzip": 31,
}

COARSE_CHUNKS = [
    4096, 6144, 7168, 7680, 7936, 8064, 8192, 8320,
    8448, 8704, 9216, 10240, 12288, 16384, 32768,
]

COMMON_PER_CHUNK = [0, 4, 8, 12, 16, 20, 24, 28, 32, 48, 64]
COMMON_GLOBAL = [0, 16, 32, 64, 80, 96, 128, 160, 192, 256]

@dataclass(frozen=True)
class Profile:
    chunk_size: int
    level: int
    wrapper: str
    mem_level: int
    strategy: str

@dataclass
class Pair:
    name: str
    open_path: str
    protected_path: str
    open_size: int
    payload_size: int
    raw: bytes

def read_magic(path: Path) -> bytes:
    with path.open("rb") as f:
        return f.read(4)

def decompress_rsc7(path: Path) -> bytes:
    data = path.read_bytes()
    if len(data) < 16 or data[:4] != MAGIC_RSC7:
        raise ValueError(f"Not RSC7: {path}")
    body = data[16:]
    try:
        return zlib.decompress(body, -15)
    except zlib.error:
        return zlib.decompress(body)

def load_pairs(open_root: Path, protected_root: Path):
    opens = {}
    for p in open_root.rglob("*.ydr"):
        try:
            if read_magic(p) == MAGIC_RSC7:
                opens.setdefault(p.name.lower(), []).append(p)
        except OSError:
            pass

    pairs = []
    for protected in protected_root.rglob("*.ydr"):
        try:
            pdata = protected.read_bytes()
        except OSError:
            continue
        if len(pdata) < FXAP_HEADER or pdata[:4] != MAGIC_FXAP:
            continue

        candidates = opens.get(protected.name.lower(), [])
        if len(candidates) != 1:
            continue
        op = candidates[0]
        raw = decompress_rsc7(op)
        pairs.append(Pair(
            name=protected.name,
            open_path=str(op),
            protected_path=str(protected),
            open_size=op.stat().st_size,
            payload_size=len(pdata) - FXAP_HEADER,
            raw=raw,
        ))

    pairs.sort(key=lambda x: x.name.lower())
    return pairs

def compressed_chunk_total(raw: bytes, profile: Profile):
    total = 0
    count = 0
    for offset in range(0, len(raw), profile.chunk_size):
        chunk = raw[offset:offset + profile.chunk_size]
        c = zlib.compressobj(
            profile.level,
            zlib.DEFLATED,
            WBITS[profile.wrapper],
            profile.mem_level,
            STRATEGIES[profile.strategy],
        )
        out = c.compress(chunk) + c.flush(zlib.Z_FINISH)
        total += len(out)
        count += 1
    return total, count

def fit_constant(payloads, bases):
    residuals = [p - b for p, b in zip(payloads, bases)]
    constant = int(round(statistics.median(residuals)))
    errors = [r - constant for r in residuals]
    mad = sum(abs(x) for x in errors) / len(errors)
    max_abs = max(abs(x) for x in errors)
    exact = sum(1 for x in errors if x == 0)
    mean_signed = sum(errors) / len(errors)
    return constant, mad, max_abs, exact, mean_signed, residuals, errors

def evaluate(profile: Profile, pairs):
    bases = []
    chunk_counts = []
    for pair in pairs:
        base, count = compressed_chunk_total(pair.raw, profile)
        bases.append(base)
        chunk_counts.append(count)

    constant, mad, max_abs, exact, mean_signed, residuals, errors = fit_constant(
        [p.payload_size for p in pairs], bases
    )

    framing = []
    if len(set(chunk_counts)) == 1:
        count = chunk_counts[0]
        for per_chunk in COMMON_PER_CHUNK:
            tail = constant - count * per_chunk
            if -256 <= tail <= 512:
                framing.append({
                    "perChunkOverhead": per_chunk,
                    "globalTail": tail,
                    "commonTail": tail in COMMON_GLOBAL,
                })

    return {
        "profile": asdict(profile),
        "pairCount": len(pairs),
        "fittedConstant": constant,
        "meanAbsoluteResidual": mad,
        "maxAbsoluteResidual": max_abs,
        "exactResidualMatches": exact,
        "meanSignedResidual": mean_signed,
        "chunkCounts": chunk_counts,
        "baseCompressedSizes": bases,
        "rawResidualsBeforeConstant": residuals,
        "residualsAfterConstant": errors,
        "framingDecompositions": framing,
    }

def rank_key(result):
    return (
        result["meanAbsoluteResidual"],
        result["maxAbsoluteResidual"],
        -result["exactResidualMatches"],
    )

def coarse_profiles():
    for chunk in COARSE_CHUNKS:
        for level in range(1, 10):
            for wrapper in WBITS:
                for strategy in STRATEGIES:
                    yield Profile(chunk, level, wrapper, 8, strategy)

def refinement_profiles(top_results):
    seen = set()
    for result in top_results:
        p = result["profile"]
        center = int(p["chunk_size"])
        chunk_candidates = sorted(set(
            [center] +
            [max(1024, center + delta) for delta in range(-1024, 1025, 128)]
        ))
        for chunk in chunk_candidates:
            for mem in range(1, 10):
                profile = Profile(
                    chunk_size=chunk,
                    level=int(p["level"]),
                    wrapper=str(p["wrapper"]),
                    mem_level=mem,
                    strategy=str(p["strategy"]),
                )
                if profile not in seen:
                    seen.add(profile)
                    yield profile

def summarize_pair_details(best, pairs):
    details = []
    bases = best["baseCompressedSizes"]
    const = best["fittedConstant"]
    for pair, base in zip(pairs, bases):
        expected = base + const
        details.append({
            "fileName": pair.name,
            "openSize": pair.open_size,
            "payloadSize": pair.payload_size,
            "baseCompressedSize": base,
            "fittedConstant": const,
            "expectedPayloadSize": expected,
            "delta": pair.payload_size - expected,
        })
    return details

def write_md(path: Path, report):
    best = report["bestProfile"]
    p = best["profile"]
    lines = [
        "# CTB FXAP Lab - V2D zlib Parameter Search",
        "",
        f"- Classification: **{report['classification']}**",
        f"- Matched pairs: {report['matchedPairs']}",
        f"- Coarse profiles tested: {report['coarseProfilesTested']}",
        f"- Refined profiles tested: {report['refinedProfilesTested']}",
        "",
        "## Best profile",
        "",
        f"- Chunk size: {p['chunk_size']}",
        f"- Level: {p['level']}",
        f"- Wrapper: {p['wrapper']}",
        f"- memLevel: {p['mem_level']}",
        f"- Strategy: {p['strategy']}",
        f"- Fitted constant: {best['fittedConstant']}",
        f"- Mean absolute residual: {best['meanAbsoluteResidual']:.3f}",
        f"- Maximum absolute residual: {best['maxAbsoluteResidual']}",
        f"- Exact residual matches: {best['exactResidualMatches']}/{best['pairCount']}",
        "",
        "## Per-pair residuals",
        "",
        "| File | OPEN | Payload | Base compressed | Constant | Expected | Delta |",
        "|---|---:|---:|---:|---:|---:|---:|",
    ]
    for item in report["bestPairDetails"]:
        lines.append(
            f"| {item['fileName']} | {item['openSize']} | {item['payloadSize']} | "
            f"{item['baseCompressedSize']} | {item['fittedConstant']} | "
            f"{item['expectedPayloadSize']} | {item['delta']} |"
        )

    lines += [
        "",
        "## Top profiles",
        "",
        "| Chunk | Level | Wrapper | memLevel | Strategy | Constant | MAD | Max | Exact |",
        "|---:|---:|---|---:|---|---:|---:|---:|---:|",
    ]
    for item in report["topProfiles"][:40]:
        q = item["profile"]
        lines.append(
            f"| {q['chunk_size']} | {q['level']} | {q['wrapper']} | {q['mem_level']} | "
            f"{q['strategy']} | {item['fittedConstant']} | "
            f"{item['meanAbsoluteResidual']:.3f} | {item['maxAbsoluteResidual']} | "
            f"{item['exactResidualMatches']}/{item['pairCount']} |"
        )

    if best["framingDecompositions"]:
        lines += ["", "## Fitted-constant framing candidates", ""]
        for item in best["framingDecompositions"]:
            lines.append(
                f"- per-chunk={item['perChunkOverhead']} global-tail={item['globalTail']} "
                f"common-tail={item['commonTail']}"
            )

    path.write_text("\n".join(lines) + "\n", encoding="utf-8")

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--open-root", required=True)
    ap.add_argument("--protected-root", required=True)
    ap.add_argument("--output", required=True)
    args = ap.parse_args()

    open_root = Path(args.open_root).resolve()
    protected_root = Path(args.protected_root).resolve()
    output = Path(args.output).resolve()
    output.mkdir(parents=True, exist_ok=True)

    pairs = load_pairs(open_root, protected_root)
    if not pairs:
        raise SystemExit("No matched RSC7/FXAP pairs found.")

    raw_sizes = sorted(set(len(p.raw) for p in pairs))
    print(f"[V2D] Matched pairs: {len(pairs)}")
    print(f"[V2D] Decompressed sizes: {raw_sizes}")

    # Coarse phase uses a representative low/mid/high OPEN-size subset.
    ordered = sorted(pairs, key=lambda x: x.open_size)
    sample = [ordered[0], ordered[len(ordered)//2], ordered[-1]]
    print("[V2D] Coarse sample: " + ", ".join(p.name for p in sample))

    coarse = []
    profiles = list(coarse_profiles())
    total = len(profiles)
    for i, profile in enumerate(profiles, 1):
        result = evaluate(profile, sample)
        coarse.append(result)
        if i % 250 == 0 or i == total:
            print(f"[V2D] Coarse {i}/{total}")

    coarse.sort(key=rank_key)
    seeds = coarse[:12]

    refined_profiles = list(refinement_profiles(seeds))
    refined = []
    total_refined = len(refined_profiles)
    for i, profile in enumerate(refined_profiles, 1):
        result = evaluate(profile, pairs)
        refined.append(result)
        if i % 100 == 0 or i == total_refined:
            print(f"[V2D] Refined {i}/{total_refined}")

    # Also evaluate the top coarse profiles exactly on the full corpus.
    for seed in seeds:
        p = seed["profile"]
        profile = Profile(
            int(p["chunk_size"]),
            int(p["level"]),
            str(p["wrapper"]),
            int(p["mem_level"]),
            str(p["strategy"]),
        )
        refined.append(evaluate(profile, pairs))

    # Deduplicate by profile, keeping the same deterministic result.
    unique = {}
    for item in refined:
        q = item["profile"]
        key = (
            q["chunk_size"], q["level"], q["wrapper"],
            q["mem_level"], q["strategy"]
        )
        unique[key] = item

    ranked = sorted(unique.values(), key=rank_key)
    best = ranked[0]

    if best["exactResidualMatches"] == len(pairs) and best["maxAbsoluteResidual"] == 0:
        classification = "EXACT_ZLIB_PROFILE_FOUND"
    elif best["meanAbsoluteResidual"] <= 64 and best["maxAbsoluteResidual"] <= 256:
        classification = "STRONG_ZLIB_PROFILE"
    elif best["meanAbsoluteResidual"] <= 512 and best["maxAbsoluteResidual"] <= 2048:
        classification = "ZLIB_PROFILE_SIGNAL"
    else:
        classification = "NO_EXACT_ZLIB_PROFILE"

    report = {
        "toolVersion": "0.2.0-v2d",
        "classification": classification,
        "openRoot": str(open_root),
        "protectedRoot": str(protected_root),
        "matchedPairs": len(pairs),
        "coarseProfilesTested": len(coarse),
        "refinedProfilesTested": len(unique),
        "bestProfile": best,
        "bestPairDetails": summarize_pair_details(best, pairs),
        "topProfiles": ranked[:100],
    }

    json_path = output / "fxap-v2d-zlib-search.json"
    md_path = output / "fxap-v2d-zlib-search.md"
    json_path.write_text(json.dumps(report, indent=2), encoding="utf-8")
    write_md(md_path, report)

    print(f"[V2D] Classification: {classification}")
    q = best["profile"]
    print(
        "[V2D] Best: "
        f"chunk={q['chunk_size']} level={q['level']} wrapper={q['wrapper']} "
        f"memLevel={q['mem_level']} strategy={q['strategy']} "
        f"constant={best['fittedConstant']} MAD={best['meanAbsoluteResidual']:.3f} "
        f"max={best['maxAbsoluteResidual']} "
        f"exact={best['exactResidualMatches']}/{best['pairCount']}"
    )
    print(f"[V2D] JSON: {json_path}")
    print(f"[V2D] MD  : {md_path}")

if __name__ == "__main__":
    main()
