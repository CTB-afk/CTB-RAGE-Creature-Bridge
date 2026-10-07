#!/usr/bin/env python3
import argparse
import json
import math
import statistics
from pathlib import Path

FXAP_HEADER = 86
MAGIC_FXAP = b"FXAP"

P = 2**255 - 19
L = 2**252 + 27742317777372353535851937790883648493
D = (-121665 * pow(121666, P - 2, P)) % P
SQRT_M1 = pow(2, (P - 1) // 4, P)

def ed25519_r_is_valid(enc):
    if len(enc) != 32:
        return False
    raw = int.from_bytes(enc, "little")
    sign = (raw >> 255) & 1
    y = raw & ((1 << 255) - 1)
    if y >= P:
        return False
    y2 = (y * y) % P
    u = (y2 - 1) % P
    v = (D * y2 + 1) % P
    if v == 0:
        return False
    x2 = (u * pow(v, P - 2, P)) % P
    x = pow(x2, (P + 3) // 8, P)
    if (x * x - x2) % P != 0:
        x = (x * SQRT_M1) % P
    if (x * x - x2) % P != 0:
        return False
    if x == 0 and sign == 1:
        return False
    return True

def ed25519_s_is_canonical(enc):
    return len(enc) == 32 and int.from_bytes(enc, "little") < L

def shannon(data):
    if not data:
        return 0.0
    counts = [0] * 256
    for b in data:
        counts[b] += 1
    n = len(data)
    out = 0.0
    for c in counts:
        if c:
            p = c / n
            out -= p * math.log2(p)
    return out

def common_prefix(items):
    if not items:
        return 0
    n = min(len(x) for x in items)
    i = 0
    while i < n and all(x[i] == items[0][i] for x in items[1:]):
        i += 1
    return i

def common_suffix(items):
    if not items:
        return 0
    n = min(len(x) for x in items)
    i = 0
    while i < n and all(x[-1-i] == items[0][-1-i] for x in items[1:]):
        i += 1
    return i

def linear_fit(x, y):
    mx = statistics.mean(x)
    my = statistics.mean(y)
    ssxx = sum((v-mx)**2 for v in x)
    if ssxx == 0:
        return 0.0, my
    slope = sum((a-mx)*(b-my) for a,b in zip(x,y)) / ssxx
    return slope, my - slope*mx

def mae(values):
    return sum(abs(x) for x in values) / len(values)

def loocv_linear(x, y):
    errors = []
    for i in range(len(x)):
        xx = [v for j,v in enumerate(x) if j != i]
        yy = [v for j,v in enumerate(y) if j != i]
        a,b = linear_fit(xx, yy)
        errors.append(y[i] - (a*x[i] + b))
    return {
        "meanAbsoluteError": mae(errors),
        "maxAbsoluteError": max(abs(x) for x in errors),
        "errors": errors,
    }

def loocv_fixed_slope_one(x, y):
    errors = []
    for i in range(len(x)):
        residuals = [yy-xx for j,(xx,yy) in enumerate(zip(x,y)) if j != i]
        c = statistics.median(residuals)
        errors.append(y[i] - (x[i] + c))
    return {
        "meanAbsoluteError": mae(errors),
        "maxAbsoluteError": max(abs(x) for x in errors),
        "errors": errors,
    }

def analyze_v2d(path):
    if not path.exists():
        return None
    data = json.loads(path.read_text(encoding="utf-8"))
    pairs = data.get("bestPairDetails", [])
    if len(pairs) < 3:
        return None

    open_sizes = [float(p["openSize"]) for p in pairs]
    payload_sizes = [float(p["payloadSize"]) for p in pairs]
    base_sizes = [float(p["baseCompressedSize"]) for p in pairs]

    open_loo = loocv_linear(open_sizes, payload_sizes)
    zlib_loo_linear = loocv_linear(base_sizes, payload_sizes)
    zlib_loo_fixed = loocv_fixed_slope_one(base_sizes, payload_sizes)

    discriminative = zlib_loo_fixed["meanAbsoluteError"] < open_loo["meanAbsoluteError"] * 0.8

    return {
        "v2dClassification": data.get("classification"),
        "bestProfile": data.get("bestProfile", {}).get("profile"),
        "openSizeLinearLoocv": open_loo,
        "zlibBaseLinearLoocv": zlib_loo_linear,
        "zlibBaseFixedSlopeLoocv": zlib_loo_fixed,
        "zlibMateriallyBeatsOpenBaseline": discriminative,
        "interpretation": (
            "ZLIB_SIGNAL_DISCRIMINATIVE"
            if discriminative
            else "ZLIB_SIGNAL_NOT_DISCRIMINATIVE"
        ),
    }

def scan_fxap(root):
    rows = []
    signatures = []
    nonces = []
    version_flags = []
    for p in sorted(root.rglob("*.ydr")):
        try:
            data = p.read_bytes()
        except OSError:
            continue
        if len(data) < FXAP_HEADER or data[:4] != MAGIC_FXAP:
            continue
        sig = data[10:74]
        nonce = data[74:86]
        payload = data[86:]
        r_ok = ed25519_r_is_valid(sig[:32])
        s_ok = ed25519_s_is_canonical(sig[32:])
        rows.append({
            "fileName": p.name,
            "path": str(p),
            "size": len(data),
            "versionFlagsHex": data[4:10].hex(),
            "signatureRValidEd25519Encoding": r_ok,
            "signatureSCanonicalEd25519Scalar": s_ok,
            "signatureStructurallyEd25519": r_ok and s_ok,
            "nonceHex": nonce.hex(),
            "payloadSize": len(payload),
            "payloadEntropy": shannon(payload),
            "payloadMod16": len(payload) % 16,
            "payloadMinus16": len(payload) - 16 if len(payload) >= 16 else None,
        })
        signatures.append(sig)
        nonces.append(nonce)
        version_flags.append(data[4:10])
    return rows, signatures, nonces, version_flags

def write_md(path, report):
    lines = [
        "# CTB FXAP Lab - V2E Crypto Envelope / Model Discriminator",
        "",
        f"- Classification: **{report['classification']}**",
        f"- FXAP files: {report['fxapFiles']}",
        f"- Unique nonces: {report['uniqueNonces']}/{report['fxapFiles']}",
        f"- Ed25519-structural signatures: {report['ed25519StructuralSignatures']}/{report['fxapFiles']}",
        f"- Common signature prefix bytes: {report['commonSignaturePrefixBytes']}",
        f"- Common signature suffix bytes: {report['commonSignatureSuffixBytes']}",
        f"- Common nonce prefix bytes: {report['commonNoncePrefixBytes']}",
        f"- Common nonce suffix bytes: {report['commonNonceSuffixBytes']}",
        "",
        "## Envelope hypothesis",
        "",
        "- 0x00..0x03: FXAP magic",
        "- 0x04..0x09: version/flags-like field",
        "- 0x0A..0x49: 64-byte Ed25519-shaped signature field",
        "- 0x4A..0x55: 12-byte nonce-like field",
        "- 0x56..EOF: high-entropy protected payload",
        "",
        "The 64-byte field is classified as Ed25519-shaped only when both R is a valid canonical compressed Edwards point encoding and S is a canonical scalar. This is still structural evidence, not signature verification.",
        "",
        "## V2D model discrimination",
        "",
    ]
    model = report.get("modelDiscriminator")
    if model:
        lines += [
            f"- V2D report label: {model['v2dClassification']}",
            f"- Interpretation: **{model['interpretation']}**",
            f"- OPEN-size linear LOOCV MAE: {model['openSizeLinearLoocv']['meanAbsoluteError']:.3f}",
            f"- zlib-base linear LOOCV MAE: {model['zlibBaseLinearLoocv']['meanAbsoluteError']:.3f}",
            f"- zlib-base fixed-slope LOOCV MAE: {model['zlibBaseFixedSlopeLoocv']['meanAbsoluteError']:.3f}",
            f"- zlib materially beats simple OPEN-size baseline: {model['zlibMateriallyBeatsOpenBaseline']}",
        ]
    else:
        lines.append("- V2D report not found; model discrimination not run.")

    lines += [
        "",
        "## Files",
        "",
        "| File | R valid | S canonical | Ed25519-shaped | Nonce | Payload | Entropy | mod16 |",
        "|---|---|---|---|---|---:|---:|---:|",
    ]
    for row in report["files"]:
        lines.append(
            f"| {row['fileName']} | {row['signatureRValidEd25519Encoding']} | "
            f"{row['signatureSCanonicalEd25519Scalar']} | {row['signatureStructurallyEd25519']} | "
            f"{row['nonceHex']} | {row['payloadSize']} | {row['payloadEntropy']:.6f} | "
            f"{row['payloadMod16']} |"
        )

    lines += [
        "",
        "## Interpretation",
        "",
        report["interpretation"],
    ]
    path.write_text("\n".join(lines) + "\n", encoding="utf-8")

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--protected-root", required=True)
    ap.add_argument("--v2d-json", required=True)
    ap.add_argument("--output", required=True)
    args = ap.parse_args()

    protected_root = Path(args.protected_root).resolve()
    v2d_path = Path(args.v2d_json).resolve()
    output = Path(args.output).resolve()
    output.mkdir(parents=True, exist_ok=True)

    rows, signatures, nonces, flags = scan_fxap(protected_root)
    if not rows:
        raise SystemExit("No FXAP YDR files found.")

    unique_nonces = len(set(nonces))
    structural = sum(1 for r in rows if r["signatureStructurallyEd25519"])
    model = analyze_v2d(v2d_path)

    signed_shape = structural == len(rows)
    nonce_unique = unique_nonces == len(rows)
    high_entropy = all(r["payloadEntropy"] > 7.99 for r in rows)

    if signed_shape and nonce_unique and high_entropy:
        classification = "SIGNED_AEAD_ENVELOPE_STRONGLY_SUSPECTED"
        interpretation = (
            "All observed signature-like fields satisfy both halves of the Ed25519 structural encoding test, "
            "all 96-bit nonce-like values are unique in the corpus, and all payloads are near-max entropy. "
            "This strongly supports a signed encrypted-envelope design. It does not identify the symmetric "
            "cipher, recover a key, or prove that the 12-byte field is an AEAD nonce."
        )
    else:
        classification = "CRYPTO_ENVELOPE_PARTIAL_SIGNAL"
        interpretation = (
            "The corpus has some cryptographic-envelope characteristics, but not all structural tests passed."
        )

    if model and model["interpretation"] == "ZLIB_SIGNAL_NOT_DISCRIMINATIVE":
        interpretation += (
            " The V2D zlib profile is not considered recovered framing because its leave-one-out prediction "
            "does not materially outperform a simple OPEN-size linear baseline."
        )

    report = {
        "toolVersion": "0.2.0-v2e",
        "classification": classification,
        "protectedRoot": str(protected_root),
        "fxapFiles": len(rows),
        "uniqueNonces": unique_nonces,
        "duplicateNonces": len(rows) - unique_nonces,
        "ed25519StructuralSignatures": structural,
        "commonSignaturePrefixBytes": common_prefix(signatures),
        "commonSignatureSuffixBytes": common_suffix(signatures),
        "commonNoncePrefixBytes": common_prefix(nonces),
        "commonNonceSuffixBytes": common_suffix(nonces),
        "versionFlagGroups": {
            k.hex(): flags.count(k) for k in sorted(set(flags))
        },
        "modelDiscriminator": model,
        "interpretation": interpretation,
        "files": rows,
    }

    jp = output / "fxap-v2e-envelope.json"
    mp = output / "fxap-v2e-envelope.md"
    jp.write_text(json.dumps(report, indent=2), encoding="utf-8")
    write_md(mp, report)

    print(f"[V2E] Classification: {classification}")
    print(f"[V2E] FXAP files: {len(rows)}")
    print(f"[V2E] Unique nonces: {unique_nonces}/{len(rows)}")
    print(f"[V2E] Ed25519-structural signatures: {structural}/{len(rows)}")
    if model:
        print(f"[V2E] V2D discriminator: {model['interpretation']}")
        print(
            "[V2E] LOOCV MAE: "
            f"open-linear={model['openSizeLinearLoocv']['meanAbsoluteError']:.3f} "
            f"zlib-linear={model['zlibBaseLinearLoocv']['meanAbsoluteError']:.3f} "
            f"zlib-fixed={model['zlibBaseFixedSlopeLoocv']['meanAbsoluteError']:.3f}"
        )
    print(f"[V2E] JSON: {jp}")
    print(f"[V2E] MD  : {mp}")

if __name__ == "__main__":
    main()
