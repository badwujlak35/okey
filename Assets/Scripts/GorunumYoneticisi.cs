using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GorunumYoneticisi : MonoBehaviour
{
    Image masaImage;
    GameObject panel;
    int masaIndex, istakaIndex;
    Dictionary<string, Sprite> onbellek = new Dictionary<string, Sprite>();
    Sprite masaOrijinal;

    Color[] masaRenkleri = {
        new Color(0.05f, 0.15f, 0.40f),
        new Color(0.03f, 0.32f, 0.14f),
        new Color(0.42f, 0.06f, 0.12f),
        new Color(0.30f, 0.10f, 0.45f),
        new Color(0.16f, 0.16f, 0.18f)
    };
    string[] masaAdlari = { "Lacivert", "Yesil", "Bordo", "Mor", "Antrasit" };

    // IstakaOrtusuAyarlayici ile ayni sira: 0 Yesil, 1 Mavi, 2 Ahsap, 3 Bordo, 4 Mor
    Color[] istakaRenkleri = {
        new Color(0.03f, 0.35f, 0.20f),
        new Color(0.05f, 0.22f, 0.55f),
        new Color(0.45f, 0.26f, 0.12f),
        new Color(0.45f, 0.07f, 0.14f),
        new Color(0.32f, 0.12f, 0.48f)
    };
    string[] istakaAdlari = { "Yesil", "Mavi", "Ahsap", "Bordo", "Mor" };

    void Start()
    {
        var masa = GameObject.Find("MasaZemini");
        if (masa != null)
        {
            masaImage = masa.GetComponent<Image>();
            if (masaImage != null) masaOrijinal = masaImage.sprite;
        }

        masaIndex = PlayerPrefs.GetInt("MasaRenk", 0);
        istakaIndex = PlayerPrefs.GetInt("SeciliIstaka", 0);
        if (masaIndex > 0) MasaUygula(masaIndex);

        ButonYap("Btn_Masa", "MASA", new Vector2(0, 0), new Vector2(115, 95),
            () => PanelAc("Masa Rengi", masaRenkleri, masaAdlari, masaIndex, MasaUygula));
        ButonYap("Btn_Istaka", "ISTAKA", new Vector2(1, 0), new Vector2(-115, 95),
            () => PanelAc("Istaka Rengi", istakaRenkleri, istakaAdlari,
                          PlayerPrefs.GetInt("SeciliIstaka", 0), IstakaUygula));
    }

    void MasaUygula(int i)
    {
        masaIndex = i;
        PlayerPrefs.SetInt("MasaRenk", i);
        if (masaImage == null) return;
        masaImage.color = Color.white;
        masaImage.sprite = i == 0 ? masaOrijinal
            : RenkliHali(masaOrijinal, masaRenkleri[i], "masa" + i);
    }

    void IstakaUygula(int i)
    {
        istakaIndex = i;
        var ayarlayici = FindAnyObjectByType<IstakaOrtusuAyarlayici>();
        if (ayarlayici != null) ayarlayici.IstakaDegistir(i);
    }

    Sprite RenkliHali(Sprite orijinal, Color hedef, string anahtar)
    {
        if (onbellek.ContainsKey(anahtar)) return onbellek[anahtar];
        try
        {
            var doku = orijinal.texture;
            var pikseller = doku.GetPixels();
            for (int p = 0; p < pikseller.Length; p++)
            {
                Color c = pikseller[p];
                if (!(c.b > c.r + 0.04f && c.b >= c.g)) continue;
                float parlaklik = Mathf.Max(c.r, c.g, c.b) / 0.35f;
                pikseller[p] = new Color(
                    Mathf.Clamp01(hedef.r * parlaklik),
                    Mathf.Clamp01(hedef.g * parlaklik),
                    Mathf.Clamp01(hedef.b * parlaklik), c.a);
            }
            var yeni = new Texture2D(doku.width, doku.height);
            yeni.SetPixels(pikseller);
            yeni.Apply();
            var sprite = Sprite.Create(yeni, orijinal.rect, new Vector2(0.5f, 0.5f),
                orijinal.pixelsPerUnit);
            onbellek[anahtar] = sprite;
            return sprite;
        }
        catch
        {
            Debug.LogWarning("Masa dokusu okunamiyor, Read/Write acilmali");
            return orijinal;
        }
    }

    void PanelAc(string baslik, Color[] renkler, string[] adlar, int secili,
                 System.Action<int> uygula)
    {
        PanelKapat();
        var canvas = GameObject.Find("Canvas").transform;

        panel = new GameObject("RenkPaneli", typeof(RectTransform), typeof(Image), typeof(Button));
        panel.transform.SetParent(canvas, false);
        var prt = panel.GetComponent<RectTransform>();
        prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one;
        prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0, 0, 0, 0.55f);
        panel.GetComponent<Button>().onClick.AddListener(PanelKapat);

        var kutu = new GameObject("Kutu", typeof(RectTransform), typeof(Image));
        kutu.transform.SetParent(panel.transform, false);
        var krt = kutu.GetComponent<RectTransform>();
        krt.sizeDelta = new Vector2(950, 380);
        kutu.GetComponent<Image>().color = new Color(0.04f, 0.10f, 0.25f, 0.97f);

        YaziYap(kutu.transform, baslik, new Vector2(0, 130), 44);

        for (int i = 0; i < renkler.Length; i++)
        {
            int secim = i;
            var yuvarlak = new GameObject("Renk" + i,
                typeof(RectTransform), typeof(Image), typeof(Button));
            yuvarlak.transform.SetParent(kutu.transform, false);
            var yrt = yuvarlak.GetComponent<RectTransform>();
            yrt.sizeDelta = new Vector2(130, 130);
            yrt.anchoredPosition = new Vector2(-340 + i * 170, 10);
            yuvarlak.GetComponent<Image>().sprite = YuvarlakSprite(renkler[i],
                i == secili ? Color.white : new Color(0.85f, 0.65f, 0.2f));
            yuvarlak.GetComponent<Button>().onClick.AddListener(() =>
            {
                uygula(secim);
                PanelAc(baslik, renkler, adlar, secim, uygula);
            });
            YaziYap(kutu.transform, adlar[i], new Vector2(-340 + i * 170, -95), 30);
        }

        YaziYap(kutu.transform, "Kapatmak icin disari tikla", new Vector2(0, -155), 26);
    }

    void PanelKapat()
    {
        if (panel != null) Destroy(panel);
        panel = null;
    }

    void YaziYap(Transform ebeveyn, string yazi, Vector2 pozisyon, int boyut)
    {
        var obj = new GameObject("Yazi", typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(ebeveyn, false);
        var rt = obj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(600, 70);
        rt.anchoredPosition = pozisyon;
        var txt = obj.GetComponent<Text>();
        txt.text = yazi;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.fontSize = boyut;
        txt.fontStyle = FontStyle.Bold;
        txt.color = Color.white;
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (txt.font == null) txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
    }

    void ButonYap(string ad, string yazi, Vector2 anchor, Vector2 pozisyon,
                  UnityEngine.Events.UnityAction tiklama)
    {
        var canvas = GameObject.Find("Canvas").transform;
        var obj = new GameObject(ad, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(canvas, false);
        var rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchor; rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(140, 140);
        rt.anchoredPosition = pozisyon;
        obj.GetComponent<Image>().sprite = YuvarlakSprite(
            new Color(0.05f, 0.15f, 0.35f), new Color(0.85f, 0.65f, 0.2f));
        obj.GetComponent<Button>().onClick.AddListener(tiklama);
        YaziYap(obj.transform, yazi, Vector2.zero, 30);
    }

    Sprite YuvarlakSprite(Color ic, Color halka)
    {
        int boyut = 256;
        var doku = new Texture2D(boyut, boyut);
        Vector2 merkez = new Vector2(boyut / 2f, boyut / 2f);
        for (int x = 0; x < boyut; x++)
            for (int y = 0; y < boyut; y++)
            {
                float mesafe = Vector2.Distance(new Vector2(x, y), merkez);
                if (mesafe > boyut / 2f) doku.SetPixel(x, y, Color.clear);
                else if (mesafe > boyut / 2f - 14) doku.SetPixel(x, y, halka);
                else doku.SetPixel(x, y, ic);
            }
        doku.Apply();
        return Sprite.Create(doku, new Rect(0, 0, boyut, boyut), new Vector2(0.5f, 0.5f));
    }
}