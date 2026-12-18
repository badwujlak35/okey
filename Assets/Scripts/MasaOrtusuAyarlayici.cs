using UnityEngine;
using UnityEngine.UI;

public class MasaOrtusuAyarlayici : MonoBehaviour
{
    [Header("Hedef Masa Objesi")]
    public Transform hedefMasa;
    public string masaObjeAdi = "MasaZemini";

    [Header("Örtü Görseli ve Renk Tonu")]
    public Sprite ortuSprite;
    public Color ortuRengi = Color.white;
    public bool baslangictaUygula = true;
    public bool siyahSeritleriOtomatikKirp = false;
    [Range(0.02f, 0.30f)] public float siyahEsigi = 0.12f;

    Sprite kirpilmisCacheSprite;
    Texture2D kirpilmisCacheTexture;
    Sprite cacheKaynakSprite;

    void Awake()
    {
        if (baslangictaUygula)
        {
            OrtuUygula();
        }
    }

    Sprite TamEkranOrtuSpriteAl(Sprite kaynak)
    {
        if (kaynak == null || kaynak.texture == null) return kaynak;
        if (!siyahSeritleriOtomatikKirp) return kaynak;
        if (kirpilmisCacheSprite != null && cacheKaynakSprite == kaynak) return kirpilmisCacheSprite;

        Texture2D tex = kaynak.texture;
        if (!tex.isReadable) return kaynak;

        int w = tex.width;
        int h = tex.height;
        Color[] pikseller = tex.GetPixels(0, 0, w, h);

        int alt = 0;
        int ust = h - 1;
        int sol = 0;
        int sag = w - 1;

        for (int y = 0; y < h; y++)
        {
            if (!SatirSiyahMi(pikseller, w, y, siyahEsigi)) { alt = y; break; }
        }
        for (int y = h - 1; y >= alt; y--)
        {
            if (!SatirSiyahMi(pikseller, w, y, siyahEsigi)) { ust = y; break; }
        }
        for (int x = 0; x < w; x++)
        {
            if (!SutunSiyahMi(pikseller, w, alt, ust, x, siyahEsigi)) { sol = x; break; }
        }
        for (int x = w - 1; x >= sol; x--)
        {
            if (!SutunSiyahMi(pikseller, w, alt, ust, x, siyahEsigi)) { sag = x; break; }
        }

        int yeniW = Mathf.Max(1, sag - sol + 1);
        int yeniH = Mathf.Max(1, ust - alt + 1);

        if (kirpilmisCacheSprite != null) Destroy(kirpilmisCacheSprite);
        if (kirpilmisCacheTexture != null) Destroy(kirpilmisCacheTexture);

        kirpilmisCacheTexture = new Texture2D(yeniW, yeniH, TextureFormat.RGBA32, false);
        kirpilmisCacheTexture.filterMode = FilterMode.Bilinear;
        kirpilmisCacheTexture.wrapMode = TextureWrapMode.Clamp;

        Color[] yeniPikseller = new Color[yeniW * yeniH];
        for (int y = 0; y < yeniH; y++)
        {
            for (int x = 0; x < yeniW; x++)
            {
                yeniPikseller[y * yeniW + x] = pikseller[(alt + y) * w + (sol + x)];
            }
        }

        kirpilmisCacheTexture.SetPixels(yeniPikseller);
        kirpilmisCacheTexture.Apply();

        kirpilmisCacheSprite = Sprite.Create(
            kirpilmisCacheTexture,
            new Rect(0f, 0f, yeniW, yeniH),
            new Vector2(0.5f, 0.5f),
            100f
        );

        cacheKaynakSprite = kaynak;
        return kirpilmisCacheSprite;
    }

    bool SatirSiyahMi(Color[] pikseller, int w, int y, float esik)
    {
        int siyahSayisi = 0;
        int satirBas = y * w;
        for (int x = 0; x < w; x++)
        {
            Color c = pikseller[satirBas + x];
            if (c.a < 0.05f || (c.r <= esik && c.g <= esik && c.b <= esik))
                siyahSayisi++;
        }
        return (float)siyahSayisi / w > 0.88f;
    }

    bool SutunSiyahMi(Color[] pikseller, int w, int alt, int ust, int x, float esik)
    {
        int siyahSayisi = 0;
        int toplam = ust - alt + 1;
        for (int y = alt; y <= ust; y++)
        {
            Color c = pikseller[y * w + x];
            if (c.a < 0.05f || (c.r <= esik && c.g <= esik && c.b <= esik))
                siyahSayisi++;
        }
        return (float)siyahSayisi / Mathf.Max(1, toplam) > 0.88f;
    }

    [ContextMenu("Masaya Ortu Uygula")]
    public void OrtuUygula()
    {
        if (hedefMasa == null && !string.IsNullOrEmpty(masaObjeAdi))
        {
            GameObject bulunan = GameObject.Find(masaObjeAdi);
            if (bulunan != null)
            {
                hedefMasa = bulunan.transform;
            }
        }

        if (hedefMasa == null || ortuSprite == null) return;

        Sprite uygulanacakSprite = TamEkranOrtuSpriteAl(ortuSprite);
        Color uygulanacakRenk = ortuRengi.a <= 0.01f ? Color.white : ortuRengi;

        Image uiImage = hedefMasa.GetComponent<Image>();
        if (uiImage != null)
        {
            RectTransform rt = hedefMasa.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                rt.localScale = Vector3.one;
            }

            uiImage.sprite = uygulanacakSprite;
            uiImage.type = Image.Type.Simple;
            uiImage.preserveAspect = false;
            uiImage.color = uygulanacakRenk;
            uiImage.enabled = true;
            uiImage.raycastTarget = false;

            AspectRatioFitter fitter = hedefMasa.GetComponent<AspectRatioFitter>();
            if (fitter == null) fitter = hedefMasa.gameObject.AddComponent<AspectRatioFitter>();

            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = (float)uygulanacakSprite.rect.width / uygulanacakSprite.rect.height;
            return;
        }

        SpriteRenderer sr = hedefMasa.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.sprite = uygulanacakSprite;
            sr.color = uygulanacakRenk;
            sr.enabled = true;
        }
    }

    public void OrtuDegistir(Sprite yeniSprite)
    {
        ortuSprite = yeniSprite;
        OrtuUygula();
    }

    void OnDestroy()
    {
        if (kirpilmisCacheSprite != null) Destroy(kirpilmisCacheSprite);
        if (kirpilmisCacheTexture != null) Destroy(kirpilmisCacheTexture);
    }
}