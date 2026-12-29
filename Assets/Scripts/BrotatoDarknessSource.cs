using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("Relentless Ring/Organic Darkness Source")]
public class BrotatoDarknessSource : MonoBehaviour
{
    internal static readonly List<BrotatoDarknessSource> ActiveSources =
        new List<BrotatoDarknessSource>(64);

    [Header("Iþýk Alaný")]
    [Min(0.2f)]
    public float yaricap = 1.0f;

    [Range(0f, 1f)]
    public float guc = 0.015f;

    [Header("Düzensiz Þekil")]
    [Range(0f, 1f)]
    public float organiklik = 0.25f;

    [Range(0.5f, 2f)]
    public float yayilma = 0.8f;

    [Range(0f, 1f)]
    public float parcaGucu = 0.005f;

    [Header("Iþýk Rengi")]
    public Color isikRengi = new Color(0.38f, 0.41f, 0.47f, 0.015f);

    [SerializeField, HideInInspector]
    private float sekilTohumu;

    internal float SekilTohumu => sekilTohumu;

    private void OnEnable()
    {
        if (sekilTohumu <= 0.001f)
            sekilTohumu = Mathf.Abs(GetInstanceID()) * 0.17317f + 19.37f;

        if (!ActiveSources.Contains(this))
            ActiveSources.Add(this);
    }

    private void OnDisable()
    {
        ActiveSources.Remove(this);
    }

    private void OnDestroy()
    {
        ActiveSources.Remove(this);
    }

    private void OnValidate()
    {
        yaricap = Mathf.Max(0.2f, yaricap);
        guc = Mathf.Clamp01(guc);
        organiklik = Mathf.Clamp01(organiklik);
        yayilma = Mathf.Clamp(yayilma, 0.5f, 2f);
        parcaGucu = Mathf.Clamp01(parcaGucu);
    }
}