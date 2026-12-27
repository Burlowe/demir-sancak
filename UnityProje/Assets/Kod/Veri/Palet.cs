using UnityEngine;

/// <summary>Malzeme adindaki renk anahtari -> renk. Sira: a b n s h m l w d g r k x t. Kir ve yipranma golgelendiriciye ayrica gider.</summary>
[System.Serializable]
public struct Palet
{
    public const string Anahtar = "abnshmlwdgrkxt";
    /// <summary>Palet dokusundaki sutunlar: 0-13 renk anahtarlari, 14 (kir, yipranma, -, tohum), 15 at isaretleri.</summary>
    public const int Sutun = 16;
    public Color a, b, n, s, h, k;
    public float kir, yipranma, tohum;
    /// <summary>At isaretleri: x akitma (0-1), y sekiler (bacak biti /15), z benek, w kil koyulugu.</summary>
    public Vector4 isaret;

    public static readonly Color M = new Color(.95f, .95f, .97f), L = new Color(.50f, .34f, .22f), W = new Color(.66f, .49f, .33f);
    public static readonly Color D = new Color(.34f, .30f, .27f), R = new Color(.48f, .15f, .11f), X = Color.white;

    public Color Al(int i)
    {
        switch (i)
        {
            case 0: return a;
            case 1: return b;
            case 2: return n;
            case 3: return s;
            case 4: return h;
            case 5: return M;
            case 6: return L;
            case 7: return W;
            case 8: return D;
            case 10: return R;
            case 11: return k;
            case 14: return new Color(kir, yipranma, 0, tohum);
            case 15: return new Color(isaret.x, isaret.y, isaret.z, isaret.w);
            default: return X;
        }
    }

    static Color Rn(float r, float g, float b) => new Color(r, g, b);
    static readonly Palet[] kr_ = {
        new Palet { a = Rn(.17f, .27f, .50f), b = Rn(.82f, .83f, .85f), n = Rn(.74f, .66f, .52f), s = Rn(.90f, .71f, .58f), h = Rn(.34f, .23f, .15f), k = Rn(.46f, .30f, .20f), kir = .25f, yipranma = .15f },
        new Palet { a = Rn(.55f, .14f, .12f), b = Rn(.87f, .65f, .27f), n = Rn(.70f, .58f, .42f), s = Rn(.83f, .63f, .47f), h = Rn(.14f, .11f, .10f), k = Rn(.46f, .30f, .20f), kir = .30f, yipranma = .15f },
        new Palet { a = Rn(.13f, .33f, .24f), b = Rn(.86f, .87f, .82f), n = Rn(.62f, .58f, .50f), s = Rn(.93f, .75f, .64f), h = Rn(.62f, .43f, .22f), k = Rn(.50f, .40f, .30f), kir = .32f, yipranma = .25f },
        new Palet { a = Rn(.24f, .20f, .18f), b = Rn(.52f, .22f, .16f), n = Rn(.52f, .44f, .33f), s = Rn(.80f, .61f, .47f), h = Rn(.20f, .15f, .12f), k = Rn(.42f, .30f, .22f), kir = .60f, yipranma = .60f } };

    public static Palet Krallik(int kr) => kr_[Mathf.Clamp(kr, 0, kr_.Length - 1)];

    public override int GetHashCode()
    {
        unchecked
        {
            int q = 17;
            for (int i = 0; i < Sutun; i++)
            {
                Color32 c = Al(i);
                q = q * 31 + (c.r | c.g << 8 | c.b << 16 | c.a << 24);
            }
            return q;
        }
    }
}
