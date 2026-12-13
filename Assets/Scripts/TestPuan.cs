using UnityEngine;

public class TestPuan : MonoBehaviour
{
    void Start()
    {
        // TEST: Sarı kendi renginde bitti, sen elini açtın ve 70'in var
        int ceza1 = GameRules.CezaHesapla(true, true, 70);
        Debug.Log("Sarı bitti, sen açtın (70 var): " + ceza1 + " ceza (Beklenen 140)");

        // TEST: Sarı bitti, açamadın
        int ceza2 = GameRules.CezaHesapla(true, false, 0);
        Debug.Log("Sarı bitti, sen açamadın: " + ceza2 + " ceza (Beklenen 400)");

        // TEST: Katlama
        Debug.Log("Baraj: " + GameRules.GetAcmaBaraji());
        GameRules.BirisiActi();
        Debug.Log("Biri açtı, yeni baraj: " + GameRules.GetAcmaBaraji());
    }
}