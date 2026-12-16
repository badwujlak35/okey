using System.Collections.Generic;
using UnityEngine;

namespace Renkli101Okey.Kurallar
{
    public class PuanTesti : MonoBehaviour
    {
        [SerializeField] private CezaPuanlamaYoneticisi puanYoneticisi;
        [SerializeField] private bool katlamaliAktifMi = false;
        [SerializeField] private bool esliModMu = false;
        [SerializeField] private string bitenOyuncuId = "Oyuncu1";
        [SerializeField] private BitisTuru bitisTuru = BitisTuru.Normal;
        [SerializeField] private bool bitisOkeyIleMi = false;

        private void Start()
        {
            if (puanYoneticisi == null)
            {
                puanYoneticisi = GetComponent<CezaPuanlamaYoneticisi>();
            }

            if (puanYoneticisi == null)
            {
                Debug.LogError("CezaPuanlamaYoneticisi bulunamadi.");
                return;
            }

            var ayarlar = new OyunModuAyarlari(katlamaliAktifMi, esliModMu);

            var oyuncular = new List<OyuncuElDurumu>
            {
                new OyuncuElDurumu("Oyuncu1") { EliniActiMi = true, IlkTurTamamlandiMi = true, ElindekiTasToplami = 0 },
                new OyuncuElDurumu("Oyuncu2") { EliniActiMi = false, IlkTurTamamlandiMi = false, ElindekiTasToplami = 0 },
                new OyuncuElDurumu("Oyuncu3") { EliniActiMi = true, IlkTurTamamlandiMi = true, ElindekiTasToplami = 24 },
                new OyuncuElDurumu("Oyuncu4") { EliniActiMi = false, IlkTurTamamlandiMi = false, ElindekiTasToplami = 0 }
            };

            ElSonucu sonuc = puanYoneticisi.EliHesapla(
                ayarlar,
                bitenOyuncuId,
                bitisTuru,
                bitisOkeyIleMi,
                oyuncular);

            string kafaEtiketi = sonuc.BitisTuru == BitisTuru.KafaAtma ? " 💥 KAFA ATMA" : string.Empty;
            Debug.Log($"Biten: {sonuc.BitenOyuncuId} | Tur: {sonuc.BitisTuru}{kafaEtiketi} | Puan: {sonuc.BitenOyuncuPuani}");

            foreach (var ceza in sonuc.OyuncuCezalari)
            {
                Debug.Log($"Ceza -> {ceza.Key}: {ceza.Value}");
            }
        }
    }
}