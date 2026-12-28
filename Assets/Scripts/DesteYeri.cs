using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DesteYeri : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public static DesteYeri Instance { get; private set; }

    [Header("Deste Ayarlari")]
    public Transform desteAlan;
    public GameObject tilePrefab;
    public int kalanTasSayisi = 0;
    public float suruklemeEsigi = 35f;

    [Header("Sayac")]
    public TMP_Text kalanTasText;

    [Header("Gorsel")]
    public Color desteRenk = new Color(0.18f, 0.36f, 0.25f, 1f);
    public Sprite desteArkaYuzSprite;

    private readonly List<Tuple<int, int>> desteHavuzu = new List<Tuple<int, int>>();
    private bool suruklemeAktif;
    private bool buSuruklemedeCekildi;
    private Vector2 baslangicEkranPozisyonu;
    private GameObject suruklenenOnizleme;
    private static Sprite uretilenDesteSprite;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (desteAlan == null) desteAlan = transform;
        if (kalanTasText == null) kalanTasText = GetComponentInChildren<TMP_Text>(true);
        DesteGorseliniGuncelle();
    }

    public void DesteyiKur(List<Tuple<int, int>> taslar)
    {
        desteHavuzu.Clear();
        if (taslar != null) desteHavuzu.AddRange(taslar);
        kalanTasSayisi = desteHavuzu.Count;
        DesteGorseliniGuncelle();
    }

    #region DestedenTasAl Grubu
    public Tuple<int, int> DestedenTasAl()
    {
        if (desteHavuzu.Count > 0)
        {
            var tas = desteHavuzu[0];
            desteHavuzu.RemoveAt(0);
            kalanTasSayisi = desteHavuzu.Count;
            DesteGorseliniGuncelle();
            return tas;
        }
        kalanTasSayisi = 0;
        DesteGorseliniGuncelle();
        return null;
    }

    public bool DestedenTasAl(out Tuple<int, int> tas)
    {
        tas = DestedenTasAl();
        return tas != null;
    }

    public bool DestedenTasAl(out int sayi, out int renk)
    {
        var tas = DestedenTasAl();
        if (tas != null) { sayi = tas.Item1; renk = tas.Item2; return true; }
        sayi = 0; renk = 0;
        return false;
    }

    public Tuple<int, int> DestedenTasAl(int botIndex) => DestedenTasAl();
    public Tuple<int, int> DestedenTasAl(bool _) => DestedenTasAl();
    public Tuple<int, int> DestedenTasAl(Transform _) => DestedenTasAl();
    public Tuple<int, int> DestedenTasCek() => DestedenTasAl();
    #endregion

    private bool CekmeIzniniKontrolEt(MasaYoneticisi masa)
    {
        if (masa == null) return false;
        if (GameRules.Instance != null)
        {
            if (GameRules.Instance.ilkTurAtmaZorunlu) return false;
            if (!GameRules.Instance.OrtadanCekebilirMi()) return false;
        }
        if (masa.oyuncuTasCektiMi) return false;
        return desteHavuzu.Count > 0;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.dragging || buSuruklemedeCekildi)
        {
            buSuruklemedeCekildi = false;
            return;
        }
        DestedenTasCekVeYerlestir(null);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        var masa = MasaYoneticisi.Instance ?? FindAnyObjectByType<MasaYoneticisi>();
        if (!CekmeIzniniKontrolEt(masa)) return;
        suruklemeAktif = true;
        buSuruklemedeCekildi = false;
        baslangicEkranPozisyonu = eventData.position;
        OnizlemeOlustur(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!suruklemeAktif) return;
        if (suruklenenOnizleme != null)
            suruklenenOnizleme.transform.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!suruklemeAktif) return;
        float mesafe = Vector2.Distance(eventData.position, baslangicEkranPozisyonu);
        if (mesafe >= suruklemeEsigi * 0.5f)
        {
            Transform hedefSlot = HedefSlotuBul(eventData);
            buSuruklemedeCekildi = DestedenTasCekVeYerlestir(hedefSlot);
        }
        suruklemeAktif = false;
        OnizlemeyiTemizle();
    }

    private bool DestedenTasCekVeYerlestir(Transform hedefSlot)
    {
        var masa = MasaYoneticisi.Instance ?? FindAnyObjectByType<MasaYoneticisi>();
        if (!CekmeIzniniKontrolEt(masa)) return false;

        Transform yerlesecekSlot = hedefSlot;
        if (yerlesecekSlot == null || yerlesecekSlot.childCount > 0)
        {
            yerlesecekSlot = null;
            foreach (var s in masa.slotlar)
            {
                if (s != null && s.childCount == 0) { yerlesecekSlot = s; break; }
            }
        }

        var prefab = tilePrefab != null ? tilePrefab : masa.tilePrefab;
        if (yerlesecekSlot == null || prefab == null) return false;

        var cekilenTas = DestedenTasAl();
        if (cekilenTas == null) return false;

        var tasObj = Instantiate(prefab, yerlesecekSlot, false);
        var rt = tasObj.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.localScale = Vector3.one;
            rt.sizeDelta = new Vector2(104f, 134f);
        }

        var tile = tasObj.GetComponent<Tile>();
        if (tile != null)
        {
            tile.istakaTasBoyutu = new Vector2(104f, 134f);
            tile.TasiAyarla(cekilenTas.Item1, cekilenTas.Item2);
            masa.TasiOkeyKontrolEt(tile);
            tile.slotParent = yerlesecekSlot;
        }

        masa.TasCekildi();
        DesteGorseliniGuncelle();
        return true;
    }

    private Transform HedefSlotuBul(PointerEventData eventData)
    {
        var masa = MasaYoneticisi.Instance ?? FindAnyObjectByType<MasaYoneticisi>();
        if (masa == null || masa.slotlar == null) return null;
        Transform enYakin = null;
        float enKucukMesafe = 140f;
        foreach (var s in masa.slotlar)
        {
            if (s == null || s.childCount > 0) continue;
            float d = Vector2.Distance(eventData.position, s.position);
            if (d < enKucukMesafe) { enKucukMesafe = d; enYakin = s; }
        }
        return enYakin;
    }

    private void OnizlemeOlustur(PointerEventData eventData)
    {
        OnizlemeyiTemizle();
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;

        suruklenenOnizleme = new GameObject("DesteSuruklemeOnizleme", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        suruklenenOnizleme.transform.SetParent(canvas.transform, false);
        suruklenenOnizleme.transform.SetAsLastSibling();

        var cg = suruklenenOnizleme.GetComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        cg.alpha = 0.75f;

        var img = suruklenenOnizleme.GetComponent<Image>();
        img.sprite = DesteSpriteAl();
        img.color = Color.white;
        img.raycastTarget = false;

        var rt = suruklenenOnizleme.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(104f, 134f);
        suruklenenOnizleme.transform.position = eventData.position;
    }

    private void OnizlemeyiTemizle()
    {
        if (suruklenenOnizleme != null)
        {
            Destroy(suruklenenOnizleme);
            suruklenenOnizleme = null;
        }
    }

    private Sprite DesteSpriteAl()
    {
        if (desteArkaYuzSprite != null) return desteArkaYuzSprite;
        if (uretilenDesteSprite != null) return uretilenDesteSprite;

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
        uretilenDesteSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        return uretilenDesteSprite;
    }

    private void DesteGorseliniGuncelle()
    {
        var img = desteAlan != null ? desteAlan.GetComponent<Image>() : GetComponent<Image>();
        int adet = desteHavuzu.Count > 0 ? desteHavuzu.Count : Mathf.Max(0, kalanTasSayisi);

        if (img != null)
        {
            bool tasVar = adet > 0;
            img.enabled = tasVar;
            img.raycastTarget = tasVar;
            img.sprite = DesteSpriteAl();
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.color = tasVar ? Color.white : new Color(1f, 1f, 1f, 0f);

            var shadow = img.GetComponent<Shadow>();
            if (shadow == null) shadow = img.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            shadow.effectDistance = new Vector2(4f, -5f);
        }

        if (kalanTasText == null)
            kalanTasText = GetComponentInChildren<TMP_Text>(true);

        if (kalanTasText != null)
        {
            kalanTasText.text = adet.ToString();
            kalanTasText.fontStyle = FontStyles.Bold;
            kalanTasText.color = new Color(0.38f, 0.24f, 0.05f, 1f);
            kalanTasText.alignment = TextAlignmentOptions.Center;
        }
    }

    void OnDisable()
    {
        OnizlemeyiTemizle();
    }
}