using UnityEngine;

namespace Renkli101.DuzOkey
{
    public sealed class DuzOkeyBaslatici : MonoBehaviour
    {
        [Header("Hedef Izole Katman")]
        [SerializeField] private DuzOkeyOturumu oturum;
        [SerializeField] private GameObject duzOkeyPanelKoku;

        [Header("Opsiyonel Gizlenecek 101 UI Kokleri")]
        [SerializeField] private GameObject[] gizlenecek101Panelleri;

        [Header("Varsayilan Duz Okey Ayarlari")]
        [SerializeField] private int oyuncuSayisi = 4;
        [SerializeField] private int varsayilanElSayisi = 10;

        [Header("Hizli Test (Play Modu)")]
        [SerializeField] private bool playModundaTestBaslat = false;

        private bool testTetiklendi;

        private void OnEnable()
        {
            testTetiklendi = false;
        }

        private void Start()
        {
            if (Application.isPlaying && playModundaTestBaslat && !testTetiklendi)
            {
                testTetiklendi = true;
                DuzOkeyBaslat(varsayilanElSayisi);
            }
        }

        public void DuzOkeyBaslat(int elSayisi)
        {
            if (oturum == null)
            {
                oturum = DuzOkeyOturumu.Aktif ??
                         FindAnyObjectByType<DuzOkeyOturumu>(FindObjectsInactive.Include);
            }

            if (oturum == null)
            {
                Debug.LogWarning("[DuzOkeyBaslatici] DuzOkeyOturumu bulunamadi.");
                return;
            }

            int hedefliEl = GecerliElSayisinaCek(elSayisi);

            // 101 panellerini yok etmeden yalnizca gorunurlugu izole et
            if (gizlenecek101Panelleri != null)
            {
                for (int i = 0; i < gizlenecek101Panelleri.Length; i++)
                {
                    if (gizlenecek101Panelleri[i] != null)
                        gizlenecek101Panelleri[i].SetActive(false);
                }
            }

            if (!oturum.gameObject.activeSelf)
                oturum.gameObject.SetActive(true);

            if (duzOkeyPanelKoku != null)
                duzOkeyPanelKoku.SetActive(true);

            oturum.YeniMacBaslat(oyuncuSayisi, hedefliEl);
            Debug.Log($"[DuzOkeyBaslatici] Duz Okey baslatildi -> Oyuncu={oyuncuSayisi}, El={hedefliEl}");
        }

        private static int GecerliElSayisinaCek(int elSayisi)
        {
            return elSayisi == 5 || elSayisi == 10 || elSayisi == 15 || elSayisi == 20
                ? elSayisi
                : 10;
        }

        [ContextMenu("Baslat / 5 El")]
        public void Baslat5El() => DuzOkeyBaslat(5);
        [ContextMenu("Baslat / Varsayilan El")]
        public void BaslatVarsayilanEl() => DuzOkeyBaslat(varsayilanElSayisi);

        [ContextMenu("Baslat / 10 El")]
        public void Baslat10El() => DuzOkeyBaslat(10);

        [ContextMenu("Baslat / 15 El")]
        public void Baslat15El() => DuzOkeyBaslat(15);

        [ContextMenu("Baslat / 20 El")]
        public void Baslat20El() => DuzOkeyBaslat(20);

        [ContextMenu("Kapat ve 101'e Don")]
        public void DuzOkeyKapatVe101eDon()
        {
            if (duzOkeyPanelKoku != null)
                duzOkeyPanelKoku.SetActive(false);

            if (oturum != null)
                oturum.gameObject.SetActive(false);

            if (gizlenecek101Panelleri != null)
            {
                for (int i = 0; i < gizlenecek101Panelleri.Length; i++)
                {
                    if (gizlenecek101Panelleri[i] != null)
                        gizlenecek101Panelleri[i].SetActive(true);
                }
            }

            Debug.Log("[DuzOkeyBaslatici] 101 gorunumune donuldu.");
        }
    }
}