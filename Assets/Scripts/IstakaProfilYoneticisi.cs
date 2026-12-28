using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;

public class IstakaProfilYoneticisi : MonoBehaviour
{
    public Sprite sametResmi;
    public Sprite ayseResmi;
    public Sprite asminResmi;

    List<Transform> istakalar = new List<Transform>();
    List<Quaternion> istakaRotasyonlari = new List<Quaternion>();
    List<Transform> profiller = new List<Transform>();

    void Start()
    {
        var canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        foreach (Transform cocuk in canvas.transform)
            if (cocuk.name.StartsWith("Profil_")) Destroy(cocuk.gameObject);

        var masa = MasaYoneticisi.Instance;
        Transform ustIstaka = null, sagIstaka = null, solIstaka = null;
        if (masa != null)
        {
            ustIstaka = masa.karsiAlan;
            sagIstaka = masa.sagAlan;
            solIstaka = masa.solAlan;
        }
        if (ustIstaka == null) ustIstaka = GameObject.Find("KarsiAlan")?.transform;
        if (sagIstaka == null) sagIstaka = GameObject.Find("SagAlan")?.transform;
        if (solIstaka == null) solIstaka = GameObject.Find("SolAlan")?.transform;

        istakalar.Clear(); istakaRotasyonlari.Clear(); profiller.Clear();
        foreach (var ist in new[] { ustIstaka, sagIstaka, solIstaka })
        {
            if (ist != null)
            {
                istakalar.Add(ist);
                istakaRotasyonlari.Add(ist.localRotation);
            }
        }

        // SENİN BULDUĞUN KESİN YERLER
        ProfilYap(canvas.transform, ayseResmi, "AYŞE", new Vector2(0, 630));
        ProfilYap(canvas.transform, sametResmi, "SAMET", new Vector2(1200, 100));
        ProfilYap(canvas.transform, asminResmi, "ASMİN", new Vector2(-1200, 100));

        StartCoroutine(IstakalariKilitle());
    }

    IEnumerator IstakalariKilitle()
    {
        while (true)
        {
            yield return null;
            for (int i = 0; i < istakalar.Count; i++)
            {
                if (istakalar[i] == null) continue;
                if (istakalar[i].localScale != Vector3.one)
                    istakalar[i].localScale = Vector3.one;
                if (istakalar[i].localRotation != istakaRotasyonlari[i])
                    istakalar[i].localRotation = istakaRotasyonlari[i];

                var rt = istakalar[i].GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.sizeDelta = new Vector2(260f, 90f);
                    for (int k = 0; k < istakalar[i].childCount; k++)
                    {
                        var tasRt = istakalar[i].GetChild(k).GetComponent<RectTransform>();
                        if (tasRt != null)
                            tasRt.anchoredPosition = new Vector2((k - 10) * 9f, 0f);
                    }
                }
            }
            foreach (var p in profiller)
                if (p != null) p.SetAsLastSibling();
        }
    }

    void ProfilYap(Transform parent, Sprite resim, string isim, Vector2 pos)
    {
        if (resim == null) return;

        var profil = new GameObject("Profil_" + isim, typeof(RectTransform), typeof(Image), typeof(Button));
        profil.transform.SetParent(parent, false);
        profil.transform.SetAsLastSibling();
        profiller.Add(profil.transform);
        var pr = profil.GetComponent<RectTransform>();
        pr.anchorMin = new Vector2(0.5f, 0.5f);
        pr.anchorMax = new Vector2(0.5f, 0.5f);
        pr.pivot = new Vector2(0.5f, 0.5f);
        pr.sizeDelta = new Vector2(85, 110);
        pr.anchoredPosition = pos; // Senin yerin

        // SADECE DÖNÜŞ - YER ELLEMEDİM
        if (isim == "SAMET")
            pr.localRotation = Quaternion.Euler(0, 0, -90);
        else if (isim == "ASMİN")
            pr.localRotation = Quaternion.Euler(0, 0, 90);
        else
            pr.localRotation = Quaternion.identity;

        var img = profil.GetComponent<Image>();
        img.sprite = resim; img.preserveAspect = true;
        img.raycastTarget = true;

        var yaziObj = new GameObject("Isim", typeof(RectTransform), typeof(Text));
        yaziObj.transform.SetParent(profil.transform, false);
        var yr = yaziObj.GetComponent<RectTransform>();
        yr.anchorMin = new Vector2(-0.8f, -0.40f); yr.anchorMax = new Vector2(1.8f, -0.05f);
        yr.offsetMin = Vector2.zero; yr.offsetMax = Vector2.zero;
        if (isim == "SAMET")
            yr.localRotation = Quaternion.Euler(0, 0, 90);
        else if (isim == "ASMİN")
            yr.localRotation = Quaternion.Euler(0, 0, -90);
        var t = yaziObj.GetComponent<Text>();
        t.text = isim; t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 16; t.color = Color.white; t.alignment = TextAnchor.MiddleCenter; t.fontStyle = FontStyle.Bold;

        var trigger = profil.AddComponent<EventTrigger>();
        var giris = new EventTrigger.Entry(); giris.eventID = EventTriggerType.PointerEnter;
        giris.callback.AddListener((d) => { StartCoroutine(Buyut(profil.transform, new Vector3(1.8f, 1.8f, 1f))); });
        trigger.triggers.Add(giris);
        var cikis = new EventTrigger.Entry(); cikis.eventID = EventTriggerType.PointerExit;
        cikis.callback.AddListener((d) => { StartCoroutine(Buyut(profil.transform, Vector3.one)); });
        trigger.triggers.Add(cikis);
    }

    IEnumerator Buyut(Transform t, Vector3 hedef)
    {
        Vector3 baslangic = t.localScale;
        float sure = 0f;
        while (sure < 0.15f)
        {
            sure += Time.deltaTime;
            if (t == null) yield break;
            t.localScale = Vector3.Lerp(baslangic, hedef, sure / 0.15f);
            yield return null;
        }
        if (t != null) t.localScale = hedef;
    }
}