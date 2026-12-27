using UnityEngine;

/// <summary>Haritanin ustunde acilan butun sefer ekranlarinin temeli. Acikken zaman ve harita girdisi durur.</summary>
public abstract class SeferEkran
{
    protected SeferArayuz A;
    protected Pencere p;
    protected RectTransform ic;
    protected float W, H;
    protected static MotorKapi M => MotorKapi.M;

    public abstract string Ad { get; }
    /// <summary>Esc ve muhurle kapanabilir mi (karar gereken anlarda hayir).</summary>
    public virtual bool Kapatilir => true;
    protected virtual Vector2 Boy => new Vector2(1500, 920);
    protected virtual float Karart => .62f;

    public virtual void Ac(SeferArayuz a, Transform kok)
    {
        A = a;
        p = Pencere.Ac(kok, Ad, Boy.x, Boy.y, Kapatilir ? () => A.Kapat() : (System.Action)null, Karart);
        ic = p.ic;
        W = p.W;
        H = p.H;
        Kur();
    }

    protected abstract void Kur();
    /// <summary>Durum degisince icerigi tazeler.</summary>
    public virtual void Yenile() { UI.Temizle(ic); Kur(); }
    public virtual void Adim(float dt) { }
    /// <summary>Esc'ye basilinca: varsayilan kapatir; ic ice sayfasi olan ekran bir adim geri gidebilir.</summary>
    public virtual void EscIle(SeferArayuz a) => a.Kapat();
    public virtual void Kapandi() { p?.Kapat(); }
}
