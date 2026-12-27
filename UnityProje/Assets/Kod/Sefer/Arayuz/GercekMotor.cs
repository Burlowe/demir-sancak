using System.Collections.Generic;

/// <summary>Yalniz arayuz testi (-gercek 1) icin: butun islemler gercek motorda yapilir, yalniz sahne degistiren cagrilar deftere yazilir.</summary>
public class GercekMotor : MotorKapi
{
    public readonly List<string> defter = new List<string>();
    public override void SefereGir(SeferDurum d) => defter.Add($"SefereGir {d.kayitAd}");
    public override void SavasaGir(SavasGirdi g) => defter.Add($"SavasaGir {g.tur} {g.sahne} {g.taraf[0].Toplam}-{g.taraf[1].Toplam}");
}
