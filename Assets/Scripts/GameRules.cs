using UnityEngine;

public enum CekmeTuru
{
    Yok,
    Ortadan,
    Yandan
}

public class GameRules : MonoBehaviour
{
    public static GameRules Instance;
    public static bool oyunBasladi = false;
    public Transform[] istaKalar;

    public bool oyuncuTasCekti = false;
    public CekmeTuru sonCekmeTuru = CekmeTuru.Yok;

    private int sira = 0;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        oyunBasladi = false;
        AlanlariOtomatikTamamla();
    }

    void Start()
    {
        sira = 0;
        TurBaslangiciniSifirla();
        AlanlariOtomatikTamamla();
        oyunBasladi = true;
        Debug.Log("Oyun basladi, sira sende! (0)");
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
    public bool SiraBenimdeMi() => oyunBasladi && sira == 0;

    public bool OrtadanCekebilirMi()
    {
        if (!SiraBenimdeMi()) return false;
        if (oyuncuTasCekti || sonCekmeTuru != CekmeTuru.Yok) return false;
        return true;
    }

    public bool YandanAlabilirMi()
    {
        if (!SiraBenimdeMi()) return false;
        if (oyuncuTasCekti || sonCekmeTuru != CekmeTuru.Yok) return false;
        return true;
    }

    public bool TasAtabilirMi()
    {
        return SiraBenimdeMi() && oyuncuTasCekti;
    }

    public void OyuncuOrtadanCekti()
    {
        oyuncuTasCekti = true;
        sonCekmeTuru = CekmeTuru.Ortadan;
    }

    public void OyuncuYandanAldi()
    {
        oyuncuTasCekti = true;
        sonCekmeTuru = CekmeTuru.Yandan;
    }

    // Eski cagrilari kirmamak icin uyumluluk metodu
    public void OyuncuCekti()
    {
        if (sonCekmeTuru == CekmeTuru.Yok)
            OyuncuOrtadanCekti();
        else
            oyuncuTasCekti = true;
    }

    public void OyuncuAtti()
    {
        oyuncuTasCekti = false;
        sonCekmeTuru = CekmeTuru.Yok;
    }

    void TurBaslangiciniSifirla()
    {
        oyuncuTasCekti = false;
        sonCekmeTuru = CekmeTuru.Yok;
    }

    public void SiraGecti()
    {
        if (!oyunBasladi) return;

        var botlar = FindObjectsOfType<BotAI>();
        foreach (var b in botlar)
        {
            if (b != null && b.hamleYapiliyor) return;
        }

        if (istaKalar == null || istaKalar.Length == 0)
            AlanlariOtomatikTamamla();

        sira = (sira + 1) % istaKalar.Length;
        Debug.Log("Sira: " + sira + (sira == 0 ? " SENDE" : ""));

        if (sira == 0)
        {
            TurBaslangiciniSifirla();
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