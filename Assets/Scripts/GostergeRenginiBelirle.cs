using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GostergeRenginiBelirle : MonoBehaviour
{
    public static GostergeRenginiBelirle Instance { get; private set; }

    [Header("Kapsayici (Renkli 101 disinda gizlenir)")]
    public GameObject butonKapsayici;

    [Header("0: Sen, 1: Sag, 2: Karsi, 3: Sol")]
    public Button[] oyuncuButonlari = new Button[4];
    public TextMeshProUGUI[] oyuncuButonYazilari = new TextMeshProUGUI[4];

    [Header("Renk Paleti (0:Kirmizi, 1:Mavi, 2:Siyah, 3:Sari)")]
    public Color[] renkPaleti = new Color[4]
    {
        new Color(0.85f, 0.22f, 0.22f, 1f), // 0: Kirmizi
        new Color(0.20f, 0.48f, 0.90f, 1f), // 1: Mavi
        new Color(0.18f, 0.20f, 0.24f, 1f), // 2: Siyah
        new Color(0.95f, 0.75f, 0.15f, 1f)  // 3: Sari
    };

    public string[] renkAdlari = new string[4] { "KIRMIZI", "MAVI", "SIYAH", "SARI" };
    public Color bosRenk = new Color(0.35f, 0.35f, 0.35f, 0.85f);

    // -1: atanmamis, 0..3: renk indeksi
    public int[] oyuncuRenkleri = new int[4] { -1, -1, -1, -1 };

    private int sonIslenenGostergeRenk = -1;
    private int sonIslenenBaslayan = -1;
    private int sonIslenenAtamaSayisi = -1;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        ButonKonumlariniUygula();
        KayittanYukle();
        ButonlariGuncelle();
    }

    void OnEnable()
    {
        OturumSkorVeRenkYonetici.OnDegisti += OturumDegistiSenkronu;
    }

    void OnDisable()
    {
        OturumSkorVeRenkYonetici.OnDegisti -= OturumDegistiSenkronu;
    }

    private void OturumDegistiSenkronu()
    {
        if (OturumBosMu())
        {
            for (int i = 0; i < 4; i++)
                oyuncuRenkleri[i] = -1;

            OnbellekSifirla();
            ButonlariGuncelle();
        }
    }

    private bool OturumBosMu()
    {
        for (int i = 0; i < 4; i++)
        {
            if (OturumSkorVeRenkYonetici.OyuncuRenkleri[i] >= 0)
                return false;
        }
        return true;
    }

    private void OnbellekSifirla()
    {
        sonIslenenGostergeRenk = -1;
        sonIslenenBaslayan = -1;
        sonIslenenAtamaSayisi = -1;
    }

    [ContextMenu("Buton Konumlarini Uygula")]
    public void ButonKonumlariniUygula()
    {
        Vector2[] pozisyonlar =
        {
            new Vector2(-450f, -200f), // Sen
            new Vector2(1050f, 200f),   // Sag
            new Vector2(0f, 500f),      // Karsi
            new Vector2(-1050f, 200f)   // Sol
        };

        for (int i = 0; i < oyuncuButonlari.Length; i++)
        {
            if (oyuncuButonlari[i] == null) continue;
            RectTransform rt = oyuncuButonlari[i].GetComponent<RectTransform>();
            if (rt == null) continue;
            rt.anchoredPosition = pozisyonlar[i];
            rt.sizeDelta = new Vector2(160f, 60f);
        }
    }

    public void GorunurluguAyarla(bool renkli101Aktif)
    {
        if (butonKapsayici != null)
            butonKapsayici.SetActive(renkli101Aktif);
    }

    public void YeniMaciSifirla()
    {
        for (int i = 0; i < 4; i++)
        {
            oyuncuRenkleri[i] = -1;
            OturumSkorVeRenkYonetici.OyuncuRenkleri[i] = -1;
        }

        OnbellekSifirla();
        ButonlariGuncelle();
    }

    public void GostergeRengiGeldi(int gostergeRenk, int baslayan22TasOyuncuIdx = -1)
    {
        if (gostergeRenk < 0 || gostergeRenk >= renkPaleti.Length) return;

        // Disaridan renk dizisi sifirlandiysa eski onbellegi gecersiz kil
        if (OturumBosMu() && AtanmisOyuncuSayisi() > 0)
        {
            for (int i = 0; i < 4; i++)
                oyuncuRenkleri[i] = -1;
            OnbellekSifirla();
        }

        int mevcutAtamaSayisi = AtanmisOyuncuSayisi();

        // Ayni elde cift tetiklenme olursa tekrar isleme
        if (gostergeRenk == sonIslenenGostergeRenk &&
            baslayan22TasOyuncuIdx == sonIslenenBaslayan &&
            mevcutAtamaSayisi == sonIslenenAtamaSayisi)
        {
            ButonlariGuncelle();
            return;
        }

        sonIslenenGostergeRenk = gostergeRenk;
        sonIslenenBaslayan = baslayan22TasOyuncuIdx;
        sonIslenenAtamaSayisi = mevcutAtamaSayisi;

        // Bu renk zaten bir oyuncuya atanmissa kimseye yeni renk verilmez.
        for (int i = 0; i < 4; i++)
        {
            if (oyuncuRenkleri[i] == gostergeRenk)
            {
                ButonlariGuncelle();
                return;
            }
        }

        // Tum 4 oyuncu zaten renk aldiysa dokunma.
        if (mevcutAtamaSayisi >= 4)
        {
            ButonlariGuncelle();
            return;
        }

        // Oncelik 22 tasla baslayan oyuncuda; bos degilse ilk bos koltuga ver.
        int hedef = (baslayan22TasOyuncuIdx >= 0 && baslayan22TasOyuncuIdx < 4 && oyuncuRenkleri[baslayan22TasOyuncuIdx] < 0)
            ? baslayan22TasOyuncuIdx
            : Array.FindIndex(oyuncuRenkleri, r => r < 0);

        if (hedef >= 0)
        {
            oyuncuRenkleri[hedef] = gostergeRenk;
            KaydaYaz();
            Debug.Log($"[RenkAtama] Koltuk={hedef} Renk={renkAdlari[gostergeRenk]} Dizi={string.Join(",", oyuncuRenkleri)}");
        }

        ButonlariGuncelle();
    }

    private int AtanmisOyuncuSayisi()
    {
        int adet = 0;
        for (int i = 0; i < 4; i++)
            if (oyuncuRenkleri[i] >= 0) adet++;
        return adet;
    }

    private void KaydaYaz()
    {
        for (int i = 0; i < 4; i++)
            OturumSkorVeRenkYonetici.OyuncuRenkleri[i] = oyuncuRenkleri[i];
    }

    private void KayittanYukle()
    {
        for (int i = 0; i < 4; i++)
            oyuncuRenkleri[i] = OturumSkorVeRenkYonetici.OyuncuRenkleri[i];
    }

    public void ButonlariGuncelle()
    {
        for (int i = 0; i < oyuncuButonlari.Length; i++)
        {
            Button btn = oyuncuButonlari[i];
            if (btn == null) continue;

            int renkIdx = (i < oyuncuRenkleri.Length) ? oyuncuRenkleri[i] : -1;
            bool atanmis = renkIdx >= 0 && renkIdx < renkPaleti.Length;
            Color hedefRenk = atanmis ? renkPaleti[renkIdx] : bosRenk;

            // Button transition tint'inin eski rengi ezmesini engelle
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = Color.white;
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(1f, 1f, 1f, 0.75f);
            btn.colors = cb;

            if (btn.targetGraphic != null)
                btn.targetGraphic.color = hedefRenk;

            if (oyuncuButonYazilari != null && i < oyuncuButonYazilari.Length && oyuncuButonYazilari[i] != null)
                oyuncuButonYazilari[i].text = atanmis ? renkAdlari[renkIdx] : "RENK";
        }
    }
}