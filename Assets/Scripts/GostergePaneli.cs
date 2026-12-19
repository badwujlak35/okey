using UnityEngine;
using UnityEngine.UI;

public class GostergePaneli : MonoBehaviour
{
    public static GostergePaneli Instance;

    Text perSayisiText;
    Text ciftSayisiText;
    Text perToplamiText;

    static Sprite yuvarlakSprite;

    void Awake()
    {
        Instance = this;
        Kur();
    }

    void Update()
    {
        int acilanPerPuani = 0;
        int acilanCiftSayisi = 0;

        if (KatlamaliAcmaKurali.Instance != null)
        {
            acilanPerPuani = KatlamaliAcmaKurali.Instance.enYuksekSeriPuan;
            acilanCiftSayisi = KatlamaliAcmaKurali.Instance.enYuksekCiftSayisi;
        }

        if (perSayisiText != null && perSayisiText.text != acilanPerPuani.ToString())
            perSayisiText.text = acilanPerPuani.ToString();

        if (ciftSayisiText != null && ciftSayisiText.text != acilanCiftSayisi.ToString())
            ciftSayisiText.text = acilanCiftSayisi.ToString();
    }

    void Kur()
    {
        GameObject canvasObj = new GameObject("GostergeCanvas");
        canvasObj.transform.SetParent(transform, false);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        perSayisiText = RozetOlustur(canvasObj.transform,
            "AÇILAN PER", new Vector2(0.5f, 1f), new Vector2(-430, -68), 215);

        ciftSayisiText = RozetOlustur(canvasObj.transform,
            "AÇILAN ÇİFT", new Vector2(0.5f, 1f), new Vector2(430, -68), 185);

        perToplamiText = RozetOlustur(canvasObj.transform,
            "PER TOPLAMI", new Vector2(0.5f, 0f), new Vector2(-350, 368), 215);

        Guncelle(0, 0, 0);
    }

    Text RozetOlustur(Transform parent, string baslik,
        Vector2 anchor, Vector2 pozisyon, float genislik)
    {
        GameObject dis = new GameObject(baslik);
        dis.transform.SetParent(parent, false);

        Image disImage = dis.AddComponent<Image>();
        disImage.sprite = YuvarlakSprite();
        disImage.type = Image.Type.Sliced;
        disImage.color = new Color(0.72f, 0.55f, 0.22f, 0.95f);
        disImage.raycastTarget = false;

        RectTransform disRect = dis.GetComponent<RectTransform>();
        disRect.anchorMin = anchor;
        disRect.anchorMax = anchor;
        disRect.pivot = new Vector2(0.5f, 0.5f);
        disRect.anchoredPosition = pozisyon;
        disRect.sizeDelta = new Vector2(genislik, 44);

        GameObject ic = new GameObject("Ic");
        ic.transform.SetParent(dis.transform, false);

        Image icImage = ic.AddComponent<Image>();
        icImage.sprite = YuvarlakSprite();
        icImage.type = Image.Type.Sliced;
        icImage.color = new Color(0.05f, 0.05f, 0.06f, 0.92f);
        icImage.raycastTarget = false;

        RectTransform icRect = ic.GetComponent<RectTransform>();
        icRect.anchorMin = Vector2.zero;
        icRect.anchorMax = Vector2.one;
        icRect.offsetMin = new Vector2(2, 2);
        icRect.offsetMax = new Vector2(-2, -2);

        Text baslikText = YaziOlustur(ic.transform, baslik, 15,
            new Color(0.92f, 0.76f, 0.38f), TextAnchor.MiddleLeft);
        RectTransform baslikRect = baslikText.GetComponent<RectTransform>();
        baslikRect.anchorMin = new Vector2(0, 0);
        baslikRect.anchorMax = new Vector2(0.62f, 1);
        baslikRect.offsetMin = new Vector2(12, 0);
        baslikRect.offsetMax = Vector2.zero;

        Text sayiText = YaziOlustur(ic.transform, "0", 25,
            Color.white, TextAnchor.MiddleCenter);
        sayiText.fontStyle = FontStyle.Bold;
        sayiText.horizontalOverflow = HorizontalWrapMode.Overflow;
        RectTransform sayiRect = sayiText.GetComponent<RectTransform>();
        sayiRect.anchorMin = new Vector2(0.62f, 0);
        sayiRect.anchorMax = Vector2.one;
        sayiRect.offsetMin = Vector2.zero;
        sayiRect.offsetMax = new Vector2(-6, 0);

        return sayiText;
    }

    Text YaziOlustur(Transform parent, string yazi, int boyut,
        Color renk, TextAnchor hiza)
    {
        GameObject obj = new GameObject("Yazi");
        obj.transform.SetParent(parent, false);

        Text text = obj.AddComponent<Text>();
        text.text = yazi;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = boyut;
        text.color = renk;
        text.alignment = hiza;
        text.raycastTarget = false;
        return text;
    }

    Sprite YuvarlakSprite()
    {
        if (yuvarlakSprite != null) return yuvarlakSprite;

        int boyut = 64;
        int yaricap = 18;
        Texture2D tex = new Texture2D(boyut, boyut);

        for (int x = 0; x < boyut; x++)
            for (int y = 0; y < boyut; y++)
            {
                int dx = Mathf.Max(yaricap - x, x - (boyut - yaricap - 1), 0);
                int dy = Mathf.Max(yaricap - y, y - (boyut - yaricap - 1), 0);
                float mesafe = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(yaricap - mesafe + 0.5f);
                tex.SetPixel(x, y, new Color(1, 1, 1, alpha));
            }

        tex.Apply();
        yuvarlakSprite = Sprite.Create(tex,
            new Rect(0, 0, boyut, boyut),
            new Vector2(0.5f, 0.5f), 100,
            0, SpriteMeshType.FullRect,
            new Vector4(yaricap, yaricap, yaricap, yaricap));

        return yuvarlakSprite;
    }

    public void Guncelle(int perSayisi, int ciftSayisi, int perToplami)
    {
        if (perSayisiText != null) perSayisiText.text = perSayisi.ToString();
        if (ciftSayisiText != null) ciftSayisiText.text = ciftSayisi.ToString();
        if (perToplamiText != null) perToplamiText.text = perToplami.ToString();
    }
}