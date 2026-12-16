using System;

namespace Renkli101Okey.Kurallar
{
    public class AcilisKontrolcusu
    {
        private readonly OyunModuAyarlari _ayarlar;
        private int _masadakiEnYuksekSayi;
        private int _masadakiEnYuksekCift;

        public int MasadakiEnYuksekSayi => _masadakiEnYuksekSayi;
        public int MasadakiEnYuksekCift => _masadakiEnYuksekCift;

        public AcilisKontrolcusu(OyunModuAyarlari ayarlar)
        {
            _ayarlar = ayarlar ?? throw new ArgumentNullException(nameof(ayarlar));
            EliSifirla();
        }

        public void EliSifirla()
        {
            _masadakiEnYuksekSayi = 0;
            _masadakiEnYuksekCift = 0;
        }

        public int GerekliMinimumSayiBaraji()
        {
            if (!_ayarlar.KatlamaliAktifMi)
            {
                return _ayarlar.TemelAcilisSayisi;
            }

            if (_masadakiEnYuksekSayi <= 0)
            {
                return _ayarlar.TemelAcilisSayisi;
            }

            return Math.Max(_ayarlar.TemelAcilisSayisi, _masadakiEnYuksekSayi + 1);
        }

        public int GerekliMinimumCiftBaraji()
        {
            if (!_ayarlar.KatlamaliAktifMi)
            {
                return _ayarlar.TemelAcilisCifti;
            }

            if (_masadakiEnYuksekCift <= 0)
            {
                return _ayarlar.TemelAcilisCifti;
            }

            return Math.Max(_ayarlar.TemelAcilisCifti, _masadakiEnYuksekCift + 1);
        }

        public bool SayiAcilisiGecerliMi(int acilanSayi)
        {
            return acilanSayi >= GerekliMinimumSayiBaraji();
        }

        public bool CiftAcilisiGecerliMi(int acilanCiftSayisi)
        {
            return acilanCiftSayisi >= GerekliMinimumCiftBaraji();
        }

        public bool SayiAcilisiKaydet(int acilanSayi)
        {
            if (!SayiAcilisiGecerliMi(acilanSayi))
            {
                return false;
            }

            if (acilanSayi > _masadakiEnYuksekSayi)
            {
                _masadakiEnYuksekSayi = acilanSayi;
            }

            return true;
        }

        public bool CiftAcilisiKaydet(int acilanCiftSayisi)
        {
            if (!CiftAcilisiGecerliMi(acilanCiftSayisi))
            {
                return false;
            }

            if (acilanCiftSayisi > _masadakiEnYuksekCift)
            {
                _masadakiEnYuksekCift = acilanCiftSayisi;
            }

            return true;
        }
    }
}