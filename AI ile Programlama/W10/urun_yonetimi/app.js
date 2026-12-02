/* =========================================================
   Akort Müzik · Ortak Sepet & Durum Motoru (app.js)
   Tüm sayfalarda yüklenir. Sepet localStorage'da
   "eticaret_sepet" anahtarı altında JSON dizisi olarak tutulur:
   [{ id, ad, fiyat, gorsel, adet, stok }]
   ========================================================= */

const SEPET_ANAHTARI = "eticaret_sepet";
const KUPON_ANAHTARI = "eticaret_kupon";

const KUPONLAR = {
  OGRENCI20: { tur: "yuzde", deger: 20, aciklama: "%20 öğrenci indirimi" },
  HOSGELDIN100: { tur: "sabit", deger: 100, aciklama: "100 TL hoş geldin indirimi" },
};

const KARGO_UCRETI = 75;
const UCRETSIZ_KARGO_SINIRI = 1500;
const KDV_ORANI = 0.2;

/* ---------- Yardımcılar ---------- */

function tl(sayi) {
  return sayi.toLocaleString("tr-TR", { minimumFractionDigits: 0, maximumFractionDigits: 2 }) + " TL";
}

function kacis(metin) {
  return String(metin).replace(/[&<>"']/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
}

/* ---------- localStorage ---------- */

function sepetiOku() {
  try {
    const veri = JSON.parse(localStorage.getItem(SEPET_ANAHTARI));
    return Array.isArray(veri) ? veri : [];
  } catch {
    return [];
  }
}

function sepetiKaydet(sepet) {
  localStorage.setItem(SEPET_ANAHTARI, JSON.stringify(sepet));
  if (sepet.length === 0) localStorage.removeItem(KUPON_ANAHTARI); // boş sepette kupon kalmasın
  sayaciGuncelle();
  document.dispatchEvent(new CustomEvent("sepet-degisti", { detail: sepet }));
}

/* ---------- Sepet fonksiyonları ---------- */

function sepettekiAdet(id) {
  const kalem = sepetiOku().find((k) => k.id === Number(id));
  return kalem ? kalem.adet : 0;
}

function toplamAdet() {
  return sepetiOku().reduce((toplam, k) => toplam + k.adet, 0);
}

// Ürün sepette varsa adedini artırır; stok sınırını asla aşmaz.
function sepeteEkle(urun, adet = 1) {
  const sepet = sepetiOku();
  let kalem = sepet.find((k) => k.id === urun.id);
  const mevcut = kalem ? kalem.adet : 0;
  const eklenecek = Math.min(adet, urun.stok - mevcut);

  if (eklenecek <= 0) {
    bildirimGoster(urun.stok === 0 ? "Bu ürün şu an stokta yok." : "Stoktaki tüm adetler zaten sepetinizde.", "uyari");
    return 0;
  }

  if (kalem) {
    kalem.adet += eklenecek;
    kalem.stok = urun.stok;
  } else {
    sepet.push({ id: urun.id, ad: urun.ad, fiyat: urun.fiyat, gorsel: urun.gorsel, adet: eklenecek, stok: urun.stok });
  }
  sepetiKaydet(sepet);

  const not = eklenecek < adet ? ` (stok nedeniyle ${eklenecek} adet)` : "";
  bildirimGoster("Ürün sepete eklendi!", "basari", `${eklenecek} × ${urun.ad}${not}`);
  return eklenecek;
}

// delta: +1 veya -1. Adet 1'in altına inmez, stoğu aşmaz.
function adetDegistir(id, delta) {
  const sepet = sepetiOku();
  const kalem = sepet.find((k) => k.id === Number(id));
  if (!kalem) return;
  const yeni = kalem.adet + delta;
  if (yeni < 1) return;
  if (yeni > kalem.stok) {
    bildirimGoster(`Bu üründen en fazla ${kalem.stok} adet alabilirsiniz.`, "uyari");
    return;
  }
  kalem.adet = yeni;
  sepetiKaydet(sepet);
}

function urunuSil(id) {
  sepetiKaydet(sepetiOku().filter((k) => k.id !== Number(id)));
}

function sepetiTemizle() {
  sepetiKaydet([]);
}

/* ---------- Kupon motoru ---------- */

function kuponuOku() {
  const kod = localStorage.getItem(KUPON_ANAHTARI);
  return kod && KUPONLAR[kod] ? kod : null;
}

// Geçerliyse kaydeder ve true döner.
function kuponUygula(kod) {
  const temiz = String(kod || "").trim().toUpperCase();
  if (!KUPONLAR[temiz]) return false;
  localStorage.setItem(KUPON_ANAHTARI, temiz);
  return true;
}

function kuponuKaldir() {
  localStorage.removeItem(KUPON_ANAHTARI);
}

/* ---------- Sipariş özeti hesaplama ---------- */

function siparisOzeti() {
  const sepet = sepetiOku();
  const araToplam = sepet.reduce((t, k) => t + k.fiyat * k.adet, 0);
  const kod = kuponuOku();

  let indirim = 0;
  if (kod && araToplam > 0) {
    const kupon = KUPONLAR[kod];
    indirim = kupon.tur === "yuzde" ? araToplam * (kupon.deger / 100) : kupon.deger;
    indirim = Math.min(indirim, araToplam);
  }

  const indirimli = araToplam - indirim;
  const kargo = araToplam === 0 || indirimli >= UCRETSIZ_KARGO_SINIRI ? 0 : KARGO_UCRETI;
  const kdv = Math.round(indirimli * KDV_ORANI * 100) / 100;
  const genelToplam = Math.round((indirimli + kargo + kdv) * 100) / 100;

  return { sepet, araToplam, kupon: kod, indirim, kargo, kdv, genelToplam };
}

/* ---------- Rozet ve bildirim ---------- */

function sayaciGuncelle() {
  const rozet = document.getElementById("sepet-sayac");
  if (rozet) rozet.textContent = toplamAdet();
}

function bildirimStiliniEkle() {
  if (document.getElementById("bildirim-stili")) return;
  const stil = document.createElement("style");
  stil.id = "bildirim-stili";
  stil.textContent = `
    .bildirim-alani { position: fixed; top: 84px; right: 24px; z-index: 100; display: grid; gap: 10px; }
    .bildirim { min-width: 260px; max-width: 340px; background: #fff; color: #18181b; border: 1px solid #e4e4e7;
      border-left: 3px solid #1f3a5f; border-radius: 6px; padding: 12px 16px; font-size: 14px;
      box-shadow: 0 8px 24px rgba(24,24,27,.08); opacity: 0; transform: translateX(16px); transition: opacity .2s, transform .2s; }
    .bildirim.goster { opacity: 1; transform: none; }
    .bildirim.uyari { border-left-color: #b3261e; }
    .bildirim strong { display: block; font-weight: 600; }
    .bildirim span { display: block; color: #66666e; font-size: 13px; margin-top: 2px; }
    @media (max-width: 760px) { .bildirim-alani { left: 16px; right: 16px; top: 16px; } .bildirim { max-width: none; } }
  `;
  document.head.appendChild(stil);
}

// Sağ üstte 3 saniye görünüp kaybolan bildirim
function bildirimGoster(baslik, tur = "basari", detay = "") {
  bildirimStiliniEkle();
  let alan = document.querySelector(".bildirim-alani");
  if (!alan) {
    alan = document.createElement("div");
    alan.className = "bildirim-alani";
    alan.setAttribute("role", "status");
    document.body.appendChild(alan);
  }
  const kutu = document.createElement("div");
  kutu.className = `bildirim ${tur}`;
  kutu.innerHTML = `<strong>${kacis(baslik)}</strong>${detay ? `<span>${kacis(detay)}</span>` : ""}`;
  alan.appendChild(kutu);
  requestAnimationFrame(() => kutu.classList.add("goster"));
  setTimeout(() => {
    kutu.classList.remove("goster");
    setTimeout(() => kutu.remove(), 250);
  }, 3000);
}

/* ---------- Başlangıç ---------- */

// Başka sekmede sepet değişirse sayacı güncelle
window.addEventListener("storage", (e) => {
  if (e.key === SEPET_ANAHTARI) {
    sayaciGuncelle();
    document.dispatchEvent(new CustomEvent("sepet-degisti", { detail: sepetiOku() }));
  }
});

if (document.readyState === "loading") {
  document.addEventListener("DOMContentLoaded", sayaciGuncelle);
} else {
  sayaciGuncelle();
}
