using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using PawAI.Core;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;
using NVec3 = System.Numerics.Vector3;

/// <summary>
/// Gắn phụ kiện / kỷ vật THẬT của game lên đầu mèo xem thử: `-head=` là 1 dòng số của PetPreview ("head": true — khung đầu lúc chụp + chỗ đội mũ đo trên da),
/// `-wear=Crown|Bow|Beanie|Scarf`, `-keep=<số WalkKeepsake>`.
/// </summary>
public class HeadWearShot : DispatchProxy
{
    public Transform Head;
    public float Radius;
    public HeadWear Fit;

    protected override object Invoke(MethodInfo m, object[] args)
    {
        switch (m.Name)
        {
            case "get_HeadAnchor": return Head;
            case "get_HeadRadius": return Radius;
            case "get_Wear": return Fit;
        }
        return m.ReturnType.IsValueType && m.ReturnType != typeof(void) ? Activator.CreateInstance(m.ReturnType) : null;
    }

    public static Transform Dress(Transform pet, string[] args)
    {
        string h = args.FirstOrDefault(a => a.StartsWith("-head=")), wear = args.FirstOrDefault(a => a.StartsWith("-wear=")), keep = args.FirstOrDefault(a => a.StartsWith("-keep="));
        if (h == null) return null;
        float[] f = h.Substring(6).Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
        NVec3 V(int i) => new NVec3(f[i], f[i + 1], f[i + 2]);
        var anchor = new GameObject("HeadAnchor").transform;
        anchor.SetParent(pet, false);
        anchor.localPosition = new Vector3(f[0], f[1], f[2]);
        anchor.localRotation = new Quaternion(f[3], f[4], f[5], f[6]);
        IPetAvatar av = Create<IPetAvatar, HeadWearShot>();
        var p = (HeadWearShot)(object)av;
        p.Head = anchor;
        p.Radius = f[7];
        p.Fit = new HeadWear { CrownAt = V(8), CrownUp = V(11), BowAt = V(14), BowUp = V(17), Nose = V(20), Mouth = V(23), Skull = f[26], CrownRing = f[27] };
        if (wear != null) AccessoryView.Attach(av, Enum.Parse<AccessoryKind>(wear.Substring(6)));
        if (keep != null)
        {
            Transform t = PawAI.Walk.View.WalkCritters.Keepsake(int.Parse(keep.Substring(6)), anchor);
            t.localPosition = new Vector3(f[23], f[24], f[25]) * f[7];
            t.localScale = Vector3.one * f[7];
        }
        return anchor;
    }
}
