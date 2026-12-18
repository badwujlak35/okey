using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using System.Collections;
using System.Collections.Generic;

public class BotAI : MonoBehaviour
{
    public Transform botAlan;
    public Transform hedefAtmaAlani;
    public float hamleGecikmesi = 0.6f;
    public bool hamleYapiliyor = false;

    // Botun el açma durumu (101 Okey kuralı: seri açan çift açamaz, çift açan seri açamaz)
    public bool botSeriActiMi = false;
    public bool botCiftActiMi = false;

    AkilliBot akilliBot;
    Tile yerdenAlinanZorunluTas;

    void Awake()
    {
        if (botAlan == null) botAlan = transform;
        akilliBot = GetComponent<AkilliBot>();
        if (akilliBot == null) akilliBot = gameObject.AddComponent<AkilliBot>();
        OtomatikAlanBul();
    }

    bool ElBittiMi()
    {
        if (!GameRules.oyunBasladi) return true;

        var elBitmisPaneli = GameObject.Find("ElBitmisPaneli");
        if (elBitmisPaneli != null && elBitmisPaneli.activeInHierarchy) return true;

        return false;
    }

    bool GercekOkeyMi(Tile t)
    {
        if (t == null || t.sahteOkeyMi) return false;
        if (t.okeyMi) return true;
        if (MasaYoneticisi.Instance != null && MasaYoneticisi.Instance.okeySayi > 0 &&
            t.sayi == MasaYoneticisi.Instance.okeySayi && t.renk == MasaYoneticisi.Instance.okeyRenk)
            return true;
        return false;
    }

    int BotIndexBul()
    {
        string ad = (botAlan != null ? botAlan.name : transform.name).ToLower()
            .Replace("ı", "i").Replace("ş", "s").Replace("ğ", "g").Replace("ç", "c").Replace("ü", "u").Replace("ö", "o");
        if (ad.Contains("sag")) return 1;
        if (ad.Contains("karsi")) return 2;
        if (ad.Contains("sol")) return 3;
        return 1;
    }

    void OtomatikAlanBul()
    {
        var tum = FindObjectsOfType<Transform>();
        Transform benimAtilan = null, karsiAtilan = null, solAtilan = null, sagAtilan = null;
        Transform benimAlan = null, karsiAlan = null, solAlan = null, sagAlan = null;

        foreach (var t in tum)
        {
            string n = t.name.ToLower().Replace("ı", "i").Replace("ş", "s").Replace("ğ", "g").Replace("ç", "c").Replace("ü", "u").Replace("ö", "o");
            if (n.Contains("atilan"))
            {
                if (n.Contains("benim")) benimAtilan = t;
                else if (n.Contains("karsi")) karsiAtilan = t;
                else if (n.Contains("sol")) solAtilan = t;
                else if (n.Contains("sag")) sagAtilan = t;
            }
            else if (n.Contains("alan"))
            {
                if (n.Contains("benim") && !n.Contains("atilan")) benimAlan = t;
                else if (n.Contains("karsi") && !n.Contains("atilan")) karsiAlan = t;
                else if (n.Contains("sol") && !n.Contains("atilan")) solAlan = t;
                else if (n.Contains("sag") && !n.Contains("atilan")) sagAlan = t;
            }
        }

        string ad = transform.name.ToLower().Replace("ı", "i").Replace("ş", "s").Replace("ğ", "g").Replace("ç", "c").Replace("ü", "u").Replace("ö", "o");
        if (ad.Contains("sag")) botAlan = sagAlan ?? botAlan;
        else if (ad.Contains("karsi")) botAlan = karsiAlan ?? botAlan;
        else if (ad.Contains("sol")) botAlan = solAlan ?? botAlan;
        else if (ad.Contains("benim")) botAlan = benimAlan ?? botAlan;

        if (ad.Contains("karsi")) hedefAtmaAlani = karsiAtilan;
        else if (ad.Contains("sol")) hedefAtmaAlani = solAtilan;
        else if (ad.Contains("sag")) hedefAtmaAlani = sagAtilan;
        else hedefAtmaAlani = karsiAtilan ?? solAtilan ?? sagAtilan;
        if (hedefAtmaAlani == null) hedefAtmaAlani = benimAtilan;
    }

    Tile YerdekiSonTasiBul()
    {
        string ad = botAlan != null ? botAlan.name.ToLower() : transform.name.ToLower();
        ad = ad.Replace("ı", "i").Replace("ş", "s").Replace("ğ", "g").Replace("ç", "c").Replace("ü", "u").Replace("ö", "o");
        var tum = FindObjectsOfType<Transform>();
        Transform hedefAtilan = null;

        string aranan = "";
        if (ad.Contains("sag")) aranan = "benim";
        else if (ad.Contains("karsi")) aranan = "sag";
        else if (ad.Contains("sol")) aranan = "karsi";
        else if (ad.Contains("benim")) aranan = "sol";

        if (!string.IsNullOrEmpty(aranan))
        {
            foreach (Transform t in tum)
            {
                string n = t.name.ToLower();
                if (n.Contains(aranan) && n.Contains("atilan"))
                {
                    hedefAtilan = t;
                    break;
                }
            }
        }

        if (hedefAtilan == null || hedefAtilan.childCount == 0) return null;
        return hedefAtilan.GetChild(hedefAtilan.childCount - 1).GetComponent<Tile>();
    }

    // 101 Okey Yandan Alma Kuralı: Bot yerdeki taşı SADECE bu tur per/çift açarken veya masaya işlerken kullanabiliyorsa alabilir
    bool YerdekiTasiBuTurKullanabilirMi(List<Tile> botEli, Tile yerdekiTas)
    {
        if (yerdekiTas == null || botEli == null || botEli.Count == 0) return false;

        // 1. Masadaki açık perlere doğrudan işleyebiliyor mu? (Sadece elini zaten açmış bot işleyebilir)
        if ((botSeriActiMi || botCiftActiMi) && IslemeYoneticisi.Instance != null)
        {
            IslemeYoneticisi.Instance.MasadakiPerleriSenkronizeEt();

            if (!botCiftActiMi && IslemeYoneticisi.Instance.UygunGruplariBul(yerdekiTas, PerTuru.Seri).Count > 0)
                return true;

            if (!botSeriActiMi)
            {
                int okeySayi = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.okeySayi : 0;
                int okeyRenk = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.okeyRenk : -1;
                var uygunCiftler = IslemeYoneticisi.Instance.UygunGruplariBul(yerdekiTas, PerTuru.Cift);
                foreach (var ciftGrup in uygunCiftler)
                {
                    bool okeyDegisimi = PerDogrulayici.GruptakiOkeyiBul(ciftGrup, yerdekiTas, okeySayi, okeyRenk) != null;
                    bool tasOkeyMi = PerDogrulayici.JokerMi(yerdekiTas, okeySayi, okeyRenk);
                    if (okeyDegisimi || tasOkeyMi)
                        return true;
                }
            }
        }

        List<Tile> testEli = new List<Tile>(botEli);
        testEli.Insert(0, yerdekiTas);
        if (testEli.Count < 4) return false;

        // 2. Seri açarak bu taşı masaya indirebiliyor mu?
        if (!botCiftActiMi && SeriAcici.Instance != null)
        {
            var perBulucu = FindObjectOfType<PerBulucu>();
            if (perBulucu != null)
            {
                List<List<Tile>> bulunanPerler = perBulucu.PerleriBul(testEli);
                int kullanilanTasSayisi = bulunanPerler.Sum(p => p.Count);

                if (bulunanPerler.Count > 0 && kullanilanTasSayisi >= testEli.Count)
                {
                    int silinecekIdx = bulunanPerler.FindLastIndex(p => !p.Contains(yerdekiTas));
                    if (silinecekIdx < 0) silinecekIdx = bulunanPerler.Count - 1;
                    bulunanPerler.RemoveAt(silinecekIdx);
                }

                if (bulunanPerler.Any(p => p.Contains(yerdekiTas)))
                {
                    int botPuan = SeriAcici.Instance.PerlerinToplamPuaniniHesapla(bulunanPerler);
                    if (botSeriActiMi || botPuan >= SeriAcici.Instance.minimumAcilisPuani)
                        return true;
                }
            }
        }

        // 3. Çift açarak bu taşı masaya indirebiliyor mu?
        if (!botSeriActiMi && CiftAcici.Instance != null)
        {
            var ciftBulucu = FindObjectOfType<CiftBulucu>();
            if (ciftBulucu != null)
            {
                List<List<Tile>> bulunanCiftler = ciftBulucu.CiftleriBul(testEli);
                int minCift = CiftAcici.Instance.minimumCiftSayisi;

                int kullanilanTasSayisi = bulunanCiftler.Sum(c => c.Count);
                if (bulunanCiftler.Count > 0 && kullanilanTasSayisi >= testEli.Count)
                {
                    int silinecekIdx = bulunanCiftler.FindLastIndex(c => !c.Contains(yerdekiTas));
                    if (silinecekIdx < 0) silinecekIdx = bulunanCiftler.Count - 1;
                    bulunanCiftler.RemoveAt(silinecekIdx);
                }

                if (bulunanCiftler.Any(c => c.Contains(yerdekiTas)))
                {
                    if ((!botCiftActiMi && bulunanCiftler.Count >= minCift) || (botCiftActiMi && bulunanCiftler.Count > 0))
                        return true;
                }
            }
        }

        return false;
    }

    public void BotOkeyiKendiAlaninaAl(int botIdx)
    {
        if (botIdx == 0 || botAlan == null) return;

        Tile[] tumTaslar = FindObjectsOfType<Tile>(true);
        foreach (var t in tumTaslar)
        {
            if (t == null || !GercekOkeyMi(t) || t.atildi) continue;

            // Zaten oyuncunun ıstaka slotundaysa dokunma
            bool oyuncuSlotundaMi = MasaYoneticisi.Instance != null &&
                                    MasaYoneticisi.Instance.slotlar != null &&
                                    MasaYoneticisi.Instance.slotlar.Any(s => s != null && t.transform.IsChildOf(s));
            if (oyuncuSlotundaMi) continue;

            // Açık per veya çift içinde değilse ve başka bir yerde askıda kaldıysa botun kendi alanına al
            bool acikPerdeMi = SeriAcici.Instance != null &&
                               SeriAcici.Instance.acilanPerler != null &&
                               SeriAcici.Instance.acilanPerler.Any(p => p != null && p.Contains(t));
            bool acikCiftteMi = CiftAcici.Instance != null &&
                                CiftAcici.Instance.acilanCiftler != null &&
                                CiftAcici.Instance.acilanCiftler.Any(c => c != null && c.Contains(t));

            if (!acikPerdeMi && !acikCiftteMi && t.transform.parent != botAlan)
            {
                var kapali = t.GetComponent<OkeyKapali>();
                if (kapali != null) Destroy(kapali);

                t.transform.SetParent(botAlan, false);
                t.slotParent = botAlan;
                t.atildi = false;
                t.tersDonmusMu = false;
                t.enabled = true;
                t.gameObject.SetActive(true);
                t.RengiGuncelle();

                var rt = t.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.localScale = Vector3.one * 0.65f;
                    rt.localRotation = Quaternion.identity;
                    rt.anchoredPosition = Vector2.zero;
                }
            }
        }
    }

    public void SiraylaOyna()
    {
        if (ElBittiMi())
        {
            CancelInvoke();
            hamleYapiliyor = false;
            return;
        }
        if (hamleYapiliyor) return;
        CancelInvoke();
        hamleYapiliyor = true;
        yerdenAlinanZorunluTas = null;
        if (akilliBot == null) akilliBot = GetComponent<AkilliBot>();
        OtomatikAlanBul();

        bool ilkTurZorunluAtis = GameRules.Instance != null &&
                                GameRules.Instance.ilkTurAtmaZorunlu &&
                                GameRules.Instance.GetSira() == BotIndexBul();

        if (!ilkTurZorunluAtis)
        {
            var masa = FindObjectOfType<MasaYoneticisi>();
            var deste = DesteYeri.Instance != null ? DesteYeri.Instance : FindObjectOfType<DesteYeri>();

            List<Tile> botEli = botAlan != null
                ? botAlan.GetComponentsInChildren<Tile>(true).Where(t => t != null && !t.atildi).ToList()
                : new List<Tile>();
            Tile yerdekiTas = YerdekiSonTasiBul();
            bool isineYaradi = false;

            if (yerdekiTas != null && botEli.Count > 0)
            {
                if (YerdekiTasiBuTurKullanabilirMi(botEli, yerdekiTas))
                {
                    int s = yerdekiTas.sayi;
                    int r = yerdekiTas.renk;
                    Destroy(yerdekiTas.gameObject);
                    masa.BotTasiOlustur(botAlan, s, r);
                    if (botAlan != null && botAlan.childCount > 0)
                        yerdenAlinanZorunluTas = botAlan.GetChild(botAlan.childCount - 1).GetComponent<Tile>();
                    Debug.Log($"[AKILLI BOT] {botAlan.name} YERDEN ALDI (Açmak/İşlemek İçin): {s}");
                    isineYaradi = true;
                }
            }

            if (!isineYaradi)
            {
                if (deste != null && masa != null && deste.DestedenTasAl(out var cekilen))
                {
                    masa.BotTasiOlustur(botAlan, cekilen.Item1, cekilen.Item2);
                    Debug.Log($"[BOT] {botAlan.name} ortadan cekti");
                }
            }
        }
        else
        {
            Debug.Log($"[BOT] {botAlan.name} 22 taşla başladı, ilk tur çekmeden taş atacak.");
        }

        if (ElBittiMi())
        {
            CancelInvoke();
            hamleYapiliyor = false;
            return;
        }

        Invoke(nameof(BotElAcmaKontrolu), 0.35f);
    }

    void BotElAcmaVeCiftDene(int botIdx)
    {
        if (botAlan == null) return;

        List<Tile> botEli = botAlan.GetComponentsInChildren<Tile>(true)
            .Where(t => t != null && !t.atildi)
            .ToList();

        // Yerden alınan zorunlu taş varsa en başa koy ki per/çift bulucu öncelikle onu kullansın
        if (yerdenAlinanZorunluTas != null && botEli.Remove(yerdenAlinanZorunluTas))
            botEli.Insert(0, yerdenAlinanZorunluTas);

        if (botEli.Count < 4) return;

        // 1. SERİ AÇMA DENEMESİ (Çift açmadıysa)
        if (!botCiftActiMi && SeriAcici.Instance != null)
        {
            var perBulucu = FindObjectOfType<PerBulucu>();
            if (perBulucu != null)
            {
                List<List<Tile>> bulunanPerler = perBulucu.PerleriBul(botEli);
                int kullanilanTasSayisi = bulunanPerler.Sum(p => p.Count);

                if (bulunanPerler.Count > 0 && kullanilanTasSayisi >= botEli.Count)
                {
                    int silinecekIdx = yerdenAlinanZorunluTas != null
                        ? bulunanPerler.FindLastIndex(p => !p.Contains(yerdenAlinanZorunluTas))
                        : bulunanPerler.Count - 1;
                    if (silinecekIdx < 0) silinecekIdx = bulunanPerler.Count - 1;
                    bulunanPerler.RemoveAt(silinecekIdx);
                }

                if (bulunanPerler.Count > 0)
                {
                    int botPuan = SeriAcici.Instance.PerlerinToplamPuaniniHesapla(bulunanPerler);

                    if (botSeriActiMi || botPuan >= SeriAcici.Instance.minimumAcilisPuani)
                    {
                        foreach (var per in bulunanPerler)
                        {
                            foreach (var tile in per)
                                BotTasiMasayaAc(tile);

                            SeriAcici.Instance.acilanPerler.Add(per);
                            if (GameRules.Instance != null)
                                GameRules.Instance.PerGrubuKaydet(botIdx, PerTuru.Seri, per, SeriAcici.Instance.acilanAlan);
                        }

                        SeriAcici.Instance.TumAcilanPerleriHizala();
                        botSeriActiMi = true;
                        Debug.Log($"[BOT SERİ AÇTI] {botAlan.name} masaya {bulunanPerler.Count} seri per açtı ({botPuan} puan)!");
                    }
                }
            }
        }

        // 2. ÇİFT AÇMA DENEMESİ (Seri açmadıysa)
        if (!botSeriActiMi && CiftAcici.Instance != null)
        {
            var ciftBulucu = FindObjectOfType<CiftBulucu>();
            if (ciftBulucu != null)
            {
                List<List<Tile>> bulunanCiftler = ciftBulucu.CiftleriBul(botEli);
                int minCift = CiftAcici.Instance.minimumCiftSayisi;

                if ((!botCiftActiMi && bulunanCiftler.Count >= minCift) || (botCiftActiMi && bulunanCiftler.Count > 0))
                {
                    int kullanilanTasSayisi = bulunanCiftler.Sum(c => c.Count);
                    if (kullanilanTasSayisi >= botEli.Count)
                    {
                        int silinecekIdx = yerdenAlinanZorunluTas != null
                            ? bulunanCiftler.FindLastIndex(c => !c.Contains(yerdenAlinanZorunluTas))
                            : bulunanCiftler.Count - 1;
                        if (silinecekIdx < 0) silinecekIdx = bulunanCiftler.Count - 1;
                        bulunanCiftler.RemoveAt(silinecekIdx);
                    }

                    if (bulunanCiftler.Count > 0)
                    {
                        foreach (var cift in bulunanCiftler)
                        {
                            foreach (var tile in cift)
                                BotTasiMasayaAc(tile);

                            CiftAcici.Instance.acilanCiftler.Add(cift);
                            if (GameRules.Instance != null)
                                GameRules.Instance.PerGrubuKaydet(botIdx, PerTuru.Cift, cift, CiftAcici.Instance.acilanCiftAlani);
                        }

                        CiftAcici.Instance.TumAcilanCiftleriHizala();
                        botCiftActiMi = true;
                        Debug.Log($"[BOT ÇİFT AÇTI] {botAlan.name} masaya {bulunanCiftler.Count} çift açtı!");
                    }
                }
            }
        }
    }

    void BotElAcmaKontrolu()
    {
        if (ElBittiMi())
        {
            CancelInvoke();
            hamleYapiliyor = false;
            return;
        }

        if (botAlan == null)
        {
            GarantiliAt();
            return;
        }

        int botIdx = BotIndexBul();

        // 1. Önce eldeki taşlarla seri/çift açmayı dene
        BotElAcmaVeCiftDene(botIdx);

        // 2. Masadaki seri ve çift gruplarına işleme yap (Okey alırsa okey botun hakkı)
        BotIslemeYoneticisi.BotIslemesiniCalistir(botAlan, botIdx, botSeriActiMi, botCiftActiMi);
        BotOkeyiKendiAlaninaAl(botIdx);

        // 3. Eğer işleme sırasında masadan Okey aldıysa, o Okey'i kullanarak tekrar per/çift açmayı ve işlemeyi dene
        bool elindeOkeyVar = botAlan.GetComponentsInChildren<Tile>(true).Any(t => t != null && !t.atildi && GercekOkeyMi(t));
        if (elindeOkeyVar)
        {
            BotElAcmaVeCiftDene(botIdx);
            BotIslemeYoneticisi.BotIslemesiniCalistir(botAlan, botIdx, botSeriActiMi, botCiftActiMi);
            BotOkeyiKendiAlaninaAl(botIdx);
        }

        if (ElBittiMi())
        {
            CancelInvoke();
            hamleYapiliyor = false;
            return;
        }

        Invoke(nameof(GarantiliAt), 0.45f);
    }

    void BotTasiMasayaAc(Tile tile)
    {
        if (tile == null) return;

        tile.gameObject.SetActive(true);
        tile.transform.rotation = Quaternion.identity;
        tile.transform.localScale = Vector3.one;

        var kapali = tile.GetComponent<OkeyKapali>();
        if (kapali != null) Destroy(kapali);

        tile.enabled = true;
        tile.atildi = false;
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

    IEnumerator AtilanTasiHavadaSuzdur(RectTransform rt, Vector2 baslangicPos, Vector2 hedefPos)
    {
        float sure = 0.38f;
        float gecen = 0f;

        while (gecen < sure && rt != null)
        {
            gecen += Time.deltaTime;
            float t = Mathf.Clamp01(gecen / sure);
            float yumusak = t * t * (3f - 2f * t);

            rt.anchoredPosition = Vector2.Lerp(baslangicPos, hedefPos, yumusak);

            float havalanma = Mathf.Sin(t * Mathf.PI) * 0.16f;
            rt.localScale = Vector3.one * (1f + havalanma);

            yield return null;
        }

        if (rt != null)
        {
            rt.anchoredPosition = hedefPos;
            rt.localScale = Vector3.one;
        }
    }

    void GarantiliAt()
    {
        CancelInvoke(nameof(GarantiliAt));
        if (ElBittiMi())
        {
            CancelInvoke();
            hamleYapiliyor = false;
            return;
        }
        if (botAlan == null || botAlan.childCount == 0) { SirayiDevret(); return; }
        if (hedefAtmaAlani == null) OtomatikAlanBul();

        Transform atilacak = null;
        List<Tile> botEli = botAlan.GetComponentsInChildren<Tile>(true)
            .Where(t => t != null && !t.atildi)
            .ToList();

        // Gerçek Okey dışındaki taşları ayır (elinde başka taş varken bot ASLA Okey atmasın)
        List<Tile> normalTaslar = botEli.Where(t => !GercekOkeyMi(t)).ToList();

        // Mümkünse masadaki açık gruplara işlenebilecek işlek taşları atma havuzundan çıkar
        List<Tile> islekOlmayanNormalTaslar = normalTaslar.Where(t =>
        {
            if (t == null || IslemeYoneticisi.Instance == null) return true;
            IslemeYoneticisi.Instance.MasadakiPerleriSenkronizeEt();
            bool seriUygun = IslemeYoneticisi.Instance.UygunGruplariBul(t, PerTuru.Seri).Count > 0;
            bool ciftUygun = IslemeYoneticisi.Instance.UygunGruplariBul(t, PerTuru.Cift).Count > 0;
            return !(seriUygun || ciftUygun);
        }).ToList();

        List<Tile> adayHavuzu = islekOlmayanNormalTaslar.Count > 0
            ? islekOlmayanNormalTaslar
            : (normalTaslar.Count > 0 ? normalTaslar : botEli);

        if (akilliBot != null && adayHavuzu.Count > 1)
        {
            Tile gereksiz = akilliBot.EnGereksizTasiBul(adayHavuzu);
            if (gereksiz != null && !GercekOkeyMi(gereksiz))
                atilacak = gereksiz.transform;
        }

        if (atilacak == null && adayHavuzu.Count > 0)
        {
            atilacak = adayHavuzu[adayHavuzu.Count - 1].transform;
        }

        if (atilacak == null)
        {
            atilacak = botAlan.GetChild(botAlan.childCount - 1);
        }

        Vector3 baslangicDunyaPos = botAlan != null ? botAlan.position : atilacak.position;

        atilacak.SetParent(hedefAtmaAlani, false);
        atilacak.SetAsLastSibling();
        atilacak.gameObject.SetActive(true);

        var kapali = atilacak.GetComponent<OkeyKapali>();
        if (kapali != null) Destroy(kapali);

        var tile = atilacak.GetComponent<Tile>();
        if (tile != null)
        {
            tile.slotParent = hedefAtmaAlani;
            tile.enabled = true;
            tile.atildi = true;
            tile.TasiAyarla(tile.sayi, tile.renk);
            tile.RengiGuncelle();
        }

        var cg = atilacak.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.blocksRaycasts = true;
            cg.interactable = true;
            cg.alpha = 1f;
        }

        var img = atilacak.GetComponent<Image>();
        if (img != null)
        {
            img.enabled = true;
            img.raycastTarget = true;
        }
        foreach (var g in atilacak.GetComponentsInChildren<Graphic>(true)) { g.enabled = true; g.gameObject.SetActive(true); }
        var txt = atilacak.GetComponentInChildren<TextMeshProUGUI>(true);
        if (txt != null) { txt.gameObject.SetActive(true); txt.enabled = true; }

        RectTransform rt = atilacak.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.sizeDelta = new Vector2(70f, 90f);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.rotation = Quaternion.identity;
            rt.localScale = Vector3.one;

            rt.position = baslangicDunyaPos;
            Vector2 baslangicLocalPos = rt.anchoredPosition;

            if (gameObject.activeInHierarchy)
                StartCoroutine(AtilanTasiHavadaSuzdur(rt, baslangicLocalPos, Vector2.zero));
            else
                rt.anchoredPosition = Vector2.zero;
        }

        yerdenAlinanZorunluTas = null;
        if (ElBittiMi())
        {
            CancelInvoke();
            hamleYapiliyor = false;
            return;
        }

        Invoke(nameof(SirayiDevret), hamleGecikmesi);
    }

    void SirayiDevret()
    {
        CancelInvoke();
        hamleYapiliyor = false;
        if (ElBittiMi()) return;

        if (GameRules.Instance != null) GameRules.Instance.SiraGecti();
        else FindObjectOfType<GameRules>().SiraGecti();
    }
}