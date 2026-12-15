using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class OkeyButonStili : MonoBehaviour
{
    [Header("6 Buton - İsimleri Aynı Kalsın")]
    public string[] butonIsimleri = new string[]
    {
        "Btn_SeriAc",
        "Btn_CiftAc",
        "Btn_SeriIsle",
        "Btn_CiftIsle",
        "Btn_SeriDiz",
        "Btn_CiftDiz"
    };

    [Header("Renkler - Gerçek Okey Masası")]
    public Color cuhaYesili = new Color32(22, 90, 55, 255);
    public Color altinRengi = new Color32(212, 175, 55, 255);
    public Color yaziRengi = new Color32(255, 248, 220, 255);

    void Start()
    {
        ButonlariStille();
    }

    void ButonlariStille()
    {
        foreach (var isim in butonIsimleri)
        {
            var btnObj = GameObject.Find(isim);
            if (btnObj == null) btnObj = IsmeGoreBul(isim);
            if (btnObj == null) continue;

            var btn = btnObj.GetComponent<Button>();
            var img = btnObj.GetComponent<Image>();
            if (btn == null || img == null) continue;

            img.color = cuhaYesili;
            img.type = Image.Type.Sliced;

            var outline = btnObj.GetComponent<Outline>();
            if (outline == null) outline = btnObj.AddComponent<Outline>();
            outline.effectColor = altinRengi;
            outline.effectDistance = new Vector2(3.5f, 3.5f);
            outline.useGraphicAlpha = false;

            var shadow = btnObj.GetComponent<Shadow>();
            if (shadow == null) shadow = btnObj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
            shadow.effectDistance = new Vector2(3f, -3f);
            shadow.useGraphicAlpha = true;

            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.9f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.1f;
            btn.colors = colors;

            // YAZI - Bir tık küçültüldü
            var tmp = btnObj.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null)
            {
                tmp.color = yaziRengi;
                tmp.fontStyle = FontStyles.Bold;
                tmp.fontSize = 27; // 34 idi, şimdi 27
                tmp.enableAutoSizing = false;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.text = tmp.text.ToUpper();

                var txtShadow = tmp.GetComponent<Shadow>();
                if (txtShadow == null) txtShadow = tmp.gameObject.AddComponent<Shadow>();
                txtShadow.effectColor = new Color(0f, 0f, 0f, 0.7f);
                txtShadow.effectDistance = new Vector2(1.5f, -1.5f);
            }

            var eskiYazi = btnObj.GetComponentInChildren<Text>();
            if (eskiYazi != null)
            {
                eskiYazi.color = yaziRengi;
                eskiYazi.fontStyle = FontStyle.Bold;
                eskiYazi.fontSize = 27;
                eskiYazi.alignment = TextAnchor.MiddleCenter;
                eskiYazi.text = eskiYazi.text.ToUpper();
                eskiYazi.resizeTextForBestFit = false;
            }

            // BUTON BOYUTU - Bir tık küçültüldü
            var rt = btnObj.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.sizeDelta = new Vector2(205f, 62f); // 250x78 idi, şimdi 205x62
            }
        }
    }

    GameObject IsmeGoreBul(string isim)
    {
        var butonlar = FindObjectsOfType<Button>();
        foreach (var b in butonlar)
        {
            if (b == null) continue;
            string ad = b.gameObject.name;
            if (isim.Contains("SeriAc") && (ad.Contains("SeriAc") || ad.Contains("Seri Aç"))) return b.gameObject;
            if (isim.Contains("CiftAc") && (ad.Contains("CiftAc") || ad.Contains("Çift Aç"))) return b.gameObject;
            if (isim.Contains("SeriIsle") && (ad.Contains("SeriIsle") || ad.Contains("Seri İşle"))) return b.gameObject;
            if (isim.Contains("CiftIsle") && (ad.Contains("CiftIsle") || ad.Contains("Çift İşle"))) return b.gameObject;
            if (isim.Contains("SeriDiz") && (ad.Contains("SeriDiz") || ad.Contains("Seri Diz"))) return b.gameObject;
            if (isim.Contains("CiftDiz") && (ad.Contains("CiftDiz") || ad.Contains("Çift Diz"))) return b.gameObject;
        }
        return null;
    }
}