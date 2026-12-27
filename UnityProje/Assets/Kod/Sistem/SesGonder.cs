using UnityEngine;

/// <summary>3B kanalin sesini mekan yankisina gonderir (kanal basina bir tane; ses is parcaciginda calisir).</summary>
public class SesGonder : MonoBehaviour
{
    /// <summary>Kanalin yankiya giden payi: guc, uzaklik ve kume payi carpimi.</summary>
    public volatile float pay;

    void OnAudioFilterRead(float[] veri, int kanal)
    {
        if (SesYanki.Acik && pay > 0) SesYanki.Gonder(veri, kanal, pay);
    }
}
