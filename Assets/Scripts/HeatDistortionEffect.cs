using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class HeatDistortionEffect : MonoBehaviour
{
    public static int ActiveCount { get; private set; }

    private ParticleSystem particleSystem;
    private bool registered;

    private void Awake()
    {
        particleSystem = GetComponent<ParticleSystem>();
    }

    private void Update()
    {
        bool isAlive = particleSystem.IsAlive(true);

        if (isAlive && !registered)
        {
            registered = true;
            ActiveCount++;
        }
        else if (!isAlive && registered)
        {
            registered = false;
            ActiveCount = Mathf.Max(0, ActiveCount - 1);
        }
    }

    private void OnDisable()
    {
        if (!registered) return;

        registered = false;
        ActiveCount = Mathf.Max(0, ActiveCount - 1);
    }
}