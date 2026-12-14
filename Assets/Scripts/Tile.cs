using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class Tile : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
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

    void Awake()
    {
        masa = FindObjectOfType<MasaYoneticisi>();
        canvas = FindObjectOfType<Canvas>();
        rect = GetComponent<RectTransform>();
        cg = GetComponent<CanvasGroup>();
        if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
        sayiText = GetComponentInChildren<TextMeshProUGUI>(true);
    }

    public void TasiAyarla(int s, int r)
    {
        // Eğer daha önce Sahte Okey olarak işaretlendiyse veya s == 0 ise Sahte Okey özelliğini koru!
        if (s == 0 || gameObject.name.ToLower().Contains("sahte"))
        {
            sahteOkeyMi = true;
            okeyMi = false;
        }

        sayi = s;
        renk = r;

        // Ön yüzü kesinlikle beyaz/dik olsun (arkası dönük kırmızı kalmasın)
        var img = GetComponent<Image>();
        if (img != null)
        {
            img.enabled = true;
            img.color = Color.white;
        }
        transform.localRotation = Quaternion.identity;

        if (sayiText == null) sayiText = GetComponentInChildren<TextMeshProUGUI>(true);
        if (sayiText != null)
        {
            sayiText.gameObject.SetActive(true);
            sayiText.enabled = true;
            sayiText.text = sahteOkeyMi ? "Sahte" : s.ToString();
            Color[] renkler =
            {
                new Color(0f, 0.4f, 1f),
                new Color(1f, 0f, 0f),
                new Color(1f, 0.75f, 0f),
                Color.black
            };
            if (r >= 0 && r < 4) sayiText.color = renkler[r];
            else if (sahteOkeyMi) sayiText.color = new Color(0.55f, 0.1f, 0.75f);
        }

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

        var img = GetComponent<Image>();
        if (img != null)
        {
            img.enabled = true;
            img.color = Color.white;
        }

        if (sayiText == null) sayiText = GetComponentInChildren<TextMeshProUGUI>(true);
        if (sayiText != null)
        {
            sayiText.gameObject.SetActive(true);
            sayiText.enabled = true;
            sayiText.text = "Sahte";
            Color[] renkler =
            {
                new Color(0f, 0.4f, 1f),
                new Color(1f, 0f, 0f),
                new Color(1f, 0.75f, 0f),
                Color.black
            };
            if (okeyRenk >= 0 && okeyRenk < 4) sayiText.color = renkler[okeyRenk];
        }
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

    public void OnBeginDrag(PointerEventData eventData)
    {
        surukleniyor = false;
        if (masa == null) masa = FindObjectOfType<MasaYoneticisi>();
        if (canvas == null) canvas = FindObjectOfType<Canvas>();
        if (rect == null) rect = GetComponent<RectTransform>();

        if (YandanAlmaEngelliMi())
            return;

        surukleniyor = true;
        slotParent = transform.parent;
        transform.SetParent(canvas.transform, true);
        transform.SetAsLastSibling();

        if (cg != null)
        {
            cg.blocksRaycasts = false;
            cg.alpha = 0.75f;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!surukleniyor || rect == null || canvas == null) return;
        rect.anchoredPosition += eventData.delta / canvas.scaleFactor;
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

        // 1) YANDAN ALMA
        if (atildi)
        {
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

        // 2) ATMA ALANINA BIRAKMA
        AtmaAlani atmaAlani = AtmaAlaniUzerindeMi(eventData);
        if (atmaAlani != null)
        {
            if (!atmaAlani.TasiBirak(this))
            {
                EskiYerineDon();
            }
            return;
        }

        // 3) ISTAKA ICI HAREKET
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