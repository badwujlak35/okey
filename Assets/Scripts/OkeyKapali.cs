using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class OkeyKapali : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public bool isKapali = true;
    Image tileImage;
    TextMeshProUGUI sayiText;
    Tile tileScript;
    Canvas canvas;
    RectTransform rect;
    CanvasGroup cg;
    MasaYoneticisi masa;

    void Awake()
    {
        tileImage = GetComponent<Image>();
        sayiText = GetComponentInChildren<TextMeshProUGUI>();
        tileScript = GetComponent<Tile>();
        rect = GetComponent<RectTransform>();
        cg = GetComponent<CanvasGroup>();
        if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
        canvas = FindObjectOfType<Canvas>();
        masa = FindObjectOfType<MasaYoneticisi>();
    }

    void Start()
    {
        KapaliYap();
    }

    void KapaliYap()
    {
        isKapali = true;
        if (sayiText != null) sayiText.gameObject.SetActive(false);
        if (tileImage != null) tileImage.color = new Color(0.15f, 0.4f, 1f); // mavi arka
    }

    void Ac()
    {
        isKapali = false;
        if (sayiText != null) sayiText.gameObject.SetActive(true);
        if (tileImage != null) tileImage.color = Color.white;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.clickCount == 2)
        {
            if (isKapali) Ac();
            else KapaliYap();
        }
    }

    // TERSKEN DE SÜRÜKLENEBİLSİN
    // TERSKEN DE SÜRÜKLENEBİLSİN - KAYMAYI DÜZELTİLDİ
    public void OnBeginDrag(PointerEventData eventData)
    {
        cg.blocksRaycasts = false;
        cg.alpha = 0.7f;
        transform.SetParent(canvas.transform, true);
        transform.SetAsLastSibling();
        // mouse'un tam altına al
        rect.position = eventData.position;
    }

    public void OnDrag(PointerEventData eventData)
    {
        // direkt mouse pozisyonuna git, delta ile değil
        rect.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        cg.blocksRaycasts = true;
        cg.alpha = 1f;

        RectTransform benimAlanRT = masa.benimAlan as RectTransform;
        Transform atilanAlan = GameObject.Find("BenimAtilanAlani")?.transform;
        RectTransform atilanRT = atilanAlan as RectTransform;

        bool atilanAlandaMi = atilanRT != null && RectTransformUtility.RectangleContainsScreenPoint(atilanRT, eventData.position, eventData.pressEventCamera);
        bool benimAlandaMi = RectTransformUtility.RectangleContainsScreenPoint(benimAlanRT, eventData.position, eventData.pressEventCamera);

        // 1. ATILAN ALAN -> AtmaAlani kilitleyecek, biz sadece bırakıyoruz
        if (atilanAlandaMi)
        {
            transform.SetParent(atilanAlan, false);
            tileScript.slotParent = atilanAlan;
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = Vector3.one;
            rect.sizeDelta = new Vector2(80, 100);
            // kilitlemeyi AtmaAlani.cs yapacak
            return;
        }

        // 2. ISTAKA (BENİMALAN) -> SADECE BOŞ SLOT, ARAYA KAYDIRMALI
        if (benimAlandaMi)
        {
            Transform enYakinBos = null;
            float enKisa = 120f;
            foreach (var slot in masa.slotlar)
            {
                if (slot.childCount > 0) continue; // doluysa atla
                float dist = Vector2.Distance(rect.position, slot.position);
                if (dist < enKisa) { enKisa = dist; enYakinBos = slot; }
            }

            if (enYakinBos != null)
            {
                transform.SetParent(enYakinBos, false);
                tileScript.slotParent = enYakinBos;
                rect.anchoredPosition = Vector2.zero;
                rect.localScale = Vector3.one;
                rect.sizeDelta = new Vector2(80, 100);
                return;
            }
        }

        // 3. HER ŞEY DIŞINDAKİ (yeşil alan, taşların üstü, boşluk değil) -> GERİ DÖN
        transform.SetParent(tileScript.slotParent, false);
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one;
        rect.sizeDelta = new Vector2(80, 100);
    }
}