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

    [Header("Duz Okey Bitis Ayarlari")]
    public bool duzOkeyCiftBitisi = false;
    public bool duzOkeyGostergeBitisi = false;

    [Header("Ayarlar")]
    public bool otomatikPanelOlustur = false;
    public GameObject bitisPaneli;
    public TextMeshProUGUI bitisBilgiYazisi;

    private readonly HashSet<int> buTurAcmaYapanlar = new HashSet<int>();
    private int takipEdilenSira = -1;
    private bool oyuncuAcmaKaydedildiMi = false;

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

    public void YeniElBaslat()
    {
        elBittiMi = false;
        bitenOyuncuIndex = -1;
        bitenOyuncuAdi = "";
        bitmeTuru = BitmeTuru.Yok;
        duzOkeyCiftBitisi = false;
        duzOkeyGostergeBitisi = false;
        buTurAcmaYapanlar.Clear();
        takipEdilenSira = -1;
        oyuncuAcmaKaydedildiMi = false;

        sonTasCekildiBekleniyor = false;
        sonTasCekildigiAndakiAtilanSayisi = -1;
        sonTasCekigiZamanReset();
        desteBitisTetiklendi = false;

        if (!DuzOkeyAktifMi() && SkorPaneli101.Instance != null)
            SkorPaneli101.Instance.YeniElIslekSayaclariniSifirla();

        if (bitisPaneli != null)
            bitisPaneli.SetActive(false);
    }

    void sonTasCekigiZamanReset()
    {
        sonTasCekildigiZaman = -1f;
    }

    public void AtilanTasiKontrolEt(int oyuncuIndex, Tile atilanTas)
    {
        if (DuzOkeyAktifMi()) return;
        if (atilanTas == null || IslemeYoneticisi.Instance == null || SkorPaneli101.Instance == null)
            return;

        IslemeYoneticisi.Instance.MasadakiPerleriSenkronizeEt();

        bool seriIslek = IslemeYoneticisi.Instance.UygunGruplariBul(atilanTas, PerTuru.Seri).Count > 0;
        bool ciftIslek = IslemeYoneticisi.Instance.UygunGruplariBul(atilanTas, PerTuru.Cift).Count > 0;

        if (seriIslek || ciftIslek)
            SkorPaneli101.Instance.IslekTasCezasiEkle(oyuncuIndex, 1);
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
        {
            oyuncuAcmaKaydedildiMi = true;
            buTurAcmaYapanlar.Add(0);
        }

        if (GameRules.Instance.masadakiPerler != null)
        {
            for (int i = GameRules.Instance.masadakiPerler.Count - 1; i >= 0; i--)
            {
                var grup = GameRules.Instance.masadakiPerler[i];
                if (grup != null && grup.acanOyuncuIndex == aktifSira)
                    buTurAcmaYapanlar.Add(aktifSira);
            }
        }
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
            BitmeTuru tur = buTurAcmaYapanlar.Contains(oyuncuIndex)
                ? BitmeTuru.EldenBitme
                : BitmeTuru.NormalBitme;

            BitmeyiTetikle(oyuncuIndex, OyuncuAdiniGetir(oyuncuIndex, alan), tur);
        }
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
        BitmeyiTetikle(kazananIndex, OyuncuAdiniGetir(kazananIndex, null), BitmeTuru.NormalBitme, bitenTas);
    }

    int AtilanTasSayisiniSay()
    {
        int toplam = 0;

        foreach (var alan in FindObjectsOfType<AtmaAlani>(true))
        {
            if (alan != null)
                toplam += alan.transform.childCount;
        }

        foreach (var tile in FindObjectsOfType<Tile>(true))
        {
            if (tile != null && tile.atildi && tile.GetComponentInParent<AtmaAlani>() == null)
                toplam++;
        }

        return toplam;
    }

    public void SonTasAtildiKontrolEt()
    {
        if (desteBitisTetiklendi || elBittiMi) return;

        var deste = DesteYeri.Instance != null ? DesteYeri.Instance : FindObjectOfType<DesteYeri>();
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

        foreach (var bot in FindObjectsOfType<BotAI>(true))
        {
            if (bot != null)
            {
                bot.CancelInvoke();
                bot.hamleYapiliyor = false;
            }
        }

        desteBitisTetiklendi = true;
        sonTasCekildiBekleniyor = false;
        BitmeyiTetikle(-1, "Deste", BitmeTuru.DesteBitti);
    }

    void DesteBittiMiKontrolEt()
    {
        if (desteBitisTetiklendi || elBittiMi) return;

        var deste = DesteYeri.Instance != null ? DesteYeri.Instance : FindObjectOfType<DesteYeri>();
        if (deste == null) return;

        if (deste.kalanTasSayisi <= 0 && !sonTasCekildiBekleniyor)
        {
            sonTasCekildiBekleniyor = true;
            sonTasCekildigiAndakiAtilanSayisi = AtilanTasSayisiniSay();
            sonTasCekigiZamanReset();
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

    int[] AcmaDurumunaGoreKalanPuanHazirla(int[] elKalanPuanlari)
    {
        int[] sonuc = new int[4];
        for (int i = 0; i < 4; i++)
            sonuc[i] = elKalanPuanlari != null && i < elKalanPuanlari.Length ? Mathf.Max(0, elKalanPuanlari[i]) : 0;

        bool kimseAcamadiMi = true;
        if (GameRules.Instance != null)
        {
            if (GameRules.Instance.oyuncuActiMi)
                kimseAcamadiMi = false;

            if (GameRules.Instance.masadakiPerler != null)
            {
                for (int i = 0; i < GameRules.Instance.masadakiPerler.Count; i++)
                {
                    var grup = GameRules.Instance.masadakiPerler[i];
                    if (grup != null && grup.acanOyuncuIndex >= 0 && grup.acanOyuncuIndex <= 3)
                    {
                        kimseAcamadiMi = false;
                        break;
                    }
                }
            }
        }

        if (kimseAcamadiMi)
        {
            for (int i = 0; i < 4; i++)
                if (sonuc[i] == 0) sonuc[i] = 1;
        }

        return sonuc;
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

    void BitmeyiTetikle(int oyuncuIndex, string oyuncuAdi, BitmeTuru tur, Tile bitenTas = null)
    {
        if (elBittiMi) return;

        elBittiMi = true;
        bitenOyuncuIndex = oyuncuIndex;
        bitenOyuncuAdi = oyuncuAdi;
        bitmeTuru = tur;

        if (bitisPaneli != null)
            bitisPaneli.SetActive(false);

        string sebep = tur switch
        {
            BitmeTuru.EldenBitme => $"{oyuncuAdi} ELDEN BİTİRDİ!",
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
            int[] elKalanPuanlari = AcmaDurumunaGoreKalanPuanHazirla(EldekiKalanTasPuanlariniHesapla());
            bool desteBitti = tur == BitmeTuru.DesteBitti || oyuncuIndex < 0;
            bool elOkey = !desteBitti && tur == BitmeTuru.EldenBitme;
            bool ciftle = !desteBitti && CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftler != null && CiftAcici.Instance.acilanCiftler.Count > 0;
            int hesapKazanan = desteBitti ? -1 : oyuncuIndex;

            panelMetni = SkorPaneli101.Instance.HesaplaVeMetinOlustur(
                hesapKazanan, elOkey, ciftle, elKalanPuanlari, out netElPuanlari);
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