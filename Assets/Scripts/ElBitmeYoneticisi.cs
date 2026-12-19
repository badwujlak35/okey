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

    [Header("Ayarlar")]
    public bool otomatikPanelOlustur = false;
    public GameObject bitisPaneli;
    public TextMeshProUGUI bitisBilgiYazisi;

    private readonly HashSet<int> buTurAcmaYapanlar = new HashSet<int>();
    private int takipEdilenSira = -1;
    private bool oyuncuAcmaKaydedildiMi = false;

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

    public void YeniElBaslat()
    {
        elBittiMi = false;
        bitenOyuncuIndex = -1;
        bitenOyuncuAdi = "";
        bitmeTuru = BitmeTuru.Yok;
        buTurAcmaYapanlar.Clear();
        takipEdilenSira = -1;
        oyuncuAcmaKaydedildiMi = false;

        if (SkorPaneli101.Instance != null)
            SkorPaneli101.Instance.YeniElIslekSayaclariniSifirla();

        if (bitisPaneli != null)
            bitisPaneli.SetActive(false);
    }

    public void AtilanTasiKontrolEt(int oyuncuIndex, Tile atilanTas)
    {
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
        if (GameRules.Instance == null) return;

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
        if (kalanTas == 0)
        {
            BitmeyiTetikle(
                oyuncuIndex,
                OyuncuAdiniGetir(oyuncuIndex, alan),
                buTurAcmaYapanlar.Contains(oyuncuIndex) ? BitmeTuru.EldenBitme : BitmeTuru.NormalBitme
            );
        }
    }

    void DesteBittiMiKontrolEt()
    {
        var deste = DesteYeri.Instance != null ? DesteYeri.Instance : FindObjectOfType<DesteYeri>();
        if (deste == null) return;

        Transform alan = deste.desteAlan != null ? deste.desteAlan : deste.transform;
        if (alan == null) return;

        int kalanDesteTasi = 0;
        for (int i = 0; i < alan.childCount; i++)
        {
            if (alan.GetChild(i).name == "DesteTasi")
                kalanDesteTasi++;
        }

        if (kalanDesteTasi == 0 && GameRules.Instance != null && !GameRules.Instance.oyuncuTasCekti)
        {
            var botlar = FindObjectsOfType<BotAI>(true);
            foreach (var b in botlar)
            {
                if (b != null && b.hamleYapiliyor) return;
            }

            BitmeyiTetikle(-1, "Deste", BitmeTuru.DesteBitti);
        }
    }

    int EldekiAtilmamisTasSayisi(int oyuncuIndex, Transform alan)
    {
        if (oyuncuIndex == 0 && MasaYoneticisi.Instance != null)
        {
            int sayi = 0;
            foreach (var t in MasaYoneticisi.Instance.EldekiTaslariAl())
            {
                if (t != null && t.enabled && !t.atildi)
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

    void BitmeyiTetikle(int oyuncuIndex, string oyuncuAdi, BitmeTuru tur)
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

        string panelMetni = sebep;
        if (SkorPaneli101.Instance != null)
            panelMetni = SkorPaneli101.Instance.HesaplaVeMetinOlustur(sebep, oyuncuIndex, tur);

        if (GameRules.Instance != null)
            GameRules.Instance.EliBitir(panelMetni);
        else if (ElBittiPaneli.Instance != null)
            ElBittiPaneli.Instance.Goster(panelMetni);

        Debug.Log($"[EL BİTTİ] {sebep}");
    }
}