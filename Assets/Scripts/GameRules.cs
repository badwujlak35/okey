using UnityEngine;

public class GameRules : MonoBehaviour
{
    public static GameRules Instance;
    public static bool oyunBasladi = false;
    public Transform[] istaKalar;
    public bool oyuncuTasCekti = false;
    private int sira = 0;

    void Awake()
    {
        Instance = this;
        oyunBasladi = false;
        AlanlariOtomatikTamamla();
    }

    void Start()
    {
        sira = 0;
        oyuncuTasCekti = false;
        AlanlariOtomatikTamamla();
        oyunBasladi = true;
        Debug.Log("Oyun başladı, sıra sende! (0)");
    }

    void AlanlariOtomatikTamamla()
    {
        var masa = FindObjectOfType<MasaYoneticisi>();
        Transform benim = masa != null && masa.benimAlan != null ? masa.benimAlan : GameObject.Find("BenimAlan")?.transform;
        Transform karsi = masa != null && masa.karsiAlan != null ? masa.karsiAlan : GameObject.Find("KarsiAlan")?.transform;
        Transform sol = masa != null && masa.solAlan != null ? masa.solAlan : GameObject.Find("SolAlan")?.transform;
        Transform sag = masa != null && masa.sagAlan != null ? masa.sagAlan : (GameObject.Find("SagAlan") ?? GameObject.Find("SağAlan"))?.transform;
        istaKalar = new Transform[] { benim, sag, karsi, sol };
    }

    public int GetSira() => sira;
    public bool SiraBenimdeMi() => sira == 0;
    public void OyuncuCekti() => oyuncuTasCekti = true;
    public void OyuncuAtti() => oyuncuTasCekti = false;

    public void SiraGecti()
    {
        if (!oyunBasladi) return;

        // Eğer bir bot halen oynuyorsa yeni sıra geçme
        var botlar = FindObjectsOfType<BotAI>();
        foreach (var b in botlar)
        {
            if (b.hamleYapiliyor) return;
        }

        sira = (sira + 1) % istaKalar.Length;
        Debug.Log("Sıra: " + sira + (sira == 0 ? " SENDE" : ""));

        if (sira == 0)
        {
            oyuncuTasCekti = false;
            return;
        }

        if (istaKalar[sira] != null)
        {
            var bot = istaKalar[sira].GetComponent<BotAI>();
            if (bot == null) bot = istaKalar[sira].gameObject.AddComponent<BotAI>();
            bot.botAlan = istaKalar[sira];
            bot.SiraylaOyna();
        }
    }

    public static int CezaHesapla(params object[] args) => 0;
    public static int GetAcmaBaraji() => 101;
    public static bool BirisiActi() => false;
}