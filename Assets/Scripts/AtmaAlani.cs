using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class AtmaAlani : MonoBehaviour, IDropHandler
{
    public void OnDrop(PointerEventData eventData)
    {
        if (eventData.pointerDrag == null) return;

        if (GameRules.Instance == null)
            GameRules.Instance = FindObjectOfType<GameRules>();

        if (GameRules.Instance != null)
        {
            Debug.Log("KONTROL: SiraBenimdeMi=" + GameRules.Instance.SiraBenimdeMi() + " oyuncuTasCekti=" + GameRules.Instance.oyuncuTasCekti + " Alan=" + gameObject.name);

            if (!GameRules.Instance.oyuncuTasCekti)
            {
                Debug.Log("ENGELLENDI! Tas cekmeden atamazsin (101) - SIRA GECMIYOR");

                // --- EKLENEN KISIM: Tasi eski yerine geri yolla ---
                var tile = eventData.pointerDrag.GetComponent<Tile>();
                if (tile != null)
                {
                    if (tile.slotParent != null)
                        eventData.pointerDrag.transform.SetParent(tile.slotParent, false);

                    var rt2 = eventData.pointerDrag.GetComponent<RectTransform>();
                    if (rt2 != null)
                    {
                        rt2.anchoredPosition = Vector2.zero;
                        rt2.localScale = Vector3.one;
                        rt2.sizeDelta = new Vector2(80, 100);
                    }
                }
                return;
            }
        }
        else
        {
            Debug.LogError("GameRules.Instance NULL! O yuzden engellemiyor");
        }

        GameObject tasObj = eventData.pointerDrag;
        tasObj.transform.SetParent(transform, false);

        var rt = tasObj.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchoredPosition = Vector2.zero;
            rt.localScale = Vector3.one * 0.85f;
            rt.sizeDelta = new Vector2(80, 100);
        }

        var cg = tasObj.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.blocksRaycasts = true;
            cg.interactable = true;
        }

        var img = tasObj.GetComponent<Image>();
        if (img != null) img.raycastTarget = true;

        Debug.Log("[ATILDI] " + tasObj.name + " -> " + gameObject.name);

        if (gameObject.name.ToLower().Contains("benim"))
        {
            if (GameRules.Instance == null)
                GameRules.Instance = FindObjectOfType<GameRules>();

            if (GameRules.Instance != null)
            {
                GameRules.Instance.OyuncuAtti();
                GameRules.Instance.SiraGecti();
            }
        }
    }
}