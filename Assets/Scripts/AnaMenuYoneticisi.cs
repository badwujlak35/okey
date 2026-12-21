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
    public float basilincaOlcek = 0.88f;
    public float birakincaTepeOlcek = 1.12f;
    public float animasyonHizi = 12f;

    private GameObject ayarPaneli;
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
        bg.GetComponent<Image>().sprite = Resources.Load<Sprite>("MasaBg");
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

        float yarimGenislik = Mathf.Clamp(0.28f * mobilMenuCarpani, 0.22f, 0.43f);
        float solX = 0.5f - yarimGenislik;
        float sagX = 0.5f + yarimGenislik;

        float oynaY0 = 0.34f, oynaY1 = 0.55f;
        float ayarY0 = 0.195f, ayarY1 = 0.335f;
        float kuralY0 = 0.055f, kuralY1 = 0.19f;

        ResimliButonYap(safeArea.transform, "ButonOyna", new Vector2(solX, oynaY0), new Vector2(sagX, oynaY1), () => SceneManager.LoadScene(oyunSahneAdi));
        ResimliButonYap(safeArea.transform, "ButonAyarlar", new Vector2(solX, ayarY0), new Vector2(sagX, ayarY1), () => { ayarPaneli.SetActive(true); ModSenkronUIGuncelle(); });
        ResimliButonYap(safeArea.transform, "ButonKurallar", new Vector2(solX, kuralY0), new Vector2(sagX, kuralY1), () => Debug.Log("Kurallar"));

        ayarPaneli = new GameObject("AyarPaneli", typeof(RectTransform), typeof(Image));
        ayarPaneli.transform.SetParent(safeArea.transform, false);
        var rt = ayarPaneli.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.18f, 0.04f); rt.anchorMax = new Vector2(0.82f, 0.96f);
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        ayarPaneli.GetComponent<Image>().color = lacivert;
        var cerceve = ayarPaneli.AddComponent<Outline>();
        cerceve.effectColor = altin; cerceve.effectDistance = new Vector2(3, 3);
        var panelGolge = ayarPaneli.AddComponent<Shadow>();
        panelGolge.effectColor = new Color(0f, 0f, 0f, 0.6f);
        panelGolge.effectDistance = new Vector2(0f, -5f);

        YaziYap(ayarPaneli.transform, "AYARLAR", new Vector2(0.05f, 0.915f), new Vector2(0.86f, 0.98f), 46, altin, true, TextAnchor.MiddleCenter);
        ButonYap(ayarPaneli.transform, "X", new Vector2(0.905f, 0.922f), new Vector2(0.96f, 0.973f), "X", kirmizi, Color.white, 24, () => ayarPaneli.SetActive(false));

        ToggleSatirYap(ayarPaneli.transform, "SES", 0.840f, "SesAcik");
        ToggleSatirYap(ayarPaneli.transform, "MÜZİK", 0.775f, "MuzikAcik");
        ToggleSatirYap(ayarPaneli.transform, "TİTREŞİM", 0.710f, "TitresimAcik");
        IkiSecimYap(ayarPaneli.transform, "RENKLİ / RENKSİZ", 0.645f, "RenkliTas", new string[] { "RENKLİ", "RENKSİZ" });
        SecimSatirYap(ayarPaneli.transform, "DÜZ OKEY", 0.580f, "DuzEl", "10", new string[] { "5", "10", "15", "20" });
        SecimSatirYap(ayarPaneli.transform, "101 OKEY", 0.515f, "Okey101El", "7", new string[] { "3", "7", "11" });
        IkiSecimYap(ayarPaneli.transform, "KATLAMALI", 0.450f, "Katlamali", new string[] { "KATLAMALI", "KATLAMASIZ" });
        SecimSatirYap(ayarPaneli.transform, "BOT ZORLUĞU", 0.385f, "BotZorlugu", "ORTA", new string[] { "KOLAY", "ORTA", "ZOR" });
        BotProfilYap(ayarPaneli.transform, 0.195f);

        ButonYap(ayarPaneli.transform, "Geri", new Vector2(0.42f, 0.03f), new Vector2(0.58f, 0.105f), "← GERİ", altin, Color.black, 25, () => ayarPaneli.SetActive(false));

        OyunModuYoneticisineBagla();
        ModSenkronUIGuncelle();
        ayarPaneli.SetActive(false);
    }

    private void OyunModuYoneticisineBagla()
    {
        var yonetici = OyunModuYonetici.Instance ?? FindFirstObjectByType<OyunModuYonetici>(FindObjectsInactive.Include);
        if (yonetici == null) return;

        Button[] duzDizisi = ListedenButonDizisi(duzElButonlari);
        Button[] okey101Dizisi = ListedenButonDizisi(okey101ElButonlari);

        Button katlamaliBtn = katlamaliButonlari.Count > 0 && katlamaliButonlari[0] != null
            ? katlamaliButonlari[0].GetComponent<Button>() : null;
        Button katlamasizBtn = katlamaliButonlari.Count > 1 && katlamaliButonlari[1] != null
            ? katlamaliButonlari[1].GetComponent<Button>() : null;

        yonetici.AyarlarPaneliniBagla(
            panelKok: ayarPaneli.transform,
            duzButonlar: duzDizisi,
            duzDegerler: new[] { 5, 10, 15, 20 },
            okey101Butonlar: okey101Dizisi,
            okey101Degerler: new[] { 3, 7, 11 },
            renkli: renkliAcikButon,
            renksiz: renksizAcikButon,
            katlamali: katlamaliBtn,
            katlamasiz: katlamasizBtn,
            katlamaliGrup: katlamaliSatirGrubu
        );
    }

    private static Button[] ListedenButonDizisi(List<GameObject> liste)
    {
        var sonuc = new List<Button>();
        for (int i = 0; i < liste.Count; i++)
        {
            if (liste[i] == null) continue;
            var btn = liste[i].GetComponent<Button>();
            if (btn != null) sonuc.Add(btn);
        }
        return sonuc.ToArray();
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

    GameObject SatirArkaPlan(Transform parent, float y, float yukseklik = 0.055f)
    {
        var o = new GameObject("SatirBg", typeof(RectTransform), typeof(Image));
        o.transform.SetParent(parent, false);
        var r = o.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0.03f, y); r.anchorMax = new Vector2(0.97f, y + yukseklik);
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
        o.GetComponent<Image>().color = lacivertKoyu;
        return o;
    }

    void ToggleSatirYap(Transform parent, string baslik, float y, string kayitAdi)
    {
        SatirArkaPlan(parent, y);
        YaziYap(parent, baslik, new Vector2(0.07f, y), new Vector2(0.55f, y + 0.055f), 28, Color.white, true, TextAnchor.MiddleLeft);
        int durum = PlayerPrefs.GetInt(kayitAdi, 1);
        var hap = new GameObject("Toggle_" + kayitAdi, typeof(RectTransform), typeof(Image), typeof(Button));
        hap.transform.SetParent(parent, false);
        var hr = hap.GetComponent<RectTransform>();
        hr.anchorMin = new Vector2(0.80f, y + 0.007f); hr.anchorMax = new Vector2(0.925f, y + 0.048f);
        hr.offsetMin = Vector2.zero; hr.offsetMax = Vector2.zero;
        hap.GetComponent<Image>().color = durum == 1 ? yesil : gri;
        ButonSusle(hap, 1.3f, true);

        var top = new GameObject("Top", typeof(RectTransform), typeof(Image));
        top.transform.SetParent(hap.transform, false);
        var tr = top.GetComponent<RectTransform>();
        void TopuKoy(int d)
        {
            tr.anchorMin = d == 1 ? new Vector2(0.58f, 0.05f) : new Vector2(0.02f, 0.05f);
            tr.anchorMax = d == 1 ? new Vector2(0.98f, 0.95f) : new Vector2(0.42f, 0.95f);
            tr.offsetMin = Vector2.zero; tr.offsetMax = Vector2.zero;
        }
        TopuKoy(durum);
        var topImg = top.GetComponent<Image>();
        topImg.color = Color.white;
        topImg.raycastTarget = false;

        hap.GetComponent<Button>().onClick.AddListener(() => {
            int yeni = PlayerPrefs.GetInt(kayitAdi, 1) == 1 ? 0 : 1;
            PlayerPrefs.SetInt(kayitAdi, yeni); PlayerPrefs.Save();
            hap.GetComponent<Image>().color = yeni == 1 ? yesil : gri;
            TopuKoy(yeni);
        });
        BuyumeEkle(hap);
    }

    void SecimSatirYap(Transform parent, string baslik, float y, string kayitAdi, string varsayilan, string[] secenekler)
    {
        SatirArkaPlan(parent, y);
        YaziYap(parent, baslik, new Vector2(0.07f, y), new Vector2(0.38f, y + 0.055f), 26, Color.white, true, TextAnchor.MiddleLeft);
        string secili = PlayerPrefs.GetString(kayitAdi, varsayilan);
        float alan = 0.54f / secenekler.Length;
        for (int i = 0; i < secenekler.Length; i++)
        {
            string deger = secenekler[i];
            bool aktif = deger == secili;
            float x0 = 0.415f + i * alan;
            float genislik = alan * 0.75f;
            float merkez = x0 + alan * 0.5f;
            var b = ButonYap(parent, "Sec_" + kayitAdi + "_" + deger, new Vector2(merkez - genislik * 0.5f, y + 0.007f), new Vector2(merkez + genislik * 0.5f, y + 0.048f), deger, aktif ? altin : lacivertKoyu, aktif ? Color.black : Color.white, 22, null);

            if (kayitAdi == "DuzEl") duzElButonlari.Add(b);
            else if (kayitAdi == "Okey101El") okey101ElButonlari.Add(b);

            b.GetComponent<Button>().onClick.AddListener(() => {
                PlayerPrefs.SetString(kayitAdi, deger);

                if (int.TryParse(deger, out int elSayisi))
                    PlayerPrefs.SetInt(OyunModuYonetici.PrefKeyElSayisi, elSayisi);

                if (kayitAdi == "DuzEl")
                {
                    PlayerPrefs.SetString(OyunModuYonetici.PrefKeyMod, OyunModuTipi.DuzOkey.ToString());
                }
                else if (kayitAdi == "Okey101El")
                {
                    bool katlamali = PlayerPrefs.GetInt(OyunModuYonetici.PrefKeyKatlamali, 1) == 1;
                    var mod = katlamali ? OyunModuTipi.Katlamali101 : OyunModuTipi.Katlamasiz101;
                    PlayerPrefs.SetString(OyunModuYonetici.PrefKeyMod, mod.ToString());
                }

                PlayerPrefs.Save();
                ModSenkronUIGuncelle();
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
                {
                    PlayerPrefs.SetInt(OyunModuYonetici.PrefKeyRenkli, yeniDeger);
                }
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