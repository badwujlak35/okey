using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class IslemeSurukleBirak : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private Tile tile;
    private RectTransform rectTransform;
    private Canvas kokCanvas;
    private CanvasGroup canvasGroup;
    private Transform oncekiParent;
    private int oncekiSiblingIndex;

    void Awake()
    {
        tile = GetComponent<Tile>();
        rectTransform = GetComponent<RectTransform>();
        kokCanvas = GetComponentInParent<Canvas>();
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (tile == null || !tile.enabled) return;
        if (IslemeYoneticisi.Instance != null) IslemeYoneticisi.Instance.TasiSec(tile);
    }

    bool MasadaAcikPerTasiMi()
    {
        if (transform.parent == null) return false;
        if (SeriAcici.Instance != null && SeriAcici.Instance.acilanAlan != null && transform.IsChildOf(SeriAcici.Instance.acilanAlan)) return true;
        if (CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftAlani != null && transform.IsChildOf(CiftAcici.Instance.acilanCiftAlani)) return true;
        if (MasaYoneticisi.Instance != null && MasaYoneticisi.Instance.ortaAlan != null && transform.IsChildOf(MasaYoneticisi.Instance.ortaAlan)) return true;
        if (IslemeYoneticisi.Instance != null && IslemeYoneticisi.Instance.islemeAlani != null && transform.IsChildOf(IslemeYoneticisi.Instance.islemeAlani)) return true;
        if (GameRules.Instance != null && GameRules.Instance.masadakiPerler != null)
        {
            foreach (var g in GameRules.Instance.masadakiPerler)
                if (g != null && g.perTaslari != null && g.perTaslari.Contains(tile)) return true;
        }
        if (tile != null && tile.transform.parent != null)
        {
            string parentName = tile.transform.parent.name.ToLower();
            if (parentName.Contains("acik") || parentName.Contains("per") || parentName.Contains("grup")) return true;
        }
        return false;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (tile == null || !tile.enabled) return;

        if (MasadaAcikPerTasiMi())
        {
            return;
        }

        if (IslemeYoneticisi.Instance != null) IslemeYoneticisi.Instance.TasiSec(tile);
        oncekiParent = tile.slotParent != null ? tile.slotParent : transform.parent;
        oncekiSiblingIndex = transform.GetSiblingIndex();
        if (kokCanvas != null) transform.SetParent(kokCanvas.transform, true);
        transform.SetAsLastSibling();
        canvasGroup.blocksRaycasts = false;

        if (PerAlanBuyutucu.Instance != null)
            PerAlanBuyutucu.Instance.SuruklemeBasladi(tile);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (tile == null || !tile.enabled || rectTransform == null) return;
        if (MasadaAcikPerTasiMi()) return;
        float olcek = kokCanvas != null ? kokCanvas.scaleFactor : 1f;
        rectTransform.anchoredPosition += eventData.delta / olcek;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (tile == null || !tile.enabled) return;
        if (MasadaAcikPerTasiMi())
        {
            if (PerAlanBuyutucu.Instance != null)
                PerAlanBuyutucu.Instance.SuruklemeBitti();
            return;
        }

        canvasGroup.blocksRaycasts = true;
        bool islendi = false;
        if (IslemeYoneticisi.Instance != null)
            islendi = IslemeYoneticisi.Instance.MasayaBirakildigindaIsle(tile, eventData.position, eventData.pressEventCamera);

        if (!islendi)
        {
            Transform geriDonus = oncekiParent != null ? oncekiParent : tile.slotParent;
            if (geriDonus != null)
            {
                transform.SetParent(geriDonus, false);
                transform.SetSiblingIndex(Mathf.Clamp(oncekiSiblingIndex, 0, Mathf.Max(0, geriDonus.childCount - 1)));
                tile.slotParent = geriDonus;
            }
            rectTransform.anchoredPosition = Vector2.zero;
            rectTransform.localScale = Vector3.one;
            var img = GetComponent<Image>();
            if (img != null) img.raycastTarget = true;
        }

        if (PerAlanBuyutucu.Instance != null)
            PerAlanBuyutucu.Instance.SuruklemeBitti();
    }

    void OnDisable()
    {
        if (PerAlanBuyutucu.Instance != null)
            PerAlanBuyutucu.Instance.SuruklemeBitti();
    }
}