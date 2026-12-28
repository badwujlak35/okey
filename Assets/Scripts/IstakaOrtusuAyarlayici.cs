using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class IstakaOrtusuAyarlayici : MonoBehaviour
{
    [Header("0 Yesil, 1 Mavi, 2 Ahsap, 3 Bordo, 4 Mor")]
    public int seciliIstaka = 0;

    [Header("Bot Istaka Boyu")]
    public float botNormalBoy = 0.72f;
    public float botBuyukBoy = 1.05f;

    List<Texture2D> olusanTexturelar = new List<Texture2D>();
    List<Sprite> olusanSpritelar = new List<Sprite>();
    List<RectTransform> botAlanlar = new List<RectTransform>();
    Dictionary<RectTransform, Vector3> botOrijinalBoy = new Dictionary<RectTransform, Vector3>();

    IEnumerator Start()
    {
        yield return null;
        yield return new WaitForSeconds(0.1f);
        IstakaDegistir(PlayerPrefs.GetInt("SeciliIstaka", seciliIstaka));
    }

    void Update()
    {
        if (Keyboard.current != null)
        {
            if (Keyboard.current.digit1Key.wasPressedThisFrame) IstakaDegistir(0);
            if (Keyboard.current.digit2Key.wasPressedThisFrame) IstakaDegistir(1);
            if (Keyboard.current.digit3Key.wasPressedThisFrame) IstakaDegistir(2);
            if (Keyboard.current.digit4Key.wasPressedThisFrame) IstakaDegistir(3);
            if (Keyboard.current.digit5Key.wasPressedThisFrame) IstakaDegistir(4);
        }

        if (Mouse.current == null) return;
        Vector2 mousePos = Mouse.current.position.ReadValue();

        foreach (RectTransform botAlan in botAlanlar)
        {
            if (botAlan == null) continue;
            if (!botOrijinalBoy.ContainsKey(botAlan)) continue;

            bool ustunde = RectTransformUtility.RectangleContainsScreenPoint(botAlan, mousePos, null);
            float hedefCarpan = ustunde ? botBuyukBoy : botNormalBoy;
            Vector3 hedefBoy = botOrijinalBoy[botAlan] * hedefCarpan;

            botAlan.localScale = Vector3.Lerp(botAlan.localScale, hedefBoy, Time.deltaTime * 10f);
        }
    }

    public void IstakaDegistir(int index)
    {
        MasaYoneticisi masa = FindAnyObjectByType<MasaYoneticisi>();
        if (masa == null) return;

        List<Transform> alanlar = new List<Transform>();
        FieldInfo[] alanBilgileri = typeof(MasaYoneticisi).GetFields(
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

        foreach (FieldInfo bilgi in alanBilgileri)
        {
            string ad = bilgi.Name.ToLower();
            bool oyuncuAlani = ad.Contains("alan") &&
                (ad.Contains("benim") || ad.Contains("karsi") || ad.Contains("karşi") ||
                 ad.Contains("sol") || ad.Contains("sag") || ad.Contains("sağ"));
            if (!oyuncuAlani) continue;
            if (bilgi.FieldType != typeof(Transform) && bilgi.FieldType != typeof(RectTransform)) continue;

            Transform alan = bilgi.GetValue(masa) as Transform;
            if (alan != null && !alanlar.Contains(alan)) alanlar.Add(alan);
        }

        if (masa.benimAlan != null && !alanlar.Contains(masa.benimAlan))
            alanlar.Add(masa.benimAlan);

        foreach (Sprite s in olusanSpritelar) if (s != null) Destroy(s);
        foreach (Texture2D t in olusanTexturelar) if (t != null) Destroy(t);
        olusanSpritelar.Clear();
        olusanTexturelar.Clear();
        botAlanlar.Clear();

        foreach (Transform alan in alanlar)
        {
            bool benimMi = alan == masa.benimAlan;
            Sprite sprite = IstakaCiz(masa, alan, index, benimMi);
            if (sprite == null) continue;

            Image img = alan.GetComponent<Image>();
            if (img == null) img = alan.gameObject.AddComponent<Image>();

            Outline outline = alan.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;

            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.color = Color.white;
            img.raycastTarget = false;
            img.enabled = true;

            if (!benimMi)
            {
                RectTransform rt = alan as RectTransform;
                if (rt != null)
                {
                    if (!botOrijinalBoy.ContainsKey(rt))
                        botOrijinalBoy[rt] = rt.localScale;
                    botAlanlar.Add(rt);
                    rt.localScale = botOrijinalBoy[rt] * botNormalBoy;
                }
            }
        }

        PlayerPrefs.SetInt("SeciliIstaka", index);
        PlayerPrefs.Save();
    }

    Sprite IstakaCiz(MasaYoneticisi masa, Transform alan, int index, bool benimMi)
    {
        RectTransform rt = alan as RectTransform;
        float genislik = rt != null ? rt.rect.width : 1000f;
        float yukseklik = rt != null ? rt.rect.height : 200f;
        if (genislik < 10f) genislik = 1000f;
        if (yukseklik < 10f) yukseklik = 200f;

        bool dik = yukseklik > genislik;
        int w, h;
        if (dik)
        {
            h = 1024;
            w = Mathf.Clamp(Mathf.RoundToInt(1024f * genislik / yukseklik), 128, 512);
        }
        else
        {
            w = 1024;
            h = Mathf.Clamp(Mathf.RoundToInt(1024f * yukseklik / genislik), 128, 512);
        }

        float ustRafY = 0.52f;
        float altRafY = 0.06f;
        float solX = 0.02f;
        float sagX = 0.98f;

        if (benimMi && masa.slotlar != null && masa.slotlar.Count >= 22 && rt != null)
        {
            float minX = 1f, maxX = 0f;
            float ustMinY = 1f, altMinY = 1f;

            for (int i = 0; i < masa.slotlar.Count; i++)
            {
                if (masa.slotlar[i] == null) continue;
                Vector3 local = rt.InverseTransformPoint(masa.slotlar[i].position);
                float u = (local.x - rt.rect.xMin) / rt.rect.width;
                float v = (local.y - rt.rect.yMin) / rt.rect.height;

                minX = Mathf.Min(minX, u);
                maxX = Mathf.Max(maxX, u);

                RectTransform slotRt = masa.slotlar[i] as RectTransform;
                float yariYukseklik = slotRt != null ? (slotRt.rect.height * 0.5f) / rt.rect.height : 0.18f;
                float tasAlt = v - yariYukseklik;

                if (i < 11) ustMinY = Mathf.Min(ustMinY, tasAlt);
                else altMinY = Mathf.Min(altMinY, tasAlt);
            }

            solX = Mathf.Clamp01(minX - 0.035f);
            sagX = Mathf.Clamp01(maxX + 0.035f);
            ustRafY = Mathf.Clamp(ustMinY - 0.015f, 0.35f, 0.75f);
            altRafY = Mathf.Clamp(altMinY - 0.015f, 0.01f, 0.35f);
        }

        Color ana, koyu, acik, cerceve, raf;
        if (index == 1) // Mavi
        {
            ana = new Color(0.05f, 0.22f, 0.55f);
            koyu = new Color(0.02f, 0.10f, 0.32f);
            acik = new Color(0.35f, 0.65f, 1f);
            cerceve = new Color(0.85f, 0.70f, 0.30f);
            raf = new Color(0.03f, 0.14f, 0.38f);
        }
        else if (index == 2) // Ahsap
        {
            ana = new Color(0.45f, 0.26f, 0.12f);
            koyu = new Color(0.28f, 0.15f, 0.06f);
            acik = new Color(0.75f, 0.50f, 0.25f);
            cerceve = new Color(0.20f, 0.10f, 0.04f);
            raf = new Color(0.32f, 0.18f, 0.08f);
        }
        else if (index == 3) // Bordo
        {
            ana = new Color(0.45f, 0.07f, 0.14f);
            koyu = new Color(0.25f, 0.03f, 0.07f);
            acik = new Color(0.90f, 0.35f, 0.45f);
            cerceve = new Color(0.85f, 0.70f, 0.30f);
            raf = new Color(0.30f, 0.04f, 0.09f);
        }
        else if (index == 4) // Mor
        {
            ana = new Color(0.32f, 0.12f, 0.48f);
            koyu = new Color(0.17f, 0.05f, 0.28f);
            acik = new Color(0.70f, 0.45f, 1f);
            cerceve = new Color(0.85f, 0.70f, 0.30f);
            raf = new Color(0.21f, 0.07f, 0.34f);
        }
        else // Yesil
        {
            ana = new Color(0.03f, 0.35f, 0.20f);
            koyu = new Color(0.01f, 0.18f, 0.10f);
            acik = new Color(0.25f, 0.85f, 0.45f);
            cerceve = new Color(0.85f, 0.70f, 0.30f);
            raf = new Color(0.02f, 0.22f, 0.12f);
        }

        Color[] p = new Color[w * h];

        for (int y = 0; y < h; y++)
        {
            float v = (float)y / h;
            for (int x = 0; x < w; x++)
            {
                float u = (float)x / w;
                Color c = Color.Lerp(koyu, ana, dik ? u : v);

                int desenX = x % 64;
                int desenY = y % 64;
                float mesafe = Mathf.Sqrt((desenX - 32) * (desenX - 32) + (desenY - 32) * (desenY - 32));
                if (mesafe < 5f) c = Color.Lerp(c, acik, 0.55f);
                else if (mesafe < 14f && mesafe > 11f) c = Color.Lerp(c, cerceve, 0.35f);

                if (index == 2)
                {
                    if (!dik && (y % 18) < 2) c = Color.Lerp(c, koyu, 0.45f);
                    if (dik && (x % 18) < 2) c = Color.Lerp(c, koyu, 0.45f);
                }

                if (!benimMi)
                {
                    float dx = (u - 0.5f) * (dik ? 1f : (float)w / h);
                    float dy = (v - 0.5f) * (dik ? (float)h / w : 1f);
                    float merkezMesafe = Mathf.Sqrt(dx * dx + dy * dy);
                    if (merkezMesafe < 0.16f) c = Color.Lerp(c, cerceve, 0.85f);
                    else if (merkezMesafe < 0.22f) c = Color.Lerp(c, acik, 0.70f);
                    else if (merkezMesafe < 0.26f) c = Color.Lerp(c, cerceve, 0.85f);
                }

                p[y * w + x] = c;
            }
        }

        if (benimMi)
        {
            DikdortgenCiz(p, w, h, solX, ustRafY - 0.035f, sagX, ustRafY + 0.012f, raf);
            DikdortgenCiz(p, w, h, solX, ustRafY + 0.012f, sagX, ustRafY + 0.022f, cerceve);
            DikdortgenCiz(p, w, h, solX, altRafY - 0.035f, sagX, altRafY + 0.012f, raf);
            DikdortgenCiz(p, w, h, solX, altRafY + 0.012f, sagX, altRafY + 0.022f, cerceve);
        }
        else
        {
            float icX = dik ? 0.10f : 0.03f;
            float icY = dik ? 0.03f : 0.10f;
            DikdortgenCiz(p, w, h, icX, icY, 1f - icX, icY + 0.015f, cerceve);
            DikdortgenCiz(p, w, h, icX, 1f - icY - 0.015f, 1f - icX, 1f - icY, cerceve);
            DikdortgenCiz(p, w, h, icX, icY, icX + 0.008f, 1f - icY, cerceve);
            DikdortgenCiz(p, w, h, 1f - icX - 0.008f, icY, 1f - icX, 1f - icY, cerceve);
        }

        DikdortgenCiz(p, w, h, 0f, 0f, 1f, dik ? 0.006f : 0.025f, cerceve);
        DikdortgenCiz(p, w, h, 0f, dik ? 0.994f : 0.975f, 1f, 1f, cerceve);
        DikdortgenCiz(p, w, h, 0f, 0f, dik ? 0.025f : 0.006f, 1f, cerceve);
        DikdortgenCiz(p, w, h, dik ? 0.975f : 0.994f, 0f, 1f, 1f, cerceve);

        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels(p);
        tex.Apply();
        olusanTexturelar.Add(tex);

        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        olusanSpritelar.Add(sprite);
        return sprite;
    }

    void DikdortgenCiz(Color[] p, int w, int h, float x1, float y1, float x2, float y2, Color renk)
    {
        int basX = Mathf.Clamp(Mathf.RoundToInt(x1 * w), 0, w - 1);
        int bitX = Mathf.Clamp(Mathf.RoundToInt(x2 * w), 0, w - 1);
        int basY = Mathf.Clamp(Mathf.RoundToInt(y1 * h), 0, h - 1);
        int bitY = Mathf.Clamp(Mathf.RoundToInt(y2 * h), 0, h - 1);

        for (int y = basY; y <= bitY; y++)
            for (int x = basX; x <= bitX; x++)
                p[y * w + x] = renk;
    }

    void OnDestroy()
    {
        foreach (Sprite s in olusanSpritelar) if (s != null) Destroy(s);
        foreach (Texture2D t in olusanTexturelar) if (t != null) Destroy(t);
    }
}