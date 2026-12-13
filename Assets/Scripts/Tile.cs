using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections.Generic;

public class Tile : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public int sayi;
    public int renk;
    public Transform slotParent;

    MasaYoneticisi masa;
    Canvas canvas;
    RectTransform rect;
    CanvasGroup cg;
    TextMeshProUGUI sayiText;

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
        sayi = s; renk = r;
        if (sayiText == null) sayiText = GetComponentInChildren<TextMeshProUGUI>(true);
        if (sayiText == null) return;

        if (s == 0) sayiText.text = "Sahte";
        else sayiText.text = s.ToString();

        Color[] renkler = new Color[4];
        renkler[0] = new Color(0f, 0.4f, 1f);
        renkler[1] = new Color(1f, 0f, 0f);
        renkler[2] = new Color(1f, 0.75f, 0f);
        renkler[3] = new Color(0f, 0f, 0f);

        if (r >= 0 && r < 4) sayiText.color = renkler[r];
        else sayiText.color = Color.magenta;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (rect == null) rect = GetComponent<RectTransform>();
        if (cg == null) cg = GetComponent<CanvasGroup>();
        if (canvas == null) canvas = FindObjectOfType<Canvas>();

        slotParent = transform.parent;

        if (cg != null)
        {
            cg.blocksRaycasts = false;
            cg.alpha = 0.7f;
        }
        if (canvas != null)
        {
            transform.SetParent(canvas.transform, true);
            transform.SetAsLastSibling();
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (rect == null || canvas == null) return;
        rect.anchoredPosition += eventData.delta / canvas.scaleFactor;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (rect == null) rect = GetComponent<RectTransform>();
        if (cg != null)
        {
            cg.blocksRaycasts = true;
            cg.alpha = 1f;
        }

        // 1. ATMA ALANI KONTROLU - Artik sadece kontrol ediyoruz, atma isini AtmaAlani.cs yapiyor
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        foreach (var result in results)
        {
            string name = result.gameObject.name.ToLower();
            if (name.Contains("benim") && name.Contains("atilan"))
            {
                // Atma alanina birakildi, yetkili AtmaAlani.cs
                // Tile olarak biz hicbir sey yapmiyoruz, geri cekmiyoruz
                Debug.Log($"[TILE] Atma alanina birakildi, AtmaAlani karar verecek: {sayi}");
                return;
            }
        }

        // 2. ATMA ALANI DEGILSE BOS SLOT ARA (EL ICINDE DIZME)
        if (masa == null) masa = FindObjectOfType<MasaYoneticisi>();
        if (masa == null || masa.slotlar == null)
        {
            transform.SetParent(slotParent, false);
            if (rect != null) rect.anchoredPosition = Vector2.zero;
            return;
        }

        Transform enYakin = null;
        float enKisa = 500f;

        foreach (var slot in masa.slotlar)
        {
            if (slot == null) continue;
            if (slot.childCount > 0) continue;
            try
            {
                float dist = Vector2.Distance(rect.position, slot.position);
                if (dist < enKisa)
                {
                    enKisa = dist;
                    enYakin = slot;
                }
            }
            catch { continue; }
        }

        if (enYakin != null)
        {
            transform.SetParent(enYakin, false);
            slotParent = enYakin;
        }
        else
        {
            if (slotParent != null)
            {
                try { transform.SetParent(slotParent, false); }
                catch { transform.SetParent(masa.benimAlan, false); }
            }
        }

        if (rect != null)
        {
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = Vector3.one;
            rect.sizeDelta = new Vector2(80, 100);
        }
    }
}