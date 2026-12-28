using System;
using System.Collections.Generic;

namespace Renkli101Okey.Kurallar
{
    public enum BitisTuru
    {
        Normal,
        OkeyIle,
        CifteIle,
        CifteVeOkeyIle,
        KafaAtma
    }

    [Serializable]
    public class OyuncuElDurumu
    {
        public string OyuncuId;
        public bool EliniActiMi;
        public bool IlkTurTamamlandiMi;
        public int ElindekiTasToplami;

        public OyuncuElDurumu(string oyuncuId)
        {
            OyuncuId = oyuncuId;
            EliniActiMi = false;
            IlkTurTamamlandiMi = false;
            ElindekiTasToplami = 0;
        }
    }

    [Serializable]
    public class OyunModuAyarlari
    {
        public bool KatlamaliAktifMi;
        public bool EsliModMu;
        public int TemelAcilisSayisi = 101;
        public int TemelAcilisCifti = 5;

        public OyunModuAyarlari(bool katlamaliAktifMi = false, bool esliModMu = false)
        {
            KatlamaliAktifMi = katlamaliAktifMi;
            EsliModMu = esliModMu;
        }
    }

    [Serializable]
    public class ElSonucu
    {
        public string BitenOyuncuId;
        public BitisTuru BitisTuru;
        public int BitenOyuncuPuani;
        [System.NonSerialized]
        public Dictionary<string, int> OyuncuCezalari = new Dictionary<string, int>();
    }
}