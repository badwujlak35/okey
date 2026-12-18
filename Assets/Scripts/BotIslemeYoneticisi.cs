using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BotIslemeYoneticisi : MonoBehaviour
{
    public static void BotIslemesiniCalistir(Transform botAlan, int botIdx, bool botSeriActiMi, bool botCiftActiMi)
    {
        if (IslemeYoneticisi.Instance == null || GameRules.Instance == null || botAlan == null)
            return;

        // 101 Okey kuralı: Elini açmayan bot işleme yapamaz ve masadan Okey alamaz
        if (!botSeriActiMi && !botCiftActiMi)
            return;

        IslemeYoneticisi.Instance.MasadakiPerleriSenkronizeEt();

        int okeySayi = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.okeySayi : 0;
        int okeyRenk = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.okeyRenk : -1;

        List<Tile> kalanEl = botAlan.GetComponentsInChildren<Tile>(true)
            .Where(t => t != null && !t.atildi)
            .ToList();

        int islenenAdet = 0;

        foreach (var tas in kalanEl)
        {
            if (tas == null || tas.atildi) continue;

            // Atacak en az 1 taş botun elinde kalmalı
            int eldeKalan = botAlan.GetComponentsInChildren<Tile>(true).Count(t => t != null && !t.atildi);
            if (eldeKalan <= 1) break;

            bool islendi = false;

            // 1. SERİ GRUPLARA İŞLEME (Çift açmadıysa)
            if (!botCiftActiMi)
            {
                var uygunSeriler = IslemeYoneticisi.Instance.UygunGruplariBul(tas, PerTuru.Seri);
                if (uygunSeriler.Count > 0)
                {
                    // Önce masadan gerçek Okey alabileceğimiz perleri dene!
                    var siraliGruplar = uygunSeriler
                        .OrderByDescending(g => PerDogrulayici.GruptakiOkeyiBul(g, tas, okeySayi, okeyRenk) != null ? 1 : 0)
                        .ToList();

                    foreach (var grup in siraliGruplar)
                    {
                        islendi = BotTasiGuvenliIsle(tas, grup, botAlan, botIdx);
                        if (islendi) break;
                    }
                }
            }

            // 2. ÇİFT GRUPLARA İŞLEME (Seri açmadıysa)
            if (!islendi && !botSeriActiMi)
            {
                var uygunCiftler = IslemeYoneticisi.Instance.UygunGruplariBul(tas, PerTuru.Cift);
                foreach (var ciftGrup in uygunCiftler)
                {
                    bool okeyDegisimi = PerDogrulayici.GruptakiOkeyiBul(ciftGrup, tas, okeySayi, okeyRenk) != null;
                    bool tasOkeyMi = PerDogrulayici.JokerMi(tas, okeySayi, okeyRenk);

                    if (okeyDegisimi || tasOkeyMi)
                    {
                        islendi = BotTasiGuvenliIsle(tas, ciftGrup, botAlan, botIdx);
                        if (islendi) break;
                    }
                }
            }

            if (islendi)
                islenenAdet++;
        }

        if (islenenAdet > 0)
            Debug.Log($"[BOT İŞLEDİ] {botAlan.name} masaya {islenenAdet} taş işledi.");
    }

    static bool GercekOkeyMi(Tile t)
    {
        if (t == null || t.sahteOkeyMi) return false;
        if (t.okeyMi) return true;
        if (MasaYoneticisi.Instance != null && MasaYoneticisi.Instance.okeySayi > 0 &&
            t.sayi == MasaYoneticisi.Instance.okeySayi && t.renk == MasaYoneticisi.Instance.okeyRenk)
            return true;
        return false;
    }

    static bool BotTasiGuvenliIsle(Tile tas, MasadakiPerGrup hedefGrup, Transform botAlan, int botIdx)
    {
        if (tas == null || hedefGrup == null || botAlan == null) return false;

        int okeySayi = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.okeySayi : 0;
        int okeyRenk = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.okeyRenk : -1;
        Tile alinacakOkey = PerDogrulayici.GruptakiOkeyiBul(hedefGrup, tas, okeySayi, okeyRenk);

        TasiGorunurVeAcikYap(tas);
        tas.slotParent = botAlan;

        bool basarili = IslemeYoneticisi.Instance.TasiGrubaIsle(tas, hedefGrup, botIdx);

        if (!basarili)
        {
            tas.slotParent = null;
            TasiBotElindeKapat(tas, botAlan);
            return false;
        }

        if (botIdx != 0)
        {
            if (alinacakOkey == null || !GercekOkeyMi(alinacakOkey))
            {
                alinacakOkey = Object.FindObjectsOfType<Tile>(true).FirstOrDefault(t =>
                    t != null &&
                    t != tas &&
                    GercekOkeyMi(t) &&
                    !t.atildi &&
                    (hedefGrup.perTaslari == null || !hedefGrup.perTaslari.Contains(t)) &&
                    MasaYoneticisi.Instance != null &&
                    MasaYoneticisi.Instance.slotlar != null &&
                    MasaYoneticisi.Instance.slotlar.Any(s => s != null && t.transform.IsChildOf(s)));
            }

            if (alinacakOkey != null)
            {
                TasiBotElindeKapat(alinacakOkey, botAlan);
                Debug.Log($"[BOT OKEY ALDI] {botAlan.name} masadaki Okey'i alıp yerine ({tas.sayi}-{tas.renk}) işledi!");
            }
        }
        else if (alinacakOkey != null && alinacakOkey.transform.parent == botAlan)
        {
            TasiBotElindeKapat(alinacakOkey, botAlan);
            Debug.Log($"[BOT OKEY ALDI] {botAlan.name} masadaki Okey'i alıp yerine ({tas.sayi}-{tas.renk}) işledi!");
        }

        return true;
    }

    static void TasiGorunurVeAcikYap(Tile tile)
    {
        if (tile == null) return;

        tile.gameObject.SetActive(true);
        tile.transform.rotation = Quaternion.identity;
        tile.transform.localScale = Vector3.one;

        var kapali = tile.GetComponent<OkeyKapali>();
        if (kapali != null) Object.Destroy(kapali);

        tile.enabled = true;
        tile.atildi = false;
        tile.tersDonmusMu = false;
        tile.TasiAyarla(tile.sayi, tile.renk);
        tile.RengiGuncelle();

        foreach (var g in tile.GetComponentsInChildren<Graphic>(true))
        {
            g.enabled = true;
            g.gameObject.SetActive(true);
        }

        var txt = tile.GetComponentInChildren<TextMeshProUGUI>(true);
        if (txt != null)
        {
            txt.gameObject.SetActive(true);
            txt.enabled = true;
        }
    }

    static void TasiBotElindeKapat(Tile tile, Transform botAlan)
    {
        if (tile == null || botAlan == null) return;

        tile.transform.SetParent(botAlan, false);
        tile.slotParent = null;
        tile.atildi = false;

        var rt = tile.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchoredPosition = Vector2.zero;
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
        }

        var kapali = tile.GetComponent<OkeyKapali>();
        if (kapali == null) kapali = tile.gameObject.AddComponent<OkeyKapali>();
        kapali.KapaliYap();
    }
}