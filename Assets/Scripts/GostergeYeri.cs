using UnityEngine;
using TMPro;

public class GostergeYeri : MonoBehaviour
{
    public static GostergeYeri Instance;

    public int okeyNumara = 7;
    public int okeyRenk = 0;
    public int gostergeNumara;
    public int gostergeRenk;

    [Header("Ekrandaki Gosterge Rakami")]
    public TextMeshProUGUI gostergeYazi;
    public float yaziBoyutu = 64f;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        YaziReferansiniHazirla();
        YaziyiGuncelle();
    }

    void YaziReferansiniHazirla()
    {
        if (gostergeYazi == null)
        {
            gostergeYazi = GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (gostergeYazi == null)
        {
            GameObject yaziObj = new GameObject("GostergeYazi");
            yaziObj.transform.SetParent(transform, false);

            RectTransform rt = yaziObj.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(4, 4);
            rt.offsetMax = new Vector2(-4, -4);

            gostergeYazi = yaziObj.AddComponent<TextMeshProUGUI>();
            gostergeYazi.raycastTarget = false;
        }

        gostergeYazi.alignment = TextAlignmentOptions.Center;
        gostergeYazi.verticalAlignment = VerticalAlignmentOptions.Middle;
        gostergeYazi.fontStyle = FontStyles.Bold;
        gostergeYazi.enableWordWrapping = false;
        gostergeYazi.overflowMode = TextOverflowModes.Overflow;
        gostergeYazi.fontSize = yaziBoyutu;
    }

    public void GostergeBelirle(int num, int renk)
    {
        gostergeNumara = num;
        gostergeRenk = renk;
        okeyNumara = num % 13 + 1;
        okeyRenk = renk;
        YaziyiGuncelle();
    }

    public void YaziyiGuncelle()
    {
        YaziReferansiniHazirla();
        if (gostergeYazi == null) return;

        gostergeYazi.fontSize = yaziBoyutu;
        gostergeYazi.text = gostergeNumara > 0 ? gostergeNumara.ToString() : "";
        gostergeYazi.color = RenkKoduGetir(gostergeRenk);
    }

    Color RenkKoduGetir(int renk)
    {
        return renk switch
        {
            0 => new Color(0f, 0.4f, 1f),        // Mavi
            1 => new Color(0.9f, 0.05f, 0.05f), // Kırmızı
            2 => new Color(0.95f, 0.7f, 0f),    // Sarı
            3 => new Color(0.08f, 0.08f, 0.08f),// Siyah
            _ => Color.black
        };
    }

    public bool BuTasOkeyMi(int num, int renk)
    {
        return num == okeyNumara && renk == okeyRenk;
    }

    public bool BuTasOkeyMi(Tile tas)
    {
        if (tas == null) return false;
        return BuTasOkeyMi(tas.sayi, tas.renk);
    }
}