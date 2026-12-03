"""Salin denah ASCII (Lampiran A) dan ubah meta JSON ke format yang bisa dibaca JsonUtility."""
import json, os, sys, shutil
SRC = "/home/claude/build/levels"
OUT = sys.argv[1] if len(sys.argv) > 1 else "/home/claude/dz/out/Assets/DeadZone/Resources/Levels"
os.makedirs(OUT, exist_ok=True)
BRIEF = {
 1: "GERBANG KARANTINA DIKUNCI DARI DALAM. KARTU AKSES MERAH ADA DI GUDANG LOGISTIK. AMBIL KARTUNYA, BUKA GERBANG UTARA, LALU MENUJU LANDASAN EVAKUASI.",
 2: "SAYAP LABORATORIUM PENUH MAKHLUK YANG LEBIH CEPAT. KARTU MERAH ADA DI GUDANG SAMPEL, KARTU BIRU DI RUANG SERVER. HATI-HATI: ADA SESUATU YANG BESAR DI DALAM. TITIK JEMPUT ADA DI BARAK.",
 3: "SUMBER MUTASI ADA DI RUANG REAKTOR. KUMPULKAN KARTU MERAH DAN BIRU, HADAPI APA PUN YANG BERSARANG DI SANA, LALU NAIK LIFT DARURAT.",
}
OBJ = {
 1: [dict(type="key", param="red", text="TEMUKAN KARTU MERAH"),
     dict(type="room", param="R5", text="BUKA GERBANG UTARA", target="door:R"),
     dict(type="extract", text="MENUJU LANDASAN EVAKUASI")],
 2: [dict(type="key", param="red", text="TEMUKAN KARTU MERAH"),
     dict(type="key", param="blue", text="TEMUKAN KARTU BIRU"),
     dict(type="extract", text="MENUJU BARAK")],
 3: [dict(type="key", param="red", text="TEMUKAN KARTU MERAH"),
     dict(type="key", param="blue", text="TEMUKAN KARTU BIRU"),
     dict(type="bossroom", text="MASUK RUANG REAKTOR"),
     dict(type="boss", text="KALAHKAN MUTANT"),
     dict(type="extract", text="NAIK LIFT EVAKUASI")],
}
THEME = {1: "facility", 2: "lab", 3: "reactor"}
for i in (1, 2, 3):
    d = json.load(open(f"{SRC}/Mission0{i}.json"))
    out = dict(id=i, name=d["name"].upper(), theme=THEME[i], briefing=BRIEF[i], width=d["width"], height=d["height"],
               rooms=[dict(id=k, name=v["name"].upper(), x=v["x"], y=v["y"], w=v["w"], h=v["h"]) for k, v in d["rooms"].items()],
               ambush=[dict(id=a["id"], room=a["room"], walkers=a["waves"]["w"], runners=a["waves"]["q"], tanks=a["waves"]["T"]) for a in d["ambush"]],
               objectives=[{**o, "param": o.get("param", ""), "target": o.get("target", "")} for o in OBJ[i]],
               hasBoss=bool(d["boss"]), bossRoom=(d["boss"] or {}).get("room", ""),
               summon66=[(d["boss"] or {}).get("summons", {}).get("66%", {}).get(k, 0) for k in ("w", "q")],
               summon33=[(d["boss"] or {}).get("summons", {}).get("33%", {}).get(k, 0) for k in ("w", "q")])
    json.dump(out, open(f"{OUT}/Mission0{i}_meta.json", "w"), indent=1)
    shutil.copy(f"{SRC}/Mission0{i}.txt", f"{OUT}/Mission0{i}.txt")
print(open(f"{OUT}/Mission03_meta.json").read()[:600])
