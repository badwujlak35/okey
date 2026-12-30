using System.Collections;

using TMPro;

using UnityEngine;

using UnityEngine.EventSystems;

using UnityEngine.UI;



public class SkorTablosuButonu : MonoBehaviour

{

    public static SkorTablosuButonu Instance { get; private set; }



    private const string MacSkorPrefsPrefix = "MacToplamSkor_";



    [Header("Animasyon ve Yerleşim")]

    public float kaymaHizi = 14f;

    public float varsayilanGenislik = 168f;

    public float varsayilanYukseklik = 56f;

    public float panelYuksekligi = 380f;

    public float yanBosluk = 32f;

    public float menuSolBoslugu = 12f;

    public int overlaySortingOrder = 500;



    private Canvas hedefCanvas;

    private Canvas overlayCanvas;

    private RectTransform kokRt;

    private RectTransform butonRt;

    private RectTransform panelRt;

    private CanvasGroup panelCg;

    private TMP_Text butonAltYazi;

    private TMP_Text modSatiri;

    private TMP_Text elSatiri;

    private TMP_Text[] oyuncuAdText = new TMP_Text[4];

    private TMP_Text[] oyuncuPuanText = new TMP_Text[4];

    private TMP_Text[] oyuncuDurumText = new TMP_Text[4];



    private bool acik;

    private Vector2 acikPos;

    private Vector2 kapaliPos;

    private Coroutine kaymaRoutine;

    private float sonGuncelleme;

    private int sonMenuHash;

    private bool kuruldu;



    void Awake()

    {

        if (Instance != null && Instance != this)

        {

            Destroy(gameObject);

            return;

        }

        Instance = this;

    }



    void OnEnable()

    {

        if (!kuruldu)

            StartCoroutine(KurulumGecikmeli());

    }



    void Start()

    {

        if (!kuruldu)

            StartCoroutine(KurulumGecikmeli());

    }



    IEnumerator KurulumGecikmeli()

    {

        for (int i = 0; i < 6; i++)

            yield return null;



        Canvas.ForceUpdateCanvases();

        UIKur();

        VerileriYenile();

    }



    void Update()

    {

        if (!kuruldu || panelRt == null || butonRt == null) return;



        RectTransform menuRt = MenuButonuBul();

        int menuHash = menuRt != null

        ? Mathf.RoundToInt(menuRt.position.x * 10f + menuRt.position.y * 100f + menuRt.rect.width * 1000f + menuRt.rect.height * 10000f)

        : -1;



        if (menuHash != sonMenuHash)

        {

            sonMenuHash = menuHash;

            MenuBoyutVeKonumUygula(menuRt);

        }



        if (Time.unscaledTime - sonGuncelleme >= 0.35f)

        {

            sonGuncelleme = Time.unscaledTime;

            VerileriYenile();

        }

    }



    void UIKur()

    {

        hedefCanvas = AnaCanvasBul();



        GameObject eski = GameObject.Find("SkorTablosuOverlay");

        if (eski != null) Destroy(eski);



        var kok = new GameObject("SkorTablosuOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

        if (hedefCanvas != null)

            kok.transform.SetParent(hedefCanvas.transform, false);



        kokRt = kok.GetComponent<RectTransform>();

        kokRt.anchorMin = Vector2.zero;

        kokRt.anchorMax = Vector2.one;

        kokRt.offsetMin = Vector2.zero;

        kokRt.offsetMax = Vector2.zero;



        overlayCanvas = kok.GetComponent<Canvas>();

        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;

        overlayCanvas.overrideSorting = true;

        overlayCanvas.sortingOrder = overlaySortingOrder;



        var scaler = kok.GetComponent<CanvasScaler>();

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution = new Vector2(1920f, 1080f);

        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

        scaler.matchWidthOrHeight = 0.5f;



        Canvas.ForceUpdateCanvases();



        RectTransform menuRt = MenuButonuBul();

        float butonGenislik = menuRt != null && menuRt.rect.width > 20f ? menuRt.rect.width : varsayilanGenislik;

        float butonYukseklik = menuRt != null && menuRt.rect.height > 20f ? menuRt.rect.height : varsayilanYukseklik;



        var btnGo = new GameObject("BtnSkorTablosu", typeof(RectTransform), typeof(Image), typeof(Button));

        btnGo.transform.SetParent(kok.transform, false);

        butonRt = btnGo.GetComponent<RectTransform>();

        butonRt.sizeDelta = new Vector2(butonGenislik, butonYukseklik);

        MenuBoyutVeKonumUygula(menuRt);



        var btnImg = btnGo.GetComponent<Image>();

        btnImg.sprite = YuvarlakSprite(256, 96, 14f,

        new Color(0.14f, 0.46f, 0.96f), new Color(0.03f, 0.12f, 0.36f),

        new Color(1f, 0.80f, 0.22f), 3f);

        btnImg.type = Image.Type.Sliced;



        var golge = btnGo.AddComponent<Shadow>();

        golge.effectColor = new Color(0f, 0f, 0f, 0.55f);

        golge.effectDistance = new Vector2(0f, -3f);



        var btn = btnGo.GetComponent<Button>();

        btn.transition = Selectable.Transition.None;

        btn.onClick.AddListener(TogglePanel);



        var ustTxt = YaziOlustur(btnGo.transform, "Baslik", "SKOR", Mathf.Clamp(butonYukseklik * 0.35f, 15f, 22f),

        new Color(1f, 0.90f, 0.45f), new Vector2(0f, butonYukseklik * 0.16f), new Vector2(butonGenislik - 10f, butonYukseklik * 0.50f));

        butonAltYazi = YaziOlustur(btnGo.transform, "ElOzeti", "1/3", Mathf.Clamp(butonYukseklik * 0.22f, 11f, 15f),

        new Color(0.84f, 0.96f, 1f), new Vector2(0f, -butonYukseklik * 0.22f), new Vector2(butonGenislik - 10f, butonYukseklik * 0.36f));



        var hover = btnGo.AddComponent<SkorButonEfekti>();

        hover.Kur(butonRt, ustTxt);



        float canvasGenislik = Mathf.Max(960f, kokRt.rect.width);

        float panelGenislik = Mathf.Max(680f, canvasGenislik - yanBosluk * 2f);



        var panelGo = new GameObject("SkorAcilirPanel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));

        panelGo.transform.SetParent(kok.transform, false);

        panelRt = panelGo.GetComponent<RectTransform>();

        panelCg = panelGo.GetComponent<CanvasGroup>();



        panelRt.anchorMin = new Vector2(0.5f, 1f);

        panelRt.anchorMax = new Vector2(0.5f, 1f);

        panelRt.pivot = new Vector2(0.5f, 1f);

        panelRt.sizeDelta = new Vector2(panelGenislik, panelYuksekligi);



        float ustOfset = Mathf.Max(84f, -butonRt.anchoredPosition.y + butonYukseklik + 12f);

        acikPos = new Vector2(0f, -ustOfset);

        kapaliPos = new Vector2(0f, panelYuksekligi + 80f);

        panelRt.anchoredPosition = kapaliPos;

        panelCg.alpha = 0f;

        panelCg.blocksRaycasts = false;

        panelCg.interactable = false;



        var pImg = panelGo.GetComponent<Image>();

        pImg.sprite = YuvarlakSprite(512, 256, 22f,

        new Color(0.07f, 0.25f, 0.66f), new Color(0.02f, 0.07f, 0.22f),

        new Color(1f, 0.78f, 0.18f), 3f);

        pImg.type = Image.Type.Sliced;



        var pGolge = panelGo.AddComponent<Shadow>();

        pGolge.effectColor = new Color(0f, 0f, 0f, 0.72f);

        pGolge.effectDistance = new Vector2(0f, -8f);



        float icGen = panelGenislik - 128f;

        var baslikTxt = YaziOlustur(panelGo.transform, "PanelBaslik", "SKOR TABLOSU", 24f,

        new Color(1f, 0.90f, 0.42f), Vector2.zero, Vector2.zero);

        KenarYerlestir(baslikTxt.rectTransform, 28f, icGen * 0.26f, -14f, -56f);

        baslikTxt.alignment = TextAlignmentOptions.Left;

        baslikTxt.textWrappingMode = TextWrappingModes.NoWrap;



        modSatiri = YaziOlustur(panelGo.transform, "ModSatiri", "Oyun: -", 20f,

        new Color(0.78f, 0.96f, 1f), Vector2.zero, Vector2.zero);

        KenarYerlestir(modSatiri.rectTransform, 28f + icGen * 0.27f, icGen * 0.46f, -14f, -56f);

        modSatiri.alignment = TextAlignmentOptions.Center;

        modSatiri.textWrappingMode = TextWrappingModes.NoWrap;



        elSatiri = YaziOlustur(panelGo.transform, "ElSatiri", "El: 1 / 3", 21f,

        new Color(1f, 0.88f, 0.38f), Vector2.zero, Vector2.zero);

        KenarYerlestir(elSatiri.rectTransform, 28f + icGen * 0.74f, icGen * 0.26f, -14f, -56f);

        elSatiri.alignment = TextAlignmentOptions.Right;

        elSatiri.textWrappingMode = TextWrappingModes.NoWrap;



        var kapatGo = new GameObject("BtnKapat", typeof(RectTransform), typeof(Image), typeof(Button));

        kapatGo.transform.SetParent(panelGo.transform, false);

        var kapatRt = kapatGo.GetComponent<RectTransform>();

        kapatRt.anchorMin = new Vector2(1f, 1f);

        kapatRt.anchorMax = new Vector2(1f, 1f);

        kapatRt.pivot = new Vector2(1f, 1f);

        kapatRt.anchoredPosition = new Vector2(-20f, -14f);

        kapatRt.sizeDelta = new Vector2(56f, 42f);

        kapatGo.GetComponent<Image>().color = new Color(0.84f, 0.18f, 0.18f);

        kapatGo.GetComponent<Button>().onClick.AddListener(() => PanelAyarla(false));

        YaziOlustur(kapatGo.transform, "X", "X", 22f, Color.white, Vector2.zero, new Vector2(56f, 42f));



        float tabloGen = panelGenislik - 56f;

        var kolAd = YaziOlustur(panelGo.transform, "KolAd", "OYUNCU", 18f, new Color(0.68f, 0.90f, 1f), Vector2.zero, Vector2.zero);

        KenarYerlestir(kolAd.rectTransform, 28f, tabloGen * 0.44f, -72f, -104f);

        kolAd.alignment = TextAlignmentOptions.Left;



        var kolPuan = YaziOlustur(panelGo.transform, "KolPuan", "TOPLAM PUAN", 18f, new Color(0.68f, 0.90f, 1f), Vector2.zero, Vector2.zero);

        KenarYerlestir(kolPuan.rectTransform, 28f + tabloGen * 0.46f, tabloGen * 0.28f, -72f, -104f);

        kolPuan.alignment = TextAlignmentOptions.Center;



        var kolDurum = YaziOlustur(panelGo.transform, "KolDurum", "DURUM", 18f, new Color(0.68f, 0.90f, 1f), Vector2.zero, Vector2.zero);

        KenarYerlestir(kolDurum.rectTransform, 28f + tabloGen * 0.76f, tabloGen * 0.24f, -72f, -104f);

        kolDurum.alignment = TextAlignmentOptions.Right;



        CizgiEkle(panelGo.transform, "CizgiKolon", -108f, panelGenislik - 40f, 1.5f, new Color(0.55f, 0.82f, 1f, 0.45f));



        float listeUst = -112f;

        float listeAlt = -panelYuksekligi + 16f;

        float satirYuk = (listeUst - listeAlt) / 4f;



        for (int i = 0; i < 4; i++)

        {

            float yTop = listeUst - i * satirYuk;

            float yBot = yTop - satirYuk;



            oyuncuAdText[i] = YaziOlustur(panelGo.transform, $"Ad_{i}", "-", 23f,

            new Color(1f, 0.92f, 0.55f), Vector2.zero, Vector2.zero);

            KenarYerlestir(oyuncuAdText[i].rectTransform, 28f, tabloGen * 0.44f, yTop, yBot + 4f);

            oyuncuAdText[i].alignment = TextAlignmentOptions.Left;

            oyuncuAdText[i].textWrappingMode = TextWrappingModes.NoWrap;

            oyuncuAdText[i].overflowMode = TextOverflowModes.Ellipsis;



            oyuncuPuanText[i] = YaziOlustur(panelGo.transform, $"Puan_{i}", "0", 24f,

            Color.white, Vector2.zero, Vector2.zero);

            KenarYerlestir(oyuncuPuanText[i].rectTransform, 28f + tabloGen * 0.46f, tabloGen * 0.28f, yTop, yBot + 4f);

            oyuncuPuanText[i].alignment = TextAlignmentOptions.Center;

            oyuncuPuanText[i].textWrappingMode = TextWrappingModes.NoWrap;



            oyuncuDurumText[i] = YaziOlustur(panelGo.transform, $"Durum_{i}", "-", 21f,

            new Color(0.75f, 0.95f, 1f), Vector2.zero, Vector2.zero);

            KenarYerlestir(oyuncuDurumText[i].rectTransform, 28f + tabloGen * 0.76f, tabloGen * 0.24f, yTop, yBot + 4f);

            oyuncuDurumText[i].alignment = TextAlignmentOptions.Right;

            oyuncuDurumText[i].textWrappingMode = TextWrappingModes.NoWrap;



            if (i < 3)

            {

                CizgiEkle(panelGo.transform, $"CizgiSatir_{i}", yBot, panelGenislik - 40f, 2f,

                new Color(0.65f, 0.85f, 1f, 0.35f));

            }

        }



        kuruldu = true;

    }



    static void KenarYerlestir(RectTransform rt, float solX, float genislik, float ustY, float altY)

    {

        rt.anchorMin = new Vector2(0f, 1f);

        rt.anchorMax = new Vector2(0f, 1f);

        rt.pivot = new Vector2(0f, 1f);

        rt.anchoredPosition = new Vector2(solX, ustY);

        rt.sizeDelta = new Vector2(genislik, Mathf.Max(20f, ustY - altY));

    }



    Canvas AnaCanvasBul()

    {

        foreach (var cv in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))

        {

            if (cv == null || cv.name == "SkorTablosuOverlay") continue;

            if (cv.renderMode != RenderMode.WorldSpace)

                return cv;

        }

        return null;

    }



    void MenuBoyutVeKonumUygula(RectTransform menuRt)

    {

        if (butonRt == null || kokRt == null) return;



        butonRt.anchorMin = new Vector2(1f, 1f);

        butonRt.anchorMax = new Vector2(1f, 1f);

        butonRt.pivot = new Vector2(1f, 1f);



        if (menuRt != null)

        {

            float genislik = menuRt.rect.width > 20f ? menuRt.rect.width : varsayilanGenislik;

            float yukseklik = menuRt.rect.height > 20f ? menuRt.rect.height : varsayilanYukseklik;

            butonRt.sizeDelta = new Vector2(genislik, yukseklik);



            Vector3[] corners = new Vector3[4];

            menuRt.GetWorldCorners(corners);

            Canvas menuCanvas = menuRt.GetComponentInParent<Canvas>();

            Camera cam = menuCanvas != null && menuCanvas.renderMode != RenderMode.ScreenSpaceOverlay

            ? menuCanvas.worldCamera : null;



            Vector2 ekranSolUst = RectTransformUtility.WorldToScreenPoint(cam, corners[1]);

            RectTransformUtility.ScreenPointToLocalPointInRectangle(kokRt, ekranSolUst, null, out Vector2 merkezYerel);



            float halfW = kokRt.rect.width * 0.5f;

            float halfH = kokRt.rect.height * 0.5f;

            float x = Mathf.Min(-12f, (merkezYerel.x - halfW) - menuSolBoslugu);

            float y = Mathf.Min(-6f, merkezYerel.y - halfH);



            butonRt.anchoredPosition = new Vector2(x, y);

            return;

        }



        butonRt.sizeDelta = new Vector2(varsayilanGenislik, varsayilanYukseklik);

        butonRt.anchoredPosition = new Vector2(-180f, -18f);

    }



    void CizgiEkle(Transform parent, string ad, float y, float genislik, float kalinlik, Color renk)

    {

        var go = new GameObject(ad, typeof(RectTransform), typeof(Image));

        go.transform.SetParent(parent, false);

        var rt = go.GetComponent<RectTransform>();

        rt.anchorMin = new Vector2(0.5f, 1f);

        rt.anchorMax = new Vector2(0.5f, 1f);

        rt.pivot = new Vector2(0.5f, 0.5f);

        rt.anchoredPosition = new Vector2(0f, y);

        rt.sizeDelta = new Vector2(genislik, kalinlik);

        var img = go.GetComponent<Image>();

        img.color = renk;

        img.raycastTarget = false;

    }



    RectTransform MenuButonuBul()

    {

        foreach (var btn in FindObjectsByType<Button>(FindObjectsInactive.Exclude))

        {

            if (btn == null || btn.name == "BtnSkorTablosu" || btn.name == "BtnKapat") continue;

            var rt = btn.GetComponent<RectTransform>();

            if (rt == null) continue;



            string n = btn.name.ToLowerInvariant();

            var tmp = btn.GetComponentInChildren<TMP_Text>();

            var leg = btn.GetComponentInChildren<Text>();

            string t = ((tmp != null ? tmp.text : "") + " " + (leg != null ? leg.text : "")).ToLowerInvariant();



            if (n.Contains("menu") || n.Contains("menü") || t.Contains("menu") || t.Contains("menü"))

                return rt;

        }

        return null;

    }



    public void TogglePanel()

    {

        PanelAyarla(!acik);

    }



    public void PanelAyarla(bool hedefAcik)

    {

        acik = hedefAcik;

        VerileriYenile();



        if (panelRt == null || panelCg == null) return;



        panelCg.blocksRaycasts = acik;

        panelCg.interactable = acik;

        if (acik && overlayCanvas != null)

            overlayCanvas.sortingOrder = Mathf.Max(overlaySortingOrder, 600);



        if (kaymaRoutine != null) StopCoroutine(kaymaRoutine);

        kaymaRoutine = StartCoroutine(KaymaAnimasyonu(acik ? acikPos : kapaliPos, acik ? 1f : 0f));

    }



    IEnumerator KaymaAnimasyonu(Vector2 hedefPos, float hedefAlpha)

    {

        while (panelRt != null && panelCg != null)

        {

            panelRt.anchoredPosition = Vector2.Lerp(panelRt.anchoredPosition, hedefPos,

            Mathf.Clamp01(Time.unscaledDeltaTime * kaymaHizi));

            panelCg.alpha = Mathf.Lerp(panelCg.alpha, hedefAlpha,

            Mathf.Clamp01(Time.unscaledDeltaTime * kaymaHizi));



            if (Vector2.Distance(panelRt.anchoredPosition, hedefPos) < 1.5f &&

            Mathf.Abs(panelCg.alpha - hedefAlpha) < 0.02f)

                break;



            yield return null;

        }



        if (panelRt != null) panelRt.anchoredPosition = hedefPos;

        if (panelCg != null) panelCg.alpha = hedefAlpha;

        kaymaRoutine = null;

    }



    public static void KaliciSkorlariKaydet(int[] puanlar)

    {

        if (puanlar == null || puanlar.Length < 4) return;

        for (int i = 0; i < 4; i++)

            PlayerPrefs.SetInt(MacSkorPrefsPrefix + i, puanlar[i]);

        PlayerPrefs.Save();

    }



    public static void KaliciSkorlariSifirla()

    {

        for (int i = 0; i < 4; i++)

        {

            PlayerPrefs.DeleteKey(MacSkorPrefsPrefix + i);

            PlayerPrefs.DeleteKey("Renkli101_MacToplam_" + i);

        }

        PlayerPrefs.DeleteKey("Renkli101_MacToplam_El");

        PlayerPrefs.Save();



        var skorYon = SkorPaneli101.Instance;

        if (skorYon != null)

        {

            if (skorYon.OyuncuToplamPuanlari != null)

                for (int i = 0; i < skorYon.OyuncuToplamPuanlari.Length; i++)

                    skorYon.OyuncuToplamPuanlari[i] = 0;

            if (skorYon.SonElPuanlari != null)

                for (int i = 0; i < skorYon.SonElPuanlari.Length; i++)

                    skorYon.SonElPuanlari[i] = 0;
            if (GostergeRenginiBelirle.Instance != null)
                GostergeRenginiBelirle.Instance.YeniMaciSifirla();

            if (Instance != null)
                Instance.VerileriYenile();
        }

    }



    static int[] KaliciSkorlariOku()

    {

        int[] sonuc = new int[4];

        var modYon = OyunModuYonetici.Instance;

        var skorYon = SkorPaneli101.Instance;



        int oynanan = 0;

        if (skorYon != null) oynanan = Mathf.Max(oynanan, skorYon.OynananElSayisi);

        if (modYon != null) oynanan = Mathf.Max(oynanan, modYon.oynananEl);



        if (oynanan <= 0)

            return sonuc;



        if (skorYon != null && skorYon.OyuncuToplamPuanlari != null && skorYon.OyuncuToplamPuanlari.Length >= 4)

        {

            for (int i = 0; i < 4; i++)

                sonuc[i] = skorYon.OyuncuToplamPuanlari[i];

            return sonuc;

        }



        for (int i = 0; i < 4; i++)

            sonuc[i] = PlayerPrefs.GetInt(MacSkorPrefsPrefix + i, 0);

        return sonuc;

    }



    public void VerileriYenile()

    {

        var modYon = OyunModuYonetici.Instance;

        OyunModuTipi mod = modYon != null ? modYon.aktifMod : ModPrefsTenOku();

        bool renkli = modYon != null

        ? modYon.renkliAktif

        : (PlayerPrefs.GetInt("RenkliMod", 1) == 1 || PlayerPrefs.GetInt("RenkliTas", 0) == 1);

        int hedefEl = modYon != null ? Mathf.Max(1, modYon.seciliElSayisi) : Mathf.Max(1, PlayerPrefs.GetInt("SeciliElSayisi", 3));



        int oynanan = 0;

        if (SkorPaneli101.Instance != null && SkorPaneli101.Instance.OynananElSayisi > 0)

            oynanan = SkorPaneli101.Instance.OynananElSayisi;

        else if (modYon != null && modYon.oynananEl > 0)

            oynanan = modYon.oynananEl;



        int gosterilenEl = oynanan <= 0 ? 1 : Mathf.Min(oynanan, hedefEl);



        string modAdi = mod switch

        {

            OyunModuTipi.DuzOkey => "Düz Okey",

            OyunModuTipi.Katlamali101 => "Katlamalı 101",

            _ => "Katlamasız 101"

        };

        string renkAdi = renkli ? "Renkli" : "Renksiz";



        if (butonAltYazi != null) butonAltYazi.text = $"{gosterilenEl}/{hedefEl} • {modAdi}";

        if (modSatiri != null) modSatiri.text = $"Oyun: <b>{renkAdi} {modAdi}</b>";

        if (elSatiri != null) elSatiri.text = $"El: <b>{gosterilenEl} / {hedefEl}</b>";



        string[] adlar =

        {

"Sen",

"Sağ (" + BotIsimAl(0, "SAMET") + ")",

"Karşı (" + BotIsimAl(2, "AYŞE") + ")",

"Sol (" + BotIsimAl(1, "ASMİN") + ")"

};

        int[] degerler = new int[4];

        bool duz = mod == OyunModuTipi.DuzOkey && DuzOkeyYoneticisi.Instance != null;



        if (duz)

        {

            var p = DuzOkeyYoneticisi.Instance.oyuncuPuanlari;

            for (int i = 0; i < 4; i++) degerler[i] = PuanAl(p, i);

        }

        else

        {

            int[] top = KaliciSkorlariOku();

            for (int i = 0; i < 4; i++) degerler[i] = top[i];

        }



        int enIyiIdx = 0;

        for (int i = 1; i < 4; i++)

        {

            if (duz)

            {

                if (degerler[i] < degerler[enIyiIdx]) enIyiIdx = i;

            }

            else

            {

                if (degerler[i] > degerler[enIyiIdx]) enIyiIdx = i;

            }

        }



        for (int i = 0; i < 4; i++)

        {

            if (oyuncuAdText[i] != null) oyuncuAdText[i].text = adlar[i];

            if (oyuncuPuanText[i] != null)

                oyuncuPuanText[i].text = duz ? $"{degerler[i]} kalan" : $"{degerler[i]} puan";

            if (oyuncuDurumText[i] != null)

                oyuncuDurumText[i].text = i == enIyiIdx ? "LİDER" : "Takip";

        }

    }



    static OyunModuTipi ModPrefsTenOku()

    {

        string raw = PlayerPrefs.GetString("OyunModuTipi", OyunModuTipi.Katlamasiz101.ToString());

        return System.Enum.TryParse(raw, out OyunModuTipi parsed) ? parsed : OyunModuTipi.Katlamasiz101;

    }



    static int PuanAl(int[] dizi, int idx)

    {

        return (dizi != null && idx >= 0 && idx < dizi.Length) ? dizi[idx] : 0;

    }



    static string BotIsimAl(int idx, string varsayilan)

    {

        string kayit = PlayerPrefs.GetString("BotIsim" + idx, varsayilan);

        return string.IsNullOrWhiteSpace(kayit) ? varsayilan : kayit.Trim().ToUpper();

    }



    static Sprite YuvarlakSprite(int w, int h, float kose, Color ust, Color alt, Color cerceve, float cerceveKalinlik)

    {

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);

        var pikseller = new Color[w * h];

        for (int y = 0; y < h; y++)

        {

            for (int x = 0; x < w; x++)

            {

                float dx = Mathf.Max(Mathf.Abs(x - w * 0.5f) - (w * 0.5f - kose), 0f);

                float dy = Mathf.Max(Mathf.Abs(y - h * 0.5f) - (h * 0.5f - kose), 0f);

                float mesafe = Mathf.Sqrt(dx * dx + dy * dy);

                Color c;

                if (mesafe > kose) c = new Color(0f, 0f, 0f, 0f);

                else if (mesafe > kose - cerceveKalinlik) c = cerceve;

                else c = Color.Lerp(alt, ust, (float)y / h);

                pikseller[y * w + x] = c;

            }

        }

        tex.SetPixels(pikseller);

        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,

        new Vector4(kose, kose, kose, kose));

    }



    static TMP_Text YaziOlustur(Transform parent, string ad, string icerik, float boyut, Color renk, Vector2 pos, Vector2 alan)

    {

        var go = new GameObject(ad, typeof(RectTransform), typeof(TextMeshProUGUI));

        go.transform.SetParent(parent, false);

        var rt = go.GetComponent<RectTransform>();

        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);

        rt.anchoredPosition = pos;

        rt.sizeDelta = alan;

        var tmp = go.GetComponent<TextMeshProUGUI>();

        tmp.text = icerik;

        tmp.fontSize = boyut;

        tmp.fontStyle = FontStyles.Bold;

        tmp.color = renk;

        tmp.alignment = TextAlignmentOptions.Center;

        tmp.raycastTarget = false;

        return tmp;

    }

}



public class SkorButonEfekti : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler

{

    private RectTransform rt;

    private TMP_Text yazi;

    private Vector3 hedef = Vector3.one;

    private Coroutine cor;



    public void Kur(RectTransform hedefRt, TMP_Text hedefYazi)

    {

        rt = hedefRt;

        yazi = hedefYazi;

    }



    public void OnPointerEnter(PointerEventData e) { hedef = Vector3.one * 1.06f; Baslat(); }

    public void OnPointerExit(PointerEventData e) { hedef = Vector3.one; Baslat(); }

    public void OnPointerDown(PointerEventData e) { hedef = Vector3.one * 0.88f; Baslat(); }

    public void OnPointerUp(PointerEventData e) { hedef = Vector3.one * 1.12f; Baslat(true); }



    void Baslat(bool ziplaVeDon = false)

    {

        if (!gameObject.activeInHierarchy) return;

        if (cor != null) StopCoroutine(cor);

        cor = StartCoroutine(Animasyon(ziplaVeDon));

    }



    IEnumerator Animasyon(bool ziplaVeDon)

    {

        while (rt != null && Vector3.Distance(rt.localScale, hedef) > 0.005f)

        {

            rt.localScale = Vector3.Lerp(rt.localScale, hedef, Mathf.Clamp01(Time.unscaledDeltaTime * 14f));

            yield return null;

        }

        if (rt != null) rt.localScale = hedef;



        if (ziplaVeDon)

        {

            Vector3 normal = Vector3.one;

            while (rt != null && Vector3.Distance(rt.localScale, normal) > 0.005f)

            {

                rt.localScale = Vector3.Lerp(rt.localScale, normal, Mathf.Clamp01(Time.unscaledDeltaTime * 14f));

                yield return null;

            }

            if (rt != null) rt.localScale = normal;

        }

    }

}