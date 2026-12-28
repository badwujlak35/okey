using UnityEngine;
using UnityEngine.UI;

public class KatlamaliAyarPanelBaglantisi : MonoBehaviour
{
    [Header("UI Bağlantısı")]
    public Toggle katlamaliToggle;

    [Header("Opsiyonel Mod Yazısı")]
    public TMPro.TMP_Text durumYazisi;

    private bool senkronizeEdiliyor;

    void OnEnable()
    {
        SenkronizeEt();
        if (katlamaliToggle != null)
        {
            katlamaliToggle.onValueChanged.RemoveListener(OnKatlamaliDegisti);
            katlamaliToggle.onValueChanged.AddListener(OnKatlamaliDegisti);
        }
    }

    void OnDisable()
    {
        if (katlamaliToggle != null)
            katlamaliToggle.onValueChanged.RemoveListener(OnKatlamaliDegisti);
    }

    public void SenkronizeEt()
    {
        var kural = KatlamaliAcmaKurali.Instance ?? FindAnyObjectByType<KatlamaliAcmaKurali>(FindObjectsInactive.Include);
        if (kural == null) return;

        kural.AyarModunuYukle();

        senkronizeEdiliyor = true;
        if (katlamaliToggle != null)
            katlamaliToggle.isOn = kural.aktif;
        senkronizeEdiliyor = false;

        DurumMetniniGuncelle(kural.aktif);
    }

    public void OnKatlamaliDegisti(bool katlamaliAktif)
    {
        if (senkronizeEdiliyor) return;

        var kural = KatlamaliAcmaKurali.Instance ?? FindAnyObjectByType<KatlamaliAcmaKurali>(FindObjectsInactive.Include);
        if (kural != null)
            kural.KatlamaliModuAyarla(katlamaliAktif, kaydet: true);
        else
        {
            PlayerPrefs.SetInt("Katlamali", katlamaliAktif ? 1 : 0);
            PlayerPrefs.Save();
        }

        DurumMetniniGuncelle(katlamaliAktif);
    }

    private void DurumMetniniGuncelle(bool katlamaliAktif)
    {
        if (durumYazisi != null)
            durumYazisi.text = katlamaliAktif ? "Katlamalı 101" : "Katlamasız 101";
    }
}