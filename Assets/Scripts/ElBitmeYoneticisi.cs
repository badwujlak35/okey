using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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
    public bool otomatikPanelOlustur = true;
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

        if (bitisPaneli != null)
            bitisPaneli.SetActive(false);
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
                {
                    buTurAcmaYapanlar.Add(aktifSira);
                }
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
            var botlar = FindObjectsOfType<BotAI>();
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

        GameRules.oyunBasladi = false;

        var botlar = FindObjectsOfType<BotAI>();
        foreach (var b in botlar)
        {
            if (b == null) continue;
            b.CancelInvoke();
            b.hamleYapiliyor = false;
        }

        string mesaj = tur switch
        {
            BitmeTuru.EldenBitme => $"[EL BİTTİ] {oyuncuAdi} ELDEN BİTİRDİ!",
            BitmeTuru.NormalBitme => $"[EL BİTTİ] {oyuncuAdi} elindeki son taşı atarak bitirdi!",
            BitmeTuru.DesteBitti => "[EL BİTTİ] Ortadaki deste bitti!",
            _ => "[EL BİTTİ]"
        };

        Debug.Log(mesaj);
        BitisPaneliniGoster(mesaj);
    }

    void BitisPaneliniGoster(string mesaj)
    {
        if (bitisPaneli == null && otomatikPanelOlustur)
        {
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas != null)
            {
                bitisPaneli = new GameObject("ElBitisPaneli", typeof(RectTransform), typeof(Image));
                bitisPaneli.transform.SetParent(canvas.transform, false);
                var panelRt = bitisPaneli.GetComponent<RectTransform>();
                panelRt.anchorMin = new Vector2(0.5f, 0.5f);
                panelRt.anchorMax = new Vector2(0.5f, 0.5f);
                panelRt.pivot = new Vector2(0.5f, 0.5f);
                panelRt.sizeDelta = new Vector2(560f, 220f);
                panelRt.anchoredPosition = Vector2.zero;

                var img = bitisPaneli.GetComponent<Image>();
                img.color = new Color(0.05f, 0.09f, 0.18f, 0.95f);

                var yaziObj = new GameObject("BitisBilgiYazisi", typeof(RectTransform), typeof(TextMeshProUGUI));
                yaziObj.transform.SetParent(bitisPaneli.transform, false);
                var yaziRt = yaziObj.GetComponent<RectTransform>();
                yaziRt.anchorMin = Vector2.zero;
                yaziRt.anchorMax = Vector2.one;
                yaziRt.offsetMin = new Vector2(24f, 24f);
                yaziRt.offsetMax = new Vector2(-24f, -24f);

                bitisBilgiYazisi = yaziObj.GetComponent<TextMeshProUGUI>();
                bitisBilgiYazisi.alignment = TextAlignmentOptions.Center;
                bitisBilgiYazisi.verticalAlignment = VerticalAlignmentOptions.Middle;
                bitisBilgiYazisi.fontSize = 30f;
                bitisBilgiYazisi.color = Color.white;
            }
        }

        if (bitisBilgiYazisi != null)
            bitisBilgiYazisi.text = mesaj;

        if (bitisPaneli != null)
        {
            bitisPaneli.SetActive(true);
            bitisPaneli.transform.SetAsLastSibling();
        }
    }
}