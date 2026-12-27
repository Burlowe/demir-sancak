using UnityEngine;

/// <summary>Yalniz arayuz testi icin harita gorunumu taklidi: kamera isteklerini deftere yazar.</summary>
public class OrnekGorunum : DunyaGorunum
{
    public override void Odakla(Vector2 p, float yakinlik = -1) => ArayuzTest.I?.Defter.Add($"Odakla {p.x:0} {p.y:0}");
}
