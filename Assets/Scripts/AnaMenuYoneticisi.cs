using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class AnaMenuYoneticisi : MonoBehaviour
{
    public string oyunSahneAdi = "SampleScene";
    private GameObject ayarPaneli;
    private Color lacivert = new Color32(18, 38, 84, 255);
    private Color lacivertKoyu = new Color32(11, 25, 58, 255);
    private Color altin = new Color32(255, 193, 7, 255);
    private Color yesil = new Color32(46, 204, 113, 255);
    private Color gri = new Color32(120, 135, 165, 255);

    void Start()
    {
        if (FindObjectOfType<EventSystem>() == null)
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

        ResimliButonYap(canvasObj.transform, "ButonOyna", new Vector2(0.33f, 0.37f), new Vector2(0.67f, 0.52f), () => SceneManager.LoadScene(oyunSahneAdi));
        ResimliButonYap(canvasObj.transform, "ButonAyarlar", new Vector2(0.33f, 0.29f), new Vector2(0.67f, 0.40f), () => ayarPaneli.SetActive(true));
        ResimliButonYap(canvasObj.transform, "ButonKurallar", new Vector2(0.33f, 0.21f), new Vector2(0.67f, 0.32f), () => Debug.Log("Kurallar"));

        ayarPaneli = new GameObject("AyarPaneli", typeof(RectTransform), typeof(Image));
        ayarPaneli.transform.SetParent(canvasObj.transform, false);
        var rt = ayarPaneli.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.22f, 0.03f); rt.anchorMax = new Vector2(0.78f, 0.97f);
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        ayarPaneli.GetComponent<Image>().color = lacivert;
        var cerceve = ayarPaneli.AddComponent<Outline>();
        cerceve.effectColor = altin; cerceve.effectDistance = new Vector2(3, 3);

        YaziYap(ayarPaneli.transform, "AYARLAR", new Vector2(0.05f, 0.92f), new Vector2(0.85f, 0.98f), 58, altin, true, TextAnchor.MiddleCenter);
        ButonYap(ayarPaneli.transform, "X", new Vector2(0.89f, 0.925f), new Vector2(0.96f, 0.975f), "X", new Color32(220, 40, 40, 255), Color.white, 32, () => ayarPaneli.SetActive(false));

        ToggleSatirYap(ayarPaneli.transform, "SES", 0.845f, "SesAcik");
        ToggleSatirYap(ayarPaneli.transform, "MÜZİK", 0.78f, "MuzikAcik");
        ToggleSatirYap(ayarPaneli.transform, "TİTREŞİM", 0.715f, "TitresimAcik");
        IkiSecimYap(ayarPaneli.transform, "RENKLİ / RENKSİZ", 0.65f, "RenkliTas", new string[] { "RENKLİ", "RENKSİZ" });
        SecimSatirYap(ayarPaneli.transform, "DÜZ OKEY", 0.585f, "DuzEl", "10", new string[] { "5", "10", "15", "20" });
        SecimSatirYap(ayarPaneli.transform, "101 OKEY", 0.52f, "Okey101El", "5", new string[] { "3", "5", "7", "11" });
        IkiSecimYap(ayarPaneli.transform, "KATLAMALI", 0.455f, "Katlamali", new string[] { "KATLAMALI", "KATLAMASIZ" });
        SecimSatirYap(ayarPaneli.transform, "BOT ZORLUĞU", 0.39f, "BotZorlugu", "ORTA", new string[] { "KOLAY", "ORTA", "ZOR" });
        BotProfilYap(ayarPaneli.transform, 0.20f);

        // GERİ bir daha yarıya kısaldı: 0.31-0.69 -> 0.405-0.595
        ButonYap(ayarPaneli.transform, "Geri", new Vector2(0.405f, 0.025f), new Vector2(0.595f, 0.085f), "←  GERİ", altin, Color.black, 38, () => ayarPaneli.SetActive(false));

        // İlk açılışta ana menü gelsin, ayarlar kapalı başlasın
        ayarPaneli.SetActive(false);
    }

    void BuyumeEkle(GameObject o)
    {
        var trigger = o.AddComponent<EventTrigger>();
        var giris = new EventTrigger.Entry();
        giris.eventID = EventTriggerType.PointerEnter;
        giris.callback.AddListener((d) => { o.transform.localScale = new Vector3(1.07f, 1.07f, 1f); });
        trigger.triggers.Add(giris);
        var cikis = new EventTrigger.Entry();
        cikis.eventID = EventTriggerType.PointerExit;
        cikis.callback.AddListener((d) => { o.transform.localScale = Vector3.one; });
        trigger.triggers.Add(cikis);
        var bas = new EventTrigger.Entry();
        bas.eventID = EventTriggerType.PointerDown;
        bas.callback.AddListener((d) => { o.transform.localScale = new Vector3(0.93f, 0.93f, 1f); });
        trigger.triggers.Add(bas);
        var birak = new EventTrigger.Entry();
        birak.eventID = EventTriggerType.PointerUp;
        birak.callback.AddListener((d) => { o.transform.localScale = new Vector3(1.07f, 1.07f, 1f); });
        trigger.triggers.Add(birak);
    }

    void SatirArkaPlan(Transform parent, float y, float yukseklik = 0.055f)
    {
        var o = new GameObject("SatirBg", typeof(RectTransform), typeof(Image));
        o.transform.SetParent(parent, false);
        var r = o.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0.03f, y); r.anchorMax = new Vector2(0.97f, y + yukseklik);
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
        o.GetComponent<Image>().color = lacivertKoyu;
    }

    void ToggleSatirYap(Transform parent, string baslik, float y, string kayitAdi)
    {
        SatirArkaPlan(parent, y);
        YaziYap(parent, baslik, new Vector2(0.07f, y), new Vector2(0.55f, y + 0.055f), 32, Color.white, true, TextAnchor.MiddleLeft);
        int durum = PlayerPrefs.GetInt(kayitAdi, 1);
        var hap = new GameObject("Toggle_" + kayitAdi, typeof(RectTransform), typeof(Image), typeof(Button));
        hap.transform.SetParent(parent, false);
        var hr = hap.GetComponent<RectTransform>();
        hr.anchorMin = new Vector2(0.76f, y + 0.007f); hr.anchorMax = new Vector2(0.93f, y + 0.048f);
        hr.offsetMin = Vector2.zero; hr.offsetMax = Vector2.zero;
        hap.GetComponent<Image>().color = durum == 1 ? yesil : gri;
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
        top.GetComponent<Image>().color = Color.white;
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
        YaziYap(parent, baslik, new Vector2(0.07f, y), new Vector2(0.38f, y + 0.055f), 30, Color.white, true, TextAnchor.MiddleLeft);
        string secili = PlayerPrefs.GetString(kayitAdi, varsayilan);
        var butonlar = new List<GameObject>();
        float alan = 0.57f / secenekler.Length;
        for (int i = 0; i < secenekler.Length; i++)
        {
            string deger = secenekler[i];
            bool aktif = deger == secili;
            float x0 = 0.39f + i * alan;
            var b = ButonYap(parent, "Sec_" + deger, new Vector2(x0 + 0.005f, y + 0.007f), new Vector2(x0 + alan - 0.005f, y + 0.048f), deger, aktif ? altin : lacivertKoyu, aktif ? Color.black : Color.white, 28, null);
            if (aktif) { var o = b.AddComponent<Outline>(); o.effectColor = altin; o.effectDistance = new Vector2(2, 2); }
            butonlar.Add(b);
            b.GetComponent<Button>().onClick.AddListener(() => {
                PlayerPrefs.SetString(kayitAdi, deger); PlayerPrefs.Save();
                foreach (var bb in butonlar) { bb.GetComponent<Image>().color = lacivertKoyu; bb.transform.GetChild(0).GetComponent<Text>().color = Color.white; var ol = bb.GetComponent<Outline>(); if (ol) Destroy(ol); }
                b.GetComponent<Image>().color = altin; b.transform.GetChild(0).GetComponent<Text>().color = Color.black;
                var oo = b.AddComponent<Outline>(); oo.effectColor = altin; oo.effectDistance = new Vector2(2, 2);
            });
        }
    }

    void IkiSecimYap(Transform parent, string baslik, float y, string kayitAdi, string[] secenekler)
    {
        SatirArkaPlan(parent, y);
        YaziYap(parent, baslik, new Vector2(0.07f, y), new Vector2(0.38f, y + 0.055f), 28, Color.white, true, TextAnchor.MiddleLeft);
        int secili = PlayerPrefs.GetInt(kayitAdi, 1);
        var butonlar = new List<GameObject>();
        for (int i = 0; i < 2; i++)
        {
            int idx = i;
            bool aktif = (idx == 0 && secili == 1) || (idx == 1 && secili == 0);
            var b = ButonYap(parent, "Iki_" + i, new Vector2(0.39f + i * 0.285f, y + 0.007f), new Vector2(0.39f + (i + 1) * 0.285f - 0.01f, y + 0.048f), secenekler[i], aktif ? yesil : lacivertKoyu, Color.white, 24, null);
            butonlar.Add(b);
            b.GetComponent<Button>().onClick.AddListener(() => {
                PlayerPrefs.SetInt(kayitAdi, idx == 0 ? 1 : 0); PlayerPrefs.Save();
                foreach (var bb in butonlar) bb.GetComponent<Image>().color = lacivertKoyu;
                b.GetComponent<Image>().color = yesil;
            });
        }
    }

    void BotProfilYap(Transform parent, float y)
    {
        SatirArkaPlan(parent, y, 0.17f);
        YaziYap(parent, "BOT PROFİLİ - İSİM YAZ", new Vector2(0.07f, y + 0.13f), new Vector2(0.93f, y + 0.17f), 28, Color.white, true, TextAnchor.MiddleLeft);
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
            br.anchorMin = new Vector2(x0 + 0.05f, y + 0.06f); br.anchorMax = new Vector2(x0 + 0.20f, y + 0.12f);
            br.offsetMin = Vector2.zero; br.offsetMax = Vector2.zero;
            var bImg = b.GetComponent<Image>();
            Sprite botSprite = Resources.Load<Sprite>("Bot_" + idx);
            if (botSprite != null)
            {
                bImg.sprite = botSprite;
                bImg.color = Color.white;
                bImg.preserveAspect = true;
                if (aktif) { var oc = b.AddComponent<Outline>(); oc.effectColor = altin; oc.effectDistance = new Vector2(3, 3); }
            }
            else
            {
                bImg.color = aktif ? altin : new Color32(60, 80, 120, 255);
                YaziYap(b.transform, isim.Substring(0, 1), Vector2.zero, Vector2.one, 40, aktif ? Color.black : Color.white, true, TextAnchor.MiddleCenter);
            }
            butonlar.Add(b);
            BuyumeEkle(b);

            var inputObj = new GameObject("Isim_" + idx, typeof(RectTransform), typeof(InputField), typeof(Image));
            inputObj.transform.SetParent(parent, false);
            var ir = inputObj.GetComponent<RectTransform>();
            ir.anchorMin = new Vector2(x0, y + 0.01f); ir.anchorMax = new Vector2(x0 + 0.25f, y + 0.05f);
            ir.offsetMin = Vector2.zero; ir.offsetMax = Vector2.zero;
            inputObj.GetComponent<Image>().color = lacivertKoyu;
            var input = inputObj.GetComponent<InputField>();
            var txtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtObj.transform.SetParent(inputObj.transform, false);
            var tr2 = txtObj.GetComponent<RectTransform>(); tr2.anchorMin = Vector2.zero; tr2.anchorMax = Vector2.one; tr2.offsetMin = Vector2.zero; tr2.offsetMax = Vector2.zero;
            var txt = txtObj.GetComponent<Text>(); txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); txt.fontSize = 26; txt.color = Color.white; txt.alignment = TextAnchor.MiddleCenter;
            input.textComponent = txt; input.text = isim;
            input.onEndEdit.AddListener((yeniIsim) => {
                if (string.IsNullOrWhiteSpace(yeniIsim)) yeniIsim = varsayilanIsimler[idx];
                PlayerPrefs.SetString(kayit, yeniIsim.ToUpper()); PlayerPrefs.Save();
                txt.text = yeniIsim.ToUpper();
            });

            b.GetComponent<Button>().onClick.AddListener(() => {
                PlayerPrefs.SetString("BotProfil", PlayerPrefs.GetString(kayit, varsayilanIsimler[idx]));
                PlayerPrefs.SetString("BotSeciliIndex", idx.ToString()); PlayerPrefs.Save();
                foreach (var bb in butonlar) { var ol = bb.GetComponent<Outline>(); if (ol) Destroy(ol); }
                var oo = b.AddComponent<Outline>(); oo.effectColor = altin; oo.effectDistance = new Vector2(3, 3);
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
        if (kalin) t.fontStyle = FontStyle.Bold;
    }

    void ResimliButonYap(Transform parent, string spriteAdi, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction tik)
    {
        var o = new GameObject(spriteAdi, typeof(RectTransform), typeof(Button), typeof(Image));
        o.transform.SetParent(parent, false);
        var rt = o.GetComponent<RectTransform>();
        rt.anchorMin = min; rt.anchorMax = max;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        o.GetComponent<Image>().sprite = Resources.Load<Sprite>(spriteAdi);
        o.GetComponent<Image>().preserveAspect = true;
        o.GetComponent<Button>().onClick.AddListener(tik);
        BuyumeEkle(o);
    }
}