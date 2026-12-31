using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class OyunUstBarYoneticisi : MonoBehaviour
{
    public static OyunUstBarYoneticisi Instance { get; private set; }

    [Header("Sahne Ayarlari")]
    public string anaMenuSahneAdi = "AnaMenu";
    public bool oyunBasindaDuraklatma = false;

    [Header("Mobil Yerlesim")]
    [Range(0.50f, 1.75f)]
    public float barOlcegi = 0.90f;

    [Range(0.50f, 1.50f)]
    public float menuButonOlcegi = 0.80f;

    [Header("Buton Animasyonu")]
    public float basilincaOlcek = 0.86f;
    public float birakincaTepeOlcek = 1.14f;
    public float animasyonHizi = 12f;

    private Canvas barCanvas;
    private GameObject menuKapatmaPerdesi;
    private GameObject acilirMenuPaneli;
    private GameObject pausePaneli;
    private GameObject ayarPaneli;
    private Text pauseDurumYazisi;
    private Text menuAcmaYazisi;
    private bool duraklatildiMi = false;
    private bool acilirMenuAcikMi = false;

    private OyunModuTipi acilisModu;
    private int acilisElSayisi;
    private bool acilisRenkli;
    private string acilisDuzEl;
    private string acilis101El;
    private int acilisKatlamali;

    private readonly List<Button> duzElButonlari = new List<Button>();
    private readonly List<int> duzElDegerleri = new List<int>();
    private readonly List<Button> okey101ElButonlari = new List<Button>();
    private readonly List<int> okey101ElDegerleri = new List<int>();

    private Button renkliButonRef;
    private Button renksizButonRef;
    private Button katlamaliButonRef;
    private Button katlamasizButonRef;
    private CanvasGroup katlamaliSatirGrubuRef;

    private readonly Color lacivert = new Color32(18, 38, 84, 255);
    private readonly Color lacivertKoyu = new Color32(11, 25, 58, 255);
    private readonly Color altin = new Color32(255, 193, 7, 255);
    private readonly Color altinParlak = new Color32(255, 226, 110, 255);
    private readonly Color yesil = new Color32(46, 204, 113, 255);
    private readonly Color kirmizi = new Color32(210, 48, 48, 255);
    private readonly Color gri = new Color32(110, 126, 156, 255);

    private readonly Dictionary<RectTransform, Coroutine> aktifOlcekAnimasyonlari = new Dictionary<RectTransform, Coroutine>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Time.timeScale = 1f;
    }

    void Start()
    {
        EventSystemiGarantiEt();
        BarVePanelleriKur();
        if (oyunBasindaDuraklatma)
            Duraklat(true);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Time.timeScale = 1f;
    }

    void EventSystemiGarantiEt()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;
        new GameObject(
            "EventSystem",
            typeof(EventSystem),
            typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule)
        );
    }

    void BarVePanelleriKur()
    {
        var canvasObj = new GameObject(
            "OyunUstBarCanvas",
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster)
        );
        canvasObj.transform.SetParent(transform, false);

        barCanvas = canvasObj.GetComponent<Canvas>();
        barCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        barCanvas.sortingOrder = 500;

        var scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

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

        // Disari tiklaninca acilir menuyu kapatan seffaf perde
        menuKapatmaPerdesi = new GameObject("MenuKapatmaPerdesi", typeof(RectTransform), typeof(Image), typeof(Button));
        menuKapatmaPerdesi.transform.SetParent(safeArea.transform, false);
        var perdeRt = menuKapatmaPerdesi.GetComponent<RectTransform>();
        perdeRt.anchorMin = Vector2.zero;
        perdeRt.anchorMax = Vector2.one;
        perdeRt.offsetMin = Vector2.zero;
        perdeRt.offsetMax = Vector2.zero;
        var perdeImg = menuKapatmaPerdesi.GetComponent<Image>();
        perdeImg.color = new Color(0f, 0f, 0f, 0.001f);
        perdeImg.raycastTarget = true;
        menuKapatmaPerdesi.GetComponent<Button>().onClick.AddListener(AcilirMenuKapat);
        menuKapatmaPerdesi.SetActive(false);

        float m = Mathf.Clamp(menuButonOlcegi, 0.50f, 1.50f);
        float dugmeGenislik = 210f * m;
        float dugmeYukseklik = 70f * m;
        float satirYuksekligi = 62f * m;
        float aralik = Mathf.Max(6f, 10f * m);
        int dikeyPadding = Mathf.Max(8, Mathf.RoundToInt(12f * m));
        int yatayPadding = Mathf.Max(8, Mathf.RoundToInt(12f * m));

        var tetikBtn = BarButonuYap(safeArea.transform, "MENU_AC", altin, Color.black, Mathf.RoundToInt(28f * m), AcilirMenuToggle);
        var tetikRt = tetikBtn.GetComponent<RectTransform>();
        tetikRt.anchorMin = new Vector2(1f, 1f);
        tetikRt.anchorMax = new Vector2(1f, 1f);
        tetikRt.pivot = new Vector2(1f, 1f);
        tetikRt.anchoredPosition = new Vector2(-16f, -14f);
        tetikRt.sizeDelta = new Vector2(dugmeGenislik, dugmeYukseklik);
        menuAcmaYazisi = tetikBtn.GetComponentInChildren<Text>();
        menuAcmaYazisi.text = "☰ MENÜ";

        acilirMenuPaneli = new GameObject("AcilirUstMenu", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        acilirMenuPaneli.transform.SetParent(safeArea.transform, false);
        var menuRt = acilirMenuPaneli.GetComponent<RectTransform>();
        menuRt.anchorMin = new Vector2(1f, 1f);
        menuRt.anchorMax = new Vector2(1f, 1f);
        menuRt.pivot = new Vector2(1f, 1f);
        menuRt.anchoredPosition = new Vector2(-16f, -(14f + dugmeYukseklik + 10f));
        float panelGenislik = 300f * m;
        float panelYukseklik = (satirYuksekligi * 4f) + (aralik * 3f) + (dikeyPadding * 2f);
        menuRt.sizeDelta = new Vector2(panelGenislik, panelYukseklik);

        var menuImg = acilirMenuPaneli.GetComponent<Image>();
        menuImg.color = new Color32(11, 25, 58, 246);
        var menuOutline = acilirMenuPaneli.AddComponent<Outline>();
        menuOutline.effectColor = altin;
        menuOutline.effectDistance = new Vector2(3f, 3f);
        var menuShadow = acilirMenuPaneli.AddComponent<Shadow>();
        menuShadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
        menuShadow.effectDistance = new Vector2(0f, -5f);

        var layout = acilirMenuPaneli.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(yatayPadding, yatayPadding, dikeyPadding, dikeyPadding);
        layout.spacing = aralik;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        void SatirBoyutlandir(GameObject satirObj, int bazFont)
        {
            var le = satirObj.GetComponent<LayoutElement>() ?? satirObj.AddComponent<LayoutElement>();
            le.preferredHeight = satirYuksekligi;
            var txt = satirObj.GetComponentInChildren<Text>();
            if (txt != null)
                txt.fontSize = Mathf.Max(14, Mathf.RoundToInt(bazFont * m));
        }

        var pauseSatir = BarButonuYap(acilirMenuPaneli.transform, "II", altin, Color.black, 26, () => { AcilirMenuKapat(); DuraklatToggle(); });
        pauseDurumYazisi = pauseSatir.GetComponentInChildren<Text>();
        pauseDurumYazisi.text = "II DURAKLAT";
        SatirBoyutlandir(pauseSatir, 26);

        var ayarSatir = BarButonuYap(acilirMenuPaneli.transform, "AYAR", lacivert, altinParlak, 25, () => { AcilirMenuKapat(); AyarPaneliniAc(); });
        ayarSatir.GetComponentInChildren<Text>().text = "⚙ AYARLAR";
        SatirBoyutlandir(ayarSatir, 25);

        var yenileSatir = BarButonuYap(acilirMenuPaneli.transform, "↻", new Color32(28, 92, 165, 255), Color.white, 24, () => { AcilirMenuKapat(); BolumuYenidenBaslat(); });
        yenileSatir.GetComponentInChildren<Text>().text = "↻ TEKRAR BAŞLAT";
        SatirBoyutlandir(yenileSatir, 24);

        var cikisSatir = BarButonuYap(acilirMenuPaneli.transform, "MENÜ", kirmizi, Color.white, 25, () => { AcilirMenuKapat(); AnaMenuyeDon(); });
        cikisSatir.GetComponentInChildren<Text>().text = "⌂ ANA MENÜ";
        SatirBoyutlandir(cikisSatir, 25);

        acilirMenuPaneli.SetActive(false);

        PausePaneliKur(safeArea.transform);
        AyarPaneliKur(safeArea.transform);
        AcilirMenuKatmanSirasiGuncelle();
    }

    private void AcilirMenuKatmanSirasiGuncelle()
    {
        if (menuKapatmaPerdesi != null)
            menuKapatmaPerdesi.transform.SetAsLastSibling();
        if (acilirMenuPaneli != null)
            acilirMenuPaneli.transform.SetAsLastSibling();
        if (menuAcmaYazisi != null && menuAcmaYazisi.transform.parent != null)
            menuAcmaYazisi.transform.parent.SetAsLastSibling();
    }

    public void AcilirMenuToggle()
    {
        acilirMenuAcikMi = !acilirMenuAcikMi;
        if (menuKapatmaPerdesi != null)
            menuKapatmaPerdesi.SetActive(acilirMenuAcikMi);
        if (acilirMenuPaneli != null)
            acilirMenuPaneli.SetActive(acilirMenuAcikMi);
        if (acilirMenuAcikMi)
            AcilirMenuKatmanSirasiGuncelle();
        if (menuAcmaYazisi != null)
            menuAcmaYazisi.text = acilirMenuAcikMi ? "✕ KAPAT" : "☰ MENÜ";
    }

    public void AcilirMenuKapat()
    {
        acilirMenuAcikMi = false;
        if (menuKapatmaPerdesi != null)
            menuKapatmaPerdesi.SetActive(false);
        if (acilirMenuPaneli != null)
            acilirMenuPaneli.SetActive(false);
        if (menuAcmaYazisi != null)
            menuAcmaYazisi.text = "☰ MENÜ";
    }

    GameObject BarButonuYap(Transform parent, string etiket, Color bg, Color fg, int yaziBoyutu, UnityEngine.Events.UnityAction tik)
    {
        var obj = new GameObject("Btn_" + etiket, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        obj.GetComponent<Image>().color = bg;

        ButonSusle(obj, fg, yaziBoyutu, cerceveKalinligi: 2.2f, icParlama: true);
        ButonEtkilesimEkle(obj);

        var btn = obj.GetComponent<Button>();
        if (tik != null) btn.onClick.AddListener(tik);

        var txtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
        txtObj.transform.SetParent(obj.transform, false);
        var rt = txtObj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var txt = txtObj.GetComponent<Text>();
        txt.text = etiket;
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = yaziBoyutu;
        txt.fontStyle = FontStyle.Bold;
        txt.color = fg;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.raycastTarget = false;

        var txtOutline = txtObj.AddComponent<Outline>();
        txtOutline.effectColor = fg == Color.black ? new Color(1f, 1f, 1f, 0.35f) : new Color(0f, 0f, 0f, 0.72f);
        txtOutline.effectDistance = new Vector2(1.2f, -1.2f);

        return obj;
    }

    void ButonSusle(GameObject obj, Color fg, int yaziBoyutu, float cerceveKalinligi, bool icParlama)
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

    void ButonEtkilesimEkle(GameObject obj)
    {
        var rt = obj.GetComponent<RectTransform>();
        if (rt == null) return;

        var trigger = obj.GetComponent<EventTrigger>() ?? obj.AddComponent<EventTrigger>();

        var downEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
        downEntry.callback.AddListener((_) => OlcekAnimasyonuBaslat(rt, basilincaOlcek, false));
        trigger.triggers.Add(downEntry);

        var upEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
        upEntry.callback.AddListener((_) => OlcekAnimasyonuBaslat(rt, birakincaTepeOlcek, true));
        trigger.triggers.Add(upEntry);

        var exitEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exitEntry.callback.AddListener((_) => OlcekAnimasyonuBaslat(rt, 1f, false));
        trigger.triggers.Add(exitEntry);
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

    void PausePaneliKur(Transform parent)
    {
        pausePaneli = new GameObject("PausePaneli", typeof(RectTransform), typeof(Image));
        pausePaneli.transform.SetParent(parent, false);
        var rt = pausePaneli.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        pausePaneli.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);

        var kart = new GameObject("PauseKart", typeof(RectTransform), typeof(Image));
        kart.transform.SetParent(pausePaneli.transform, false);
        var kRt = kart.GetComponent<RectTransform>();
        kRt.anchorMin = new Vector2(0.34f, 0.29f);
        kRt.anchorMax = new Vector2(0.66f, 0.71f);
        kRt.offsetMin = Vector2.zero;
        kRt.offsetMax = Vector2.zero;
        kart.GetComponent<Image>().color = lacivert;
        var outline = kart.AddComponent<Outline>();
        outline.effectColor = altin;
        outline.effectDistance = new Vector2(2.5f, 2.5f);

        YaziYap(kart.transform, "DURAKLATILDI", new Vector2(0.08f, 0.77f), new Vector2(0.92f, 0.92f), 28, altin, true, TextAnchor.MiddleCenter);
        ButonYap(kart.transform, "Devam", new Vector2(0.24f, 0.56f), new Vector2(0.76f, 0.71f), "DEVAM ET", yesil, Color.white, 23, () => Duraklat(false));
        ButonYap(kart.transform, "Ayarlar", new Vector2(0.24f, 0.37f), new Vector2(0.76f, 0.51f), "AYARLAR", lacivertKoyu, altinParlak, 21, AyarPaneliniAc);
        ButonYap(kart.transform, "TekrarBaslat", new Vector2(0.20f, 0.19f), new Vector2(0.49f, 0.32f), "TEKRAR BAŞLAT", new Color32(28, 92, 165, 255), Color.white, 17, BolumuYenidenBaslat);
        ButonYap(kart.transform, "AnaMenu", new Vector2(0.525f, 0.19f), new Vector2(0.78f, 0.32f), "ANA MENÜ", kirmizi, Color.white, 19, AnaMenuyeDon);

        pausePaneli.SetActive(false);
    }

    void AyarPaneliKur(Transform parent)
    {
        duzElButonlari.Clear();
        duzElDegerleri.Clear();
        okey101ElButonlari.Clear();
        okey101ElDegerleri.Clear();
        renkliButonRef = null;
        renksizButonRef = null;
        katlamaliButonRef = null;
        katlamasizButonRef = null;
        katlamaliSatirGrubuRef = null;

        ayarPaneli = new GameObject("OyunAyarPaneli", typeof(RectTransform), typeof(Image));
        ayarPaneli.transform.SetParent(parent, false);
        var rt = ayarPaneli.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.18f, 0.04f);
        rt.anchorMax = new Vector2(0.82f, 0.96f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        ayarPaneli.GetComponent<Image>().color = lacivert;
        var outline = ayarPaneli.AddComponent<Outline>();
        outline.effectColor = altin;
        outline.effectDistance = new Vector2(2.5f, 2.5f);

        YaziYap(ayarPaneli.transform, "AYARLAR", new Vector2(0.06f, 0.915f), new Vector2(0.85f, 0.98f), 38, altin, true, TextAnchor.MiddleCenter);
        ButonYap(ayarPaneli.transform, "Kapat", new Vector2(0.90f, 0.92f), new Vector2(0.96f, 0.975f), "X", kirmizi, Color.white, 23, AyarIptalVeDevamEt);

        ToggleSatirYap(ayarPaneli.transform, "SES", 0.840f, "SesAcik");
        ToggleSatirYap(ayarPaneli.transform, "MÜZİK", 0.775f, "MuzikAcik");
        ToggleSatirYap(ayarPaneli.transform, "TİTREŞİM", 0.710f, "TitresimAcik");
        IkiSecimYap(ayarPaneli.transform, "RENKLİ / RENKSİZ", 0.645f, "RenkliTas", new[] { "RENKLİ", "RENKSİZ" });
        SecimSatirYap(ayarPaneli.transform, "DÜZ OKEY", 0.580f, "DuzEl", "10", new[] { "5", "10", "15", "20" });
        SecimSatirYap(ayarPaneli.transform, "101 OKEY", 0.515f, "Okey101El", "7", new[] { "3", "7", "11" });
        IkiSecimYap(ayarPaneli.transform, "KATLAMALI", 0.450f, "Katlamali", new[] { "KATLAMALI", "KATLAMASIZ" });
        SecimSatirYap(ayarPaneli.transform, "BOT ZORLUĞU", 0.385f, "BotZorlugu", "ORTA", new[] { "KOLAY", "ORTA", "ZOR" });
        BotProfilYap(ayarPaneli.transform, 0.195f);

        ButonYap(ayarPaneli.transform, "DevamEt", new Vector2(0.24f, 0.03f), new Vector2(0.48f, 0.105f), "← DEVAM ET", altin, Color.black, 22, AyarIptalVeDevamEt);
        ButonYap(ayarPaneli.transform, "Tamam", new Vector2(0.52f, 0.03f), new Vector2(0.76f, 0.105f), "TAMAM", yesil, Color.white, 22, AyarTamamVeUygula);

        OyunModuYoneticisineBagla();
        ayarPaneli.SetActive(false);
    }

    void OyunModuYoneticisineBagla()
    {
        var yonetici = OyunModuYonetici.Instance ?? FindAnyObjectByType<OyunModuYonetici>(FindObjectsInactive.Include);
        if (yonetici == null) return;

        yonetici.AyarlarPaneliniBagla(
            panelKok: ayarPaneli.transform,
            duzButonlar: duzElButonlari.ToArray(),
            duzDegerler: duzElDegerleri.ToArray(),
            okey101Butonlar: okey101ElButonlari.ToArray(),
            okey101Degerler: okey101ElDegerleri.ToArray(),
            renkli: renkliButonRef,
            renksiz: renksizButonRef,
            katlamali: katlamaliButonRef,
            katlamasiz: katlamasizButonRef,
            katlamaliGrup: katlamaliSatirGrubuRef
        );
    }

    void ToggleSatirYap(Transform parent, string baslik, float y, string kayitAdi)
    {
        SatirBg(parent, y, 0.055f);
        YaziYap(parent, baslik, new Vector2(0.07f, y), new Vector2(0.55f, y + 0.055f), 23, Color.white, true, TextAnchor.MiddleLeft);

        int durum = PlayerPrefs.GetInt(kayitAdi, 1);
        var hap = new GameObject("Toggle_" + kayitAdi, typeof(RectTransform), typeof(Image), typeof(Button));
        hap.transform.SetParent(parent, false);
        var hr = hap.GetComponent<RectTransform>();
        hr.anchorMin = new Vector2(0.79f, y + 0.007f);
        hr.anchorMax = new Vector2(0.92f, y + 0.048f);
        hr.offsetMin = Vector2.zero;
        hr.offsetMax = Vector2.zero;
        hap.GetComponent<Image>().color = durum == 1 ? yesil : gri;
        ButonSusle(hap, Color.white, 18, 1.3f, true);
        ButonEtkilesimEkle(hap);

        var top = new GameObject("Top", typeof(RectTransform), typeof(Image));
        top.transform.SetParent(hap.transform, false);
        var tr = top.GetComponent<RectTransform>();
        void TopuKoy(int d)
        {
            tr.anchorMin = d == 1 ? new Vector2(0.58f, 0.06f) : new Vector2(0.02f, 0.06f);
            tr.anchorMax = d == 1 ? new Vector2(0.98f, 0.94f) : new Vector2(0.42f, 0.94f);
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;
        }
        TopuKoy(durum);
        var topImg = top.GetComponent<Image>();
        topImg.color = Color.white;
        topImg.raycastTarget = false;

        hap.GetComponent<Button>().onClick.AddListener(() =>
        {
            int yeni = PlayerPrefs.GetInt(kayitAdi, 1) == 1 ? 0 : 1;
            PlayerPrefs.SetInt(kayitAdi, yeni);
            PlayerPrefs.Save();
            hap.GetComponent<Image>().color = yeni == 1 ? yesil : gri;
            TopuKoy(yeni);
        });
    }

    void SecimSatirYap(Transform parent, string baslik, float y, string kayitAdi, string varsayilan, string[] secenekler)
    {
        SatirBg(parent, y, 0.055f);
        YaziYap(parent, baslik, new Vector2(0.07f, y), new Vector2(0.38f, y + 0.055f), 22, Color.white, true, TextAnchor.MiddleLeft);

        string secili = PlayerPrefs.GetString(kayitAdi, varsayilan);
        var butonlar = new List<GameObject>();
        float alan = 0.54f / secenekler.Length;
        for (int i = 0; i < secenekler.Length; i++)
        {
            string deger = secenekler[i];
            bool aktif = deger == secili;
            float x0 = 0.41f + i * alan;
            string butonAdi = kayitAdi == "DuzEl"
                ? "Duz_Sec_" + deger
                : (kayitAdi == "Okey101El" ? "Okey101_Sec_" + deger : "Sec_" + kayitAdi + "_" + deger);

            var b = ButonYap(parent, butonAdi, new Vector2(x0 + 0.008f, y + 0.007f), new Vector2(x0 + alan - 0.008f, y + 0.048f), deger, aktif ? altin : lacivert, aktif ? Color.black : Color.white, 19, null);
            butonlar.Add(b);

            var btn = b.GetComponent<Button>();
            if (kayitAdi == "DuzEl" && int.TryParse(deger, out int duzVal))
            {
                duzElButonlari.Add(btn);
                duzElDegerleri.Add(duzVal);
            }
            else if (kayitAdi == "Okey101El" && int.TryParse(deger, out int okeyVal))
            {
                okey101ElButonlari.Add(btn);
                okey101ElDegerleri.Add(okeyVal);
            }

            btn.onClick.AddListener(() =>
            {
                PlayerPrefs.SetString(kayitAdi, deger);
                PlayerPrefs.Save();
                foreach (var bb in butonlar)
                {
                    bb.GetComponent<Image>().color = lacivert;
                    bb.GetComponentInChildren<Text>().color = Color.white;
                }
                b.GetComponent<Image>().color = altin;
                b.GetComponentInChildren<Text>().color = Color.black;
            });
        }
    }

    void IkiSecimYap(Transform parent, string baslik, float y, string kayitAdi, string[] secenekler)
    {
        var satir = SatirBg(parent, y, 0.055f);
        YaziYap(parent, baslik, new Vector2(0.07f, y), new Vector2(0.38f, y + 0.055f), 21, Color.white, true, TextAnchor.MiddleLeft);

        if (kayitAdi == "Katlamali")
            katlamaliSatirGrubuRef = satir.GetComponent<CanvasGroup>() ?? satir.AddComponent<CanvasGroup>();

        int secili = PlayerPrefs.GetInt(kayitAdi, 1);
        var butonlar = new List<GameObject>();
        for (int i = 0; i < 2; i++)
        {
            int idx = i;
            bool aktif = (idx == 0 && secili == 1) || (idx == 1 && secili == 0);
            float x0 = 0.42f + i * 0.265f;
            var b = ButonYap(parent, "Iki_" + kayitAdi + "_" + i, new Vector2(x0 + 0.015f, y + 0.007f), new Vector2(x0 + 0.220f, y + 0.048f), secenekler[i], aktif ? yesil : lacivert, Color.white, 18, null);
            butonlar.Add(b);

            var btn = b.GetComponent<Button>();
            if (kayitAdi == "RenkliTas")
            {
                if (idx == 0) renkliButonRef = btn;
                else renksizButonRef = btn;
            }
            else if (kayitAdi == "Katlamali")
            {
                if (idx == 0) katlamaliButonRef = btn;
                else katlamasizButonRef = btn;
            }

            btn.onClick.AddListener(() =>
            {
                PlayerPrefs.SetInt(kayitAdi, idx == 0 ? 1 : 0);
                PlayerPrefs.Save();
                foreach (var bb in butonlar) bb.GetComponent<Image>().color = lacivert;
                b.GetComponent<Image>().color = yesil;
            });
        }
    }

    void BotProfilYap(Transform parent, float y)
    {
        SatirBg(parent, y, 0.175f);
        YaziYap(parent, "BOT PROFİLİ - İSİM YAZ", new Vector2(0.07f, y + 0.132f), new Vector2(0.93f, y + 0.172f), 21, Color.white, true, TextAnchor.MiddleLeft);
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
            br.anchorMin = new Vector2(x0 + 0.065f, y + 0.062f);
            br.anchorMax = new Vector2(x0 + 0.185f, y + 0.122f);
            br.offsetMin = Vector2.zero;
            br.offsetMax = Vector2.zero;
            var bImg = b.GetComponent<Image>();
            Sprite botSprite = Resources.Load<Sprite>("Bot_" + idx);
            if (botSprite != null)
            {
                bImg.sprite = botSprite;
                bImg.color = Color.white;
                bImg.preserveAspect = true;
                if (aktif) { var oc = b.AddComponent<Outline>(); oc.effectColor = altin; oc.effectDistance = new Vector2(2f, 2f); }
            }
            else
            {
                bImg.color = aktif ? altin : new Color32(60, 80, 120, 255);
                YaziYap(b.transform, isim.Substring(0, 1), Vector2.zero, Vector2.one, 26, aktif ? Color.black : Color.white, true, TextAnchor.MiddleCenter);
            }
            ButonSusle(b, Color.white, 20, 1.5f, false);
            ButonEtkilesimEkle(b);
            butonlar.Add(b);

            var inputObj = new GameObject("Isim_" + idx, typeof(RectTransform), typeof(InputField), typeof(Image));
            inputObj.transform.SetParent(parent, false);
            var ir = inputObj.GetComponent<RectTransform>();
            ir.anchorMin = new Vector2(x0 + 0.02f, y + 0.01f);
            ir.anchorMax = new Vector2(x0 + 0.23f, y + 0.052f);
            ir.offsetMin = Vector2.zero;
            ir.offsetMax = Vector2.zero;
            inputObj.GetComponent<Image>().color = lacivert;
            var input = inputObj.GetComponent<InputField>();

            var txtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtObj.transform.SetParent(inputObj.transform, false);
            var tr2 = txtObj.GetComponent<RectTransform>();
            tr2.anchorMin = Vector2.zero;
            tr2.anchorMax = Vector2.one;
            tr2.offsetMin = Vector2.zero;
            tr2.offsetMax = Vector2.zero;
            var txt = txtObj.GetComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 19;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            input.textComponent = txt;
            input.text = isim;
            input.onEndEdit.AddListener((yeniIsim) =>
            {
                if (string.IsNullOrWhiteSpace(yeniIsim)) yeniIsim = varsayilanIsimler[idx];
                PlayerPrefs.SetString(kayit, yeniIsim.ToUpper());
                PlayerPrefs.Save();
                txt.text = yeniIsim.ToUpper();
            });

            b.GetComponent<Button>().onClick.AddListener(() =>
            {
                PlayerPrefs.SetString("BotProfil", PlayerPrefs.GetString(kayit, varsayilanIsimler[idx]));
                PlayerPrefs.SetString("BotSeciliIndex", idx.ToString());
                PlayerPrefs.Save();
                foreach (var bb in butonlar) { var ol = bb.GetComponent<Outline>(); if (ol) Destroy(ol); }
                var oo = b.AddComponent<Outline>();
                oo.effectColor = altin;
                oo.effectDistance = new Vector2(2f, 2f);
            });
        }
    }

    GameObject SatirBg(Transform parent, float y, float yukseklik)
    {
        var o = new GameObject("SatirBg", typeof(RectTransform), typeof(Image));
        o.transform.SetParent(parent, false);
        var r = o.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0.03f, y);
        r.anchorMax = new Vector2(0.97f, y + yukseklik);
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
        o.GetComponent<Image>().color = lacivertKoyu;
        return o;
    }

    GameObject ButonYap(Transform parent, string ad, Vector2 min, Vector2 max, string yazi, Color bg, Color fg, int boyut, UnityEngine.Events.UnityAction tik)
    {
        var obj = new GameObject(ad, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        var rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        obj.GetComponent<Image>().color = bg;

        ButonSusle(obj, fg, boyut, cerceveKalinligi: 1.8f, icParlama: true);
        ButonEtkilesimEkle(obj);

        if (tik != null) obj.GetComponent<Button>().onClick.AddListener(tik);
        YaziYap(obj.transform, yazi, Vector2.zero, Vector2.one, boyut, fg, true, TextAnchor.MiddleCenter);
        return obj;
    }

    void YaziYap(Transform parent, string yazi, Vector2 min, Vector2 max, int boyut, Color renk, bool kalin, TextAnchor hiza)
    {
        var obj = new GameObject("Yazi", typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);
        var rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var t = obj.GetComponent<Text>();
        t.text = yazi;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = boyut;
        t.color = renk;
        t.fontStyle = kalin ? FontStyle.Bold : FontStyle.Normal;
        t.alignment = hiza;
        t.raycastTarget = false;

        var outline = obj.AddComponent<Outline>();
        outline.effectColor = renk == Color.black ? new Color(1f, 1f, 1f, 0.35f) : new Color(0f, 0f, 0f, 0.72f);
        outline.effectDistance = new Vector2(1.2f, -1.2f);
    }

    public void DuraklatToggle() => Duraklat(!duraklatildiMi);

    public void Duraklat(bool durum)
    {
        AcilirMenuKapat();
        duraklatildiMi = durum;
        Time.timeScale = durum ? 0f : 1f;
        if (pausePaneli != null) pausePaneli.SetActive(durum);
        if (!durum && ayarPaneli != null) ayarPaneli.SetActive(false);
        if (pauseDurumYazisi != null) pauseDurumYazisi.text = durum ? "▶ DEVAM" : "II DURAKLAT";
    }

    private void AcilisAyarlariniKaydet()
    {
        var yonetici = OyunModuYonetici.Instance;
        if (yonetici != null)
        {
            acilisModu = yonetici.aktifMod;
            acilisElSayisi = yonetici.seciliElSayisi;
            acilisRenkli = yonetici.renkliAktif;
        }
        else
        {
            string modStr = PlayerPrefs.GetString(OyunModuYonetici.PrefKeyMod, OyunModuTipi.Katlamali101.ToString());
            if (!System.Enum.TryParse(modStr, out acilisModu))
                acilisModu = OyunModuTipi.Katlamali101;
            acilisElSayisi = PlayerPrefs.GetInt(OyunModuYonetici.PrefKeyElSayisi, 7);
            acilisRenkli = PlayerPrefs.GetInt(OyunModuYonetici.PrefKeyRenkli, 1) == 1;
        }

        acilisDuzEl = PlayerPrefs.GetString("DuzEl", "10");
        acilis101El = PlayerPrefs.GetString("Okey101El", "7");
        acilisKatlamali = PlayerPrefs.GetInt(OyunModuYonetici.PrefKeyKatlamali, 1);
    }

    private bool OyunModuDegistiMi()
    {
        var yonetici = OyunModuYonetici.Instance;
        if (yonetici != null)
        {
            return yonetici.aktifMod != acilisModu
                || yonetici.seciliElSayisi != acilisElSayisi
                || yonetici.renkliAktif != acilisRenkli;
        }

        string guncelModStr = PlayerPrefs.GetString(OyunModuYonetici.PrefKeyMod, OyunModuTipi.Katlamali101.ToString());
        if (!System.Enum.TryParse(guncelModStr, out OyunModuTipi guncelMod))
            guncelMod = OyunModuTipi.Katlamali101;

        int guncelEl = PlayerPrefs.GetInt(OyunModuYonetici.PrefKeyElSayisi, 7);
        bool guncelRenkli = PlayerPrefs.GetInt(OyunModuYonetici.PrefKeyRenkli, 1) == 1;
        return guncelMod != acilisModu || guncelEl != acilisElSayisi || guncelRenkli != acilisRenkli;
    }

    public void AyarPaneliniAc()
    {
        AcilirMenuKapat();
        Time.timeScale = 0f;
        duraklatildiMi = true;
        AcilisAyarlariniKaydet();
        if (pauseDurumYazisi != null) pauseDurumYazisi.text = "▶ DEVAM";
        if (pausePaneli != null) pausePaneli.SetActive(false);
        if (ayarPaneli != null) ayarPaneli.SetActive(true);
        OyunModuYonetici.Instance?.UIGuncelle();
    }

    public void AyarIptalVeDevamEt()
    {
        PlayerPrefs.SetString("DuzEl", acilisDuzEl);
        PlayerPrefs.SetString("Okey101El", acilis101El);
        PlayerPrefs.SetInt(OyunModuYonetici.PrefKeyKatlamali, acilisKatlamali);

        var yonetici = OyunModuYonetici.Instance;
        if (yonetici != null)
        {
            yonetici.renkliAktif = acilisRenkli;
            yonetici.ModuAyarla(acilisModu, acilisElSayisi);
        }
        else
        {
            PlayerPrefs.SetString(OyunModuYonetici.PrefKeyMod, acilisModu.ToString());
            PlayerPrefs.SetInt(OyunModuYonetici.PrefKeyElSayisi, acilisElSayisi);
            PlayerPrefs.SetInt(OyunModuYonetici.PrefKeyRenkli, acilisRenkli ? 1 : 0);
            PlayerPrefs.Save();
        }

        AyarKapatVeDevamEt();
    }

    public void AyarTamamVeUygula()
    {
        bool modDegisti = OyunModuDegistiMi();
        OyunModuYonetici.Instance?.Kaydet();
        AyarKapatVeDevamEt();

        if (modDegisti)
            BolumuYenidenBaslat();
    }

    public void AyarKapatVeDevamEt()
    {
        if (ayarPaneli != null) ayarPaneli.SetActive(false);
        if (pausePaneli != null) pausePaneli.SetActive(false);
        duraklatildiMi = false;
        Time.timeScale = 1f;
        if (pauseDurumYazisi != null) pauseDurumYazisi.text = "II DURAKLAT";
    }

    private void MacKayitlariniTamSifirla()
    {
        OturumSkorVeRenkYonetici.YeniMacSifirla();

        if (GostergeRenginiBelirle.Instance != null)
            GostergeRenginiBelirle.Instance.YeniMaciSifirla();

        for (int i = 0; i < 4; i++)
        {
            PlayerPrefs.DeleteKey("Renkli101_OyuncuRenk_" + i);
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

        if (SkorPaneli101.Instance != null)
            SkorPaneli101.Instance.ToplamPuanlariSifirla(macIdSifirla: true);

        if (ElBitmeYoneticisi.Instance != null)
            ElBitmeYoneticisi.Instance.elBittiMi = false;
    }

    public void BolumuYenidenBaslat()
    {
        AcilirMenuKapat();
        Time.timeScale = 1f;
        duraklatildiMi = false;
        MacKayitlariniTamSifirla();
        Scene aktif = SceneManager.GetActiveScene();
        Debug.Log($"[YenidenBaslat] onceSkor0={OturumSkorVeRenkYonetici.ToplamPuanlar[0]} el={OturumSkorVeRenkYonetici.OynananEl}");
        SceneManager.LoadScene(aktif.buildIndex);
    }
    public void AnaMenuyeDon()
    {
        AcilirMenuKapat();
        Time.timeScale = 1f;
        duraklatildiMi = false;
        if (ElBitmeYoneticisi.Instance != null)
            ElBitmeYoneticisi.Instance.elBittiMi = false;
        SceneManager.LoadScene(anaMenuSahneAdi);
    }
}