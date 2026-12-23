using System.Reflection;
using TMPro;
using UnityEngine;

public class PanelModEtiketSaglayici : MonoBehaviour
{
    public static PanelModEtiketSaglayici Instance { get; private set; }

    public struct PanelModBilgisi
    {
        public bool duzOkey;
        public bool renkli;
        public bool katlamali;
        public int katlamaCarpani;
        public string baslik;
        public string rozet;
        public string modKodu;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public bool DuzOkeyAktifMi()
    {
        if (DuzOkeyYoneticisi.Instance != null && DuzOkeyYoneticisi.Instance.DuzOkeyAktifMi())
            return true;

        string kayitliMod = PlayerPrefs.GetString(OyunModuYonetici.PrefKeyMod, "");
        return kayitliMod == OyunModuTipi.DuzOkey.ToString();
    }

    public bool RenkliAktifMi()
    {
        int renkli = PlayerPrefs.GetInt("RenkliTas", PlayerPrefs.GetInt(OyunModuYonetici.PrefKeyRenkli, 0));
        if (renkli == 1) return true;

        var modYon = OyunModuYonetici.Instance;
        if (modYon != null)
        {
            var alan = modYon.GetType().GetField("renkliTas", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (alan != null && alan.FieldType == typeof(bool))
                return (bool)alan.GetValue(modYon);
        }
        return false;
    }

    public bool KatlamaliAktifMi()
    {
        int kat = PlayerPrefs.GetInt("Katlamali", PlayerPrefs.GetInt(OyunModuYonetici.PrefKeyKatlamali, 0));
        if (kat == 1) return true;

        var modYon = OyunModuYonetici.Instance;
        if (modYon != null)
        {
            var alan = modYon.GetType().GetField("katlamali", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (alan != null && alan.FieldType == typeof(bool))
                return (bool)alan.GetValue(modYon);
        }
        return false;
    }

    public int KatlamaCarpaniOku()
    {
        if (!KatlamaliAktifMi())
            return 1;

        int carpan = Mathf.Max(1, PlayerPrefs.GetInt("KatlamaCarpani", 1));

        if (GameRules.Instance != null)
        {
            string[] adayAlanlar = { "katlamaCarpani", "aktifKatlama", "katlamaSayisi", "barajCarpani" };
            foreach (string ad in adayAlanlar)
            {
                var alan = GameRules.Instance.GetType().GetField(ad, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (alan != null && alan.FieldType == typeof(int))
                {
                    int val = (int)alan.GetValue(GameRules.Instance);
                    if (val > carpan) carpan = val;
                }
            }
        }

        return Mathf.Clamp(carpan, 1, 16);
    }

    public PanelModBilgisi BilgiyiHesapla()
    {
        bool duz = DuzOkeyAktifMi();
        bool renkli = RenkliAktifMi();
        bool katlamali = KatlamaliAktifMi();
        int carpan = KatlamaCarpaniOku();

        string renkMetni = renkli ? "RENKLİ" : "RENKSİZ";
        string katMetni = katlamali ? "KATLAMALI" : "KATLAMASIZ";

        PanelModBilgisi bilgi = new PanelModBilgisi
        {
            duzOkey = duz,
            renkli = renkli,
            katlamali = katlamali,
            katlamaCarpani = carpan
        };

        if (duz)
        {
            bilgi.baslik = $"{renkMetni} DÜZ OKEY";
            bilgi.rozet = renkli ? "RD" : "DÜZ";
            bilgi.modKodu = "DÜZ OKEY";
        }
        else
        {
            bilgi.baslik = $"{renkMetni} {katMetni} BANKOLU OKEY 101";
            string r = renkli ? "R" : "";
            string k = katlamali ? (carpan > 1 ? $"K x{carpan}" : "K") : "101";
            bilgi.rozet = r + k;
            bilgi.modKodu = katlamali ? (carpan > 1 ? $"101 x{carpan}" : "101 KAT") : "101";
        }

        return bilgi;
    }

    public void Uygula(TMP_Text baslikYazi, TMP_Text rozetYazi, TMP_Text modYazi)
    {
        PanelModBilgisi b = BilgiyiHesapla();
        if (baslikYazi != null) baslikYazi.text = b.baslik;
        if (rozetYazi != null) rozetYazi.text = b.rozet;
        if (modYazi != null) modYazi.text = b.modKodu;
    }
}