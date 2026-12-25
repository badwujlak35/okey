using System;
using System.Collections.Generic;
using UnityEngine;

namespace Renkli101.DuzOkey
{
    public enum DuzOkeyBitisTipi
    {
        NormalEl,
        OkeyleBitirme,
        CiftleBitirme,
        CiftVeOkeyleBitirme
    }

    public sealed class DuzOkeyOturumu : MonoBehaviour
    {
        public static DuzOkeyOturumu Aktif { get; private set; }

        [Header("Oturum Ayarlari")]
        [Tooltip("Desteklenen el sayilari: 5, 10, 15, 20")]
        [SerializeField] private int seciliElSayisi = 10;

        [SerializeField] private int baslangicTasSayisi = 15;
        [SerializeField] private bool katlamaAktif = false; // Duz Okey'de her zaman kapali

        [Header("Puan Ayarlari (10'dan Dusen)")]
        [SerializeField] private int tabanPuan = 10;
        [SerializeField] private int normalDususu = 2;
        [SerializeField] private int okeyDususu = 4;
        [SerializeField] private int ciftDususu = 4;
        [SerializeField] private int ciftVeOkeyDususu = 8;

        private readonly int[] gecerliElSayilari = { 5, 10, 15, 20 };
        private readonly Dictionary<int, int> oyuncuPuanlari = new Dictionary<int, int>();

        public int MevcutEl { get; private set; }
        public int SeciliElSayisi => seciliElSayisi;
        public int BaslangicTasSayisi => baslangicTasSayisi;
        public bool KatlamaAktif => katlamaAktif;
        public bool MacBittiMi => MevcutEl >= seciliElSayisi;

        public event Action<int, int> OnElDegisti;
        public event Action<IReadOnlyDictionary<int, int>> OnSkorGuncellendi;
        public event Action<int, IReadOnlyDictionary<int, int>> OnMacBitti;

        private void Awake()
        {
            if (Aktif != null && Aktif != this)
            {
                Destroy(gameObject);
                return;
            }

            Aktif = this;
            katlamaAktif = false;
            ElSayisiniAyarla(seciliElSayisi);
        }

        public void ElSayisiniAyarla(int elSayisi)
        {
            bool gecerli = false;
            for (int i = 0; i < gecerliElSayilari.Length; i++)
            {
                if (gecerliElSayilari[i] == elSayisi)
                {
                    gecerli = true;
                    break;
                }
            }

            seciliElSayisi = gecerli ? elSayisi : 10;
        }

        public void YeniMacBaslat(int oyuncuSayisi, int elSayisi)
        {
            katlamaAktif = false;
            ElSayisiniAyarla(elSayisi);
            MevcutEl = 1;

            oyuncuPuanlari.Clear();
            for (int i = 0; i < oyuncuSayisi; i++)
            {
                oyuncuPuanlari[i] = tabanPuan;
            }

            OnElDegisti?.Invoke(MevcutEl, seciliElSayisi);
            OnSkorGuncellendi?.Invoke(oyuncuPuanlari);
        }

        public void ElSonuPuanla(int kazananOyuncuIndex, DuzOkeyBitisTipi bitisTipi)
        {
            if (oyuncuPuanlari.Count == 0) return;

            int dusus = normalDususu;
            switch (bitisTipi)
            {
                case DuzOkeyBitisTipi.OkeyleBitirme:
                    dusus = okeyDususu;
                    break;
                case DuzOkeyBitisTipi.CiftleBitirme:
                    dusus = ciftDususu;
                    break;
                case DuzOkeyBitisTipi.CiftVeOkeyleBitirme:
                    dusus = ciftVeOkeyDususu;
                    break;
            }

            var anahtarlar = new List<int>(oyuncuPuanlari.Keys);
            for (int i = 0; i < anahtarlar.Count; i++)
            {
                int idx = anahtarlar[i];
                if (idx == kazananOyuncuIndex)
                {
                    oyuncuPuanlari[idx] = Mathf.Max(0, oyuncuPuanlari[idx] - dusus);
                }
            }

            OnSkorGuncellendi?.Invoke(oyuncuPuanlari);

            if (MevcutEl >= seciliElSayisi)
            {
                OnMacBitti?.Invoke(kazananOyuncuIndex, oyuncuPuanlari);
            }
            else
            {
                MevcutEl++;
                OnElDegisti?.Invoke(MevcutEl, seciliElSayisi);
            }
        }
    }
}