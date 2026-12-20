using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class ButonSusleyici : MonoBehaviour
{
    static Sprite butonSprite;
    static Sprite parlamaSprite;

    readonly Dictionary<string, string> yazilar = new Dictionary<string, string>
    {
        { "Btn_SeriDiz", "SERİ\nDİZ" },
        { "Btn_CiftDiz", "ÇİFT\nDİZ" },
        { "Btn_SeriAc", "SERİ\nAÇ" },
        { "Btn_CiftAc", "ÇİFT\nAÇ" },
        { "Btn_SeriIsle", "SERİ\nİŞLE" },
        { "Btn_CiftIsle", "ÇİFT\nİŞLE" }
    };

    void Start()
    {
        StartCoroutine(BekleVeSusle());
    }

    IEnumerator BekleVeSusle()
    {
        yield return new WaitForEndOfFrame();
        yield return null;
        Canvas.ForceUpdateCanvases();
        GameObject altButonlar = GameObject.Find("AltButonlar");
        if (altButonlar != null)
        {
            RectTransform r = altButonlar.GetComponent<RectTransform>();
            if (r != null) LayoutRebuilder.ForceRebuildLayoutImmediate(r);
        }
        Canvas.ForceUpdateCanvases();
        Susle();

        while (true)
        {
            yield return new WaitForSeconds(0.5f);
            Susle();
        }
    }

    void Susle()
    {
        // EKLENDİ: AltButonlar'ın dikdörtgen arka planını her seferinde kapat
        // Butonlar dışarı taşındıysa bile arka plan kalmasın
        GameObject alt = GameObject.Find("AltButonlar");
        if (alt != null)
        {
            Image altImg = alt.GetComponent<Image>();
            if (altImg != null) altImg.enabled = false;
        }

        var bulunanlar = new List<(Button buton, string yazi, Vector3 merkez)>();
        foreach (var cift in yazilar)
        {
            GameObject obj = GameObject.Find(cift.Key);
            if (obj == null) continue;
            Button buton = obj.GetComponent<Button>();
            if (buton == null) continue;
            if (buton.GetComponent<ButonParlama>() != null) continue;
            RectTransform r = buton.GetComponent<RectTransform>();
            Vector3[] koseler = new Vector3[4];
            r.GetWorldCorners(koseler);
            Vector3 merkez = (koseler[0] + koseler[2]) * 0.5f;
            bulunanlar.Add((buton, cift.Value, merkez));
        }
        if (bulunanlar.Count == 0) return;
        Transform ust = bulunanlar[0].buton.transform.parent;
        Transform yeniUst = ust != null && ust.parent != null ? ust.parent : ust;
        if (ust != null)
        {
            foreach (var grup in ust.GetComponents<LayoutGroup>())
                grup.enabled = false;
            var sigdirici = ust.GetComponent<ContentSizeFitter>();
            if (sigdirici != null) sigdirici.enabled = false;
        }
        foreach (var (buton, yazi, merkez) in bulunanlar)
        {
            TMP_Text tmpYazi = buton.GetComponentInChildren<TMP_Text>(true);
            Text normalYazi = buton.GetComponentInChildren<Text>(true);
            var layout = buton.GetComponent<LayoutElement>();
            if (layout != null) layout.ignoreLayout = true;
            buton.transform.SetParent(yeniUst, true);
            buton.transform.SetAsLastSibling();
            RectTransform rect = buton.GetComponent<RectTransform>();
            RectTransform ustRect = yeniUst.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(130, 130);
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
            if (ustRect != null)
            {
                Vector3 yerel = ustRect.InverseTransformPoint(merkez);
                Vector2 capraz = new Vector2((0.5f - ustRect.pivot.x) * ustRect.rect.width, (0.5f - ustRect.pivot.y) * ustRect.rect.height);
                rect.anchoredPosition = new Vector2(yerel.x, yerel.y) - capraz;
            }
            Image image = buton.targetGraphic as Image;
            if (image == null) image = buton.GetComponent<Image>();
            if (image == null) image = buton.gameObject.AddComponent<Image>();
            foreach (var cocukResim in buton.GetComponentsInChildren<Image>(true))
            {
                if (cocukResim != image) cocukResim.enabled = false;
            }
            image.enabled = true;
            image.sprite = ButonSprite();
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.color = Color.white;
            image.material = null;
            image.alphaHitTestMinimumThreshold = 0.4f;
            RectTransform imageRect = image.GetComponent<RectTransform>();
            if (imageRect != rect)
            {
                imageRect.anchorMin = Vector2.zero;
                imageRect.anchorMax = Vector2.one;
                imageRect.offsetMin = Vector2.zero;
                imageRect.offsetMax = Vector2.zero;
            }
            buton.targetGraphic = image;
            buton.transition = Selectable.Transition.ColorTint;
            Navigation nav = buton.navigation;
            nav.mode = Navigation.Mode.None;
            buton.navigation = nav;
            ColorBlock renkler = buton.colors;
            renkler.normalColor = Color.white;
            renkler.highlightedColor = new Color(1.18f, 1.15f, 1f, 1f);
            renkler.pressedColor = new Color(0.75f, 0.75f, 0.7f, 1f);
            renkler.selectedColor = Color.white;
            renkler.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.8f);
            renkler.fadeDuration = 0.08f;
            buton.colors = renkler;
            GameObject parlama = new GameObject("Parlama");
            parlama.transform.SetParent(buton.transform, false);
            parlama.transform.SetAsFirstSibling();
            Image parlamaImage = parlama.AddComponent<Image>();
            parlamaImage.sprite = ParlamaSprite();
            parlamaImage.raycastTarget = false;
            parlamaImage.color = new Color(1f, 0.85f, 0.35f, 0.85f);
            RectTransform parlamaRect = parlama.GetComponent<RectTransform>();
            parlamaRect.anchorMin = Vector2.zero;
            parlamaRect.anchorMax = Vector2.one;
            parlamaRect.offsetMin = new Vector2(-14, -14);
            parlamaRect.offsetMax = new Vector2(14, 14);
            parlama.SetActive(false);
            if (tmpYazi != null)
            {
                tmpYazi.text = yazi;
                tmpYazi.fontSize = 27;
                tmpYazi.fontStyle = FontStyles.Bold;
                tmpYazi.alignment = TextAlignmentOptions.Center;
                tmpYazi.color = new Color(1f, 0.92f, 0.68f);
                tmpYazi.raycastTarget = false;
                tmpYazi.textWrappingMode = TextWrappingModes.NoWrap;
                tmpYazi.overflowMode = TextOverflowModes.Overflow;
                RectTransform yaziRect = tmpYazi.GetComponent<RectTransform>();
                yaziRect.anchorMin = Vector2.zero;
                yaziRect.anchorMax = Vector2.one;
                yaziRect.offsetMin = Vector2.zero;
                yaziRect.offsetMax = Vector2.zero;
                tmpYazi.transform.SetAsLastSibling();
            }
            else if (normalYazi != null)
            {
                normalYazi.text = yazi;
                normalYazi.fontSize = 27;
                normalYazi.fontStyle = FontStyle.Bold;
                normalYazi.alignment = TextAnchor.MiddleCenter;
                normalYazi.color = new Color(1f, 0.92f, 0.68f);
                normalYazi.raycastTarget = false;
                normalYazi.horizontalOverflow = HorizontalWrapMode.Overflow;
                normalYazi.verticalOverflow = VerticalWrapMode.Overflow;
                RectTransform yaziRect = normalYazi.GetComponent<RectTransform>();
                yaziRect.anchorMin = Vector2.zero;
                yaziRect.anchorMax = Vector2.one;
                yaziRect.offsetMin = Vector2.zero;
                yaziRect.offsetMax = Vector2.zero;
                normalYazi.transform.SetAsLastSibling();
            }
            ButonParlama parlamaScript = buton.gameObject.AddComponent<ButonParlama>();
            parlamaScript.Kur(parlama, tmpYazi, normalYazi, image, ButonSprite());
        }
        // EKLENDİ: Butonlar taşındı, AltButonlar'ın kendisini kapat ki dikdörtgen kalmasın
        if (ust != null)
        {
            Image ustImg = ust.GetComponent<Image>();
            if (ustImg != null) ustImg.enabled = false;
            if (ust.childCount == 0) ust.gameObject.SetActive(false);
        }
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    Sprite ButonSprite()
    {
        if (butonSprite != null) return butonSprite;
        int boyut = 256;
        Texture2D tex = new Texture2D(boyut, boyut);
        Vector2 merkez = new Vector2(boyut / 2f, boyut / 2f);
        float yaricap = boyut / 2f - 2f;
        Color altin = new Color(0.85f, 0.65f, 0.25f);
        Color altinAcik = new Color(1f, 0.88f, 0.5f);
        Color zumrutAcik = new Color(0.05f, 0.45f, 0.32f);
        Color zumrutKoyu = new Color(0.01f, 0.22f, 0.16f);
        for (int x = 0; x < boyut; x++)
            for (int y = 0; y < boyut; y++)
            {
                float mesafe = Vector2.Distance(new Vector2(x, y), merkez);
                float oran = mesafe / yaricap;
                if (oran > 1f) { tex.SetPixel(x, y, Color.clear); continue; }
                Color renk;
                if (oran > 0.94f) renk = Color.Lerp(altin, altinAcik, y / (float)boyut);
                else if (oran > 0.90f) renk = new Color(0.35f, 0.25f, 0.08f);
                else if (oran > 0.875f) renk = altin;
                else
                {
                    renk = Color.Lerp(zumrutAcik, zumrutKoyu, oran);
                    float desen = Mathf.Sin((x + y) * 0.22f) * Mathf.Sin((x - y) * 0.22f);
                    if (desen > 0.82f) renk = Color.Lerp(renk, altin, 0.18f);
                    float parlaklik = Mathf.Clamp01((y - boyut * 0.55f) / (boyut * 0.45f));
                    renk = Color.Lerp(renk, Color.white, parlaklik * 0.13f);
                }
                renk.a = Mathf.Clamp01((1f - oran) * yaricap);
                tex.SetPixel(x, y, renk);
            }
        tex.Apply();
        butonSprite = Sprite.Create(tex, new Rect(0, 0, boyut, boyut), new Vector2(0.5f, 0.5f), 100);
        return butonSprite;
    }

    Sprite ParlamaSprite()
    {
        if (parlamaSprite != null) return parlamaSprite;
        int boyut = 256;
        Texture2D tex = new Texture2D(boyut, boyut);
        Vector2 merkez = new Vector2(boyut / 2f, boyut / 2f);
        float yaricap = boyut / 2f;
        for (int x = 0; x < boyut; x++)
            for (int y = 0; y < boyut; y++)
            {
                float oran = Vector2.Distance(new Vector2(x, y), merkez) / yaricap;
                float alpha = oran < 0.78f ? 0f : Mathf.Clamp01(1f - (oran - 0.78f) / 0.22f);
                tex.SetPixel(x, y, new Color(1, 1, 1, alpha * alpha));
            }
        tex.Apply();
        parlamaSprite = Sprite.Create(tex, new Rect(0, 0, boyut, boyut), new Vector2(0.5f, 0.5f), 100);
        return parlamaSprite;
    }
}

public class ButonParlama : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    GameObject parlama;
    TMP_Text tmpYazi;
    Text normalYazi;
    Image resim;
    Sprite desen;
    RectTransform rect;
    Vector3 normalOlcek;
    Color normalYaziRengi;
    bool ustunde;

    public void Kur(GameObject parlamaObjesi, TMP_Text tmp, Text normal, Image image, Sprite sprite)
    {
        parlama = parlamaObjesi;
        tmpYazi = tmp;
        normalYazi = normal;
        resim = image;
        desen = sprite;
        rect = GetComponent<RectTransform>();
        normalOlcek = transform.localScale;
        normalYaziRengi = tmpYazi != null ? tmpYazi.color : normalYazi != null ? normalYazi.color : Color.white;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        ustunde = true;
        if (parlama != null) parlama.SetActive(true);
        if (tmpYazi != null) tmpYazi.color = Color.white;
        if (normalYazi != null) normalYazi.color = Color.white;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ustunde = false;
        if (parlama != null) parlama.SetActive(false);
        if (tmpYazi != null) tmpYazi.color = normalYaziRengi;
        if (normalYazi != null) normalYazi.color = normalYaziRengi;
    }

    void LateUpdate()
    {
        if (resim != null)
        {
            if (!resim.enabled) resim.enabled = true;
            if (resim.sprite != desen) resim.sprite = desen;
            if (resim.material != null) resim.material = null;
        }
        if (rect != null && rect.sizeDelta != new Vector2(130, 130))
            rect.sizeDelta = new Vector2(130, 130);
        Vector3 hedef = ustunde ? normalOlcek * 1.14f : normalOlcek;
        transform.localScale = Vector3.Lerp(transform.localScale, hedef, Time.deltaTime * 14f);
    }
}