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
        var taslar = masa.EldekiTaslariAl();
        var perler = perBulucu.PerleriBul(taslar);
        masa.PerleriDiz(perler);
    }
}