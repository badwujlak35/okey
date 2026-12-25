using UnityEngine;
using UnityEngine.UI;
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

    private Image zeminImage;
    private static Sprite uretilenZeminSprite;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        ZeminiHazirla();
        YaziReferansiniHazirla();
        YaziyiGuncelle();
    }

    void ZeminiHazirla()
    {
        zeminImage = GetComponent<Image>();
        if (zeminImage == null) zeminImage = gameObject.AddComponent<Image>();
        zeminImage.sprite = ZeminSpriteAl();
        zeminImage.type = Image.Type.Simple;
        zeminImage.preserveAspect = true;
        zeminImage.color = Color.white;
        zeminImage.raycastTarget = false;

        var shadow = GetComponent<Shadow>();
        if (shadow == null) shadow = gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
        shadow.effectDistance = new Vector2(4f, -5f);

        // Eski çiçek kaldıysa gizle
        Transform cicek = transform.Find("GostergeCicek");
        if (cicek != null) cicek.gameObject.SetActive(false);
    }

    Sprite ZeminSpriteAl()
    {
        if (uretilenZeminSprite != null) return uretilenZeminSprite;

        int w = 110, h = 140;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color koyuAltin = new Color(0.62f, 0.42f, 0.08f, 1f);
        Color altin = new Color(0.85f, 0.65f, 0.20f, 1f);
        Color acikAltin = new Color(0.98f, 0.85f, 0.45f, 1f);
        Color krem = new Color(0.98f, 0.95f, 0.87f, 1f);

        float cornerRadius = 15f;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x - (w - 1) * 0.5f) - (w * 0.5f - cornerRadius));
                float dy = Mathf.Max(0f, Mathf.Abs(y - (h - 1) * 0.5f) - (h * 0.5f - cornerRadius));
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                if (dist > cornerRadius + 1f) { tex.SetPixel(x, y, Color.clear); continue; }

                float alpha = Mathf.Clamp01(cornerRadius + 1f - dist);
                float minEdge = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                float kenar = Mathf.Min(minEdge, cornerRadius - dist + 7f);

                Color c;
                if (kenar < 3f) c = koyuAltin;
                else if (kenar < 8f) c = altin;
                else if (kenar < 10f) c = acikAltin;
                else if (kenar >= 14f && kenar < 16f) c = altin;
                else
                {
                    float shade = Mathf.Lerp(0.96f, 1.02f, (float)y / h);
                    c = new Color(Mathf.Clamp01(krem.r * shade), Mathf.Clamp01(krem.g * shade), Mathf.Clamp01(krem.b * shade), 1f);
                }
                c.a = alpha;
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        uretilenZeminSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        return uretilenZeminSprite;
    }

    void YaziReferansiniHazirla()
    {
        if (gostergeYazi == null)
            gostergeYazi = GetComponentInChildren<TextMeshProUGUI>(true);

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

        var yrt = gostergeYazi.rectTransform;
        yrt.anchorMin = Vector2.zero;
        yrt.anchorMax = Vector2.one;
        yrt.offsetMin = new Vector2(4f, 4f);
        yrt.offsetMax = new Vector2(-4f, -4f);

        gostergeYazi.alignment = TextAlignmentOptions.Center;
        gostergeYazi.verticalAlignment = VerticalAlignmentOptions.Middle;
        gostergeYazi.fontStyle = FontStyles.Bold;
        gostergeYazi.textWrappingMode = TextWrappingModes.NoWrap;
        gostergeYazi.overflowMode = TextOverflowModes.Overflow;
        gostergeYazi.fontSize = yaziBoyutu;
        gostergeYazi.raycastTarget = false;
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
        ZeminiHazirla();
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
            0 => new Color32(20, 90, 210, 255),
            1 => new Color32(15, 15, 15, 255),
            2 => new Color32(210, 15, 30, 255),
            3 => new Color32(225, 165, 0, 255),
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