"""Pinkie defterlerinin sunucudaki kopyası ve Claude'un eklediği notların sırası.

Windows'taki Pinkie bunu SSH ile çalıştırır: stdin'den {"Notlar": [...], "Alinan": [...]} verir,
stdout'tan daha almadığı notları okur. Asıl notlar Windows'tadır; buradaki kopya yalnız okunur.
"""
import contextlib
import fcntl
import json
import os
import sys
import uuid
from pathlib import Path

KLASOR = Path(__file__).resolve().parent / "pinkie-veri"
KOPYA, SIRA = "kopya.json", "gelen.json"


@contextlib.contextmanager
def kilit():
    KLASOR.mkdir(mode=0o700, exist_ok=True)
    with open(KLASOR / ".kilit", "w") as f:
        fcntl.flock(f, fcntl.LOCK_EX)
        yield


def oku(ad: str) -> list:
    try:
        return json.loads((KLASOR / ad).read_text(encoding="utf-8"))
    except FileNotFoundError:
        return []


def yaz(ad: str, veri: list) -> None:
    gecici = KLASOR / (ad + ".tmp")
    with open(gecici, "w", encoding="utf-8", errors="replace", opener=lambda p, b: os.open(p, b, 0o600)) as f:
        json.dump(veri, f, ensure_ascii=False)
        f.flush()
        os.fsync(f.fileno())
    os.replace(gecici, KLASOR / ad)


def ekle(metin: str, baslik: str, defter: str) -> None:
    with kilit():
        yaz(SIRA, oku(SIRA) + [{"Id": uuid.uuid4().hex, "Baslik": baslik, "Metin": metin, "Defter": defter}])


def esitle(gelen: dict) -> list:
    notlar, alinan = gelen["Notlar"], set(gelen["Alinan"])
    if not isinstance(notlar, list):
        raise ValueError("Notlar liste değil")
    with kilit():
        sira = oku(SIRA)
        kalan = [n for n in sira if n["Id"] not in alinan]
        if len(kalan) != len(sira):
            yaz(SIRA, kalan)
        try:
            ayni = (KLASOR / KOPYA).exists() and oku(KOPYA) == notlar
        except ValueError:  # bozulmuş kopya eşitlemeyi durdurmasın, yenisi üstüne yazılır
            ayni = False
        if ayni:
            os.utime(KLASOR / KOPYA)  # dosyanın saati son bağlantıyı gösterir
        else:
            yaz(KOPYA, notlar)
    return kalan


if __name__ == "__main__":
    json.dump(esitle(json.loads(sys.stdin.buffer.read().decode("utf-8"))), sys.stdout)
