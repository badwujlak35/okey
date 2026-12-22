using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ElBittiPaneli : MonoBehaviour
{
    public static ElBittiPaneli Instance { get; private set; }
    public const string IlkBaslayanPrefsKey = "Renkli101_IlkBaslayanIndex";

    private GameObject panelKok;
    private TMP_Text altYazi;
    private TMP_Text elSayisiYazi;
    private TMP_Text senYazi;
    private TMP_Text alinanYazi;
    private TMP_Text toplamYazi;
    private TMP_Text acilisYazi;
    private TMP_Text modYazi;
    private TMP_Text sureYazi;
    private TMP_Text devamBtnYazi;

    private TMP_Text sagBotAdYazi;
    private TMP_Text sagBotElYazi;
    private TMP_Text sagBotToplamYazi;

    private TMP_Text karsiBotAdYazi;
    private TMP_Text karsiBotElYazi;
    private TMP_Text karsiBotToplamYazi;

    private TMP_Text solBotAdYazi;
    private TMP_Text solBotElYazi;
    private TMP_Text solBotToplamYazi;

    private float baslangicZamani;
    private int toplamSkor;
    private int sonSenElPuani;
    private int[] botElSkor = new int[4];
    private int[] botToplamSkor = new int[4];
    private int[] oyuncuAcilisSayilari = new int[4];
    private bool manuelSkorAktif;
    private bool gecisYapiliyor;
    private bool macBittiAktif;

    private readonly string[] varsayilanBotIsimleri = { "SAMET", "ASMİN", "AYŞE" };

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        gecisYapiliyor = false;
        baslangicZamani = Time.unscaledTime;
        PaneliKur();
        if (panelKok != null) panelKok.SetActive(false);
    }

    void OnEnable()
    {
        if (SkorPaneli101.Instance != null)
            SkorPaneli101.Instance.OnSkorGuncellendi += SkorPanelindenGuncelle;
    }

    void OnDisable()
    {
        if (SkorPaneli101.Instance != null)
            SkorPaneli101.Instance.OnSkorGuncellendi -= SkorPanelindenGuncelle;
    }

    void OnDestroy()
    {
        if (SkorPaneli101.Instance != null)
            SkorPaneli101.Instance.OnSkorGuncellendi -= SkorPanelindenGuncelle;
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        if (SkorPaneli101.Instance != null)
        {
            SkorPaneli101.Instance.OnSkorGuncellendi -= SkorPanelindenGuncelle;
            SkorPaneli101.Instance.OnSkorGuncellendi += SkorPanelindenGuncelle;
            SkorPanelindenGuncelle(SkorPaneli101.Instance.OyuncuToplamPuanlari);
        }
        BaglantilariKur();
        ElSayisiniGuncelle();
    }

    void SkorPanelindenGuncelle(int[] toplamlar)
    {
        var skorYon = SkorPaneli101.Instance;
        if (skorYon == null) return;

        int[] top = toplamlar != null && toplamlar.Length >= 4
            ? toplamlar
            : skorYon.OyuncuToplamPuanlari;

        if (top != null && top.Length >= 4)
        {
            toplamSkor = top[0];
            for (int i = 1; i < 4; i++)
                botToplamSkor[i] = top[i];
        }

        if (skorYon.SonElPuanlari != null && skorYon.SonElPuanlari.Length >= 4)
        {
            sonSenElPuani = skorYon.SonElPuanlari[0];
            for (int i = 1; i < 4; i++)
                botElSkor[i] = skorYon.SonElPuanlari[i];
        }

        ElSayisiniGuncelle();
        if (panelKok != null && panelKok.activeSelf)
            Yenile();
    }

    bool DuzOkeyAktifMi()
    {
        return DuzOkeyYoneticisi.Instance != null && DuzOkeyYoneticisi.Instance.DuzOkeyAktifMi();
    }

    void BaglantilariKur()
    {
        if (panelKok == null) return;
        foreach (var mb in FindObjectsOfType<MonoBehaviour>())
        {
            if (mb == null || mb == this) continue;
            foreach (var alan in mb.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                string ad = alan.Name.ToLower();
                if (alan.FieldType == typeof(GameObject) &&
                    (ad.Contains("bitispanel") || ad.Contains("elbitmispanel") || ad.Contains("elbittipanel")))
                {
                    alan.SetValue(mb, panelKok);
                }
            }
        }
        Debug.Log("[ElBittiPaneli] Baglantilar kuruldu, panel hazir.");
    }

    void PaneliKur()
    {
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;

        Transform mevcut = canvas.transform.Find("ElBittiPaneli");
        if (mevcut != null) Destroy(mevcut.gameObject);

        panelKok = new GameObject("ElBittiPaneli", typeof(RectTransform), typeof(Image), typeof(ElBittiTetikleyici));
        panelKok.transform.SetParent(canvas.transform, false);
        panelKok.transform.SetAsLastSibling();
        var kokRt = panelKok.GetComponent<RectTransform>();
        kokRt.anchorMin = Vector2.zero;
        kokRt.anchorMax = Vector2.one;
        kokRt.offsetMin = Vector2.zero;
        kokRt.offsetMax = Vector2.zero;
        panelKok.GetComponent<Image>().color = new Color(0.01f, 0.03f, 0.10f, 0.88f);
        panelKok.GetComponent<ElBittiTetikleyici>().panel = this;

        GameObject kart = Kutu(panelKok.transform, "Kart", new Vector2(0, 0), new Vector2(950, 1020),
            new Color(0.10f, 0.35f, 0.85f), new Color(0.03f, 0.10f, 0.30f), new Color(1f, 0.76f, 0.03f), 46f);

        Yazi(kart.transform, "Baslik", "EL BİTTİ", 66f, new Color(0.65f, 0.95f, 1f), new Vector2(0, 442), new Vector2(860, 86));

        GameObject rozet = Kutu(kart.transform, "Rozet", new Vector2(0, 366), new Vector2(146, 64),
            new Color(0.85f, 0.55f, 0.05f), new Color(0.45f, 0.25f, 0.02f), new Color(1f, 0.85f, 0.35f), 28f);
        Yazi(rozet.transform, "RB", "RB", 38f, new Color(1f, 0.90f, 0.45f), Vector2.zero, new Vector2(134, 54));

        GameObject elRozet = Kutu(kart.transform, "ElRozeti", new Vector2(330, 366), new Vector2(215, 58),
            new Color(0.07f, 0.24f, 0.58f), new Color(0.03f, 0.10f, 0.28f), new Color(1f, 0.82f, 0.32f), 22f);
        elSayisiYazi = Yazi(elRozet.transform, "ElSayisi", "EL: 0 / 0", 26f, new Color(1f, 0.90f, 0.42f), Vector2.zero, new Vector2(200, 46));
        elSayisiYazi.textWrappingMode = TextWrappingModes.NoWrap;
        elRozet.transform.SetAsLastSibling();

        Yazi(kart.transform, "OyunAdi", "RENKLİ BANKOLU OKEY 101", 28f, new Color(1f, 0.85f, 0.40f), new Vector2(0, 310), new Vector2(880, 44));
        altYazi = Yazi(kart.transform, "AltYazi", "", 24f, new Color(0.80f, 0.95f, 1f), new Vector2(0, 266), new Vector2(880, 40));
        altYazi.textWrappingMode = TextWrappingModes.NoWrap;
        altYazi.overflowMode = TextOverflowModes.Ellipsis;

        senYazi = SkorKutusu(kart.transform, "SEN", -295f, 162f, Color.white);
        alinanYazi = SkorKutusu(kart.transform, "ALINAN PUAN", 0f, 162f, new Color(0.45f, 1f, 0.75f));
        toplamYazi = SkorKutusu(kart.transform, "TOPLAM SKOR", 295f, 162f, new Color(1f, 0.85f, 0.35f));

        acilisYazi = BilgiKutusu(kart.transform, "AÇILIŞ", -295f, 24f);
        modYazi = BilgiKutusu(kart.transform, "MOD", 0f, 24f);
        modYazi.text = "101";
        sureYazi = BilgiKutusu(kart.transform, "SÜRE", 295f, 24f);

        BotKutusuKur(kart.transform, "SOL BOT", -295f, out solBotAdYazi, out solBotElYazi, out solBotToplamYazi);
        BotKutusuKur(kart.transform, "KARŞI BOT", 0f, out karsiBotAdYazi, out karsiBotElYazi, out karsiBotToplamYazi);
        BotKutusuKur(kart.transform, "SAĞ BOT", 295f, out sagBotAdYazi, out sagBotElYazi, out sagBotToplamYazi);

        BotIsimleriniYaz();

        Buton(kart.transform, "BtnDevamEt", "DEVAM ET »", new Vector2(0, -308), new Vector2(410, 86),
            new Color(0.10f, 0.55f, 1f), new Color(0.02f, 0.25f, 0.75f), 34f, DevamEt);
        var btnDevamObj = kart.transform.Find("BtnDevamEt");
        if (btnDevamObj != null)
            devamBtnYazi = btnDevamObj.GetComponentInChildren<TMP_Text>();

        Buton(kart.transform, "BtnAnaMenu", "Ana Menü", new Vector2(0, -416), new Vector2(260, 64),
            new Color(0.16f, 0.30f, 0.60f), new Color(0.06f, 0.14f, 0.35f), 25f, AnaMenu);

        ElSayisiniGuncelle();
    }

    void ElSayisiniGuncelle()
    {
        if (elSayisiYazi == null) return;
        var modYon = OyunModuYonetici.Instance;
        int hedefEl = modYon != null && modYon.seciliElSayisi > 0
            ? modYon.seciliElSayisi
            : PlayerPrefs.GetInt("SeciliElSayisi", 0);

        int oynanan = modYon != null ? modYon.oynananEl : 0;
        if (SkorPaneli101.Instance != null && SkorPaneli101.Instance.OynananElSayisi > oynanan)
            oynanan = SkorPaneli101.Instance.OynananElSayisi;

        if (hedefEl > 0)
            elSayisiYazi.text = $"EL: {oynanan} / {hedefEl}";
        else
            elSayisiYazi.text = "EL: - / -";
    }

    string BotIsmiGetir(int koltukIndex)
    {
        int prefsSlot = koltukIndex switch
        {
            1 => 0,
            2 => 2,
            3 => 1,
            _ => 0
        };

        string varsayilan = varsayilanBotIsimleri[prefsSlot];
        string kayitli = PlayerPrefs.GetString("BotIsim" + prefsSlot, varsayilan);
        string isim = string.IsNullOrWhiteSpace(kayitli) ? varsayilan : kayitli.Trim().ToUpper();

        var profilYon = FindObjectOfType<IstakaProfilYoneticisi>();
        if (profilYon != null)
        {
            var alan = profilYon.GetType().GetField("botIsimleri", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (alan != null && alan.GetValue(profilYon) is string[] dizi && dizi.Length > prefsSlot && !string.IsNullOrWhiteSpace(dizi[prefsSlot]))
                isim = dizi[prefsSlot].Trim().ToUpper();
        }

        return isim;
    }

    void BotIsimleriniYaz()
    {
        if (sagBotAdYazi != null) sagBotAdYazi.text = BotIsmiGetir(1);
        if (karsiBotAdYazi != null) karsiBotAdYazi.text = BotIsmiGetir(2);
        if (solBotAdYazi != null) solBotAdYazi.text = BotIsmiGetir(3);
    }

    TMP_Text SkorKutusu(Transform parent, string etiket, float x, float y, Color degerRengi)
    {
        GameObject kutu = Kutu(parent, "Kutu_" + etiket, new Vector2(x, y), new Vector2(276, 162),
            new Color(0.06f, 0.22f, 0.55f), new Color(0.02f, 0.08f, 0.25f), new Color(0.25f, 0.80f, 1f), 22f);
        Yazi(kutu.transform, "Etiket", etiket, 20f, new Color(0.65f, 0.90f, 1f), new Vector2(0, 52), new Vector2(256, 36));
        return Yazi(kutu.transform, "Deger", "0", 46f, degerRengi, new Vector2(0, -18), new Vector2(256, 66));
    }

    TMP_Text BilgiKutusu(Transform parent, string etiket, float x, float y)
    {
        GameObject kutu = Kutu(parent, "Bilgi_" + etiket, new Vector2(x, y), new Vector2(276, 102),
            new Color(0.05f, 0.18f, 0.45f), new Color(0.02f, 0.07f, 0.22f), new Color(0.20f, 0.70f, 0.95f), 18f);
        Yazi(kutu.transform, "Etiket", etiket, 18f, new Color(0.65f, 0.90f, 1f), new Vector2(0, 29), new Vector2(256, 32));
        return Yazi(kutu.transform, "Deger", "-", 32f, Color.white, new Vector2(0, -16), new Vector2(256, 46));
    }

    void BotKutusuKur(Transform parent, string ad, float x, out TMP_Text adTxt, out TMP_Text elTxt, out TMP_Text toplamTxt)
    {
        GameObject kutu = Kutu(parent, "Bot_" + ad, new Vector2(x, -142f), new Vector2(276, 174),
            new Color(0.10f, 0.16f, 0.38f), new Color(0.03f, 0.06f, 0.18f), new Color(0.55f, 0.65f, 0.95f), 20f);

        adTxt = Yazi(kutu.transform, "Ad", ad, 22f, new Color(1f, 0.86f, 0.38f), new Vector2(0, 58), new Vector2(256, 36));
        elTxt = Yazi(kutu.transform, "ElPuan", "0", 40f, new Color(0.45f, 1f, 0.75f), new Vector2(0, 4), new Vector2(256, 56));
        toplamTxt = Yazi(kutu.transform, "ToplamPuan", "TOPLAM: 0", 21f, new Color(0.80f, 0.90f, 1f), new Vector2(0, -54), new Vector2(256, 36));
    }

    GameObject Kutu(Transform parent, string ad, Vector2 pos, Vector2 boyut, Color ustRenk, Color altRenk, Color cerceve, float kose)
    {
        var go = new GameObject(ad, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = boyut;
        var img = go.GetComponent<Image>();
        img.sprite = YuvarlakSprite((int)boyut.x, (int)boyut.y, kose, ustRenk, altRenk, cerceve, 3f);
        img.type = Image.Type.Simple;
        return go;
    }

    void Buton(Transform parent, string ad, string etiket, Vector2 pos, Vector2 boyut,
        Color ustRenk, Color altRenk, float yaziBoyutu, UnityEngine.Events.UnityAction tiklama)
    {
        GameObject go = Kutu(parent, ad, pos, boyut, ustRenk, altRenk, new Color(1f, 0.82f, 0.32f), boyut.y / 2f);
        go.AddComponent<Button>();
        var btn = go.GetComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(tiklama);
        TMP_Text txt = Yazi(go.transform, "Yazi", etiket, yaziBoyutu, Color.white, Vector2.zero, boyut);
        var hover = go.AddComponent<ButonBuyumeEfekti>();
        hover.Kur(go.GetComponent<RectTransform>(), go.GetComponent<Image>(), txt);
    }

    TMP_Text Yazi(Transform parent, string ad, string icerik, float boyut, Color renk, Vector2 pos, Vector2 alan)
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

    Sprite YuvarlakSprite(int w, int h, float kose, Color ust, Color alt, Color cerceve, float cerceveKalinlik)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var pikseller = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x - w / 2f) - (w / 2f - kose), 0f);
                float dy = Mathf.Max(Mathf.Abs(y - h / 2f) - (h / 2f - kose), 0f);
                float mesafe = Mathf.Sqrt(dx * dx + dy * dy);
                Color c;
                if (mesafe > kose) c = new Color(0, 0, 0, 0);
                else if (mesafe > kose - cerceveKalinlik) c = cerceve;
                else c = Color.Lerp(alt, ust, (float)y / h);
                pikseller[y * w + x] = c;
            }
        }
        tex.SetPixels(pikseller);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    void AcilisSayilariniHesapla()
    {
        for (int i = 0; i < 4; i++)
            oyuncuAcilisSayilari[i] = 0;

        if (GameRules.Instance == null || GameRules.Instance.masadakiPerler == null)
            return;

        foreach (var grup in GameRules.Instance.masadakiPerler)
        {
            if (grup == null) continue;
            int idx = Mathf.Clamp(grup.acanOyuncuIndex, 0, 3);
            int grupPuan = 0;
            if (grup.sayilar != null)
            {
                for (int s = 0; s < grup.sayilar.Count; s++)
                    grupPuan += Mathf.Max(0, grup.sayilar[s]);
            }
            if (grupPuan <= 0 && grup.perTaslari != null)
            {
                foreach (var t in grup.perTaslari)
                {
                    if (t != null) grupPuan += Mathf.Max(0, t.sayi);
                }
            }
            oyuncuAcilisSayilari[idx] += grupPuan;
        }
    }

    public void SkorlariUygula(int[] elPuanlari, string ozetSatir)
    {
        if (elPuanlari == null || elPuanlari.Length < 4) return;

        manuelSkorAktif = true;
        sonSenElPuani = elPuanlari[0];

        var skorYon = SkorPaneli101.Instance;
        if (skorYon != null && skorYon.OyuncuToplamPuanlari != null && skorYon.OyuncuToplamPuanlari.Length >= 4)
        {
            toplamSkor = skorYon.OyuncuToplamPuanlari[0];
            for (int i = 1; i < 4; i++)
            {
                botElSkor[i] = elPuanlari[i];
                botToplamSkor[i] = skorYon.OyuncuToplamPuanlari[i];
            }
        }
        else
        {
            toplamSkor += elPuanlari[0];
            for (int i = 1; i < 4; i++)
            {
                botElSkor[i] = elPuanlari[i];
                botToplamSkor[i] += elPuanlari[i];
            }
        }

        if (altYazi != null && !string.IsNullOrEmpty(ozetSatir))
            altYazi.text = ozetSatir.Split('\n')[0];

        BotIsimleriniYaz();
        Yenile();
    }

    public void MacBittiDurumunuUygula(bool macBitti, string kazananEtiketi = "")
    {
        macBittiAktif = macBitti;
        ElSayisiniGuncelle();

        if (devamBtnYazi != null)
            devamBtnYazi.text = macBitti ? "YENİ MAÇ" : "DEVAM ET »";

        if (macBitti && altYazi != null)
            altYazi.text = string.IsNullOrEmpty(kazananEtiketi)
                ? "MAÇ BİTTİ"
                : $"MAÇ BİTTİ — Kazanan: {kazananEtiketi}";
    }

    void BotSatirlariniYaz(int index, TMP_Text elTxt, TMP_Text toplamTxt)
    {
        if (elTxt != null)
            elTxt.text = Mathf.Abs(botElSkor[index]).ToString();
        if (toplamTxt != null)
            toplamTxt.text = $"TOPLAM: {Mathf.Abs(botToplamSkor[index])}";
    }

    public void Goster(string sebep, int alinanPuan = 0)
    {
        bool duzOkey = DuzOkeyAktifMi();
        bool skorUygulandi = manuelSkorAktif;

        AcilisSayilariniHesapla();

        if (duzOkey)
        {
            var dYon = DuzOkeyYoneticisi.Instance;
            int dusulen = dYon != null ? dYon.sonDusenPuan : Mathf.Abs(alinanPuan);
            int kalanSen = dYon != null && dYon.oyuncuPuanlari.Length > 0 ? dYon.oyuncuPuanlari[0] : 10;

            if (alinanYazi != null) alinanYazi.text = dusulen > 0 ? "-" + dusulen : "0";
            if (senYazi != null) senYazi.text = kalanSen.ToString();
            if (toplamYazi != null) toplamYazi.text = kalanSen.ToString();
        }
        else if (!skorUygulandi)
        {
            var skorYon = SkorPaneli101.Instance;
            if (skorYon != null && skorYon.OyuncuToplamPuanlari != null && skorYon.OyuncuToplamPuanlari.Length >= 4)
            {
                toplamSkor = skorYon.OyuncuToplamPuanlari[0];
                sonSenElPuani = skorYon.SonElPuanlari != null && skorYon.SonElPuanlari.Length > 0
                    ? skorYon.SonElPuanlari[0]
                    : alinanPuan;
                for (int i = 1; i < 4; i++)
                {
                    botToplamSkor[i] = skorYon.OyuncuToplamPuanlari[i];
                    botElSkor[i] = skorYon.SonElPuanlari != null && skorYon.SonElPuanlari.Length > i
                        ? skorYon.SonElPuanlari[i]
                        : 0;
                }
            }
            else
            {
                sonSenElPuani = alinanPuan;
                toplamSkor += alinanPuan;
            }
        }

        if (altYazi != null && !string.IsNullOrEmpty(sebep) && !macBittiAktif)
            altYazi.text = sebep.Split('\n')[0];

        BotIsimleriniYaz();
        Yenile();

        if (panelKok != null)
        {
            panelKok.SetActive(true);
            panelKok.transform.SetAsLastSibling();
        }

        manuelSkorAktif = false;
    }

    public void Yenile()
    {
        ElSayisiniGuncelle();
        AcilisSayilariniHesapla();

        if (DuzOkeyAktifMi())
        {
            var dYon = DuzOkeyYoneticisi.Instance;
            int[] puanlar = dYon != null ? dYon.oyuncuPuanlari : new int[] { 10, 10, 10, 10 };

            if (senYazi != null) senYazi.text = puanlar[0].ToString();
            if (toplamYazi != null) toplamYazi.text = puanlar[0].ToString();
            if (acilisYazi != null) acilisYazi.text = "YOK";
            if (modYazi != null) modYazi.text = "DÜZ OKEY";

            if (sagBotElYazi != null) sagBotElYazi.text = dYon != null && dYon.sonKazananIndex == 1 ? "-" + dYon.sonDusenPuan : "0";
            if (sagBotToplamYazi != null) sagBotToplamYazi.text = "KALAN: " + puanlar[1];

            if (karsiBotElYazi != null) karsiBotElYazi.text = dYon != null && dYon.sonKazananIndex == 2 ? "-" + dYon.sonDusenPuan : "0";
            if (karsiBotToplamYazi != null) karsiBotToplamYazi.text = "KALAN: " + puanlar[2];

            if (solBotElYazi != null) solBotElYazi.text = dYon != null && dYon.sonKazananIndex == 3 ? "-" + dYon.sonDusenPuan : "0";
            if (solBotToplamYazi != null) solBotToplamYazi.text = "KALAN: " + puanlar[3];
        }
        else
        {
            var skorYon = SkorPaneli101.Instance;
            if (skorYon != null && skorYon.OyuncuToplamPuanlari != null && skorYon.OyuncuToplamPuanlari.Length >= 4)
            {
                toplamSkor = skorYon.OyuncuToplamPuanlari[0];
                for (int i = 1; i < 4; i++)
                    botToplamSkor[i] = skorYon.OyuncuToplamPuanlari[i];

                if (skorYon.SonElPuanlari != null && skorYon.SonElPuanlari.Length >= 4)
                {
                    sonSenElPuani = skorYon.SonElPuanlari[0];
                    for (int i = 1; i < 4; i++)
                        botElSkor[i] = skorYon.SonElPuanlari[i];
                }
            }

            bool actiMi = oyuncuAcilisSayilari[0] > 0 || (GameRules.Instance != null && GameRules.Instance.oyuncuActiMi);
            int senGosterim = Mathf.Abs(sonSenElPuani);
            if (senYazi != null)
                senYazi.text = senGosterim.ToString();
            if (alinanYazi != null)
                alinanYazi.text = senGosterim.ToString();
            if (toplamYazi != null)
                toplamYazi.text = Mathf.Abs(toplamSkor).ToString();
            if (acilisYazi != null)
                acilisYazi.text = actiMi ? "VAR" : "YOK";
            if (modYazi != null)
                modYazi.text = "101";

            BotSatirlariniYaz(1, sagBotElYazi, sagBotToplamYazi);
            BotSatirlariniYaz(2, karsiBotElYazi, karsiBotToplamYazi);
            BotSatirlariniYaz(3, solBotElYazi, solBotToplamYazi);
        }

        float gecen = Mathf.Max(0f, Time.unscaledTime - baslangicZamani);
        if (sureYazi != null) sureYazi.text = $"{Mathf.FloorToInt(gecen / 60f):00}:{Mathf.FloorToInt(gecen % 60f):00}";
    }

    public void DevamEt()
    {
        if (gecisYapiliyor) return;
        gecisYapiliyor = true;
        Time.timeScale = 1f;

        if (panelKok != null) panelKok.SetActive(false);

        if (macBittiAktif)
        {
            macBittiAktif = false;
            if (devamBtnYazi != null) devamBtnYazi.text = "DEVAM ET »";

            toplamSkor = 0;
            sonSenElPuani = 0;
            for (int i = 0; i < 4; i++)
            {
                botElSkor[i] = 0;
                botToplamSkor[i] = 0;
                oyuncuAcilisSayilari[i] = 0;
            }

            if (SkorPaneli101.Instance != null)
                SkorPaneli101.Instance.YeniMacBaslat();
            else if (OyunModuYonetici.Instance != null)
                OyunModuYonetici.Instance.YeniMaciSifirla();

            PlayerPrefs.DeleteKey(IlkBaslayanPrefsKey);
            PlayerPrefs.Save();

            YeniElKurulumRunner.Baslat(SceneManager.GetActiveScene().buildIndex, yeniMac: true);
            return;
        }

        int mevcutBaslayan = GameRules.Instance != null
            ? Mathf.Clamp(GameRules.Instance.ilkBaslayanOyuncuIndex, 0, 3)
            : PlayerPrefs.GetInt(IlkBaslayanPrefsKey, 0);
        int sonrakiBaslayan = (mevcutBaslayan + 1) % 4;
        PlayerPrefs.SetInt(IlkBaslayanPrefsKey, sonrakiBaslayan);
        PlayerPrefs.Save();

        YeniElKurulumRunner.Baslat(SceneManager.GetActiveScene().buildIndex, yeniMac: false);
    }

    public class YeniElKurulumRunner : MonoBehaviour
    {
        private static YeniElKurulumRunner instance;
        private static int hedefBuildIndex;
        private static bool yeniMacIstendi;

        public static void Baslat(int buildIndex, bool yeniMac = false)
        {
            hedefBuildIndex = buildIndex;
            yeniMacIstendi = yeniMac;

            if (instance == null)
            {
                var go = new GameObject("YeniElKurulumRunner");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<YeniElKurulumRunner>();
            }

            instance.StopAllCoroutines();
            instance.StartCoroutine(instance.SahneYukleVeKur());
        }

        private IEnumerator SahneYukleVeKur()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.LoadScene(hedefBuildIndex);
            yield break;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            StartCoroutine(YeniElKurulumuCoroutine());
        }

        private IEnumerator YeniElKurulumuCoroutine()
        {
            yield return null;
            yield return new WaitForEndOfFrame();

            Time.timeScale = 1f;

            if (yeniMacIstendi)
            {
                if (OyunModuYonetici.Instance != null)
                    OyunModuYonetici.Instance.YeniMaciSifirla();
                if (SkorPaneli101.Instance != null)
                    SkorPaneli101.Instance.ToplamPuanlariSifirla();
            }

            if (SeriAcici.Instance != null) SeriAcici.Instance.acilanPerler.Clear();
            if (CiftAcici.Instance != null) CiftAcici.Instance.acilanCiftler.Clear();
            if (GameRules.Instance != null && GameRules.Instance.masadakiPerler != null)
                GameRules.Instance.masadakiPerler.Clear();

            foreach (var alan in FindObjectsOfType<AtmaAlani>(true))
            {
                if (alan == null) continue;
                for (int c = alan.transform.childCount - 1; c >= 0; c--)
                    Destroy(alan.transform.GetChild(c).gameObject);
            }

            var masa = MasaYoneticisi.Instance ?? FindObjectOfType<MasaYoneticisi>();
            if (masa != null)
                masa.TaslariDagit106();

            if (ElBittiPaneli.Instance != null)
            {
                ElBittiPaneli.Instance.gecisYapiliyor = false;
                ElBittiPaneli.Instance.ElSayisiniGuncelle();
            }

            if (SkorTablosuButonu.Instance != null)
                SkorTablosuButonu.Instance.VerileriYenile();

            yeniMacIstendi = false;
            Destroy(gameObject);
            instance = null;
        }
    }

    public void AnaMenu()
    {
        if (gecisYapiliyor) return;
        Time.timeScale = 1f;
        PlayerPrefs.DeleteKey(IlkBaslayanPrefsKey);
        PlayerPrefs.Save();

        if (panelKok != null) panelKok.SetActive(false);

        if (Application.CanStreamedLevelBeLoaded(0) && SceneManager.GetActiveScene().buildIndex != 0)
        {
            gecisYapiliyor = true;
            SceneManager.LoadScene(0);
        }
        else DevamEt();
    }
}

public class ElBittiTetikleyici : MonoBehaviour
{
    public ElBittiPaneli panel;
    void OnEnable() { if (panel != null) panel.Yenile(); }
}

public class ButonBuyumeEfekti : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    private RectTransform rt;
    private TMP_Text yazi;
    private Vector3 hedef = Vector3.one;
    private Coroutine cor;

    public void Kur(RectTransform hedefRt, Image img, TMP_Text hedefYazi)
    {
        rt = hedefRt;
        yazi = hedefYazi;
    }

    public void OnPointerEnter(PointerEventData e) { hedef = Vector3.one * 1.06f; Baslat(); }
    public void OnPointerExit(PointerEventData e) { hedef = Vector3.one; Baslat(); }
    public void OnPointerDown(PointerEventData e) { hedef = Vector3.one * 0.86f; Baslat(); }
    public void OnPointerUp(PointerEventData e) { hedef = Vector3.one * 1.14f; Baslat(true); }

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