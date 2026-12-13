using UnityEngine;
using UnityEngine.UI;

public class CiftDizButonu : MonoBehaviour
{
    MasaYoneticisi masa;
    CiftBulucu ciftBulucu;
    void Start()
    {
        masa = FindObjectOfType<MasaYoneticisi>();
        ciftBulucu = FindObjectOfType<CiftBulucu>();
        GetComponent<Button>().onClick.AddListener(OnClick);
    }
    void OnClick()
    {
        var taslar = masa.EldekiTaslariAl();
        var ciftler = ciftBulucu.CiftleriBul(taslar);
        masa.PerleriDiz(ciftler);
    }
}