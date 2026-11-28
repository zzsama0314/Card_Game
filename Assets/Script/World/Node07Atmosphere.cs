namespace Game.World
{
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Node07Atmosphere : MonoBehaviour
{
    [Header("Animation")]
    public float ringRotationSpeed = 18f;
    public float coreBobHeight = 0.16f;
    public float coreBobSpeed = 1.4f;

    private readonly List<Transform> rings = new List<Transform>();
    private readonly List<Transform> spinners = new List<Transform>();
    private readonly List<Transform> floatingCores = new List<Transform>();
    private readonly List<Transform> memoryFragments = new List<Transform>();
    private Light[] pulsingLights;
    private float[] baseIntensities;
    private Vector3[] baseCorePositions;
    private Vector3[] baseFragmentPositions;

    void Awake()
    {
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child.name.StartsWith("DataRing"))
                rings.Add(child);
            else if (child.name.StartsWith("Spinner"))
                spinners.Add(child);
            else if (child.name.StartsWith("FloatingCore"))
                floatingCores.Add(child);
            else if (child.name.StartsWith("MemoryFragment_") &&
                     !child.name.StartsWith("MemoryFragmentGlow_"))
                memoryFragments.Add(child);
        }

        pulsingLights = GetComponentsInChildren<Light>(true)
            .Where(light => light.type == LightType.Point)
            .ToArray();
        baseIntensities = pulsingLights.Select(light => light.intensity).ToArray();
        baseCorePositions = floatingCores.Select(core => core.localPosition).ToArray();
        baseFragmentPositions = memoryFragments.Select(fragment => fragment.localPosition).ToArray();
    }

    void Update()
    {
        float time = Time.time;
        foreach (Transform ring in rings)
            ring.Rotate(Vector3.up, ringRotationSpeed * Time.deltaTime, Space.Self);

        foreach (Transform spinner in spinners)
            spinner.Rotate(new Vector3(0f, 32f, 14f), Time.deltaTime, Space.Self);

        for (int i = 0; i < floatingCores.Count; i++)
        {
            Vector3 position = baseCorePositions[i];
            position.y += Mathf.Sin(time * coreBobSpeed + i * 1.7f) * coreBobHeight;
            floatingCores[i].localPosition = position;
        }

        for (int i = 0; i < memoryFragments.Count; i++)
        {
            Vector3 position = baseFragmentPositions[i];
            position.y += Mathf.Sin(time * 0.55f + i * 0.9f) * 0.12f;
            memoryFragments[i].localPosition = position;
            memoryFragments[i].Rotate(
                new Vector3(1.8f, 8f, 0.7f) * Time.deltaTime,
                Space.Self);
        }

        for (int i = 0; i < pulsingLights.Length; i++)
        {
            float pulse = 0.86f + Mathf.Sin(time * 2.1f + i * 1.3f) * 0.14f;
            pulsingLights[i].intensity = baseIntensities[i] * pulse;
        }
    }
}
}
