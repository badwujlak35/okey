using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class Tile : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public int sayi;
    public int renk;
    public bool okeyMi = false;
    public bool sahteOkeyMi = false;
    public Transform slotParent;
    [HideInInspector] public bool atildi = false;

    [Header("Ayarlar")]
    public float slotYakalamaMesafesi = 140f;
    public Vector2 istakaTasBoyutu = new Vector2(80f, 100f);

    MasaYoneticisi masa;
    Canvas canvas;
    RectTransform rect;
    CanvasGroup cg;
    TextMeshProUGUI sayiText;
    bool surukleniyor = false;

    private Tile beraberSuruklenenEslenigim;
    private Transform eslenikEskiSlot;
    private Vector2 eslenikEskiPozisyon;

    void Awake()
    {
        masa = FindObjectOfType<MasaYoneticisi>();
        canvas = FindObjectOfType<Canvas>();
        rect = GetComponent<RectTransform>();
        cg = GetComponent<CanvasGroup>();
        if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
        sayiText = GetComponentInChildren<TextMeshProUGUI>(true);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (atildi || !enabled) return;

        if (IslemeYoneticisi.Instance != null)
        {
            IslemeYoneticisi.Instance.TasiSec(this);
        }
    }

    // Açılan veya hizalanan taşın rengini mevcut değerlerine göre yeniden uygular
    public void RengiGuncelle()
    {
        TasGorunumunuUygula(renk, sahteOkeyMi ? "Sahte" : sayi.ToString(), sahteOkeyMi);
    }

    // Taşın arka plan rengini (0: Mavi, 1: Kırmızı, 2: Sarı, 3: Siyah) ayarlar, sayıyı sabit/okunaklı tutar
    void TasGorunumunuUygula(int r, string yazi, bool sahteMi)
    {
        var img = GetComponent<Image>();
        Color[] tasZeminRenkleri =
        {
            new Color(0.22f, 0.58f, 1.00f, 1f), // 0 - Mavi
            new Color(0.95f, 0.26f, 0.26f, 1f), // 1 - Kırmızı
            new Color(1.00f, 0.85f, 0.18f, 1f), // 2 - Sarı
            new Color(0.18f, 0.20f, 0.24f, 1f)  // 3 - Siyah (antrasit)
        };

        Color[] sabitSayiRenkleri =
        {
            new Color(0.06f, 0.08f, 0.12f, 1f), // 0 - Mavi taş üstünde koyu sabit sayı
            new Color(0.06f, 0.08f, 0.12f, 1f), // 1 - Kırmızı taş üstünde koyu sabit sayı
            new Color(0.06f, 0.08f, 0.12f, 1f), // 2 - Sarı taş üstünde koyu sabit sayı
            new Color(0.96f, 0.96f, 0.96f, 1f)  // 3 - Siyah taş üstünde okunaklı açık sayı
        };

        if (img != null)
        {
            img.enabled = true;
            if (sahteMi)
                img.color = new Color(0.72f, 0.45f, 0.92f, 1f);
            else if (r >= 0 && r < tasZeminRenkleri.Length)
                img.color = tasZeminRenkleri[r];
            else
                img.color = Color.white;
        }

        transform.localRotation = Quaternion.identity;

        if (sayiText == null) sayiText = GetComponentInChildren<TextMeshProUGUI>(true);
        if (sayiText != null)
        {
            sayiText.gameObject.SetActive(true);
            sayiText.enabled = true;
            sayiText.text = yazi;

            if (sahteMi)
                sayiText.color = Color.white;
            else if (r >= 0 && r < sabitSayiRenkleri.Length)
                sayiText.color = sabitSayiRenkleri[r];
            else
                sayiText.color = new Color(0.06f, 0.08f, 0.12f, 1f);
        }
    }

    public void TasiAyarla(int s, int r)
    {
        if (s == 0 || gameObject.name.ToLower().Contains("sahte"))
        {
            sahteOkeyMi = true;
            okeyMi = false;
        }

        sayi = s;
        renk = r;

        TasGorunumunuUygula(r, sahteOkeyMi ? "Sahte" : s.ToString(), sahteOkeyMi);

        if (!sahteOkeyMi && MasaYoneticisi.Instance != null)
            MasaYoneticisi.Instance.TasiOkeyKontrolEt(this);
    }

    public void OkeyOlarakIsaretle(bool durum)
    {
        if (sahteOkeyMi)
        {
            okeyMi = false;
            return;
        }

        okeyMi = durum;
        if (durum)
        {
            gameObject.name = $"Okey_{renk}_{sayi}";
        }
    }

    public void SahteOkeyDegeriAta(int okeySayi, int okeyRenk)
    {
        sahteOkeyMi = true;
        okeyMi = false;
        gameObject.name = "SahteOkey";
        sayi = okeySayi;
        renk = okeyRenk;

        TasGorunumunuUygula(okeyRenk, "Sahte", true);
    }

    bool YandanAlmaEngelliMi()
    {
        if (!atildi) return false;

        if (transform.parent != null && transform.parent.name.ToLower().Contains("benimatilan"))
            return true;

        if (GameRules.Instance == null)
            GameRules.Instance = FindObjectOfType<GameRules>();

        if (GameRules.Instance != null)
        {
            if (!GameRules.Instance.SiraBenimdeMi())
                return true;

            if (GameRules.Instance.oyuncuTasCekti || GameRules.Instance.sonCekmeTuru != CekmeTuru.Yok)
            {
                if (GameRules.Instance.sonCekmeTuru == CekmeTuru.Ortadan)
                    Debug.Log("Ortadan taş çektin, yandan taş alamazsın!");
                else
                    Debug.Log("Bu tur zaten taş aldın, şimdi taş atmalısın!");
                return true;
            }

            if (!GameRules.Instance.YandanAlabilirMi())
                return true;
        }

        return false;
    }

    Tile EldekiEslenikCiftiBul()
    {
        if (atildi || masa == null) return null;
        List<Tile> eldeki = masa.EldekiTaslariAl();
        if (eldeki == null) return null;

        foreach (var t in eldeki)
        {
            if (t == null || t == this || !t.enabled || t.atildi) continue;
            if (t.sayi == sayi && t.renk == renk)
                return t;
        }
        return null;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        surukleniyor = false;
        beraberSuruklenenEslenigim = null;

        if (masa == null) masa = FindObjectOfType<MasaYoneticisi>();
        if (canvas == null) canvas = FindObjectOfType<Canvas>();
        if (rect == null) rect = GetComponent<RectTransform>();

        if (YandanAlmaEngelliMi())
            return;

        if (IslemeYoneticisi.Instance != null && !atildi)
            IslemeYoneticisi.Instance.TasiSec(this);

        surukleniyor = true;
        slotParent = transform.parent;
        transform.SetParent(canvas.transform, true);
        transform.SetAsLastSibling();

        if (cg != null)
        {
            cg.blocksRaycasts = false;
            cg.alpha = 0.75f;
        }

        Tile eslenik = EldekiEslenikCiftiBul();
        if (eslenik != null)
        {
            RectTransform esRt = eslenik.GetComponent<RectTransform>();
            if (esRt != null)
            {
                beraberSuruklenenEslenigim = eslenik;
                eslenikEskiSlot = eslenik.transform.parent;
                eslenikEskiPozisyon = esRt.anchoredPosition;

                eslenik.transform.SetParent(canvas.transform, true);
                eslenik.transform.SetAsLastSibling();
                esRt.anchoredPosition = rect.anchoredPosition + new Vector2(46f, 0f);

                var esCg = eslenik.GetComponent<CanvasGroup>();
                if (esCg != null)
                {
                    esCg.blocksRaycasts = false;
                    esCg.alpha = 0.75f;
                }
            }
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!surukleniyor || rect == null || canvas == null) return;
        Vector2 delta = eventData.delta / canvas.scaleFactor;
        rect.anchoredPosition += delta;

        if (beraberSuruklenenEslenigim != null)
        {
            RectTransform esRt = beraberSuruklenenEslenigim.GetComponent<RectTransform>();
            if (esRt != null)
                esRt.anchoredPosition += delta;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!surukleniyor) return;
        surukleniyor = false;

        if (rect == null) rect = GetComponent<RectTransform>();
        if (masa == null) masa = FindObjectOfType<MasaYoneticisi>();

        if (cg != null)
        {
            cg.blocksRaycasts = true;
            cg.alpha = 1f;
        }

        if (beraberSuruklenenEslenigim != null)
        {
            var esCg = beraberSuruklenenEslenigim.GetComponent<CanvasGroup>();
            if (esCg != null)
            {
                esCg.blocksRaycasts = true;
                esCg.alpha = 1f;
            }
        }

        if (atildi)
        {
            EslenigiEskiYerineDondur();
            if (YandanAlmaEngelliMi())
            {
                EskiYerineDon();
                return;
            }

            Transform hedefSlot = EnYakinBosSlotuBul();
            if (hedefSlot != null)
            {
                SlotaYerlestir(hedefSlot, istakaTasBoyutu, Vector3.one);
                atildi = false;

                if (GameRules.Instance != null)
                    GameRules.Instance.OyuncuYandanAldi();

                Debug.Log("Yandan taş aldın! Bu tur ortadan çekemezsin.");
            }
            else
            {
                EskiYerineDon();
            }
            return;
        }

        AtmaAlani atmaAlani = AtmaAlaniUzerindeMi(eventData);
        if (atmaAlani != null)
        {
            EslenigiEskiYerineDondur();
            if (!atmaAlani.TasiBirak(this))
            {
                EskiYerineDon();
            }
            return;
        }

        if (IslemeYoneticisi.Instance != null)
        {
            Camera cam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? canvas.worldCamera
                : eventData.pressEventCamera;

            if (IslemeYoneticisi.Instance.MasayaBirakildigindaIsle(this, eventData.position, cam))
            {
                beraberSuruklenenEslenigim = null;
                return;
            }
        }

        EslenigiEskiYerineDondur();

        Transform enYakinSlot = EnYakinSlotuBul();
        if (enYakinSlot != null)
        {
            if (enYakinSlot.childCount == 0)
            {
                SlotaYerlestir(enYakinSlot, istakaTasBoyutu, Vector3.one);
            }
            else if (slotParent != null && slotParent != enYakinSlot)
            {
                Transform digerTas = enYakinSlot.GetChild(0);
                digerTas.SetParent(slotParent, false);
                Tile digerTile = digerTas.GetComponent<Tile>();
                if (digerTile != null) digerTile.slotParent = slotParent;
                RectTransform digerRect = digerTas.GetComponent<RectTransform>();
                if (digerRect != null)
                {
                    digerRect.anchoredPosition = Vector2.zero;
                    digerRect.localScale = Vector3.one;
                }

                SlotaYerlestir(enYakinSlot, istakaTasBoyutu, Vector3.one);
            }
            else
            {
                EskiYerineDon();
            }
        }
        else
        {
            EskiYerineDon();
        }
    }

    void EslenigiEskiYerineDondur()
    {
        if (beraberSuruklenenEslenigim == null) return;

        if (eslenikEskiSlot != null)
        {
            beraberSuruklenenEslenigim.transform.SetParent(eslenikEskiSlot, false);
            beraberSuruklenenEslenigim.slotParent = eslenikEskiSlot;
        }

        RectTransform esRt = beraberSuruklenenEslenigim.GetComponent<RectTransform>();
        if (esRt != null)
        {
            esRt.anchoredPosition = eslenikEskiSlot != null ? Vector2.zero : eslenikEskiPozisyon;
            esRt.localScale = Vector3.one;
            esRt.sizeDelta = istakaTasBoyutu;
        }

        beraberSuruklenenEslenigim = null;
    }

    Transform EnYakinSlotuBul()
    {
        if (masa == null || masa.slotlar == null) return null;

        Camera cam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? canvas.worldCamera
            : null;

        foreach (var slot in masa.slotlar)
        {
            if (slot == null) continue;
            RectTransform slotRt = slot.GetComponent<RectTransform>();
            if (slotRt != null && RectTransformUtility.RectangleContainsScreenPoint(slotRt, rect.position, cam))
            {
                return slot;
            }
        }

        Transform enYakin = null;
        float enKisaMesafe = float.MaxValue;

        foreach (var slot in masa.slotlar)
        {
            if (slot == null) continue;
            float mesafe = Vector2.Distance(rect.position, slot.position);
            if (mesafe < enKisaMesafe)
            {
                enKisaMesafe = mesafe;
                enYakin = slot;
            }
        }

        float maxMesafe = 55f * (canvas != null ? canvas.scaleFactor : 1f);
        if (enKisaMesafe > maxMesafe) return null;

        return enYakin;
    }

    Transform EnYakinBosSlotuBul()
    {
        if (masa == null || masa.slotlar == null) return null;
        foreach (var slot in masa.slotlar)
        {
            if (slot != null && slot.childCount == 0)
                return slot;
        }
        return null;
    }

    AtmaAlani AtmaAlaniUzerindeMi(PointerEventData eventData)
    {
        if (eventData.pointerEnter != null)
        {
            AtmaAlani alan = eventData.pointerEnter.GetComponentInParent<AtmaAlani>();
            if (alan != null) return alan;
        }

        AtmaAlani sahnedekiAlan = FindObjectOfType<AtmaAlani>();
        if (sahnedekiAlan != null)
        {
            RectTransform alanRect = sahnedekiAlan.GetComponent<RectTransform>();
            if (alanRect != null &&
                RectTransformUtility.RectangleContainsScreenPoint(alanRect, eventData.position, eventData.pressEventCamera))
            {
                return sahnedekiAlan;
            }
        }

        return null;
    }

    void SlotaYerlestir(Transform hedefSlot, Vector2 boyut, Vector3 olcek)
    {
        transform.SetParent(hedefSlot, false);
        slotParent = hedefSlot;
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = olcek;
        rect.sizeDelta = boyut;
    }

    void EskiYerineDon()
    {
        if (slotParent != null)
        {
            transform.SetParent(slotParent, false);
        }
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one;
        rect.sizeDelta = istakaTasBoyutu;
    }
}