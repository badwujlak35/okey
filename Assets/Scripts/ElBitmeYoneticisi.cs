using System.Collections.Generic;
using TMPro;
using UnityEngine;

public enum BitmeTuru
{
    Yok,
    NormalBitme,
    EldenBitme,
    DesteBitti
}

public class ElBitmeYoneticisi : MonoBehaviour
{
    public static ElBitmeYoneticisi Instance { get; private set; }

    [Header("Bitme Durumu")]
    public bool elBittiMi = false;
    public int bitenOyuncuIndex = -1; // 0: Oyuncu, 1: Sag, 2: Karsi, 3: Sol
    public string bitenOyuncuAdi = "";
    public BitmeTuru bitmeTuru = BitmeTuru.Yok;
    public bool sonBitmeOkeyleMi = false;
    public bool sonBitmeCiftleMi = false;

    [Header("Duz Okey Bitis Ayarlari")]
    public bool duzOkeyCiftBitisi = false;
    public bool duzOkeyGostergeBitisi = false;

    [Header("Ayarlar")]
    public bool otomatikPanelOlustur = false;
    public GameObject bitisPaneli;
    public TextMeshProUGUI bitisBilgiYazisi;

    private readonly HashSet<int> buTurAcmaYapanlar = new HashSet<int>();
    private readonly int[] elAtilanOkeyCezalari = new int[4];
    private readonly int[] elYandanAcilisCezalari = new int[4];

    private int takipEdilenSira = -1;
    private bool oyuncuAcmaKaydedildiMi = false;
    private bool kimseAcamadiMi = true;
    private int acilisYapanTurSayisi = 0;

    private bool sonTasCekildiBekleniyor = false;
    private int sonTasCekildigiAndakiAtilanSayisi = -1;
    private float sonTasCekildigiZaman = -1f;
    private bool desteBitisTetiklendi = false;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        otomatikPanelOlustur = false;
    }

    void Start()
    {
        YeniElBaslat();
    }

    void Update()
    {
        if (elBittiMi || !GameRules.oyunBasladi) return;

        TurAcmaTakibiniGuncelle();
        DesteBittiMiKontrolEt();
    }

    bool DuzOkeyAktifMi()
    {
        return DuzOkeyYoneticisi.Instance != null && DuzOkeyYoneticisi.Instance.DuzOkeyAktifMi();
    }

    bool RenkliKatlamasiz101AktifMi()
    {
        return OyunModuYonetici.Instance != null && OyunModuYonetici.Instance.RenkliKatlamasiz101Mi();
    }

    int[] Renkli101OyuncuRenkleriniAl()
    {
        if (OturumSkorVeRenkYonetici.OyuncuRenkleri != null &&
            OturumSkorVeRenkYonetici.OyuncuRenkleri.Length == 4)
        {
            return (int[])OturumSkorVeRenkYonetici.OyuncuRenkleri.Clone();
        }

        if (GostergeRenginiBelirle.Instance != null &&
            GostergeRenginiBelirle.Instance.oyuncuRenkleri != null &&
            GostergeRenginiBelirle.Instance.oyuncuRenkleri.Length == 4)
        {
            return (int[])GostergeRenginiBelirle.Instance.oyuncuRenkleri.Clone();
        }

        return new int[] { -1, -1, -1, -1 };
    }

    int[] Renkli101ElSonuRenkleriniAl()
    {
        if (!RenkliKatlamasiz101AktifMi())
            return null;

        return Renkli101OyuncuRenkleriniAl();
    }

    public void AcmaKaydet(int oyuncuIndex)
    {
        if (oyuncuIndex < 0 || oyuncuIndex >= 4) return;

        if (!buTurAcmaYapanlar.Contains(oyuncuIndex))
            acilisYapanTurSayisi++;

        buTurAcmaYapanlar.Add(oyuncuIndex);
        kimseAcamadiMi = false;

        if (oyuncuIndex == 0)
            oyuncuAcmaKaydedildiMi = true;
    }

    public void OkeyAlmaCezasiEkle(int sonOkeyAtanOyuncu)
    {
        if (sonOkeyAtanOyuncu < 0 || sonOkeyAtanOyuncu >= 4) return;
        elAtilanOkeyCezalari[sonOkeyAtanOyuncu] += RenkliKatlamasiz101Kurallari.OkeyCezasi;
    }

    public void YandanAcilisCezasiEkle(int atanOyuncu, int tasDegeri, bool ciftAcilisi)
    {
        if (atanOyuncu < 0 || atanOyuncu >= 4) return;
        elYandanAcilisCezalari[atanOyuncu] +=
            RenkliKatlamasiz101Kurallari.YandanAcilisCezasiHesapla(tasDegeri, ciftAcilisi);
    }

    bool[] EldekiOkeyDurumlariniHesapla()
    {
        bool[] okeyVar = new bool[4];
        var alanlar = GameRules.Instance != null ? GameRules.Instance.istaKalar : null;

        for (int i = 0; i < 4; i++)
        {
            if (i == 0 && MasaYoneticisi.Instance != null)
            {
                foreach (var t in MasaYoneticisi.Instance.EldekiTaslariAl())
                {
                    if (t != null && t.enabled && t.gameObject.activeInHierarchy && !t.atildi && TasOkeyMi(t))
                    {
                        okeyVar[0] = true;
                        break;
                    }
                }
                continue;
            }

            Transform alan = (alanlar != null && i < alanlar.Length) ? alanlar[i] : null;
            if (alan == null) continue;

            foreach (var t in alan.GetComponentsInChildren<Tile>(true))
            {
                if (t != null && t.gameObject.activeInHierarchy && !t.atildi && TasOkeyMi(t))
                {
                    okeyVar[i] = true;
                    break;
                }
            }
        }

        return okeyVar;
    }

    bool[] OyuncuAcmaDurumlariniHesapla()
    {
        bool[] acti = new bool[4];
        if (GameRules.Instance != null)
        {
            acti[0] = GameRules.Instance.oyuncuActiMi;

            if (GameRules.Instance.masadakiPerler != null)
            {
                foreach (var grup in GameRules.Instance.masadakiPerler)
                {
                    if (grup != null && grup.acanOyuncuIndex >= 0 && grup.acanOyuncuIndex < 4)
                        acti[grup.acanOyuncuIndex] = true;
                }
            }
        }

        foreach (var bot in FindObjectsByType<BotAI>(FindObjectsInactive.Include))
        {
            if (bot == null || bot.botAlan == null) continue;
            string ad = bot.botAlan.name.ToLower();
            int idx = ad.Contains("sag") ? 1 : ad.Contains("karsi") ? 2 : ad.Contains("sol") ? 3 : -1;
            if (idx > 0 && bot.botCiftActiMi)
                acti[idx] = true;
        }

        return acti;
    }

    public void YeniElBaslat()
    {
        elBittiMi = false;
        bitenOyuncuIndex = -1;
        bitenOyuncuAdi = "";
        bitmeTuru = BitmeTuru.Yok;
        sonBitmeOkeyleMi = false;
        sonBitmeCiftleMi = false;
        duzOkeyCiftBitisi = false;
        duzOkeyGostergeBitisi = false;

        buTurAcmaYapanlar.Clear();
        for (int i = 0; i < 4; i++)
        {
            elAtilanOkeyCezalari[i] = 0;
            elYandanAcilisCezalari[i] = 0;
        }

        takipEdilenSira = -1;
        oyuncuAcmaKaydedildiMi = false;
        kimseAcamadiMi = true;
        acilisYapanTurSayisi = 0;

        sonTasCekildiBekleniyor = false;
        sonTasCekildigiAndakiAtilanSayisi = -1;
        SonTasCekildigiZamanSifirla();
        desteBitisTetiklendi = false;

        if (!DuzOkeyAktifMi() && SkorPaneli101.Instance != null)
            SkorPaneli101.Instance.YeniElIslekSayaclariniSifirla();

        if (bitisPaneli != null)
            bitisPaneli.SetActive(false);
    }

    void SonTasCekildigiZamanSifirla()
    {
        sonTasCekildigiZaman = -1f;
    }

    public void AtilanTasiKontrolEt(int oyuncuIndex, Tile atilanTas)
    {
        if (DuzOkeyAktifMi()) return;
        if (atilanTas == null || IslemeYoneticisi.Instance == null || SkorPaneli101.Instance == null)
        {
            Debug.LogWarning($"[IslekKontrol SKIP] oyuncu={oyuncuIndex} tasNull={atilanTas == null} islemeNull={IslemeYoneticisi.Instance == null} skorNull={SkorPaneli101.Instance == null}");
            return;
        }

        if (IslemeYoneticisi.Instance != null)
            IslemeYoneticisi.Instance.SendMessage("MasadakiPerleriSenkronizeEt", UnityEngine.SendMessageOptions.DontRequireReceiver);

        int seriSayi = IslemeYoneticisi.Instance.UygunGruplariBul(atilanTas, PerTuru.Seri).Count;
        int ciftSayi = IslemeYoneticisi.Instance.UygunGruplariBul(atilanTas, PerTuru.Cift).Count;
        bool seriIslek = seriSayi > 0;
        bool ciftIslek = ciftSayi > 0;

        Debug.Log($"[IslekKontrol] oyuncu={oyuncuIndex} tas={atilanTas.name} seri={seriSayi} cift={ciftSayi}");

        if (seriIslek || ciftIslek)
        {
            SkorPaneli101.Instance.IslekTasCezasiEkle(oyuncuIndex, 1);
            if (oyuncuIndex >= 0 && oyuncuIndex < 4)
                elAtilanOkeyCezalari[oyuncuIndex] += RenkliKatlamasiz101Kurallari.OkeyCezasi;
            Debug.Log($"[ISLEK CEZA] Oyuncu {oyuncuIndex} +{RenkliKatlamasiz101Kurallari.OkeyCezasi} ceza aldi!");
        }
    }
    void TurAcmaTakibiniGuncelle()
    {
        if (DuzOkeyAktifMi() || GameRules.Instance == null) return;

        int aktifSira = GameRules.Instance.GetSira();
        if (aktifSira != takipEdilenSira)
        {
            takipEdilenSira = aktifSira;
            buTurAcmaYapanlar.Clear();
            oyuncuAcmaKaydedildiMi = GameRules.Instance.oyuncuActiMi;
        }

        if (GameRules.Instance.oyuncuActiMi && !oyuncuAcmaKaydedildiMi)
            AcmaKaydet(0);

        if (GameRules.Instance.masadakiPerler != null)
        {
            for (int i = GameRules.Instance.masadakiPerler.Count - 1; i >= 0; i--)
            {
                var grup = GameRules.Instance.masadakiPerler[i];
                if (grup != null && grup.acanOyuncuIndex >= 0 && grup.acanOyuncuIndex < 4)
                    AcmaKaydet(grup.acanOyuncuIndex);
            }
        }
    }
    bool EldenBitmeKosuluGecerliMi(int oyuncuIndex)
    {
        bool kimseOnceAcmedi = kimseAcamadiMi && acilisYapanTurSayisi <= 1;
        bool tekHamledeBitti = buTurAcmaYapanlar.Contains(oyuncuIndex);
        bool islekYapilmadi = oyuncuIndex < 0 || oyuncuIndex >= 4 || elAtilanOkeyCezalari[oyuncuIndex] == 0;
        return RenkliKatlamasiz101Kurallari.EldenBitmeGecerliMi(kimseOnceAcmedi, tekHamledeBitti, islekYapilmadi);
    }

    public void OyuncuTasAttiKontrol(int oyuncuIndex, Transform alan)
    {
        if (elBittiMi || !GameRules.oyunBasladi) return;

        TurAcmaTakibiniGuncelle();

        int kalanTas = EldekiAtilmamisTasSayisi(oyuncuIndex, alan);
        if (DuzOkeyAktifMi())
        {
            if (kalanTas == 0)
            {
                BitmeyiTetikle(oyuncuIndex, OyuncuAdiniGetir(oyuncuIndex, alan), BitmeTuru.NormalBitme);
                return;
            }

            bool ciftBitis = false;
            if (kalanTas == 14 && DuzOkey14TasGecerliMi(oyuncuIndex, alan, out ciftBitis))
            {
                duzOkeyCiftBitisi = ciftBitis;
                BitmeyiTetikle(oyuncuIndex, OyuncuAdiniGetir(oyuncuIndex, alan), BitmeTuru.NormalBitme);
                return;
            }

            SonTasAtildiKontrolEt();
            return;
        }

        if (kalanTas == 0)
        {
            bool turDonmedenBittiMi = kimseAcamadiMi && buTurAcmaYapanlar.Contains(oyuncuIndex) && acilisYapanTurSayisi <= 1;
            BitmeTuru tur = turDonmedenBittiMi ? BitmeTuru.EldenBitme : BitmeTuru.NormalBitme;

            bool okeyleMi = tur == BitmeTuru.EldenBitme && EldenOkeyleBitirildiMi(oyuncuIndex, alan, null);
            bool ciftleMi = tur != BitmeTuru.EldenBitme && OyuncuCiftleBitirdiMi(oyuncuIndex);
            BitmeyiTetikle(oyuncuIndex, OyuncuAdiniGetir(oyuncuIndex, alan), tur, null, okeyleMi, ciftleMi);
        }
    }

    bool OyuncuCiftleBitirdiMi(int oyuncuIndex)
    {
        if (oyuncuIndex < 0 || oyuncuIndex >= 4 || GameRules.Instance == null)
            return false;

        var bot = FindObjectsByType<BotAI>(FindObjectsInactive.Include);
        if (oyuncuIndex > 0)
        {
            foreach (var b in bot)
            {
                if (b == null || b.botAlan == null) continue;
                string ad = b.botAlan.name.ToLower();
                if ((oyuncuIndex == 1 && ad.Contains("sag")) ||
                    (oyuncuIndex == 2 && ad.Contains("karsi")) ||
                    (oyuncuIndex == 3 && ad.Contains("sol")))
                {
                    if (b.botCiftActiMi) return true;
                }
            }
        }

        if (GameRules.Instance.masadakiPerler != null)
        {
            bool oyuncuCiftGrubuVar = false;
            bool oyuncuSeriGrubuVar = false;
            foreach (var grup in GameRules.Instance.masadakiPerler)
            {
                if (grup == null || grup.acanOyuncuIndex != oyuncuIndex) continue;
                if (grup.tur == PerTuru.Cift) oyuncuCiftGrubuVar = true;
                else if (grup.tur == PerTuru.Seri) oyuncuSeriGrubuVar = true;
            }
            if (oyuncuCiftGrubuVar && !oyuncuSeriGrubuVar)
                return true;
        }

        return false;
    }

    bool EldenOkeyleBitirildiMi(int oyuncuIndex, Transform alan, Tile bitenTas)
    {
        if (bitenTas != null && TasOkeyMi(bitenTas))
            return true;

        if (oyuncuIndex == 0 && MasaYoneticisi.Instance != null)
        {
            foreach (var t in MasaYoneticisi.Instance.EldekiTaslariAl())
            {
                if (t != null && t.enabled && t.gameObject.activeInHierarchy && !t.atildi && TasOkeyMi(t))
                    return true;
            }
            return false;
        }

        if (alan != null)
        {
            foreach (var t in alan.GetComponentsInChildren<Tile>(true))
            {
                if (t != null && t.gameObject.activeInHierarchy && !t.atildi && TasOkeyMi(t))
                    return true;
            }
        }

        return false;
    }

    bool TasOkeyMi(Tile t)
    {
        if (t == null || t.sahteOkeyMi) return false;
        if (t.okeyMi) return true;
        var masa = MasaYoneticisi.Instance;
        return masa != null && masa.okeySayi > 0 && t.sayi == masa.okeySayi && t.renk == masa.okeyRenk;
    }

    bool DuzOkey14TasGecerliMi(int oyuncuIndex, Transform alan, out bool ciftBitisMi)
    {
        ciftBitisMi = false;
        var taslar = new List<Tile>();

        if (oyuncuIndex == 0)
        {
            if (MasaYoneticisi.Instance == null) return false;
            foreach (var t in MasaYoneticisi.Instance.EldekiTaslariAl())
            {
                if (t != null && t.enabled && t.gameObject.activeInHierarchy && !t.atildi)
                    taslar.Add(t);
            }
        }
        else
        {
            if (alan == null) return false;
            foreach (var t in alan.GetComponentsInChildren<Tile>(true))
            {
                if (t != null && t.gameObject.activeInHierarchy && !t.atildi)
                    taslar.Add(t);
            }
        }

        if (taslar.Count != 14) return false;

        int okeySayi = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.okeySayi : 0;
        int okeyRenk = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.okeyRenk : -1;

        if (CiftBolunebilirMi(taslar, okeySayi, okeyRenk))
        {
            ciftBitisMi = true;
            return true;
        }

        return PerBolunebilirMi(taslar, 0, okeySayi, okeyRenk);
    }

    bool CiftBolunebilirMi(List<Tile> taslar, int okeySayi, int okeyRenk)
    {
        if (taslar.Count % 2 != 0) return false;

        var kalan = new List<Tile>(taslar);
        return CiftEslesmeAra(kalan, okeySayi, okeyRenk);
    }

    bool CiftEslesmeAra(List<Tile> kalan, int okeySayi, int okeyRenk)
    {
        if (kalan.Count == 0) return true;

        Tile ilk = kalan[0];
        kalan.RemoveAt(0);

        for (int i = 0; i < kalan.Count; i++)
        {
            Tile ikinci = kalan[i];
            if (!IkiTasCiftMi(ilk, ikinci, okeySayi, okeyRenk)) continue;

            kalan.RemoveAt(i);
            if (CiftEslesmeAra(kalan, okeySayi, okeyRenk))
                return true;
            kalan.Insert(i, ikinci);
        }

        kalan.Insert(0, ilk);
        return false;
    }

    bool IkiTasCiftMi(Tile a, Tile b, int okeySayi, int okeyRenk)
    {
        if (a == null || b == null) return false;
        bool aOkey = !a.sahteOkeyMi && (a.okeyMi || (okeySayi > 0 && a.sayi == okeySayi && a.renk == okeyRenk));
        bool bOkey = !b.sahteOkeyMi && (b.okeyMi || (okeySayi > 0 && b.sayi == okeySayi && b.renk == okeyRenk));
        if (aOkey || bOkey) return true;
        return a.sayi == b.sayi && a.renk == b.renk;
    }

    bool PerBolunebilirMi(List<Tile> kalan, int grupSayisi, int okeySayi, int okeyRenk)
    {
        if (kalan.Count == 0) return grupSayisi >= 2;
        if (kalan.Count < 3) return false;

        int n = kalan.Count;
        int maskLimit = 1 << n;

        for (int mask = 1; mask < maskLimit; mask++)
        {
            if ((mask & 1) == 0) continue;

            int adet = 0;
            var grup = new List<Tile>();
            for (int i = 0; i < n; i++)
            {
                if ((mask & (1 << i)) != 0)
                {
                    adet++;
                    grup.Add(kalan[i]);
                }
            }

            if (adet < 3 || adet > 13) continue;
            if (!PerDogrulayici.SeriMi(grup, okeySayi, okeyRenk, out _)) continue;

            var sonrakiKalan = new List<Tile>(n - adet);
            for (int i = 0; i < n; i++)
            {
                if ((mask & (1 << i)) == 0)
                    sonrakiKalan.Add(kalan[i]);
            }

            if (PerBolunebilirMi(sonrakiKalan, grupSayisi + 1, okeySayi, okeyRenk))
                return true;
        }

        return false;
    }

    public void DuzOkeyBitisiniTetikle(
        int kazananIndex = 0,
        bool ciftBitisMi = false,
        bool gostergeBitisiMi = false,
        Tile bitenTas = null)
    {
        if (elBittiMi) return;
        duzOkeyCiftBitisi = ciftBitisMi;
        duzOkeyGostergeBitisi = gostergeBitisiMi;
        BitmeyiTetikle(kazananIndex, OyuncuAdiniGetir(kazananIndex, null), BitmeTuru.NormalBitme, bitenTas, false, false);
    }

    int AtilanTasSayisiniSay()
    {
        int toplam = 0;

        foreach (var alan in FindObjectsByType<AtmaAlani>(FindObjectsInactive.Include))
        {
            if (alan != null)
                toplam += alan.transform.childCount;
        }

        foreach (var tile in FindObjectsByType<Tile>(FindObjectsInactive.Include))
        {
            if (tile != null && tile.atildi && tile.GetComponentInParent<AtmaAlani>() == null)
                toplam++;
        }

        return toplam;
    }

    public void SonTasAtildiKontrolEt()
    {
        if (desteBitisTetiklendi || elBittiMi) return;

        var deste = DesteYeri.Instance != null ? DesteYeri.Instance : FindAnyObjectByType<DesteYeri>();
        if (deste == null || deste.kalanTasSayisi > 0) return;

        if (!sonTasCekildiBekleniyor)
        {
            sonTasCekildiBekleniyor = true;
            sonTasCekildigiAndakiAtilanSayisi = AtilanTasSayisiniSay();
            sonTasCekildigiZaman = Time.unscaledTime;
            return;
        }

        if (Time.unscaledTime - sonTasCekildigiZaman < 0.15f) return;
        if (AtilanTasSayisiniSay() <= sonTasCekildigiAndakiAtilanSayisi) return;

        foreach (var bot in FindObjectsByType<BotAI>(FindObjectsInactive.Include))
        {
            if (bot != null)
            {
                bot.CancelInvoke();
                bot.hamleYapiliyor = false;
            }
        }

        desteBitisTetiklendi = true;
        sonTasCekildiBekleniyor = false;
        BitmeyiTetikle(-1, "Deste", BitmeTuru.DesteBitti, null, false, false);
    }

    void DesteBittiMiKontrolEt()
    {
        if (desteBitisTetiklendi || elBittiMi) return;

        var deste = DesteYeri.Instance != null ? DesteYeri.Instance : FindAnyObjectByType<DesteYeri>();
        if (deste == null) return;

        if (deste.kalanTasSayisi <= 0 && !sonTasCekildiBekleniyor)
        {
            sonTasCekildiBekleniyor = true;
            sonTasCekildigiAndakiAtilanSayisi = AtilanTasSayisiniSay();
            SonTasCekildigiZamanSifirla();
            sonTasCekildigiZaman = Time.unscaledTime;
            return;
        }

        if (sonTasCekildiBekleniyor)
            SonTasAtildiKontrolEt();
    }

    int EldekiAtilmamisTasSayisi(int oyuncuIndex, Transform alan)
    {
        if (oyuncuIndex == 0 && MasaYoneticisi.Instance != null)
        {
            int sayi = 0;
            foreach (var t in MasaYoneticisi.Instance.EldekiTaslariAl())
            {
                if (t != null && t.enabled && t.gameObject.activeInHierarchy && !t.atildi)
                    sayi++;
            }
            return sayi;
        }

        if (alan == null) return 0;

        int botTasSayisi = 0;
        for (int i = 0; i < alan.childCount; i++)
        {
            var child = alan.GetChild(i);
            var tile = child.GetComponent<Tile>();
            if (tile != null)
            {
                if (!tile.atildi) botTasSayisi++;
            }
            else if (child.name.ToLower().Contains("tas"))
            {
                botTasSayisi++;
            }
        }
        return botTasSayisi;
    }

    int[] EldekiKalanTasPuanlariniHesapla()
    {
        int[] kalanPuanlar = new int[4];
        var alanlar = GameRules.Instance != null ? GameRules.Instance.istaKalar : null;

        for (int i = 0; i < 4; i++)
        {
            if (i == 0 && MasaYoneticisi.Instance != null)
            {
                foreach (var t in MasaYoneticisi.Instance.EldekiTaslariAl())
                {
                    if (t != null && t.enabled && t.gameObject.activeInHierarchy && !t.atildi)
                        kalanPuanlar[0] += Mathf.Max(0, t.sayi);
                }
                continue;
            }

            Transform alan = (alanlar != null && i < alanlar.Length) ? alanlar[i] : null;
            if (alan == null) continue;

            foreach (var t in alan.GetComponentsInChildren<Tile>(true))
            {
                if (t != null && t.gameObject.activeInHierarchy && !t.atildi)
                    kalanPuanlar[i] += Mathf.Max(0, t.sayi);
            }
        }

        return kalanPuanlar;
    }

    string OyuncuAdiniGetir(int oyuncuIndex, Transform alan)
    {
        if (oyuncuIndex == 0) return "Oyuncu (Sen)";
        if (alan != null && !string.IsNullOrEmpty(alan.name)) return alan.name;
        return oyuncuIndex switch
        {
            1 => "SagAlan",
            2 => "KarsiAlan",
            3 => "SolAlan",
            _ => $"Oyuncu {oyuncuIndex}"
        };
    }

    void BitmeyiTetikle(
        int oyuncuIndex,
        string oyuncuAdi,
        BitmeTuru tur,
        Tile bitenTas = null,
        bool okeyleBittiMi = false,
        bool ciftleBittiMi = false)
    {
        if (elBittiMi) return;

        elBittiMi = true;
        bitenOyuncuIndex = oyuncuIndex;
        bitenOyuncuAdi = oyuncuAdi;
        bitmeTuru = tur;
        sonBitmeOkeyleMi = okeyleBittiMi;
        sonBitmeCiftleMi = ciftleBittiMi;

        if (bitisPaneli != null)
            bitisPaneli.SetActive(false);

        string sebep = tur switch
        {
            BitmeTuru.EldenBitme => okeyleBittiMi
                ? $"{oyuncuAdi} ELDEN OKEYLE BİTİRDİ!"
                : $"{oyuncuAdi} ELDEN BİTİRDİ!",
            BitmeTuru.NormalBitme => $"{oyuncuAdi} elindeki son taşı atarak bitirdi!",
            BitmeTuru.DesteBitti => "Ortadaki deste bitti!",
            _ => "El tamamlandı!"
        };

        if (DuzOkeyAktifMi())
        {
            var dYon = DuzOkeyYoneticisi.Instance;

            if (tur == BitmeTuru.DesteBitti)
            {
                string desteOzeti = "Ortadaki deste bitti! (Kazanan: Yok)";

                if (OyunModuYonetici.Instance != null)
                    OyunModuYonetici.Instance.ElBittiVeMacTamamlandiMi();

                GameRules.oyunBasladi = false;
                Time.timeScale = 0f;

                if (bitisBilgiYazisi != null)
                    bitisBilgiYazisi.text = desteOzeti;

                if (ElBittiPaneli.Instance != null)
                    ElBittiPaneli.Instance.Goster(desteOzeti, 0);

                Debug.Log($"[DÜZ OKEY DESTE BİTTİ] {desteOzeti}");
                return;
            }

            int kazanan = oyuncuIndex >= 0 ? oyuncuIndex : 0;
            var eldekiTaslar = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.EldekiTaslariAl() : null;

            DuzOkeyBitisTipi tip = dYon.BitisTipiniBelirle(
                eldekiTaslar,
                bitenTas,
                duzOkeyCiftBitisi,
                duzOkeyGostergeBitisi
            );

            string ozet = dYon.BitisUygula(kazanan, tip);

            if (OyunModuYonetici.Instance != null)
                OyunModuYonetici.Instance.ElBittiVeMacTamamlandiMi();

            GameRules.oyunBasladi = false;
            Time.timeScale = 0f;

            if (bitisBilgiYazisi != null)
                bitisBilgiYazisi.text = ozet;

            if (ElBittiPaneli.Instance != null)
                ElBittiPaneli.Instance.Goster(ozet, -dYon.sonDusenPuan);

            Debug.Log($"[DÜZ OKEY BİTTİ] {ozet}");
            return;
        }

        string panelMetni = sebep;
        int[] netElPuanlari = null;
        if (SkorPaneli101.Instance != null)
        {
            int[] elKalanPuanlari = EldekiKalanTasPuanlariniHesapla();

            if (RenkliKatlamasiz101AktifMi())
            {
                int[] kaynakRenkler = Renkli101ElSonuRenkleriniAl();
                int[] oyuncuRenkleri = new int[4] { -1, -1, -1, -1 };
                if (kaynakRenkler != null)
                {
                    for (int i = 0; i < 4 && i < kaynakRenkler.Length; i++)
                        oyuncuRenkleri[i] = kaynakRenkler[i];
                }

                int aktifGostergeRengi = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.okeyRenk : -1;
                int elGostergeRengi = aktifGostergeRengi;

                var hesapGirdi = new HesapMakinesiGirdi
                {
                    oyuncuSayisi = 4,
                    bitirenOyuncu = oyuncuIndex,
                    elGostergeRengi = elGostergeRengi,
                    oyuncuRenkleri = oyuncuRenkleri,
                    kalanTasToplamlari = elKalanPuanlari,
                    eldeOkeyVar = EldekiOkeyDurumlariniHesapla(),
                    oyuncuActiMi = OyuncuAcmaDurumlariniHesapla(),
                    okeyAtarakBitti = okeyleBittiMi,
                    cifteBitti = ciftleBittiMi,
                    eldenBitti = tur == BitmeTuru.EldenBitme,
                    atilanOkeyCeza = (int[])elAtilanOkeyCezalari.Clone(),
                    yandanAcilisCeza = (int[])elYandanAcilisCezalari.Clone()
                };

                Debug.Log($"[HESAP MAKINESI GIRDI] Biten:{oyuncuIndex} | ElGosterge:{hesapGirdi.elGostergeRengi} | OyuncuRenkleri:{string.Join(",", hesapGirdi.oyuncuRenkleri)} | Acti:{string.Join(",", hesapGirdi.oyuncuActiMi)}");
                Debug.Log($"[GirdiKontrol] biten={hesapGirdi.bitirenOyuncu}, gosterge={hesapGirdi.elGostergeRengi}, renkler={string.Join(",", hesapGirdi.oyuncuRenkleri)}, kalan={string.Join(",", hesapGirdi.kalanTasToplamlari)}");
                var hesapSonuc = HesapMakinesi.ElHesapla(hesapGirdi);
                if (hesapSonuc != null)
                {
                    netElPuanlari = hesapSonuc.puanDegisimleri;
                    panelMetni = $"{sebep} | {hesapSonuc.ozet}";
                }
            }
            else
            {
                var sonuc = Okey101PuanKurallari.Hesapla(
                 tur, oyuncuIndex, okeyleBittiMi, ciftleBittiMi, elKalanPuanlari);

                netElPuanlari = sonuc.netPuanlar;
                if (netElPuanlari != null)
                {
                    for (int i = 0; i < netElPuanlari.Length && i < elAtilanOkeyCezalari.Length; i++)
                        netElPuanlari[i] += elAtilanOkeyCezalari[i];
                }
                panelMetni = sonuc.ozet;
            }

            if (netElPuanlari != null)
                SkorPaneli101.Instance.ElSkoruEkle(netElPuanlari, elSayaciniArtir: false);
        }

        if (ElBittiPaneli.Instance != null && netElPuanlari != null)
            ElBittiPaneli.Instance.SkorlariUygula(netElPuanlari, panelMetni);

        if (GameRules.Instance != null)
            GameRules.Instance.EliBitir(panelMetni);
        else if (ElBittiPaneli.Instance != null)
            ElBittiPaneli.Instance.Goster(panelMetni, netElPuanlari != null ? netElPuanlari[0] : 0);

        Debug.Log($"[EL BİTTİ] {sebep}");
    }
}