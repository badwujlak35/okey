using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DesteYeri : MonoBehaviour
{
    public static DesteYeri Instance { get; private set; }

    public Transform desteAlan;
    public TMP_FontAsset font;

    private readonly List<Tuple<int, int>> havuz = new List<Tuple<int, int>>();
    private TextMeshProUGUI sayacYazi;
    private MasaYoneticisi masa;
    private bool cekmeKilidi = false;

    void Awake()
    {
        Instance = this;
        if (desteAlan == null) desteAlan = transform;
        masa = FindObjectOfType<MasaYoneticisi>();
    }

    public void DesteyiKur(List<Tuple<int, int>> kalanTaslar)
    {
        cekmeKilidi = false;
        havuz.Clear();
        if (kalanTaslar != null) havuz.AddRange(kalanTaslar);

        if (desteAlan != null)
        {
            foreach (Transform c in desteAlan) Destroy(c.gameObject);

            for (int i = 0; i < havuz.Count; i++)
            {
                var go = new GameObject("DesteTasi", typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(desteAlan, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-4f, 4f), UnityEngine.Random.Range(-4f, 4f));
                rt.sizeDelta = new Vector2(80, 100);
                var img = go.GetComponent<Image>();
                img.color = new Color(0.85f, 0.85f, 0.85f, 1f);
                go.GetComponent<Button>().onClick.AddListener(BenCek);
            }
        }

        SayacHazirlaVeGuncelle();
    }

    public bool DestedenTasAl(out Tuple<int, int> tas)
    {
        tas = null;
        if (havuz.Count == 0)
        {
            SayacHazirlaVeGuncelle();
            EliBitirVeBotlariDurdur();
            return false;
        }

        int son = havuz.Count - 1;
        tas = havuz[son];
        havuz.RemoveAt(son);

        if (desteAlan != null)
        {
            for (int i = desteAlan.childCount - 1; i >= 0; i--)
            {
                if (desteAlan.GetChild(i).name == "DesteTasi")
                {
                    Destroy(desteAlan.GetChild(i).gameObject);
                    break;
                }
            }
        }

        SayacHazirlaVeGuncelle();
        return true;
    }

    public void BenCek()
    {
        if (cekmeKilidi) return;
        if (!GameRules.oyunBasladi) return;

        if (GameRules.Instance == null)
            GameRules.Instance = FindObjectOfType<GameRules>();

        if (GameRules.Instance != null && !GameRules.Instance.SiraBenimdeMi())
        {
            Debug.Log("Sıra sende değil!");
            return;
        }

        if (GameRules.Instance != null && !GameRules.Instance.OrtadanCekebilirMi())
        {
            if (GameRules.Instance.sonCekmeTuru == CekmeTuru.Yandan)
                Debug.Log("Yandan taş aldın, bu tur ortadan çekemezsin! Şimdi 1 taş at.");
            else
                Debug.Log("Bu tur zaten taş çektin! Şimdi 1 taş at.");
            return;
        }

        if (masa == null) masa = FindObjectOfType<MasaYoneticisi>();
        if (masa == null || masa.tilePrefab == null) return;

        Transform bosSlot = null;
        foreach (var s in masa.slotlar)
        {
            if (s != null && s.childCount == 0) { bosSlot = s; break; }
        }

        if (bosSlot == null)
        {
            Debug.Log("Boş slot yok!");
            return;
        }

        cekmeKilidi = true;

        if (!DestedenTasAl(out var cekilen))
        {
            cekmeKilidi = false;
            Debug.Log("Deste bitti!");
            return;
        }

        var obj = Instantiate(masa.tilePrefab, bosSlot, false);
        var r = obj.GetComponent<RectTransform>();
        r.anchoredPosition = Vector2.zero;
        r.localScale = Vector3.one;
        r.sizeDelta = new Vector2(80, 100);

        var tile = obj.GetComponent<Tile>();
        if (tile != null)
        {
            tile.TasiAyarla(cekilen.Item1, cekilen.Item2);
            tile.slotParent = bosSlot;
            tile.atildi = false;
            masa.TasiOkeyKontrolEt(tile);

            if (tile.okeyMi && !tile.sahteOkeyMi)
            {
                tile.tersDonmusMu = true;
                var kapali = obj.GetComponent<OkeyKapali>();
                if (kapali == null) kapali = obj.AddComponent<OkeyKapali>();
                kapali.KapaliYap();
            }
        }

        if (GameRules.Instance != null)
            GameRules.Instance.OyuncuOrtadanCekti();

        Debug.Log($"[OYUNCU] ORTADAN ÇEKTİ: ({cekilen.Item1},{cekilen.Item2}) - Artık yandan ve tekrar ortadan çekemez, sadece atabilir!");
        cekmeKilidi = false;
    }

    void EliBitirVeBotlariDurdur()
    {
        const string sebep = "Ortadaki deste bitti";

        if (GameRules.Instance == null)
            GameRules.Instance = FindObjectOfType<GameRules>();

        if (GameRules.Instance != null)
        {
            GameRules.Instance.EliBitir(sebep);
            return;
        }

        GameRules.oyunBasladi = false;

        var botlar = FindObjectsOfType<BotAI>(true);
        foreach (var bot in botlar)
        {
            if (bot == null) continue;
            bot.CancelInvoke();
            bot.StopAllCoroutines();
            bot.hamleYapiliyor = false;
        }

        if (ElBittiPaneli.Instance != null)
            ElBittiPaneli.Instance.Goster(sebep);
    }

    void SayacHazirlaVeGuncelle()
    {
        if (desteAlan == null) return;

        if (sayacYazi == null)
        {
            var mevcut = desteAlan.Find("KalanSayac");
            if (mevcut != null) sayacYazi = mevcut.GetComponent<TextMeshProUGUI>();
        }

        if (sayacYazi == null)
        {
            var go = new GameObject("KalanSayac", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(desteAlan, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            sayacYazi = go.GetComponent<TextMeshProUGUI>();
            if (font != null) sayacYazi.font = font;
            sayacYazi.alignment = TextAlignmentOptions.Center;
            sayacYazi.verticalAlignment = VerticalAlignmentOptions.Middle;
            sayacYazi.fontSize = 38f;
            sayacYazi.fontStyle = FontStyles.Bold;
            sayacYazi.color = Color.black;
            sayacYazi.raycastTarget = false;
        }

        sayacYazi.text = havuz.Count.ToString();
        sayacYazi.transform.SetAsLastSibling();
    }
}