using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class YandanGeriButonuYoneticisi : MonoBehaviour
{
    public static YandanGeriButonuYoneticisi Instance { get; private set; }

    [Header("UI Baglantilari")]
    public Button geriButonu;
    public Transform solAtmaAlani;
    public bool otomatikButonOlustur = true;
    public Vector2 butonOfset = Vector2.zero;

    [Header("Kare Buton ve Yazi Ayarlari")]
    public float kareBoyut = 72f;
    public float yaziBoyutu = 20f;
    public Color yaziRengi = Color.black;
    public Color butonArkaPlanRengi = new Color32(255, 255, 255, 235);

    [Header("Guvenlik")]
    public bool acmaVeyaIslemeYaptiysaGeriAlmayiEngelle = true;

    private Tile takipEdilenYandanTas;
    private bool buTurAcmaVeyaIslemeOldu = false;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        AlanVeButonuHazirla();
        ButonDurumunuGuncelle();
    }

    void Update()
    {
        if (GameRules.Instance != null && !GameRules.Instance.SiraBenimdeMi())
        {
            buTurAcmaVeyaIslemeOldu = false;
            takipEdilenYandanTas = null;
            ButonDurumunuGuncelle();
            return;
        }

        if (YandanAlmaYoneticisi.Instance != null && YandanAlmaYoneticisi.Instance.AktifYandanTasVarMi())
        {
            if (YandanAlmaYoneticisi.Instance.YandanTasKullanildiMi())
                buTurAcmaVeyaIslemeOldu = true;
        }
        else
        {
            takipEdilenYandanTas = null;
            if (GameRules.Instance != null && !GameRules.Instance.oyuncuTasCekti)
                buTurAcmaVeyaIslemeOldu = false;
        }

        ButonDurumunuGuncelle();
    }

    void EskiCakisanButonlariTemizle(Button korunacak)
    {
        if (solAtmaAlani == null) return;

        for (int i = solAtmaAlani.childCount - 1; i >= 0; i--)
        {
            Transform child = solAtmaAlani.GetChild(i);
            if (child == null) continue;
            if (korunacak != null && child.gameObject == korunacak.gameObject) continue;

            if (child.name == "Btn_YandanGeri")
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }
    }

    void YaziStiliniSabitle(TextMeshProUGUI tmp)
    {
        if (tmp == null) return;
        tmp.text = "GERİ";
        tmp.fontSize = yaziBoyutu;
        tmp.enableAutoSizing = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.black;
        tmp.outlineWidth = 0.25f;
        tmp.outlineColor = new Color32(0, 0, 0, 255);
        tmp.raycastTarget = false;
    }

    void KareFormuUygula(Button btn)
    {
        if (btn == null) return;

        if (solAtmaAlani != null && btn.transform.parent != solAtmaAlani)
            btn.transform.SetParent(solAtmaAlani, false);

        RectTransform rt = btn.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = butonOfset;
            rt.sizeDelta = new Vector2(kareBoyut, kareBoyut);
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
        }

        Image img = btn.GetComponent<Image>();
        if (img != null)
        {
            img.color = butonArkaPlanRengi;
            img.raycastTarget = true;
        }

        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.96f, 0.96f, 0.96f, 1f);
        cb.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
        cb.selectedColor = Color.white;
        cb.disabledColor = new Color(1f, 1f, 1f, 0.45f);
        btn.colors = cb;

        TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
        {
            RectTransform tRt = tmp.GetComponent<RectTransform>();
            if (tRt != null)
            {
                tRt.anchorMin = Vector2.zero;
                tRt.anchorMax = Vector2.one;
                tRt.offsetMin = new Vector2(2f, 2f);
                tRt.offsetMax = new Vector2(-2f, -2f);
            }
            YaziStiliniSabitle(tmp);
        }

        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(YandanTasiGeriBirak);
    }

    void AlanVeButonuHazirla()
    {
        if (solAtmaAlani == null)
        {
            if (YandanAlmaYoneticisi.Instance != null && YandanAlmaYoneticisi.Instance.solAtmaAlani != null)
                solAtmaAlani = YandanAlmaYoneticisi.Instance.solAtmaAlani;
            else
            {
                var obj = GameObject.Find("SolAtilanAlani");
                if (obj != null) solAtmaAlani = obj.transform;
            }
        }

        if (geriButonu == null && otomatikButonOlustur && solAtmaAlani != null)
        {
            EskiCakisanButonlariTemizle(null);

            var btnObj = new GameObject("Btn_YandanGeri", typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(solAtmaAlani, false);

            var textObj = new GameObject("Yazi", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObj.transform.SetParent(btnObj.transform, false);

            geriButonu = btnObj.GetComponent<Button>();
            KareFormuUygula(geriButonu);
        }
        else if (geriButonu != null)
        {
            EskiCakisanButonlariTemizle(geriButonu);
            KareFormuUygula(geriButonu);
        }
    }

    public void YandanAlimKaydet(Tile tas)
    {
        takipEdilenYandanTas = tas;
        buTurAcmaVeyaIslemeOldu = false;
        ButonDurumunuGuncelle();
    }

    public void AcmaVeyaIslemeOlduBildir()
    {
        buTurAcmaVeyaIslemeOldu = true;
        ButonDurumunuGuncelle();
    }

    public bool GeriBirakilabilirMi()
    {
        if (YandanAlmaYoneticisi.Instance == null) return false;
        if (!YandanAlmaYoneticisi.Instance.AktifYandanTasVarMi()) return false;
        if (YandanAlmaYoneticisi.Instance.YandanTasKullanildiMi()) return false;
        if (acmaVeyaIslemeYaptiysaGeriAlmayiEngelle && buTurAcmaVeyaIslemeOldu) return false;
        if (GameRules.Instance != null && !GameRules.Instance.SiraBenimdeMi()) return false;
        return true;
    }

    public void YandanTasiGeriBirak()
    {
        if (!GeriBirakilabilirMi()) return;

        if (YandanAlmaYoneticisi.Instance != null)
            YandanAlmaYoneticisi.Instance.YandanTasiEskiYerineDondur();

        if (IslemeYoneticisi.Instance != null)
        {
            IslemeYoneticisi.Instance.seciliOyuncuTasi = null;
            IslemeYoneticisi.Instance.DisaridanIslekYenile();
        }

        takipEdilenYandanTas = null;
        buTurAcmaVeyaIslemeOldu = false;
        ButonDurumunuGuncelle();
    }

    public bool TasinSolAtmaAlaninaGeriBirakilmasiniDene(Tile tas)
    {
        if (tas == null || !GeriBirakilabilirMi()) return false;
        if (takipEdilenYandanTas != null && tas != takipEdilenYandanTas) return false;

        YandanTasiGeriBirak();
        return true;
    }

    void ButonDurumunuGuncelle()
    {
        if (geriButonu == null) return;
        bool aktif = GeriBirakilabilirMi();
        geriButonu.gameObject.SetActive(aktif);
        geriButonu.interactable = aktif;
        if (aktif)
            geriButonu.transform.SetAsLastSibling();
    }
}