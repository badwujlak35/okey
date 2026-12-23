using System.Collections.Generic;
using UnityEngine;

public static class Okey101PuanKurallari
{
    public struct HesapSonucu
    {
        public int[] netPuanlar;
        public string ozet;
    }

    public static bool OyuncuActiMi(int oyuncuIndex)
    {
        if (oyuncuIndex < 0 || oyuncuIndex >= 4 || GameRules.Instance == null)
            return false;

        if (oyuncuIndex == 0 && GameRules.Instance.oyuncuActiMi)
            return true;

        if (GameRules.Instance.masadakiPerler != null)
        {
            for (int i = 0; i < GameRules.Instance.masadakiPerler.Count; i++)
            {
                var grup = GameRules.Instance.masadakiPerler[i];
                if (grup != null && grup.acanOyuncuIndex == oyuncuIndex)
                    return true;
            }
        }

        return false;
    }

    public static bool KimseAcamadiMi()
    {
        for (int i = 0; i < 4; i++)
            if (OyuncuActiMi(i)) return false;
        return true;
    }

    public static HesapSonucu Hesapla(
        BitmeTuru tur,
        int bitenOyuncuIndex,
        bool okeyleBittiMi,
        bool ciftleBittiMi,
        int[] elKalanPuanlari)
    {
        int[] net = new int[4];
        bool[] acti = new bool[4];
        int[] kalan = new int[4];

        for (int i = 0; i < 4; i++)
        {
            acti[i] = OyuncuActiMi(i);
            kalan[i] = (elKalanPuanlari != null && i < elKalanPuanlari.Length)
                ? Mathf.Max(0, elKalanPuanlari[i])
                : 0;
        }

        bool kimseAcamadi = !acti[0] && !acti[1] && !acti[2] && !acti[3];
        bool ozelCiftVeyaOkey = ciftleBittiMi || okeyleBittiMi;

        // 1. Kimse açmadan elden bitme
        if (tur == BitmeTuru.EldenBitme && kimseAcamadi && bitenOyuncuIndex >= 0 && bitenOyuncuIndex < 4)
        {
            int bitenCeza = okeyleBittiMi ? -404 : -202;
            int rakipCeza = okeyleBittiMi ? 808 : 404;

            for (int i = 0; i < 4; i++)
                net[i] = (i == bitenOyuncuIndex) ? bitenCeza : rakipCeza;

            string etiket = okeyleBittiMi ? "Elden + Okey" : "Elden Bitme";
            return new HesapSonucu
            {
                netPuanlar = net,
                ozet = $"Bitiş: {etiket} | Sen: {net[0]:+#;-#;0}"
            };
        }

        // 2. Deste bitmesi (bitme olmadan)
        if (tur == BitmeTuru.DesteBitti || bitenOyuncuIndex < 0 || bitenOyuncuIndex >= 4)
        {
            for (int i = 0; i < 4; i++)
                net[i] = acti[i] ? kalan[i] : 202;

            return new HesapSonucu
            {
                netPuanlar = net,
                ozet = $"Bitiş: Deste Bitti | Sen: {net[0]:+#;-#;0}"
            };
        }

        // 3. Çifte veya okeyle bitme
        if (ozelCiftVeyaOkey)
        {
            for (int i = 0; i < 4; i++)
            {
                if (i == bitenOyuncuIndex)
                    net[i] = -202;
                else
                    net[i] = acti[i] ? kalan[i] * 2 : 404;
            }

            string etiket = okeyleBittiMi ? "Okeyle Bitme" : "Çifte Bitme";
            return new HesapSonucu
            {
                netPuanlar = net,
                ozet = $"Bitiş: {etiket} | Sen: {net[0]:+#;-#;0}"
            };
        }

        // 4. Normal bitme (veya açma varken bitme)
        for (int i = 0; i < 4; i++)
        {
            if (i == bitenOyuncuIndex)
                net[i] = -101;
            else
                net[i] = acti[i] ? kalan[i] : 202;
        }

        return new HesapSonucu
        {
            netPuanlar = net,
            ozet = $"Bitiş: Normal Bitme | Sen: {net[0]:+#;-#;0}"
        };
    }
}