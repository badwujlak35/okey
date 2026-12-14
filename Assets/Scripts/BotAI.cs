using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;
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

    void Awake()
    {
        if (botAlan == null) botAlan = transform;
        akilliBot = GetComponent<AkilliBot>();
        if (akilliBot == null) akilliBot = gameObject.AddComponent<AkilliBot>();
        OtomatikAlanBul();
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

        if (ad.Contains("sag")) hedefAtilan = tum.FirstOrDefault(t => t.name.ToLower().Contains("benim") && t.name.ToLower().Contains("atilan"));
        else if (ad.Contains("karsi")) hedefAtilan = tum.FirstOrDefault(t => t.name.ToLower().Contains("sag") && t.name.ToLower().Contains("atilan"));
        else if (ad.Contains("sol")) hedefAtilan = tum.FirstOrDefault(t => t.name.ToLower().Contains("karsi") && t.name.ToLower().Contains("atilan"));
        else if (ad.Contains("benim")) hedefAtilan = tum.FirstOrDefault(t => t.name.ToLower().Contains("sol") && t.name.ToLower().Contains("atilan"));

        if (hedefAtilan == null || hedefAtilan.childCount == 0) return null;
        return hedefAtilan.GetChild(hedefAtilan.childCount - 1).GetComponent<Tile>();
    }

    public void SiraylaOyna()
    {
        if (!GameRules.oyunBasladi) return;
        if (hamleYapiliyor) return;
        CancelInvoke();
        hamleYapiliyor = true;
        if (akilliBot == null) akilliBot = GetComponent<AkilliBot>();
        OtomatikAlanBul();

        var masa = FindObjectOfType<MasaYoneticisi>();
        var deste = DesteYeri.Instance != null ? DesteYeri.Instance : FindObjectOfType<DesteYeri>();

        List<Tile> botEli = botAlan != null ? botAlan.GetComponentsInChildren<Tile>(true).ToList() : new List<Tile>();
        Tile yerdekiTas = YerdekiSonTasiBul();
        bool isineYaradi = false;

        if (yerdekiTas != null && akilliBot != null && botEli.Count > 0)
        {
            if (akilliBot.YerdekiTasIsimeYararMi(botEli, yerdekiTas))
            {
                int s = yerdekiTas.sayi;
                int r = yerdekiTas.renk;
                Destroy(yerdekiTas.gameObject);
                masa.BotTasiOlustur(botAlan, s, r);
                Debug.Log($"[AKILLI BOT] {botAlan.name} YERDEN ALDI: {s}");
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

        // Taş çektikten sonra el açma ve işleme kontrolü yap, ardından taş at
        Invoke(nameof(BotElAcmaKontrolu), 0.35f);
    }

    void BotElAcmaKontrolu()
    {
        if (botAlan == null)
        {
            GarantiliAt();
            return;
        }

        List<Tile> botEli = botAlan.GetComponentsInChildren<Tile>(true)
            .Where(t => t != null && !t.atildi)
            .ToList();

        int botIdx = BotIndexBul();

        // Atacak en az 1 taş kalması için elde yeterince taş olmalı
        if (botEli.Count >= 4)
        {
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
                        bulunanPerler.RemoveAt(bulunanPerler.Count - 1);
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
                            bulunanCiftler.RemoveAt(bulunanCiftler.Count - 1);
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

        // 3. MASADAKİ SERİ VE ÇİFT GRUPLARINA İŞLEME DENEMESİ
        BotMasayaIslemeKontrolu(botIdx);

        Invoke(nameof(GarantiliAt), 0.45f);
    }

    // Botun elindeki uygun taşları masadaki açık seri ve çift perlere işler (atacak en az 1 taş bırakır)
    void BotMasayaIslemeKontrolu(int botIdx)
    {
        if (IslemeYoneticisi.Instance == null || GameRules.Instance == null || botAlan == null)
            return;

        if (!botSeriActiMi && !botCiftActiMi)
            return;

        IslemeYoneticisi.Instance.MasadakiPerleriSenkronizeEt();

        List<Tile> kalanEl = botAlan.GetComponentsInChildren<Tile>(true)
            .Where(t => t != null && !t.atildi)
            .ToList();

        int islenenAdet = 0;

        foreach (var tas in kalanEl)
        {
            // Elinde atacak en az 1 taş kalsın
            int mevcutTasSayisi = botAlan.GetComponentsInChildren<Tile>(true).Count(t => t != null && !t.atildi);
            if (mevcutTasSayisi <= 1) break;

            bool islendi = false;

            if (!botCiftActiMi)
            {
                var uygunSeriler = IslemeYoneticisi.Instance.UygunGruplariBul(tas, PerTuru.Seri);
                if (uygunSeriler.Count > 0)
                {
                    BotTasiMasayaAc(tas);
                    islendi = IslemeYoneticisi.Instance.TasiGrubaIsle(tas, uygunSeriler[0], botIdx);
                }
            }

            if (!islendi && !botSeriActiMi)
            {
                var uygunCiftler = IslemeYoneticisi.Instance.UygunGruplariBul(tas, PerTuru.Cift);
                if (uygunCiftler.Count > 0)
                {
                    BotTasiMasayaAc(tas);
                    islendi = IslemeYoneticisi.Instance.CiftGrubunuMasayaIsle(tas, botIdx);
                }
            }

            if (islendi)
                islenenAdet++;
        }

        if (islenenAdet > 0)
            Debug.Log($"[BOT İŞLEDİ] {botAlan.name} masaya {islenenAdet} taş işledi.");
    }

    // Botun kapalı taşının kılıfını söküp masada görünür hale getirir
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

    void GarantiliAt()
    {
        CancelInvoke(nameof(GarantiliAt));
        if (botAlan == null || botAlan.childCount == 0) { SirayiDevret(); return; }
        if (hedefAtmaAlani == null) OtomatikAlanBul();

        Transform atilacak;
        List<Tile> botEli = botAlan.GetComponentsInChildren<Tile>(true).ToList();
        if (akilliBot != null && botEli.Count > 1)
        {
            Tile gereksiz = akilliBot.EnGereksizTasiBul(botEli);
            atilacak = gereksiz != null ? gereksiz.transform : botAlan.GetChild(botAlan.childCount - 1);
        }
        else
        {
            atilacak = botAlan.GetChild(botAlan.childCount - 1);
        }

        atilacak.SetParent(hedefAtmaAlani, false);
        atilacak.SetAsLastSibling();
        atilacak.gameObject.SetActive(true);

        RectTransform rt = atilacak.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.sizeDelta = new Vector2(70f, 90f);
            rt.anchoredPosition = Vector2.zero;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.localScale = Vector3.one;
        }
        atilacak.rotation = Quaternion.identity;
        atilacak.localScale = Vector3.one;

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

        Invoke(nameof(SirayiDevret), hamleGecikmesi);
    }

    void SirayiDevret()
    {
        CancelInvoke();
        hamleYapiliyor = false;
        if (GameRules.Instance != null) GameRules.Instance.SiraGecti();
        else FindObjectOfType<GameRules>().SiraGecti();
    }
}