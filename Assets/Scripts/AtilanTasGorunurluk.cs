using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AtilanTasGorunurluk : MonoBehaviour
{
    public float kontrolAraligi = 0.2f;
    public Vector2 tasBoyutu = new Vector2(70f, 90f);
    public float tasOlcegi = 0.75f;

    private readonly HashSet<GameObject> islenenTaslar = new HashSet<GameObject>();
    private float zamanSayaci = 0f;

    private readonly string[] alanIsimleri =
    {
        "KarsiAtilanAlanı",
        "KarşıAtılanAlanı",
        "SolAtilanAlanı",
        "SağAtılanAlanı",
        "SagAtılanAlanı",
        "BenimAtilanAlanı"
    };

    void OnEnable()
    {
        zamanSayaci = 0f;
        AlanTaslariniGuncelle();
    }

    void Update()
    {
        zamanSayaci += Time.deltaTime;
        if (zamanSayaci >= kontrolAraligi)
        {
            zamanSayaci = 0f;
            AlanTaslariniGuncelle();
        }
    }

    public void AlanTaslariniGuncelle()
    {
        foreach (string alanAdi in alanIsimleri)
        {
            GameObject alanObj = GameObject.Find(alanAdi);
            if (alanObj == null) continue;

            Transform alanTr = alanObj.transform;
            for (int i = 0; i < alanTr.childCount; i++)
            {
                Transform cocuk = alanTr.GetChild(i);
                if (cocuk == null) continue;

                TasiGorunurYap(cocuk.gameObject);
            }
        }
    }

    void TasiGorunurYap(GameObject tasObj)
    {
        tasObj.SetActive(true);
        tasObj.transform.SetAsLastSibling();

        var rt = tasObj.GetComponent<RectTransform>();
        if (rt != null && !islenenTaslar.Contains(tasObj))
        {
            float offsetX = Random.Range(-14f, 14f);
            float offsetY = Random.Range(-14f, 14f);
            rt.anchoredPosition = new Vector2(offsetX, offsetY);
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one * tasOlcegi;
            rt.sizeDelta = tasBoyutu;
            islenenTaslar.Add(tasObj);
        }

        var cg = tasObj.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.alpha = 1f;
            cg.blocksRaycasts = false;
            cg.interactable = false;
        }

        var tile = tasObj.GetComponent<Tile>();
        if (tile != null)
        {
            tile.TasiAyarla(tile.sayi, tile.renk);
        }

        foreach (Graphic g in tasObj.GetComponentsInChildren<Graphic>(true))
        {
            g.gameObject.SetActive(true);
            g.enabled = true;
            g.raycastTarget = false;

            Color c = g.color;
            if (c.a < 0.85f)
            {
                c.a = 1f;
                g.color = c;
            }
        }

        foreach (TextMeshProUGUI tmp in tasObj.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            tmp.gameObject.SetActive(true);
            tmp.enabled = true;
            tmp.raycastTarget = false;

            Color c = tmp.color;
            if (c.a < 0.85f)
            {
                c.a = 1f;
                tmp.color = c;
            }
        }
    }
}