using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class AnaMenuYoneticisi : MonoBehaviour
{
    public string oyunSahneAdi = "SampleScene";

    [Header("Mobil Boyut Ayari")]
    [Range(0.85f, 1.55f)]
    public float mobilMenuCarpani = 1.34f;

    [Header("Buton Animasyonu")]
    public float basilincaOlcek = 0.96f;
    public float birakincaTepeOlcek = 1.12f;
    public float animasyonHizi = 12f;

    private GameObject ayarPaneli;
    private GameObject elPaneli;
    private GameObject gunlukPaneli;
    private GameObject siralamaPaneli;
    private GameObject kurallarPaneli;
    private Text elPanelBaslik;
    private readonly List<GameObject> elButonlari = new List<GameObject>();
    private string seciliModAdi;
    private bool seciliRenkli;
    private bool secili101;
    private string seciliEl;

        private RectTransform botIsik;
    private Sprite botIsikSprite;
    private RectTransform botCerceve;
    private Sprite botCerceveSprite;
    private RectTransform elIsik;
    private RectTransform elCerceve;
    private Sprite elCerceveSprite;
    private Sprite elSeciliSprite;

    private readonly Color lacivert = new Color32(18, 38, 84, 255);
    private readonly Color lacivertKoyu = new Color32(11, 25, 58, 255);
    private readonly Color altin = new Color32(255, 193, 7, 255);
    private readonly Color altinParlak = new Color32(255, 226, 110, 255);
    private readonly Color yesil = new Color32(46, 204, 113, 255);
    private readonly Color kirmizi = new Color32(210, 48, 48, 255);
    private readonly Color gri = new Color32(120, 135, 165, 255);

    private readonly Dictionary<RectTransform, Coroutine> aktifOlcekAnimasyonlari = new Dictionary<RectTransform, Coroutine>();

    private readonly List<GameObject> duzElButonlari = new List<GameObject>();
    private readonly List<GameObject> okey101ElButonlari = new List<GameObject>();
    private CanvasGroup katlamaliSatirGrubu;
    private readonly List<GameObject> katlamaliButonlari = new List<GameObject>();
    private Button renkliAcikButon;
    private Button renksizAcikButon;

    void Update()
    {
        if (botIsik != null && botIsik.gameObject.activeInHierarchy)
        {
            float hw = 84f, hh = 31f;
            float cevre = 4f * (hw + hh);
            float d = (Time.time * 200f) % cevre;
            Vector2 p;
            if (d < 2f * hw) p = new Vector2(-hw + d, hh);
            else if (d < 2f * hw + 2f * hh) p = new Vector2(hw, hh - (d - 2f * hw));
            else if (d < 4f * hw + 2f * hh) p = new Vector2(hw - (d - 2f * hw - 2f * hh), -hh);
            else p = new Vector2(-hw, -hh + (d - 4f * hw - 2f * hh));
            botIsik.anchoredPosition = p;
            float olcek = 1f + Mathf.Sin(Time.time * 6f) * 0.15f;
            botIsik.localScale = new Vector3(olcek, olcek, 1f);
        }
        if (elIsik != null && elIsik.gameObject.activeInHierarchy)
        {
            float hw = 185f, hh = 91f;
            float cevre = 4f * (hw + hh);
            float d = (Time.time * 340f) % cevre;
            Vector2 p;
            if (d < 2f * hw) p = new Vector2(-hw + d, hh);
            else if (d < 2f * hw + 2f * hh) p = new Vector2(hw, hh - (d - 2f * hw));
            else if (d < 4f * hw + 2f * hh) p = new Vector2(hw - (d - 2f * hw - 2f * hh), -hh);
            else p = new Vector2(-hw, -hh + (d - 4f * hw - 2f * hh));
            elIsik.anchoredPosition = p;
            float olcek = 1f + Mathf.Sin(Time.time * 6f) * 0.15f;
            elIsik.localScale = new Vector3(olcek, olcek, 1f);
        }
    }

    Sprite IsikSpriteYap()
    {
        int n = 256;
        var tex = new Texture2D(n, n);
        for (int px = 0; px < n; px++)
            for (int py = 0; py < n; py++)
            {
                float dx = (px / (float)n - 0.5f) * 2f;
                float dy = (py / (float)n - 0.5f) * 2f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float aci = Mathf.Atan2(dy, dx);
                float isin = 0.55f + 0.45f * Mathf.Sin(aci * 12f);
                float alfa = Mathf.Clamp01(1f - r) * isin;
                tex.SetPixel(px, py, new Color(1f, 0.85f, 0.25f, alfa * alfa));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
    }

    Sprite CerceveSpriteYap()
    {
        int w = 256, h = 96;
        var tex = new Texture2D(w, h);
        for (int px = 0; px < w; px++)
            for (int py = 0; py < h; py++)
            {
                int kenar = Mathf.Min(Mathf.Min(px, w - 1 - px), Mathf.Min(py, h - 1 - py));
                float alfa = kenar < 8 ? 1f - kenar / 8f : 0f;
                tex.SetPixel(px, py, new Color(1f, 0.85f, 0.25f, alfa));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
    }

    void Start()
    {
        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));

        var canvasObj = new GameObject("AnaMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var bg = new GameObject("ArkaPlan", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(canvasObj.transform, false);
        var bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
        bg.GetComponent<Image>().sprite = Resources.Load<Sprite>("AnaMenuArkaPlan");
        bg.GetComponent<Image>().preserveAspect = false;

        var safeArea = new GameObject("SafeArea", typeof(RectTransform));
        safeArea.transform.SetParent(canvasObj.transform, false);
        var safeRt = safeArea.GetComponent<RectTransform>();
        Rect sa = Screen.safeArea;
        if (Screen.width > 0 && Screen.height > 0)
        {
            safeRt.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            safeRt.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
        }
        else
        {
            safeRt.anchorMin = Vector2.zero;
            safeRt.anchorMax = Vector2.one;
        }
        safeRt.offsetMin = Vector2.zero;
        safeRt.offsetMax = Vector2.zero;
        bg.transform.SetParent(safeArea.transform, false);

        SeffafButon(safeArea.transform, "AyarlarBtn", 0.935f, 0.82f, 0.998f, 0.995f,
            () => { ayarPaneli.SetActive(true); ModSenkronUIGuncelle(); });

        SeffafButon(safeArea.transform, "Mod101Katlamali", 0.043f, 0.445f, 0.343f, 0.635f,
            () => ElPaneliAc("101 Katlamalı", OyunModuTipi.Katlamali101.ToString(), false, true));
        SeffafButon(safeArea.transform, "Mod101Katlamasiz", 0.348f, 0.445f, 0.650f, 0.635f,
            () => ElPaneliAc("101 Katlamasız", OyunModuTipi.Katlamasiz101.ToString(), false, true));
        SeffafButon(safeArea.transform, "ModDuz", 0.657f, 0.445f, 0.965f, 0.635f,
            () => ElPaneliAc("Düz Okey", OyunModuTipi.DuzOkey.ToString(), false, false));
        SeffafButon(safeArea.transform, "ModRenkliDuz", 0.043f, 0.245f, 0.343f, 0.435f,
            () => ElPaneliAc("Renkli Düz Okey", OyunModuTipi.DuzOkey.ToString(), true, false));
        SeffafButon(safeArea.transform, "ModRenkliKatlamali", 0.348f, 0.245f, 0.650f, 0.435f,
            () => ElPaneliAc("Renkli Katlamalı", OyunModuTipi.Katlamali101.ToString(), true, true));
        SeffafButon(safeArea.transform, "ModRenkliKatlamasiz", 0.657f, 0.245f, 0.965f, 0.435f,
            () => ElPaneliAc("Renkli Katlamasız", OyunModuTipi.Katlamasiz101.ToString(), true, true));

        SeffafButon(safeArea.transform, "GunlukBtn", 0.328f, 0.070f, 0.437f, 0.225f,
            () => gunlukPaneli.SetActive(true));
        SeffafButon(safeArea.transform, "SiralamaBtn", 0.448f, 0.070f, 0.558f, 0.225f,
            () => siralamaPaneli.SetActive(true));
        SeffafButon(safeArea.transform, "KurallarBtn", 0.568f, 0.070f, 0.672f, 0.225f,
            () => kurallarPaneli.SetActive(true));

        ayarPaneli = PanelYap(safeArea.transform, "AyarPaneli", out Transform ayarIcerik);
        var ayarRt = ayarIcerik.GetComponent<RectTransform>();
        ayarRt.anchorMin = new Vector2(0.29f, 0.05f); ayarRt.anchorMax = new Vector2(0.71f, 0.95f);
        ayarRt.offsetMin = Vector2.zero; ayarRt.offsetMax = Vector2.zero;
        var ayarImg = ayarIcerik.GetComponent<Image>();
        ayarImg.sprite = Resources.Load<Sprite>("AltinCerceve");
        ayarImg.color = Color.white;
        var ayarOutline = ayarIcerik.GetComponent<Outline>();
        if (ayarOutline != null) Destroy(ayarOutline);

        YaziYap(ayarIcerik, "AYARLAR", new Vector2(0.15f, 0.865f), new Vector2(0.85f, 0.95f), 48, altin, true, TextAnchor.MiddleCenter);
        ButonYap(ayarIcerik, "X", new Vector2(0.855f, 0.885f), new Vector2(0.93f, 0.94f), "X", kirmizi, Color.white, 24, () => ayarPaneli.SetActive(false));

        ToggleSatirYap(ayarIcerik, "MÜZİK", 0.65f, "MuzikAcik");
        ToggleSatirYap(ayarIcerik, "SES EFEKTLERİ", 0.535f, "SesAcik");
        ToggleSatirYap(ayarIcerik, "TİTREŞİM", 0.42f, "TitresimAcik");
        SecimSatirYap(ayarIcerik, "BOT ZORLUĞU", 0.21f, "BotZorlugu", "ORTA", new string[] { "KOLAY", "ORTA", "ZOR" });

        ButonYap(ayarIcerik, "Geri", new Vector2(0.30f, 0.10f), new Vector2(0.70f, 0.19f), "KAPAT", kirmizi, Color.white, 34, () => ayarPaneli.SetActive(false));

        ModSenkronUIGuncelle();
        ayarPaneli.SetActive(false);

        elPaneli = PanelYap(safeArea.transform, "ElPaneli", out Transform elIcerik);
        var elImg = elIcerik.GetComponent<Image>();
        elImg.sprite = Resources.Load<Sprite>("ElPaneli");
        elImg.color = Color.white;
        var elOutline = elIcerik.GetComponent<Outline>();
        if (elOutline != null) Destroy(elOutline);
        elPanelBaslik = YaziDondur(elIcerik, "", new Vector2(0.18f, 0.865f), new Vector2(0.82f, 0.97f), 44, lacivertKoyu);
        YaziYap(elIcerik, "El Sayısı Seç", new Vector2(0.20f, 0.765f), new Vector2(0.80f, 0.85f), 40, altinParlak, true, TextAnchor.MiddleCenter);
        SeffafButon(elIcerik, "ElX", 0.910f, 0.850f, 1.000f, 0.955f, () => elPaneli.SetActive(false), true);
        var elXRect = elIcerik.Find("ElX").GetComponent<RectTransform>();
        elXRect.offsetMin = new Vector2(-36.76f, -22.37f);
        elXRect.offsetMax = new Vector2(-22.05f, -14.81f);
        SeffafButon(elIcerik, "Vazgec", 0.13f, 0.095f, 0.485f, 0.23f, () => elPaneli.SetActive(false));
        SeffafButon(elIcerik, "Oyna", 0.515f, 0.095f, 0.87f, 0.23f, ModuBaslat);
        var elCerceveObj = new GameObject("ElCerceve", typeof(RectTransform), typeof(Image));
        elCerceveObj.transform.SetParent(elIcerik, false);
        elCerceve = elCerceveObj.GetComponent<RectTransform>();
        elCerceve.anchorMin = elCerceve.anchorMax = new Vector2(0.5f, 0.5f);
        elCerceve.sizeDelta = new Vector2(370f, 183f);
        var elCerceveImg = elCerceveObj.GetComponent<Image>();
        if (botCerceveSprite == null) botCerceveSprite = CerceveSpriteYap();
        elCerceveImg.sprite = botCerceveSprite;
        elCerceveImg.color = new Color(1f, 0.85f, 0.25f, 0.8f);
        elCerceveImg.raycastTarget = false;
        var elIsikObj = new GameObject("ElIsik", typeof(RectTransform), typeof(Image));
        elIsikObj.transform.SetParent(elCerceveObj.transform, false);
        elIsik = elIsikObj.GetComponent<RectTransform>();
        elIsik.anchorMin = elIsik.anchorMax = new Vector2(0.5f, 0.5f);
        elIsik.sizeDelta = new Vector2(52f, 52f);
        var elIsikImg = elIsikObj.GetComponent<Image>();
        if (botIsikSprite == null) botIsikSprite = IsikSpriteYap();
        elIsikImg.sprite = botIsikSprite;
        elIsikImg.color = new Color(1f, 0.9f, 0.4f, 0.95f);
        elIsikImg.raycastTarget = false;
        elPaneli.SetActive(false);

        gunlukPaneli = BasitPanel(safeArea.transform, "GÜNLÜK ÖDÜL", "Ödül sistemi yakında bağlanacak.");
        siralamaPaneli = BasitPanel(safeArea.transform, "SIRALAMA", "Henüz sıralama yok.");
        kurallarPaneli = BasitPanel(safeArea.transform, "RENKLİ OYUN KURALLARI", "Kurallar buraya yazılacak.");
    }

    void ModButonu(Transform parent, string yazi, float x0, float y0, float x1, float y1, UnityEngine.Events.UnityAction tik)
    {
        ButonYap(parent, "Mod_" + yazi, new Vector2(x0, y0), new Vector2(x1, y1), yazi, lacivert, Color.white, 46, tik);
    }
    static Sprite dikdortgenSprite;
    Sprite YuvarlakDikdortgenSprite()
    {
        if (dikdortgenSprite != null) return dikdortgenSprite;
        int s = 256; float r = 56f;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        var pikseller = new Color[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float qx = Mathf.Abs(x - s / 2f) - (s / 2f - r);
                float qy = Mathf.Abs(y - s / 2f) - (s / 2f - r);
                float d = Mathf.Sqrt(Mathf.Max(qx, 0) * Mathf.Max(qx, 0) + Mathf.Max(qy, 0) * Mathf.Max(qy, 0)) - r;
                pikseller[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
            }
        tex.SetPixels(pikseller); tex.Apply();
        dikdortgenSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        return dikdortgenSprite;
    }
    GameObject SeffafButon(Transform parent, string isim, float x0, float y0, float x1, float y1, UnityEngine.Events.UnityAction tik, bool yuvarlak = false)
    {
        var o = new GameObject(isim, typeof(RectTransform), typeof(Button), typeof(Image));
        o.transform.SetParent(parent, false);
        var rt = o.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(x0, y0);
        rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var img = o.GetComponent<Image>();
        img.sprite = yuvarlak ? YuvarlakSprite() : YuvarlakDikdortgenSprite();
        if (yuvarlak) img.preserveAspect = true;
        else img.type = Image.Type.Sliced;
        img.color = new Color(1f, 0.85f, 0.3f, 0f);
        o.GetComponent<Button>().onClick.AddListener(tik);

        var trigger = o.AddComponent<EventTrigger>();

        var bas = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
        bas.callback.AddListener((d) => {
            img.color = new Color(1f, 0.85f, 0.3f, 0.45f);
            OlcekAnimasyonuBaslat(rt, 0.99f, false);
        });
        trigger.triggers.Add(bas);

        var birak = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
        birak.callback.AddListener((d) => {
            img.color = new Color(1f, 0.85f, 0.3f, 0f);
            OlcekAnimasyonuBaslat(rt, 1.03f, true);
            if (isim.StartsWith("El_")) ElButonlariniBoya();
        });
        trigger.triggers.Add(birak);
        return o;
    }

    static Sprite yuvarlakSprite;
    Sprite YuvarlakSprite()
    {
        if (yuvarlakSprite != null) return yuvarlakSprite;
        int s = 256;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        var pikseller = new Color[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = x - s / 2f;
                float dy = y - s / 2f;
                float mesafe = Mathf.Sqrt(dx * dx + dy * dy);
                float alfa = Mathf.Clamp01(s / 2f - mesafe + 0.5f);
                pikseller[y * s + x] = new Color(1f, 1f, 1f, alfa);
            }
        tex.SetPixels(pikseller);
        tex.Apply();
        yuvarlakSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        return yuvarlakSprite;
    }

    void ElPaneliAc(string baslik, string modAdi, bool renkli, bool is101)
    {
        seciliModAdi = modAdi;
        seciliRenkli = renkli;
        secili101 = is101;
        elPanelBaslik.text = baslik;

        string[] eller = is101 ? new string[] { "3", "5", "7", "11" } : new string[] { "5", "10", "15", "20" };
        seciliEl = PlayerPrefs.GetString(is101 ? "Okey101El" : "DuzEl", is101 ? "7" : "10");
        bool gecerli = false;
        foreach (var e in eller) if (e == seciliEl) gecerli = true;
        if (!gecerli) seciliEl = eller[1];

        foreach (var b in elButonlari) Destroy(b);
        elButonlari.Clear();

        Transform icerik = elPaneli.transform.GetChild(0);
        for (int i = 0; i < eller.Length; i++)
        {
            string el = eller[i];
            float x0 = i % 2 == 0 ? 0.13f : 0.515f;
            float y0 = i < 2 ? 0.485f : 0.275f;
            var b = SeffafButon(icerik, "El_" + el, x0, y0, x0 + 0.355f, y0 + 0.195f,
                () => { seciliEl = el; ElButonlariniBoya(); });
            YaziYap(b.transform, el + " EL", Vector2.zero, Vector2.one, 52, Color.white, true, TextAnchor.MiddleCenter);
            elButonlari.Add(b);
        }
        ElButonlariniBoya();
        elPaneli.SetActive(true);
    }

    void ElButonlariniBoya()
    {
        foreach (var b in elButonlari)
        {
            var txt = b.GetComponentInChildren<Text>();
            bool secili = txt != null && txt.text == seciliEl + " EL";
            b.GetComponent<Image>().color = secili ? new Color(1f, 0.78f, 0.08f, 0.25f) : new Color(1f, 0.85f, 0.3f, 0f);
            if (txt != null) txt.color = secili ? Color.black : Color.white;
            if (elCerceve != null) elCerceve.gameObject.SetActive(false);
        }
    }

    void ModuBaslat()
    {
        PlayerPrefs.SetString(OyunModuYonetici.PrefKeyMod, seciliModAdi);
        PlayerPrefs.SetInt(OyunModuYonetici.PrefKeyRenkli, seciliRenkli ? 1 : 0);
        PlayerPrefs.SetInt("RenkliTas", seciliRenkli ? 1 : 0);
        if (secili101)
        {
            int katlamali = seciliModAdi == OyunModuTipi.Katlamali101.ToString() ? 1 : 0;
            PlayerPrefs.SetInt(OyunModuYonetici.PrefKeyKatlamali, katlamali);
            PlayerPrefs.SetInt("Katlamali", katlamali);
            PlayerPrefs.SetString("Okey101El", seciliEl);
        }
        else
        {
            PlayerPrefs.SetString("DuzEl", seciliEl);
        }
        if (int.TryParse(seciliEl, out int elSayisi))
            PlayerPrefs.SetInt(OyunModuYonetici.PrefKeyElSayisi, elSayisi);
        PlayerPrefs.Save();
        OyunuTemizBaslat();
    }

    GameObject PanelYap(Transform parent, string isim, out Transform icerik)
    {
        var karartma = new GameObject(isim, typeof(RectTransform), typeof(Image));
        karartma.transform.SetParent(parent, false);
        var kRt = karartma.GetComponent<RectTransform>();
        kRt.anchorMin = Vector2.zero; kRt.anchorMax = Vector2.one;
        kRt.offsetMin = Vector2.zero; kRt.offsetMax = Vector2.zero;
        karartma.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);

        var panel = new GameObject("Icerik", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(karartma.transform, false);
        var pRt = panel.GetComponent<RectTransform>();
        pRt.anchorMin = new Vector2(0.24f, 0.10f); pRt.anchorMax = new Vector2(0.76f, 0.92f);
        pRt.offsetMin = Vector2.zero; pRt.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = lacivert;
        var cerceve = panel.AddComponent<Outline>();
        cerceve.effectColor = altin; cerceve.effectDistance = new Vector2(3, 3);

        icerik = panel.transform;
        return karartma;
    }

    GameObject BasitPanel(Transform parent, string baslik, string govde)
    {
        var panel = PanelYap(parent, "Panel_" + baslik, out Transform icerik);
        var rt = icerik.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.29f, 0.05f); rt.anchorMax = new Vector2(0.71f, 0.95f);
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        var img = icerik.GetComponent<Image>();
        img.sprite = Resources.Load<Sprite>("AltinCerceve");
        img.color = Color.white;
        var outline = icerik.GetComponent<Outline>();
        if (outline != null) Destroy(outline);
        YaziYap(icerik, baslik, new Vector2(0.12f, 0.865f), new Vector2(0.88f, 0.95f), baslik.Length > 12 ? 32 : 44, lacivertKoyu, true, TextAnchor.MiddleCenter);
        ButonYap(icerik, "X", new Vector2(0.855f, 0.885f), new Vector2(0.93f, 0.94f), "X", kirmizi, Color.white, 24, () => panel.SetActive(false));
        YaziYap(icerik, govde, new Vector2(0.16f, 0.28f), new Vector2(0.84f, 0.80f), 36, Color.white, false, TextAnchor.MiddleCenter);
        ButonYap(icerik, "Kapat", new Vector2(0.30f, 0.10f), new Vector2(0.70f, 0.19f), "KAPAT", kirmizi, Color.white, 34, () => panel.SetActive(false));
        panel.SetActive(false);
        return panel;
    }
    Text YaziDondur(Transform parent, string yazi, Vector2 min, Vector2 max, int boyut, Color renk)
    {
        YaziYap(parent, yazi, min, max, boyut, renk, true, TextAnchor.MiddleCenter);
        return parent.GetChild(parent.childCount - 1).GetComponent<Text>();
    }

    private void OyunuTemizBaslat()
    {
        for (int i = 0; i < 4; i++)
        {
            PlayerPrefs.DeleteKey("PanelSkor_" + i);
            PlayerPrefs.DeleteKey("Renkli101_MacToplam_" + i);
            PlayerPrefs.DeleteKey("MacToplamSkor_" + i);
        }
        PlayerPrefs.DeleteKey("PanelOynananEl");
        PlayerPrefs.DeleteKey("PanelSonIslenenEl");
        PlayerPrefs.DeleteKey("Renkli101_MacToplam_El");
        PlayerPrefs.DeleteKey("Renkli101_OynananEl");
        PlayerPrefs.DeleteKey("Renkli101_IlkBaslayanIndex");
        PlayerPrefs.Save();
        SceneManager.LoadScene(oyunSahneAdi);
    }

    void ButonSusle(GameObject obj, float cerceveKalinligi, bool icParlama)
    {
        var golge = obj.AddComponent<Shadow>();
        golge.effectColor = new Color(0f, 0f, 0f, 0.55f);
        golge.effectDistance = new Vector2(0f, -3f);
        var cerceve = obj.AddComponent<Outline>();
        cerceve.effectColor = altinParlak;
        cerceve.effectDistance = new Vector2(cerceveKalinligi, cerceveKalinligi);
        if (icParlama)
        {
            var parlama = new GameObject("IcParlama", typeof(RectTransform), typeof(Image));
            parlama.transform.SetParent(obj.transform, false);
            var pRt = parlama.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.08f, 0.56f);
            pRt.anchorMax = new Vector2(0.92f, 0.90f);
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;
            var pImg = parlama.GetComponent<Image>();
            pImg.color = new Color(1f, 1f, 1f, 0.22f);
            pImg.raycastTarget = false;
        }
    }

    void BuyumeEkle(GameObject o)
    {
        var rt = o.GetComponent<RectTransform>();
        if (rt == null) return;
        var trigger = o.GetComponent<EventTrigger>() ?? o.AddComponent<EventTrigger>();
        var giris = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        giris.callback.AddListener((d) => OlcekAnimasyonuBaslat(rt, 1.06f, false));
        trigger.triggers.Add(giris);
        var cikis = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        cikis.callback.AddListener((d) => OlcekAnimasyonuBaslat(rt, 1f, false));
        trigger.triggers.Add(cikis);
        var bas = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
        bas.callback.AddListener((d) => OlcekAnimasyonuBaslat(rt, basilincaOlcek, false));
        trigger.triggers.Add(bas);
        var birak = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
        birak.callback.AddListener((d) => OlcekAnimasyonuBaslat(rt, birakincaTepeOlcek, true));
        trigger.triggers.Add(birak);
    }

    void OlcekAnimasyonuBaslat(RectTransform rt, float hedefOlcek, bool ziplaVeDon)
    {
        if (rt == null || !gameObject.activeInHierarchy) return;
        if (aktifOlcekAnimasyonlari.TryGetValue(rt, out var eski) && eski != null)
            StopCoroutine(eski);
        aktifOlcekAnimasyonlari[rt] = StartCoroutine(OlcekCoroutine(rt, hedefOlcek, ziplaVeDon));
    }

    IEnumerator OlcekCoroutine(RectTransform rt, float hedefOlcek, bool ziplaVeDon)
    {
        Vector3 hedef = Vector3.one * hedefOlcek;
        while (rt != null && Vector3.Distance(rt.localScale, hedef) > 0.01f)
        {
            rt.localScale = Vector3.Lerp(rt.localScale, hedef, Time.unscaledDeltaTime * animasyonHizi);
            yield return null;
        }
        if (rt != null) rt.localScale = hedef;
        if (ziplaVeDon)
        {
            Vector3 normal = Vector3.one;
            while (rt != null && Vector3.Distance(rt.localScale, normal) > 0.01f)
            {
                rt.localScale = Vector3.Lerp(rt.localScale, normal, Time.unscaledDeltaTime * animasyonHizi);
                yield return null;
            }
            if (rt != null) rt.localScale = normal;
        }
        if (rt != null) aktifOlcekAnimasyonlari.Remove(rt);
    }

    GameObject SatirArkaPlan(Transform parent, float y, float yukseklik = 0.0825f)
    {
        var o = new GameObject("SatirBg", typeof(RectTransform), typeof(Image));
        o.transform.SetParent(parent, false);
        var r = o.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0.10f, y); r.anchorMax = new Vector2(0.90f, y + yukseklik);
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
        o.GetComponent<Image>().color = lacivertKoyu;
        return o;
    }

    void ToggleSatirYap(Transform parent, string baslik, float y, string kayitAdi)
    {
        int durum = PlayerPrefs.GetInt(kayitAdi, 1);
        var hap = new GameObject("Toggle_" + kayitAdi, typeof(RectTransform), typeof(Image), typeof(Button));
        hap.transform.SetParent(parent, false);
        var hr = hap.GetComponent<RectTransform>();
        hr.anchorMin = new Vector2(0.16f, y); hr.anchorMax = new Vector2(0.84f, y + 0.095f);
        hr.offsetMin = Vector2.zero; hr.offsetMax = Vector2.zero;
        hap.GetComponent<Image>().color = lacivertKoyu;
        ButonSusle(hap, 2f, true);
        YaziYap(hap.transform, baslik, new Vector2(0.06f, 0f), new Vector2(0.62f, 1f), 32, Color.white, true, TextAnchor.MiddleLeft);

        var durumObj = new GameObject("Durum", typeof(RectTransform), typeof(Image));
        durumObj.transform.SetParent(hap.transform, false);
        var dr = durumObj.GetComponent<RectTransform>();
        dr.anchorMin = new Vector2(0.66f, 0.14f); dr.anchorMax = new Vector2(0.95f, 0.86f);
        dr.offsetMin = Vector2.zero; dr.offsetMax = Vector2.zero;
        durumObj.GetComponent<Image>().color = durum == 1 ? yesil : gri;
        durumObj.GetComponent<Image>().raycastTarget = false;
        YaziYap(durumObj.transform, durum == 1 ? "AÇIK" : "KAPALI", Vector2.zero, Vector2.one, 28, Color.white, true, TextAnchor.MiddleCenter);
        var durumYazi = durumObj.GetComponentInChildren<Text>();

        hap.GetComponent<Button>().onClick.AddListener(() => {
            int yeni = PlayerPrefs.GetInt(kayitAdi, 1) == 1 ? 0 : 1;
            PlayerPrefs.SetInt(kayitAdi, yeni); PlayerPrefs.Save();
            durumObj.GetComponent<Image>().color = yeni == 1 ? yesil : gri;
            durumYazi.text = yeni == 1 ? "AÇIK" : "KAPALI";
        });
        BuyumeEkle(hap);
    }

    void SecimSatirYap(Transform parent, string baslik, float y, string kayitAdi, string varsayilan, string[] secenekler)
    {
        YaziYap(parent, baslik, new Vector2(0.16f, y + 0.085f), new Vector2(0.84f, y + 0.14f), 32, altinParlak, true, TextAnchor.MiddleCenter);
        string secili = PlayerPrefs.GetString(kayitAdi, varsayilan);
        var butonlar = new List<GameObject>();
        float alan = 0.68f / secenekler.Length;
        for (int i = 0; i < secenekler.Length; i++)
        {
            string deger = secenekler[i];
            bool aktif = deger == secili;
            float x0 = 0.16f + i * alan;
            var b = ButonYap(parent, "Secim_" + i, new Vector2(x0 + 0.008f, y), new Vector2(x0 + alan - 0.008f, y + 0.075f),
                deger, aktif ? altin : lacivertKoyu, aktif ? Color.black : Color.white, 28, null);
            butonlar.Add(b);
            b.GetComponent<Button>().onClick.AddListener(() => {
                PlayerPrefs.SetString(kayitAdi, deger); PlayerPrefs.Save();
                foreach (var obj in butonlar)
                {
                    var txt = obj.GetComponentInChildren<Text>();
                    bool sec = txt != null && txt.text == deger;
                    obj.GetComponent<Image>().color = sec ? altin : lacivertKoyu;
                    if (txt != null) txt.color = sec ? Color.black : Color.white;
                }
            });
        }
    }


    void IkiSecimYap(Transform parent, string baslik, float y, string kayitAdi, string[] secenekler)
    {
        var satir = SatirArkaPlan(parent, y);
        YaziYap(parent, baslik, new Vector2(0.07f, y), new Vector2(0.38f, y + 0.055f), 25, Color.white, true, TextAnchor.MiddleLeft);
        int secili = PlayerPrefs.GetInt(kayitAdi, 1);
        if (kayitAdi == "Katlamali")
            katlamaliSatirGrubu = satir.GetComponent<CanvasGroup>() ?? satir.AddComponent<CanvasGroup>();
        for (int i = 0; i < 2; i++)
        {
            int idx = i;
            bool aktif = (idx == 0 && secili == 1) || (idx == 1 && secili == 0);
            float hucreBas = 0.41f + i * 0.27f;
            float hucreSon = hucreBas + 0.25f;
            float merkez = (hucreBas + hucreSon) * 0.5f;
            float yarim = (hucreSon - hucreBas) * 0.375f;
            var b = ButonYap(parent, "Iki_" + kayitAdi + "_" + i, new Vector2(merkez - yarim, y + 0.007f), new Vector2(merkez + yarim, y + 0.048f), secenekler[i], aktif ? yesil : lacivertKoyu, Color.white, 20, null);
            if (kayitAdi == "Katlamali")
                katlamaliButonlari.Add(b);
            else if (kayitAdi == "RenkliTas")
            {
                if (idx == 0) renkliAcikButon = b.GetComponent<Button>();
                else renksizAcikButon = b.GetComponent<Button>();
            }
            b.GetComponent<Button>().onClick.AddListener(() => {
                int yeniDeger = idx == 0 ? 1 : 0;
                PlayerPrefs.SetInt(kayitAdi, yeniDeger);
                if (kayitAdi == "RenkliTas")
                    PlayerPrefs.SetInt(OyunModuYonetici.PrefKeyRenkli, yeniDeger);
                else if (kayitAdi == "Katlamali")
                {
                    PlayerPrefs.SetInt(OyunModuYonetici.PrefKeyKatlamali, yeniDeger);
                    var mod = yeniDeger == 1 ? OyunModuTipi.Katlamali101 : OyunModuTipi.Katlamasiz101;
                    PlayerPrefs.SetString(OyunModuYonetici.PrefKeyMod, mod.ToString());
                }
                PlayerPrefs.Save();
                ModSenkronUIGuncelle();
            });
        }
    }

    private void ModSenkronUIGuncelle()
    {
        string kayitliMod = PlayerPrefs.GetString(OyunModuYonetici.PrefKeyMod, OyunModuTipi.Katlamali101.ToString());
        bool is101 = kayitliMod != OyunModuTipi.DuzOkey.ToString();
        bool isKatlamali = PlayerPrefs.GetInt(OyunModuYonetici.PrefKeyKatlamali, 1) == 1;
        string seciliDuz = PlayerPrefs.GetString("DuzEl", "10");
        string secili101 = PlayerPrefs.GetString("Okey101El", "7");
        GrupSecimBoya(duzElButonlari, !is101, seciliDuz);
        GrupSecimBoya(okey101ElButonlari, is101, secili101);
        if (katlamaliSatirGrubu != null)
        {
            katlamaliSatirGrubu.interactable = is101;
            katlamaliSatirGrubu.alpha = is101 ? 1f : 0.45f;
        }
        for (int i = 0; i < katlamaliButonlari.Count; i++)
        {
            var obj = katlamaliButonlari[i];
            if (obj == null) continue;
            var btn = obj.GetComponent<Button>();
            var img = obj.GetComponent<Image>();
            bool aktif = is101 && ((i == 0 && isKatlamali) || (i == 1 && !isKatlamali));
            if (btn != null) btn.interactable = is101;
            if (img != null) img.color = !is101 ? gri : (aktif ? yesil : lacivertKoyu);
        }
        int renkli = PlayerPrefs.GetInt(OyunModuYonetici.PrefKeyRenkli, PlayerPrefs.GetInt("RenkliTas", 1));
        if (renkliAcikButon != null)
            renkliAcikButon.GetComponent<Image>().color = renkli == 1 ? yesil : lacivertKoyu;
        if (renksizAcikButon != null)
            renksizAcikButon.GetComponent<Image>().color = renkli == 0 ? yesil : lacivertKoyu;
    }

    private void GrupSecimBoya(List<GameObject> grup, bool grupAktif, string seciliDeger)
    {
        foreach (var obj in grup)
        {
            if (obj == null) continue;
            var img = obj.GetComponent<Image>();
            var txt = obj.GetComponentInChildren<Text>();
            var btn = obj.GetComponent<Button>();
            bool secili = grupAktif && txt != null && txt.text == seciliDeger;
            if (btn != null) btn.interactable = grupAktif;
            if (img != null) img.color = secili ? altin : (grupAktif ? lacivertKoyu : gri);
            if (txt != null) txt.color = secili ? Color.black : Color.white;
        }
    }

    void BotProfilYap(Transform parent, float y)
    {
        SatirArkaPlan(parent, y, 0.17f);
        YaziYap(parent, "BOT PROFİLİ - İSİM YAZ", new Vector2(0.07f, y + 0.13f), new Vector2(0.93f, y + 0.17f), 25, Color.white, true, TextAnchor.MiddleLeft);
        string[] varsayilanIsimler = { "SAMET", "ASMİN", "AYŞE" };
        var butonlar = new List<GameObject>();
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            string kayit = "BotIsim" + idx;
            string isim = PlayerPrefs.GetString(kayit, varsayilanIsimler[idx]);
            bool aktif = PlayerPrefs.GetString("BotSeciliIndex", "1") == idx.ToString();
            float x0 = 0.08f + i * 0.30f;
            var b = new GameObject("Bot_" + idx, typeof(RectTransform), typeof(Button), typeof(Image));
            b.transform.SetParent(parent, false);
            var br = b.GetComponent<RectTransform>();
            br.anchorMin = new Vector2(x0 + 0.068f, y + 0.06f); br.anchorMax = new Vector2(x0 + 0.182f, y + 0.12f);
            br.offsetMin = Vector2.zero; br.offsetMax = Vector2.zero;
            var bImg = b.GetComponent<Image>();
            Sprite botSprite = Resources.Load<Sprite>("Bot_" + idx);
            if (botSprite != null)
            {
                bImg.sprite = botSprite;
                bImg.color = Color.white;
                bImg.preserveAspect = true;
            }
            else
            {
                bImg.color = aktif ? altin : new Color32(60, 80, 120, 255);
                YaziYap(b.transform, isim.Substring(0, 1), Vector2.zero, Vector2.one, 32, aktif ? Color.black : Color.white, true, TextAnchor.MiddleCenter);
            }
            ButonSusle(b, aktif ? 2.5f : 1.5f, false);
            butonlar.Add(b);
            BuyumeEkle(b);
            var inputObj = new GameObject("Isim_" + idx, typeof(RectTransform), typeof(InputField), typeof(Image));
            inputObj.transform.SetParent(parent, false);
            var ir = inputObj.GetComponent<RectTransform>();
            ir.anchorMin = new Vector2(x0 + 0.025f, y + 0.01f); ir.anchorMax = new Vector2(x0 + 0.225f, y + 0.05f);
            ir.offsetMin = Vector2.zero; ir.offsetMax = Vector2.zero;
            inputObj.GetComponent<Image>().color = lacivertKoyu;
            var input = inputObj.GetComponent<InputField>();
            var txtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtObj.transform.SetParent(inputObj.transform, false);
            var tr2 = txtObj.GetComponent<RectTransform>(); tr2.anchorMin = Vector2.zero; tr2.anchorMax = Vector2.one; tr2.offsetMin = Vector2.zero; tr2.offsetMax = Vector2.zero;
            var txt = txtObj.GetComponent<Text>(); txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); txt.fontSize = 22; txt.color = Color.white; txt.alignment = TextAnchor.MiddleCenter;
            input.textComponent = txt; input.text = isim;
            input.onEndEdit.AddListener((yeniIsim) => {
                if (string.IsNullOrWhiteSpace(yeniIsim)) yeniIsim = varsayilanIsimler[idx];
                PlayerPrefs.SetString(kayit, yeniIsim.ToUpper()); PlayerPrefs.Save();
                txt.text = yeniIsim.ToUpper();
            });
            b.GetComponent<Button>().onClick.AddListener(() => {
                PlayerPrefs.SetString("BotProfil", PlayerPrefs.GetString(kayit, varsayilanIsimler[idx]));
                PlayerPrefs.SetString("BotSeciliIndex", idx.ToString()); PlayerPrefs.Save();
                foreach (var bb in butonlar) { var ol = bb.GetComponent<Outline>(); if (ol) ol.effectDistance = new Vector2(1.5f, 1.5f); }
                var oo = b.GetComponent<Outline>(); if (oo) oo.effectDistance = new Vector2(2.5f, 2.5f);
            });
        }
    }

    GameObject ButonYap(Transform parent, string isim, Vector2 min, Vector2 max, string yazi, Color bg, Color yaziRenk, int boyut, UnityEngine.Events.UnityAction tik)
    {
        var o = new GameObject(isim, typeof(RectTransform), typeof(Button), typeof(Image));
        o.transform.SetParent(parent, false);
        var rt = o.GetComponent<RectTransform>();
        rt.anchorMin = min; rt.anchorMax = max;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        o.GetComponent<Image>().color = bg;
        ButonSusle(o, 1.6f, true);
        if (tik != null) o.GetComponent<Button>().onClick.AddListener(tik);
        YaziYap(o.transform, yazi, Vector2.zero, Vector2.one, boyut, yaziRenk, true, TextAnchor.MiddleCenter);
        BuyumeEkle(o);
        return o;
    }

    void YaziYap(Transform parent, string yazi, Vector2 min, Vector2 max, int boyut, Color renk, bool kalin = false, TextAnchor hiza = TextAnchor.MiddleCenter)
    {
        var o = new GameObject("Yazi_" + yazi, typeof(RectTransform), typeof(Text));
        o.transform.SetParent(parent, false);
        var rt = o.GetComponent<RectTransform>();
        rt.anchorMin = min; rt.anchorMax = max;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        var t = o.GetComponent<Text>();
        t.text = yazi; t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = boyut; t.color = renk;
        t.alignment = hiza;
        t.raycastTarget = false;
        if (kalin) t.fontStyle = FontStyle.Bold;
        var outl = o.AddComponent<Outline>();
        outl.effectColor = renk == Color.black ? new Color(1f, 1f, 1f, 0.35f) : new Color(0f, 0f, 0f, 0.72f);
        outl.effectDistance = new Vector2(1.2f, -1.2f);
    }

    void ResimliButonYap(Transform parent, string spriteAdi, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction tik)
    {
        var o = new GameObject(spriteAdi, typeof(RectTransform), typeof(Button), typeof(Image));
        o.transform.SetParent(parent, false);
        var rt = o.GetComponent<RectTransform>();
        rt.anchorMin = min; rt.anchorMax = max;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        var img = o.GetComponent<Image>();
        img.sprite = Resources.Load<Sprite>(spriteAdi);
        img.preserveAspect = true;
        o.GetComponent<Button>().onClick.AddListener(tik);
        BuyumeEkle(o);
    }
}