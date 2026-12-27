/// <summary>Karakter yeteneklerinin (TASARIM_V2 bolum 5) savastaki carpanlari.</summary>
public class YetenekEtki
{
    public static readonly YetenekEtki Yok = new YetenekEtki();

    public float yakinHasar = 1, yakinHiz = 1;
    public float okSapma = 1, okHasar = 1, okGerilme = 1;
    public float atHiz = 1, atManevra = 1, hucumHasar = 1;
    public float dayanYen = 1;
    public float canEk, moralEk;

    public static YetenekEtki Kur(int[] y)
    {
        if (y == null || y.Length < 6) return Yok;
        int yakin = y[(int)Yetenek.YakinDovus];
        int ok = y[(int)Yetenek.Okculuk];
        int bin = y[(int)Yetenek.Binicilik];
        int day = y[(int)Yetenek.Dayaniklilik];
        return new YetenekEtki
        {
            yakinHasar = 1 + yakin * .03f,
            yakinHiz = 1 + yakin * .015f,
            okSapma = 1 - ok * .06f,
            okHasar = 1 + ok * .025f,
            okGerilme = 1 + ok * .03f,
            atHiz = 1 + bin * .015f,
            atManevra = 1 + bin * .03f,
            hucumHasar = 1 + bin * .04f,
            dayanYen = 1 + day * .04f,
            canEk = day * 8,
            moralEk = y[(int)Yetenek.Liderlik] * 2
        };
    }
}
