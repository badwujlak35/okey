using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine.UI;

public class IntroGecis : MonoBehaviour
{
    public Image logoImage;
    public float belirmeSuresi = 1.5f;

    void Start()
    {
        StartCoroutine(BelirerekGec());
    }

    IEnumerator BelirerekGec()
    {
        // Başta görünmez + küçük başla, derinlerden geliyormuş gibi
        logoImage.color = new Color(1, 1, 1, 0);
        logoImage.transform.localScale = new Vector3(0.8f, 0.8f, 1f);

        float gecenSure = 0;
        while (gecenSure < belirmeSuresi)
        {
            gecenSure += Time.deltaTime;
            float oran = gecenSure / belirmeSuresi;
            logoImage.color = new Color(1, 1, 1, oran);
            float scale = 0.8f + (oran * 0.2f);
            logoImage.transform.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }

        yield return new WaitForSeconds(1f);
        SceneManager.LoadScene("Splash");
    }
}