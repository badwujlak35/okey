using System.Collections.Generic;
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

    readonly List<OkeyKapali> birlikteSuruklenenler = new List<OkeyKapali>();
    readonly Dictionary<OkeyKapali, Vector2> suruklemeOfsetleri = new Dictionary<OkeyKapali, Vector2>();
    readonly Dictionary<OkeyKapali, Transform> oncekiSlotlar = new Dictionary<OkeyKapali, Transform>();

    void Awake()
    {
        tileImage = GetComponent<Image>();
        sayiText = GetComponentInChildren<TextMeshProUGUI>(true);
        tileScript = GetComponent<Tile>();
        rect = GetComponent<RectTransform>();
        cg = GetComponent<CanvasGroup>();
        if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
        canvas = GetComponentInParent<Canvas>() ?? FindObjectOfType<Canvas>();
        masa = MasaYoneticisi.Instance ?? FindObjectOfType<MasaYoneticisi>();
    }

    void Start()
    {
        if (isKapali)
            KapaliYap();
        else
            Ac();
    }

    void LateUpdate()
    {
        if (!isKapali) return;

        if (sayiText != null && sayiText.gameObject.activeSelf)
            sayiText.gameObject.SetActive(false);

        if (tileImage != null)
        {
            Color maviArka = new Color(0.15f, 0.4f, 1f, 1f);
            if (tileImage.color != maviArka)
                tileImage.color = maviArka;
        }
    }

    public void KapaliYap()
    {
        isKapali = true;
        if (tileScript != null) tileScript.tersDonmusMu = true;
        if (sayiText != null) sayiText.gameObject.SetActive(false);
        if (tileImage != null) tileImage.color = new Color(0.15f, 0.4f, 1f, 1f);
    }

    public void Ac()
    {
        isKapali = false;
        if (tileScript != null)
        {
            tileScript.tersDonmusMu = false;
            tileScript.RengiGuncelle();
        }
        else if (sayiText != null)
        {
            sayiText.gameObject.SetActive(true);
        }

        if (tileImage != null && (tileScript == null || !tileScript.sahteOkeyMi))
            tileImage.color = Color.white;
    }

    void SlotaYerlestir(Transform hedefSlot, OkeyKapali hedefKapali = null)
    {
        OkeyKapali kap = hedefKapali != null ? hedefKapali : this;
        RectTransform rt = kap.GetComponent<RectTransform>();
        Tile t = kap.GetComponent<Tile>();

        if (hedefSlot == null || rt == null) return;
        kap.transform.SetParent(hedefSlot, false);
        if (t != null)
        {
            t.slotParent = hedefSlot;
            t.atildi = false;
        }
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        rt.sizeDelta = new Vector2(80, 100);
    }

    void GrubuEskiSlotlarinaDondur()
    {
        foreach (var item in birlikteSuruklenenler)
        {
            if (item == null) continue;
            Tile iTile = item.GetComponent<Tile>();
            Transform geriSlot = oncekiSlotlar.TryGetValue(item, out Transform pSlot) && pSlot != null
                ? pSlot
                : (iTile != null ? iTile.slotParent : null);
            if (geriSlot != null)
                SlotaYerlestir(geriSlot, item);
        }
    }

    OkeyKapali KomsuCiftTasiniBul()
    {
        if (masa == null || masa.slotlar == null || tileScript == null) return null;
        Transform mevcutSlot = tileScript.slotParent != null ? tileScript.slotParent : transform.parent;
        if (mevcutSlot == null) return null;

        int idx = masa.slotlar.IndexOf(mevcutSlot);
        if (idx < 0) return null;

        int[] komsuIndeksler = { idx - 1, idx + 1 };
        foreach (int kIdx in komsuIndeksler)
        {
            if (kIdx < 0 || kIdx >= masa.slotlar.Count) continue;
            Transform kSlot = masa.slotlar[kIdx];
            if (kSlot == null || kSlot.childCount == 0) continue;

            foreach (Transform c in kSlot)
            {
                Tile komsuTile = c.GetComponent<Tile>();
                if (komsuTile == null || komsuTile == tileScript || komsuTile.atildi) continue;

                bool ciftSayilir = (CiftAcici.Instance != null && CiftAcici.Instance.IstakadaCiftSayilirMi(tileScript, komsuTile))
                    || (komsuTile.sayi == tileScript.sayi && komsuTile.renk == tileScript.renk);

                if (ciftSayilir)
                {
                    OkeyKapali kKap = c.GetComponent<OkeyKapali>();
                    if (kKap == null)
                    {
                        kKap = c.gameObject.AddComponent<OkeyKapali>();
                        kKap.Ac();
                    }
                    return kKap;
                }
            }
        }
        return null;
    }

    Transform AltindakiBosSlotuBul(PointerEventData eventData)
    {
        if (EventSystem.current != null && eventData != null)
        {
            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(eventData, results);
            foreach (var r in results)
            {
                if (r.gameObject == null || r.gameObject == gameObject) continue;
                if (r.gameObject.name.StartsWith("Slot_") && r.gameObject.transform.childCount == 0)
                    return r.gameObject.transform;
                var slotParent = r.gameObject.GetComponentInParent<Transform>();
                if (slotParent != null && slotParent.name.StartsWith("Slot_") && slotParent.childCount == 0)
                    return slotParent;
            }
        }

        if (masa != null && masa.slotlar != null && eventData != null)
        {
            foreach (var slot in masa.slotlar)
            {
                if (slot == null || slot.childCount > 0) continue;
                var slotRect = slot as RectTransform;
                if (slotRect != null && RectTransformUtility.RectangleContainsScreenPoint(slotRect, eventData.position, eventData.pressEventCamera))
                    return slot;
            }
        }

        return null;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData != null && eventData.clickCount >= 2)
        {
            if (isKapali) Ac();
            else KapaliYap();
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (cg == null) cg = GetComponent<CanvasGroup>();
        if (rect == null) rect = GetComponent<RectTransform>();
        if (canvas == null) canvas = GetComponentInParent<Canvas>() ?? FindObjectOfType<Canvas>();
        if (masa == null) masa = MasaYoneticisi.Instance ?? FindObjectOfType<MasaYoneticisi>();
        if (tileScript == null) tileScript = GetComponent<Tile>();

        birlikteSuruklenenler.Clear();
        suruklemeOfsetleri.Clear();
        oncekiSlotlar.Clear();

        if (tileScript != null && tileScript.atildi)
        {
            if (tileScript.transform.parent != null &&
                (tileScript.transform.parent.GetComponent<AtmaAlani>() != null ||
                 tileScript.transform.parent.name.ToLower().Contains("atilan")))
            {
                tileScript.ilkKaynakAtmaAlani = tileScript.transform.parent;
            }
        }

        birlikteSuruklenenler.Add(this);
        if (tileScript != null && tileScript.slotParent != null)
            oncekiSlotlar[this] = tileScript.slotParent;

        OkeyKapali komsu = KomsuCiftTasiniBul();
        if (komsu != null && !birlikteSuruklenenler.Contains(komsu))
        {
            birlikteSuruklenenler.Add(komsu);
            Tile kTile = komsu.GetComponent<Tile>();
            if (kTile != null && kTile.slotParent != null)
                oncekiSlotlar[komsu] = kTile.slotParent;
        }

        Vector2 anaPos = rect != null ? (Vector2)rect.position : eventData.position;

        foreach (var item in birlikteSuruklenenler)
        {
            if (item == null) continue;
            var itemRect = item.GetComponent<RectTransform>();
            var itemCg = item.GetComponent<CanvasGroup>();
            if (itemCg == null) itemCg = item.gameObject.AddComponent<CanvasGroup>();

            if (itemRect != null)
                suruklemeOfsetleri[item] = (Vector2)itemRect.position - anaPos;

            itemCg.blocksRaycasts = false;
            itemCg.alpha = 0.7f;
            if (canvas != null) item.transform.SetParent(canvas.transform, true);
            item.transform.SetAsLastSibling();
        }

        if (rect != null) rect.position = eventData.position;
        foreach (var item in birlikteSuruklenenler)
        {
            if (item == null || item == this) continue;
            var itemRect = item.GetComponent<RectTransform>();
            if (itemRect != null && suruklemeOfsetleri.TryGetValue(item, out Vector2 ofset))
                itemRect.position = eventData.position + ofset;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (rect == null) rect = GetComponent<RectTransform>();
        if (rect != null) rect.position = eventData.position;

        foreach (var item in birlikteSuruklenenler)
        {
            if (item == null || item == this) continue;
            var itemRect = item.GetComponent<RectTransform>();
            if (itemRect != null && suruklemeOfsetleri.TryGetValue(item, out Vector2 ofset))
                itemRect.position = eventData.position + ofset;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (cg == null) cg = GetComponent<CanvasGroup>();
        if (rect == null) rect = GetComponent<RectTransform>();
        if (masa == null) masa = MasaYoneticisi.Instance ?? FindObjectOfType<MasaYoneticisi>();
        if (tileScript == null) tileScript = GetComponent<Tile>();

        if (birlikteSuruklenenler.Count == 0)
            birlikteSuruklenenler.Add(this);

        foreach (var item in birlikteSuruklenenler)
        {
            if (item == null) continue;
            var itemCg = item.GetComponent<CanvasGroup>();
            if (itemCg != null)
            {
                itemCg.blocksRaycasts = true;
                itemCg.alpha = 1f;
            }
        }

        if (tileScript != null && tileScript.atildi)
        {
            Transform hedefSlot = null;
            if (masa != null && masa.slotlar != null)
            {
                foreach (var slot in masa.slotlar)
                {
                    if (slot != null && slot.childCount == 0) { hedefSlot = slot; break; }
                }
            }

            if (hedefSlot != null)
            {
                if (YandanAlmaYoneticisi.Instance != null)
                    YandanAlmaYoneticisi.Instance.YandanTasAlindi(tileScript, botMu: false);

                SlotaYerlestir(hedefSlot, this);
                if (GameRules.Instance != null)
                    GameRules.Instance.OyuncuYandanAldi();
                if (masa != null)
                    masa.TasCekildi();

                birlikteSuruklenenler.Clear();
                return;
            }
        }

        if (CiftAcici.Instance != null && tileScript != null &&
            CiftAcici.Instance.ElleCiftIsle(tileScript, eventData.position, eventData.pressEventCamera))
        {
            foreach (var item in birlikteSuruklenenler)
            {
                if (item == null || item == this) continue;
                if (oncekiSlotlar.TryGetValue(item, out Transform pSlot) && pSlot != null && pSlot.childCount == 0)
                    SlotaYerlestir(pSlot, item);
            }
            birlikteSuruklenenler.Clear();
            return;
        }

        Transform atilanAlan = GameObject.Find("BenimAtilanAlani")?.transform;
        RectTransform atilanRT = atilanAlan as RectTransform;
        bool atilanAlandaMi = atilanRT != null && RectTransformUtility.RectangleContainsScreenPoint(atilanRT, eventData.position, eventData.pressEventCamera);

        if (atilanAlandaMi)
        {
            AtmaAlani alanBileseni = atilanAlan.GetComponent<AtmaAlani>();
            if (alanBileseni != null && tileScript != null)
            {
                if (!alanBileseni.TasiBirak(tileScript) && tileScript.slotParent != null)
                {
                    SlotaYerlestir(tileScript.slotParent, this);
                }
            }
            else
            {
                transform.SetParent(atilanAlan, false);
                if (tileScript != null) tileScript.slotParent = atilanAlan;
                if (rect != null)
                {
                    rect.anchoredPosition = Vector2.zero;
                    rect.localScale = Vector3.one;
                    rect.sizeDelta = new Vector2(80, 100);
                }
            }

            foreach (var item in birlikteSuruklenenler)
            {
                if (item == null || item == this) continue;
                if (oncekiSlotlar.TryGetValue(item, out Transform pSlot) && pSlot != null && pSlot.childCount == 0)
                    SlotaYerlestir(pSlot, item);
            }
            birlikteSuruklenenler.Clear();
            return;
        }

        Transform hedefBosSlot = AltindakiBosSlotuBul(eventData);
        if (hedefBosSlot != null)
        {
            SlotaYerlestir(hedefBosSlot, this);

            if (birlikteSuruklenenler.Count > 1 && masa != null && masa.slotlar != null)
            {
                int hedefIdx = masa.slotlar.IndexOf(hedefBosSlot);
                foreach (var item in birlikteSuruklenenler)
                {
                    if (item == null || item == this) continue;
                    Transform yanSlot = null;

                    if (hedefIdx >= 0)
                    {
                        int[] adaylar = { hedefIdx + 1, hedefIdx - 1 };
                        foreach (int aIdx in adaylar)
                        {
                            if (aIdx >= 0 && aIdx < masa.slotlar.Count &&
                                masa.slotlar[aIdx] != null && masa.slotlar[aIdx].childCount == 0)
                            {
                                yanSlot = masa.slotlar[aIdx];
                                break;
                            }
                        }
                    }

                    if (yanSlot == null)
                    {
                        foreach (var s in masa.slotlar)
                        {
                            if (s != null && s != hedefBosSlot && s.childCount == 0)
                            {
                                yanSlot = s;
                                break;
                            }
                        }
                    }

                    if (yanSlot != null)
                        SlotaYerlestir(yanSlot, item);
                    else if (oncekiSlotlar.TryGetValue(item, out Transform pSlot) && pSlot != null)
                        SlotaYerlestir(pSlot, item);
                }
            }

            birlikteSuruklenenler.Clear();
            return;
        }

        GrubuEskiSlotlarinaDondur();
        birlikteSuruklenenler.Clear();
    }
}