using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using System.Collections.Generic;

public class BotAI : MonoBehaviour
{
    public Transform botAlan;
    public Transform hedefAtmaAlani;
    public float hamleGecikmesi = 0.6f;
    public bool hamleYapiliyor = false;
    AkilliBot akilliBot;

    void Awake()
    {
        if (botAlan == null) botAlan = transform;
        akilliBot = GetComponent<AkilliBot>();
        if (akilliBot == null) akilliBot = gameObject.AddComponent<AkilliBot>();
        OtomatikAlanBul();
    }

    void OtomatikAlanBul()
    {
        var tum = FindObjectsOfType<Transform>();
        Transform benimAtilan = null, karsiAtilan = null, solAtilan = null, sagAtilan = null;
        Transform benimAlan = null, karsiAlan = null, solAlan = null, sagAlan = null;

        foreach (var t in tum)
        {
            string n = t.name.ToLower().Replace("ı", "i").Replace("ş", "s").Replace("ğ", "g").Replace("ç", "c").Replace("ü", "u").Replace("ö", "o");
            if (n.Contains("atilan"))
            {
                if (n.Contains("benim")) benimAtilan = t;
                else if (n.Contains("karsi")) karsiAtilan = t;
                else if (n.Contains("sol")) solAtilan = t;
                else if (n.Contains("sag")) sagAtilan = t;
            }
            else if (n.Contains("alan"))
            {
                if (n.Contains("benim") && !n.Contains("atilan")) benimAlan = t;
                else if (n.Contains("karsi") && !n.Contains("atilan")) karsiAlan = t;
                else if (n.Contains("sol") && !n.Contains("atilan")) solAlan = t;
                else if (n.Contains("sag") && !n.Contains("atilan")) sagAlan = t;
            }
        }

        // Bot Alanını otomatik bul
        string ad = transform.name.ToLower().Replace("ı", "i").Replace("ş", "s").Replace("ğ", "g").Replace("ç", "c").Replace("ü", "u").Replace("ö", "o");
        if (ad.Contains("sag")) botAlan = sagAlan ?? botAlan;
        else if (ad.Contains("karsi")) botAlan = karsiAlan ?? botAlan;
        else if (ad.Contains("sol")) botAlan = solAlan ?? botAlan;
        else if (ad.Contains("benim")) botAlan = benimAlan ?? botAlan;

        // Hedef atma alanı
        if (ad.Contains("karsi")) hedefAtmaAlani = karsiAtilan;
        else if (ad.Contains("sol")) hedefAtmaAlani = solAtilan;
        else if (ad.Contains("sag")) hedefAtmaAlani = sagAtilan;
        else hedefAtmaAlani = karsiAtilan ?? solAtilan ?? sagAtilan;
        if (hedefAtmaAlani == null) hedefAtmaAlani = benimAtilan;

        Debug.Log($"[BOT BULUCU] {transform.name} -> BotAlan: {botAlan?.name}, AtmaAlan: {hedefAtmaAlani?.name}");
    }

    Tile YerdekiSonTasiBul()
    {
        string ad = botAlan != null ? botAlan.name.ToLower() : transform.name.ToLower();
        ad = ad.Replace("ı", "i").Replace("ş", "s").Replace("ğ", "g").Replace("ç", "c").Replace("ü", "u").Replace("ö", "o");
        var tum = FindObjectsOfType<Transform>();
        Transform hedefAtilan = null;

        if (ad.Contains("sag")) hedefAtilan = tum.FirstOrDefault(t => t.name.ToLower().Contains("benim") && t.name.ToLower().Contains("atilan"));
        else if (ad.Contains("karsi")) hedefAtilan = tum.FirstOrDefault(t => t.name.ToLower().Contains("sag") && t.name.ToLower().Contains("atilan"));
        else if (ad.Contains("sol")) hedefAtilan = tum.FirstOrDefault(t => t.name.ToLower().Contains("karsi") && t.name.ToLower().Contains("atilan"));
        else if (ad.Contains("benim")) hedefAtilan = tum.FirstOrDefault(t => t.name.ToLower().Contains("sol") && t.name.ToLower().Contains("atilan"));

        if (hedefAtilan == null || hedefAtilan.childCount == 0) return null;
        return hedefAtilan.GetChild(hedefAtilan.childCount - 1).GetComponent<Tile>();
    }

    public void SiraylaOyna()
    {
        if (!GameRules.oyunBasladi) return;
        if (hamleYapiliyor) return;
        CancelInvoke();
        hamleYapiliyor = true;
        if (akilliBot == null) akilliBot = GetComponent<AkilliBot>();
        OtomatikAlanBul();

        var masa = FindObjectOfType<MasaYoneticisi>();
        var deste = DesteYeri.Instance != null ? DesteYeri.Instance : FindObjectOfType<DesteYeri>();

        List<Tile> botEli = botAlan != null ? botAlan.GetComponentsInChildren<Tile>(true).ToList() : new List<Tile>();
        Tile yerdekiTas = YerdekiSonTasiBul();
        bool isineYaradi = false;

        if (yerdekiTas != null && akilliBot != null && botEli.Count > 0)
        {
            if (akilliBot.YerdekiTasIsimeYararMi(botEli, yerdekiTas))
            {
                // DÜZELTİLDİ: Yerdeki taşı SİL, bot için KAPALI taş oluştur
                int s = yerdekiTas.sayi;
                int r = yerdekiTas.renk;
                Destroy(yerdekiTas.gameObject);
                masa.BotTasiOlustur(botAlan, s, r);
                Debug.Log($"[AKILLI BOT] {botAlan.name} YERDEN ALDI: {s}");
                isineYaradi = true;
            }
        }

        if (!isineYaradi)
        {
            if (deste != null && masa != null && deste.DestedenTasAl(out var cekilen))
            {
                masa.BotTasiOlustur(botAlan, cekilen.Item1, cekilen.Item2);
                Debug.Log($"[BOT] {botAlan.name} ortadan cekti");
            }
        }
        Invoke(nameof(GarantiliAt), 0.4f);
    }

    void GarantiliAt()
    {
        CancelInvoke(nameof(GarantiliAt));
        if (botAlan == null || botAlan.childCount == 0) { SirayiDevret(); return; }
        if (hedefAtmaAlani == null) OtomatikAlanBul();

        Transform atilacak;
        List<Tile> botEli = botAlan.GetComponentsInChildren<Tile>(true).ToList();
        if (akilliBot != null && botEli.Count > 1)
        {
            Tile gereksiz = akilliBot.EnGereksizTasiBul(botEli);
            atilacak = gereksiz != null ? gereksiz.transform : botAlan.GetChild(botAlan.childCount - 1);
        }
        else
        {
            atilacak = botAlan.GetChild(botAlan.childCount - 1);
        }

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

        var kapali = atilacak.GetComponent<OkeyKapali>();
        if (kapali != null) Destroy(kapali);

        var tile = atilacak.GetComponent<Tile>();
        if (tile != null)
        {
            tile.enabled = true;
            tile.atildi = true;
            tile.TasiAyarla(tile.sayi, tile.renk);
        }

        var cg = atilacak.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.blocksRaycasts = true;
            cg.interactable = true;
            cg.alpha = 1f;
        }

        var img = atilacak.GetComponent<Image>();
        if (img != null) { img.enabled = true; img.color = Color.white; img.raycastTarget = true; }
        foreach (var g in atilacak.GetComponentsInChildren<Graphic>(true)) { g.enabled = true; g.gameObject.SetActive(true); }
        var txt = atilacak.GetComponentInChildren<TextMeshProUGUI>(true);
        if (txt != null) { txt.gameObject.SetActive(true); txt.enabled = true; }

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