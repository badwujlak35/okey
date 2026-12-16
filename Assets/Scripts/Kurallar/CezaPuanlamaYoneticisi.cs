using System;
using System.Collections.Generic;
using UnityEngine;

namespace Renkli101Okey.Kurallar
{
    public class CezaPuanlamaYoneticisi : MonoBehaviour
    {
        private const int AcmamisCezaPuani = 202;
        private const int NormalBitisPuani = -101;
        private const int CifteBitisPuani = -202;
        private const int CifteVeOkeyBitisPuani = -404;

        public ElSonucu EliHesapla(
            OyunModuAyarlari ayarlar,
            string bitenOyuncuId,
            BitisTuru istenenBitisTuru,
            bool bitisOkeyIleMi,
            List<OyuncuElDurumu> oyuncular)
        {
            if (ayarlar == null)
            {
                throw new ArgumentNullException(nameof(ayarlar));
            }

            if (oyuncular == null || oyuncular.Count == 0)
            {
                throw new ArgumentException("En az bir oyuncu durumu gereklidir.", nameof(oyuncular));
            }

            OyuncuElDurumu bitenOyuncu = oyuncular.Find(o => o.OyuncuId == bitenOyuncuId);
            if (bitenOyuncu == null)
            {
                throw new ArgumentException($"Biten oyuncu bulunamadi: {bitenOyuncuId}", nameof(bitenOyuncuId));
            }

            BitisTuru gercekBitisTuru = BitisTurunuNetlestir(
                bitenOyuncu,
                istenenBitisTuru,
                bitisOkeyIleMi);

            int bitenPuani = BitenOyuncuPuaniniHesapla(gercekBitisTuru);
            int cezaCarpani = CezaCarpaniHesapla(ayarlar, gercekBitisTuru, bitisOkeyIleMi);

            var sonuc = new ElSonucu
            {
                BitenOyuncuId = bitenOyuncuId,
                BitisTuru = gercekBitisTuru,
                BitenOyuncuPuani = bitenPuani
            };

            foreach (OyuncuElDurumu oyuncu in oyuncular)
            {
                if (oyuncu.OyuncuId == bitenOyuncuId)
                {
                    continue;
                }

                int hamCeza = OyuncuHamCezasi(oyuncu, gercekBitisTuru);
                sonuc.OyuncuCezalari[oyuncu.OyuncuId] = hamCeza * cezaCarpani;
            }

            return sonuc;
        }

        private BitisTuru BitisTurunuNetlestir(
            OyuncuElDurumu bitenOyuncu,
            BitisTuru istenenBitisTuru,
            bool bitisOkeyIleMi)
        {
            // El hic yere acilmamissa ve ilk tur tamamlanmadan bitiliyorsa kafa atmadir.
            // Ilk tur tamamlandiysa kafa sayilmaz ve normal/okey bitise doner.
            if (!bitenOyuncu.EliniActiMi && !bitenOyuncu.IlkTurTamamlandiMi)
            {
                if (istenenBitisTuru == BitisTuru.KafaAtma || bitisOkeyIleMi)
                {
                    return BitisTuru.KafaAtma;
                }

                return BitisTuru.Normal;
            }

            if (istenenBitisTuru == BitisTuru.KafaAtma)
            {
                return bitisOkeyIleMi ? BitisTuru.OkeyIle : BitisTuru.Normal;
            }

            return istenenBitisTuru;
        }

        private int BitenOyuncuPuaniniHesapla(BitisTuru bitisTuru)
        {
            // Esli modda bitenin eksi puani sabit kalir (-101, -202, -404).
            switch (bitisTuru)
            {
                case BitisTuru.CifteVeOkeyIle:
                    return CifteVeOkeyBitisPuani;
                case BitisTuru.CifteIle:
                case BitisTuru.OkeyIle:
                case BitisTuru.KafaAtma:
                    return CifteBitisPuani;
                case BitisTuru.Normal:
                default:
                    return NormalBitisPuani;
            }
        }

        private int CezaCarpaniHesapla(
            OyunModuAyarlari ayarlar,
            BitisTuru bitisTuru,
            bool bitisOkeyIleMi)
        {
            int carpan = 1;

            if (bitisTuru == BitisTuru.KafaAtma)
            {
                carpan *= 2;
                if (bitisOkeyIleMi)
                {
                    carpan *= 2;
                }
            }
            else if (bitisTuru == BitisTuru.CifteVeOkeyIle)
            {
                carpan *= 4;
            }
            else if (bitisTuru == BitisTuru.CifteIle || bitisTuru == BitisTuru.OkeyIle)
            {
                carpan *= 2;
            }

            if (ayarlar.EsliModMu)
            {
                carpan *= 2;
            }

            return carpan;
        }

        private int OyuncuHamCezasi(OyuncuElDurumu oyuncu, BitisTuru bitisTuru)
        {
            if (bitisTuru == BitisTuru.KafaAtma)
            {
                // Kafa atma disinda hic acmamis oyuncuya 202 baz cezasi uygulanir.
                return oyuncu.EliniActiMi ? Math.Max(0, oyuncu.ElindekiTasToplami) : AcmamisCezaPuani;
            }

            if (!oyuncu.EliniActiMi)
            {
                return AcmamisCezaPuani;
            }

            return Math.Max(0, oyuncu.ElindekiTasToplami);
        }
    }
}