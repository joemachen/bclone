"""Summarise ZzDrought's ZZS and ZZD lines (D1008, `specs/drought.md`). Usage: python drought.py <log> [<log> ...]

ZZS: one line per save — the newest save of each folder is kept for the village table (a folder is one village); every save
     is kept for the early-years table. ZZD: one line per run and arm, grouped by (arm, pct, well, bank) and compared with base
     on the same label.
"""
import re
import statistics as st
import sys
from collections import defaultdict


def kv(text):
    toks = text.split()
    out = {}
    for i in range(0, len(toks) - 1):
        if re.fullmatch(r"[A-Za-z][A-Za-z0-9]*", toks[i]) and re.fullmatch(r"-?[0-9.]+|-", toks[i + 1]):
            out[toks[i]] = toks[i + 1]
    return out


def num(d, k):
    v = d.get(k, "-")
    return None if v == "-" else float(v)


def q(xs, p):
    xs = sorted(xs)
    if not xs:
        return float("nan")
    return xs[min(len(xs) - 1, int(p * (len(xs) - 1) + 0.5))]


statics, runs = [], []
for path in sys.argv[1:]:
    for line in open(path, encoding="utf-8", errors="replace"):
        m = re.search(r"ZZS S (\S+) Y(\d+) (\w+) (.*)", line)
        if m and "ZZD" not in line:
            d = kv(m.group(4))
            d["label"], d["year"], d["season"] = m.group(1), int(m.group(2)), m.group(3)
            statics.append(d)
            continue
        m = re.search(r"ZZD (\S+) (.*?) \| S \S+ Y(\d+) (\w+) (.*)", line)
        if m:
            d = kv(m.group(2))
            d.update({"s_" + k: v for k, v in kv(m.group(5)).items()})
            d["label"], d["year"] = m.group(1), int(m.group(3))
            d["arm"] = m.group(2).split()[1]
            runs.append(d)

if statics:
    newest = {}
    for d in statics:
        folder = d["label"].split("/")[0]
        if folder not in newest or d["year"] > newest[folder]["year"]:
            newest[folder] = d
    vs = list(newest.values())
    print(f"== villages (newest save per folder): {len(vs)}; every save {len(statics)}")
    farmed = [d for d in vs if num(d, "farms") > 0]
    print(f"with a farm {len(farmed)}; a well {sum(1 for d in vs if num(d, 'wells') > 0)}; both {sum(1 for d in farmed if num(d, 'wells') > 0)}")
    one = [d for d in farmed if num(d, "barleyFarms") == 0]
    print(f"one-crop (wheat only) among farmed: {len(one)} of {len(farmed)}; barley learned in {sum(1 for d in vs if num(d, 'barleyLearned') == 1)} of {len(vs)}"
          f" (of the farmed: {sum(1 for d in farmed if num(d, 'barleyLearned') == 1)}); barley-learned but wheat only: "
          f"{sum(1 for d in farmed if num(d, 'barleyLearned') == 1 and num(d, 'barleyFarms') == 0)}")
    raw = lambda d: max(1.0, num(d, "pAll") - num(d, "pBread"))
    shares = [(num(d, "pWheat") + num(d, "pBarley")) / raw(d) for d in farmed]
    print("grain share of food ever produced (farmed villages): p10 %.2f median %.2f p90 %.2f" % (q(shares, .1), q(shares, .5), q(shares, .9)))
    for k in ["pForage", "pFish", "pMeat"]:
        s = [num(d, k) / raw(d) for d in farmed]
        print(f"  {k} share median {q(s, .5):.2f}")
    allshare = [(num(d, "pWheat") + num(d, "pBarley")) / raw(d) for d in vs]
    print("grain share, every village: p10 %.2f median %.2f p90 %.2f; zero-grain villages %d" % (q(allshare, .1), q(allshare, .5), q(allshare, .9), sum(1 for s in allshare if s == 0)))
    months = [num(d, "held") / num(d, "eatLast") * 12 for d in vs if num(d, "eatLast") and num(d, "eatLast") > 0]
    print("food held, in months of last year's eating: p10 %.1f median %.1f p90 %.1f (n %d)" % (q(months, .1), q(months, .5), q(months, .9), len(months)))
    print("people: p10 %d median %d p90 %d; years: median %d" % (q([num(d, 'pop') for d in vs], .1), q([num(d, 'pop') for d in vs], .5), q([num(d, 'pop') for d in vs], .9), q([d['year'] for d in vs], .5)))
    ft = sum(num(d, "fields") for d in farmed)
    print(f"field tiles in all farmed villages: {ft:.0f}")
    for k in ["w3", "w5", "w8", "w12", "b1", "b2", "b4", "w5b1", "w5b2", "w8b2"]:
        tot = sum(num(d, k) for d in farmed)
        per = [num(d, k) / num(d, "fields") for d in farmed if num(d, "fields") > 0]
        print(f"  watered {k:5}: {tot / ft:5.1%} of tiles; per village median {q(per, .5):.0%}, villages with none {sum(1 for p in per if p == 0)} of {len(per)}")
    ff = [num(d, "firstFarm") for d in vs if num(d, "firstFarm") is not None]
    fw = [num(d, "firstWell") for d in vs if num(d, "firstWell") is not None]
    print("first farm raised (year): p10 %.1f median %.1f p90 %.1f (n %d) — RaisedAtTick of standing farms, a rebuild resets it" % (q(ff, .1), q(ff, .5), q(ff, .9), len(ff)))
    print("first well raised (year): p10 %.1f median %.1f p90 %.1f (n %d)" % (q(fw, .1), q(fw, .5), q(fw, .9), len(fw)))
    print(f"libraries in {sum(1 for d in vs if num(d, 'libs') > 0)}; living graduates in {sum(1 for d in vs if num(d, 'grads') > 0)}")
    # early years, every save: by year band, how many had a farm and what share of food was grain
    print("== every save by year band: saves, with a farm, grain share median (of those with a farm), people median, most-ever >= 15")
    bands = [(2, 4), (5, 7), (8, 11), (12, 16), (17, 25), (26, 40), (41, 999)]
    for lo, hi in bands:
        b = [d for d in statics if lo <= d["year"] <= hi]
        if not b:
            continue
        f = [d for d in b if num(d, "farms") > 0]
        gs = [(num(d, "pWheat") + num(d, "pBarley")) / raw(d) for d in f]
        print(f"  Y{lo}-{hi}: {len(b):3} saves, farm {len(f):3} ({len(f) / len(b):.0%}), grain share {q(gs, .5) if gs else float('nan'):.2f}, "
              f"people {q([num(d, 'pop') for d in b], .5):.0f}, held15 {sum(1 for d in b if num(d, 'most') >= 15)}, wells {sum(1 for d in b if num(d, 'wells') > 0)}")

if runs:
    print("== runs")
    by = defaultdict(dict)
    for d in runs:
        key = (d["arm"], "crop" + str(d.get("crop", d.get("pct"))), "forage" + str(d.get("forage", "-")), "run" + str(d.get("run", "1")), "well" + str(d.get("well")), "bank" + str(d.get("bank")))
        by[key][d["label"]] = d
    base = next((v for k, v in by.items() if k[0] == "base"), {})
    for key, rs in sorted(by.items()):
        labels = [l for l in rs if l in base] if key[0] != "base" else list(rs)
        S = lambda k, src=rs: sum(float(src[l][k]) for l in labels)
        B = lambda k: sum(float(base[l][k]) for l in labels)
        hit = [l for l in labels if float(rs[l]["starved"]) > float(base[l]["starved"])]
        print(f"{key}: runs {len(labels)} alive0 {S('alive0'):.0f} alive {S('alive'):.0f} (base {B('alive'):.0f}) starved {S('starved'):.0f} "
              f"(base {B('starved'):.0f}) kids {S('starvedKids'):.0f} elders {S('starvedElders'):.0f} left {S('left'):.0f} (base {B('left'):.0f}) "
              f"born {S('born'):.0f} (base {B('born'):.0f}) grainDry {S('grainDry'):.0f} (base {B('grainDry'):.0f}) ripe {S('ripe'):.0f} "
              f"withered {S('withered'):.0f} watered {S('watered'):.0f}; villages with more starved than base: {len(hit)}")
        if key[0] != "base":
            for l in sorted(hit, key=lambda l: -(float(rs[l]['starved']) - float(base[l]['starved']))):
                r, b0 = rs[l], base[l]
                print(f"     {l}: pop {r['alive0']} starved {b0['starved']} -> {r['starved']}, grain {b0['grainDry']} -> {r['grainDry']}, "
                      f"food at spring {b0['foodSpring']} -> {r['foodSpring']}, min {b0['foodMin']} -> {r['foodMin']}, "
                      f"grain share {(float(r['s_pWheat']) + float(r['s_pBarley'])) / max(1.0, float(r['s_pAll']) - float(r['s_pBread'])):.2f}")
