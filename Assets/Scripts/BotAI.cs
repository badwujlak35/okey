using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BotAI : MonoBehaviour
{
    public Transform botAlan;
    public Transform hedefAtmaAlani;
    public float hamleGecikmesi = 0.6f;
    public bool hamleYapiliyor = false; // <-- public oldu, kilit için gerekli

    void Awake()
    {
        if (botAlan == null) botAlan = transform;
        OtomatikAlanBul();
    }

    void OtomatikAlanBul()
    {
        var tum = FindObjectsOfType<Transform>();
        Transform benimAtilan = null, karsiAtilan = null, solAtilan = null, sagAtilan = null;
        foreach (var t in tum)
        {
            string n = t.name.ToLower().Replace("ı", "i").Replace("ş", "s").Replace("ğ", "g").Replace("ç", "c").Replace("ü", "u").Replace("ö", "o");
            if (!n.Contains("atilan")) continue;
            if (n.Contains("benim")) benimAtilan = t;
            else if (n.Contains("karsi")) karsiAtilan = t;
            else if (n.Contains("sol")) solAtilan = t;
            else if (n.Contains("sag")) sagAtilan = t;
        }
        string ad = botAlan.name.ToLower().Replace("ı", "i").Replace("ş", "s").Replace("ğ", "g").Replace("ç", "c").Replace("ü", "u").Replace("ö", "o");
        if (ad.Contains("karsi")) hedefAtmaAlani = karsiAtilan;
        else if (ad.Contains("sol")) hedefAtmaAlani = solAtilan;
        else if (ad.Contains("sag")) hedefAtmaAlani = sagAtilan;
        else hedefAtmaAlani = karsiAtilan ?? solAtilan ?? sagAtilan;
        if (hedefAtmaAlani == null) hedefAtmaAlani = benimAtilan;
    }

    public void SiraylaOyna()
    {
        if (!GameRules.oyunBasladi) return;
        if (hamleYapiliyor) return;
        CancelInvoke();
        hamleYapiliyor = true;

        if (botAlan == null) botAlan = transform;
        OtomatikAlanBul();
        if (hedefAtmaAlani != null) hedefAtmaAlani.gameObject.SetActive(true);

        var deste = DesteYeri.Instance != null ? DesteYeri.Instance : FindObjectOfType<DesteYeri>();
        var masa = FindObjectOfType<MasaYoneticisi>();
        if (deste != null && masa != null && deste.DestedenTasAl(out var cekilen))
        {
            masa.BotTasiOlustur(botAlan, cekilen.Item1, cekilen.Item2);
            Debug.Log($"[BOT] {botAlan.name} cekti");
        }
        Invoke(nameof(GarantiliAt), 0.4f);
    }

    void GarantiliAt()
    {
        CancelInvoke(nameof(GarantiliAt));
        if (botAlan == null || botAlan.childCount == 0) { SirayiDevret(); return; }
        if (hedefAtmaAlani == null) OtomatikAlanBul();

        Transform atilacak = botAlan.GetChild(botAlan.childCount - 1);
        atilacak.SetParent(hedefAtmaAlani, false);
        atilacak.SetAsLastSibling();
        atilacak.gameObject.SetActive(true);

        RectTransform rt = atilacak.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.sizeDelta = new Vector2(70f, 90f);
            rt.anchoredPosition = Vector2.zero;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.localScale = Vector3.one;
        }
        atilacak.rotation = Quaternion.identity;
        atilacak.localScale = Vector3.one;
        foreach (var c in atilacak.GetComponentsInChildren<Transform>(true))
            c.localRotation = Quaternion.identity;

        var kapali = atilacak.GetComponent<OkeyKapali>();
        if (kapali != null) Destroy(kapali);

        var tile = atilacak.GetComponent<Tile>();
        if (tile != null)
        {
            tile.enabled = true;
            tile.TasiAyarla(tile.sayi, tile.renk);
        }

        var img = atilacak.GetComponent<Image>();
        if (img != null)
        {
            img.enabled = true;
            img.color = Color.white;
            img.raycastTarget = false;
        }

        foreach (var g in atilacak.GetComponentsInChildren<Graphic>(true))
        {
            g.enabled = true;
            g.gameObject.SetActive(true);
        }

        var txt = atilacak.GetComponentInChildren<TextMeshProUGUI>(true);
        if (txt != null)
        {
            txt.gameObject.SetActive(true);
            txt.enabled = true;
        }

        Invoke(nameof(SirayiDevret), hamleGecikmesi);
    }

    void SirayiDevret()
    {
        CancelInvoke();
        hamleYapiliyor = false;
        if (GameRules.Instance != null) GameRules.Instance.SiraGecti();
        else FindObjectOfType<GameRules>().SiraGecti();
    }
}