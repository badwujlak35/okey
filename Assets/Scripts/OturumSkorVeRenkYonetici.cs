using System;

public static class OturumSkorVeRenkYonetici
{
    public static int[] ToplamPuanlar { get; } = new int[4];
    public static int[] SonElPuanlari { get; } = new int[4];
    public static int[] OyuncuRenkleri { get; } = { -1, -1, -1, -1 };
    public static int OynananEl { get; set; }
    public static int MacSayaci { get; private set; } = 1;

    public static event Action OnDegisti;

    public static void YeniMacSifirla(bool macSayaciniArtir = false)
    {
        UnityEngine.Debug.Log($"[OturumSifirla] OncekiSkor0={ToplamPuanlar[0]} El={OynananEl}");
        for (int i = 0; i < 4; i++)
        {
            ToplamPuanlar[i] = 0;
            SonElPuanlari[i] = 0;
            OyuncuRenkleri[i] = -1;
        }
        OynananEl = 0;
        if (macSayaciniArtir)
            MacSayaci++;

        OnDegisti?.Invoke();
    }

    public static void ElSonuKaydet(int[] elPuanlari, bool elSayaciniArtir = true)
    {
        if (elPuanlari == null || elPuanlari.Length < 4) return;
        for (int i = 0; i < 4; i++)
        {
            SonElPuanlari[i] = elPuanlari[i];
            ToplamPuanlar[i] += elPuanlari[i];
        }
        if (elSayaciniArtir) OynananEl++;
        OnDegisti?.Invoke();
    }
}