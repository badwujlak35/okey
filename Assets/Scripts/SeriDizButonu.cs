using UnityEngine;
using UnityEngine.UI;

public class SeriDizButonu : MonoBehaviour
{
    MasaYoneticisi masa;
    PerBulucu perBulucu;

    void Start()
    {
        masa = FindObjectOfType<MasaYoneticisi>();
        perBulucu = FindObjectOfType<PerBulucu>();
        GetComponent<Button>().onClick.AddListener(OnClick);
    }

    void OnClick()
    {
        if (masa == null) masa = FindObjectOfType<MasaYoneticisi>();
        if (perBulucu == null) perBulucu = FindObjectOfType<PerBulucu>();
        if (masa == null || perBulucu == null) return;

        var taslar = masa.EldekiTaslariAl();
        var perler = perBulucu.PerleriBul(taslar);
        masa.PerleriDiz(perler);

        // PerKenetleyici silindi
    }
}