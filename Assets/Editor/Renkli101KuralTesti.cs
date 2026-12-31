using UnityEditor;
using UnityEngine;

public static class Renkli101KuralTesti
{
    [MenuItem("Tools/Renkli 101/Kural Testlerini Calistir")]
    public static void Calistir()
    {
        int hata = 0;

        // 1) EldenBitmeGecerliMi kosullari
        hata += Bekle(
            "EldenBitme: ilk acan + tek hamle + islek yok",
            RenkliKatlamasiz101Kurallari.EldenBitmeGecerliMi(true, true, true),
            true);

        hata += Bekle(
            "EldenBitme: baskasi once acmissa olmaz",
            RenkliKatlamasiz101Kurallari.EldenBitmeGecerliMi(false, true, true),
            false);

        hata += Bekle(
            "EldenBitme: islek yapilmissa olmaz",
            RenkliKatlamasiz101Kurallari.EldenBitmeGecerliMi(true, true, false),
            false);

        // 2) Temel + kendi renginde bitis (-202, rakipler x2, acmayan 404)
        // Not: HesapMakinesi icinde hamGosterge=2 -> eslesen=0 (Kirmizi)
        var gKendiRenk = new HesapMakinesiGirdi
        {
            oyuncuSayisi = 4,
            bitirenOyuncu = 0,
            elGostergeRengi = 2,
            oyuncuRenkleri = new[] { 0, 1, 2, 3 },
            oyuncuActiMi = new[] { true, true, false, true },
            kalanTasToplamlari = new[] { 0, 5, 0, 10 }
        };
        var sKendiRenk = HesapMakinesi.ElHesapla(gKendiRenk);
        hata += BekleDizi("Kendi renginde bitis puanlari", sKendiRenk.puanDegisimleri, new[] { -202, 10, 404, 20 });

        // 3) Baskasinin renginde bitis (-101, sadece eslesen renk x2)
        var gBaskaRenk = new HesapMakinesiGirdi
        {
            oyuncuSayisi = 4,
            bitirenOyuncu = 1,
            elGostergeRengi = 2, // eslesen=0
            oyuncuRenkleri = new[] { 0, 1, 2, 3 },
            oyuncuActiMi = new[] { true, true, true, true },
            kalanTasToplamlari = new[] { 5, 0, 5, 5 }
        };
        var sBaskaRenk = HesapMakinesi.ElHesapla(gBaskaRenk);
        hata += BekleDizi("Baskasinin renginde bitis", sBaskaRenk.puanDegisimleri, new[] { 10, -101, 5, 5 });

        // 4) Deste bitti: ekstra bitis carpani yok, sadece eslesen renk x2
        var gDeste = new HesapMakinesiGirdi
        {
            oyuncuSayisi = 4,
            bitirenOyuncu = -1,
            elGostergeRengi = 2,
            oyuncuRenkleri = new[] { 0, 1, 2, 3 },
            oyuncuActiMi = new[] { false, true, true, true },
            kalanTasToplamlari = new[] { 0, 6, 6, 6 },
            okeyAtarakBitti = true,
            cifteBitti = true,
            eldenBitti = true
        };
        var sDeste = HesapMakinesi.ElHesapla(gDeste);
        hata += BekleDizi("Deste bitti (ekstra katlama yok)", sDeste.puanDegisimleri, new[] { 404, 6, 6, 6 });

        // 5) Okey atarak bitis (+2x)
        var gOkey = new HesapMakinesiGirdi
        {
            oyuncuSayisi = 4,
            bitirenOyuncu = 1,
            elGostergeRengi = -1,
            oyuncuRenkleri = new[] { -1, -1, -1, -1 },
            oyuncuActiMi = new[] { false, true, true, true },
            kalanTasToplamlari = new[] { 0, 0, 10, 5 },
            okeyAtarakBitti = true
        };
        var sOkey = HesapMakinesi.ElHesapla(gOkey);
        hata += BekleDizi("Okey atarak bitis (2x)", sOkey.puanDegisimleri, new[] { 404, -202, 20, 10 });

        // 6) Cifte bitis (+2x)
        var gCift = new HesapMakinesiGirdi
        {
            oyuncuSayisi = 4,
            bitirenOyuncu = 1,
            elGostergeRengi = -1,
            oyuncuRenkleri = new[] { -1, -1, -1, -1 },
            oyuncuActiMi = new[] { false, true, true, true },
            kalanTasToplamlari = new[] { 0, 0, 10, 5 },
            cifteBitti = true
        };
        var sCift = HesapMakinesi.ElHesapla(gCift);
        hata += BekleDizi("Cifte bitis (2x)", sCift.puanDegisimleri, new[] { 404, -202, 20, 10 });

        // 7) Elden bitis (+2x)
        var gElden = new HesapMakinesiGirdi
        {
            oyuncuSayisi = 4,
            bitirenOyuncu = 1,
            elGostergeRengi = -1,
            oyuncuRenkleri = new[] { -1, -1, -1, -1 },
            oyuncuActiMi = new[] { false, true, true, true },
            kalanTasToplamlari = new[] { 0, 0, 10, 5 },
            eldenBitti = true
        };
        var sElden = HesapMakinesi.ElHesapla(gElden);
        hata += BekleDizi("Elden bitis (2x)", sElden.puanDegisimleri, new[] { 404, -202, 20, 10 });

        // 8) Katlamalar ust uste: Renk(2) * Okey(2) * Cifte(2) = 8x -> acmayan 202 * 8 = 1616
        var gStack = new HesapMakinesiGirdi
        {
            oyuncuSayisi = 4,
            bitirenOyuncu = 0,
            elGostergeRengi = 2, // oyuncu 0 kendi renginde
            oyuncuRenkleri = new[] { 0, 1, 2, 3 },
            oyuncuActiMi = new[] { true, false, true, true },
            kalanTasToplamlari = new[] { 0, 0, 5, 2 },
            okeyAtarakBitti = true,
            cifteBitti = true
        };
        var sStack = HesapMakinesi.ElHesapla(gStack);
        // biten: -202 * 4 = -808; oyuncu 1 (acmayan): 202 * 8 = 1616; oyuncu 2: 5 * 8 = 40; oyuncu 3: 2 * 8 = 16
        hata += BekleDizi("Renk + Okey + Cifte (8x, acmayan 1616)", sStack.puanDegisimleri, new[] { -808, 1616, 40, 16 });

        // 9) RenkliKatlamasiz101Kurallari kontrolu (okeyPayi uyarisi dahil)
        var rGirdi = new Renkli101ElSonuGirdisi
        {
            oyuncuSayisi = 4,
            bitirenOyuncu = 0,
            elGostergeRengi = 0,
            oyuncuRenkleri = new[] { 0, 1, 2, 3 },
            oyuncuActiMi = new[] { true, true, true, true },
            kalanTasToplamlari = new[] { 0, 10, 10, 10 },
            eldeOkeyVar = new[] { false, true, false, false },
            okeyAtarakBitti = true,
            cifteBitti = true,
            eldenBitti = true
        };
        var rSonuc = RenkliKatlamasiz101Kurallari.ElSonuHesapla(rGirdi);
        Debug.Log($"[TEST Kurallar] {rSonuc.ozet} | Puanlar: {string.Join(",", rSonuc.puanDegisimleri)}");

        if (hata == 0)
            Debug.Log("<color=green>[TEST TAMAM] Tum kural testleri gecti.</color>");
        else
            Debug.LogError($"<color=red>[TEST HATALI] {hata} test beklenen degeri vermedi.</color>");
    }

    static int Bekle(string ad, bool gercek, bool beklenen)
    {
        if (gercek == beklenen)
        {
            Debug.Log($"[OK] {ad}: {gercek}");
            return 0;
        }
        Debug.LogError($"[FAIL] {ad}: beklenen={beklenen}, gelen={gercek}");
        return 1;
    }

    static int BekleDizi(string ad, int[] gercek, int[] beklenen)
    {
        if (gercek != null && gercek.Length == beklenen.Length)
        {
            bool esit = true;
            for (int i = 0; i < beklenen.Length; i++)
            {
                if (gercek[i] != beklenen[i]) { esit = false; break; }
            }
            if (esit)
            {
                Debug.Log($"[OK] {ad}: [{string.Join(", ", gercek)}]");
                return 0;
            }
        }
        Debug.LogError($"[FAIL] {ad}: beklenen=[{string.Join(", ", beklenen)}], gelen=[{(gercek == null ? "null" : string.Join(", ", gercek))}]");
        return 1;
    }
}