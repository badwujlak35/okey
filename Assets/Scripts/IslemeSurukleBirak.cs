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
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (tile == null || !tile.enabled) return;
        if (IslemeYoneticisi.Instance != null)
            IslemeYoneticisi.Instance.TasiSec(tile);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (tile == null || !tile.enabled) return;

        if (IslemeYoneticisi.Instance != null)
            IslemeYoneticisi.Instance.TasiSec(tile);

        oncekiParent = tile.slotParent != null ? tile.slotParent : transform.parent;
        oncekiSiblingIndex = transform.GetSiblingIndex();

        if (kokCanvas != null)
            transform.SetParent(kokCanvas.transform, true);

        transform.SetAsLastSibling();
        canvasGroup.blocksRaycasts = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (tile == null || !tile.enabled || rectTransform == null) return;

        float olcek = kokCanvas != null ? kokCanvas.scaleFactor : 1f;
        rectTransform.anchoredPosition += eventData.delta / olcek;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (tile == null || !tile.enabled) return;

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
    }
}