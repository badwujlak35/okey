using System.Collections.Generic;
using System.Text;
using Renkli101.DuzOkey;
using TMPro;
using UnityEngine;

namespace Renkli101.DuzOkey
{
    public sealed class DuzOkeyPanelBaglayici : MonoBehaviour
    {
        [Header("Baglantilar")]
        [SerializeField] private DuzOkeyOturumu oturum;
        [SerializeField] private GameObject panelKoku;

        [Header("UI Metinleri (Opsiyonel)")]
        [SerializeField] private TMP_Text elMetni;
        [SerializeField] private TMP_Text skorTablosuMetni;
        [SerializeField] private TMP_Text durumMetni;

        private void OnEnable()
        {
            if (oturum == null)
            {
                oturum = DuzOkeyOturumu.Aktif ??
                         FindAnyObjectByType<DuzOkeyOturumu>(FindObjectsInactive.Include);
            }

            if (oturum == null) return;

            oturum.OnElDegisti += ElDegisti;
            oturum.OnSkorGuncellendi += SkorGuncellendi;
            oturum.OnMacBitti += MacBitti;

            ElDegisti(oturum.MevcutEl > 0 ? oturum.MevcutEl : 1, oturum.SeciliElSayisi);
        }

        private void OnDisable()
        {
            if (oturum == null) return;

            oturum.OnElDegisti -= ElDegisti;
            oturum.OnSkorGuncellendi -= SkorGuncellendi;
            oturum.OnMacBitti -= MacBitti;
        }

        private void ElDegisti(int mevcutEl, int toplamEl)
        {
            if (elMetni != null)
                elMetni.text = $"El: {mevcutEl}/{toplamEl}";

            if (durumMetni != null)
                durumMetni.text = "Duz Okey Aktif (Katlama Kapali)";
        }

        private void SkorGuncellendi(IReadOnlyDictionary<int, int> puanlar)
        {
            if (skorTablosuMetni == null || puanlar == null) return;

            var sb = new StringBuilder();
            foreach (var kvp in puanlar)
            {
                sb.AppendLine($"Oyuncu {kvp.Key + 1}: {kvp.Value} puan");
            }
            skorTablosuMetni.text = sb.ToString().TrimEnd();
        }

        private void MacBitti(int kazananIndex, IReadOnlyDictionary<int, int> puanlar)
        {
            if (panelKoku != null)
                panelKoku.SetActive(true);

            if (durumMetni != null)
                durumMetni.text = $"Mac Bitti - Kazanan: Oyuncu {kazananIndex + 1}";

            SkorGuncellendi(puanlar);
        }
    }
}