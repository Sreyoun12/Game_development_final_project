using UnityEngine;

/// <summary>
/// Attach to KhmerTempleDoor in Unity Hub.
/// Smoothly opens and closes the heavy double-leaf stone doors (press E or call ToggleDoor())
/// and drives flickering temple torchlight + curling incense smoke particles.
/// </summary>
public class TempleDoorAtmosphere : MonoBehaviour
{
    [Header("Door Hinges")]
    public Transform leftDoorPivot;
    public Transform rightDoorPivot;
    public bool isOpen = false;
    [Range(0f, 120f)] public float openAngle = 94f;
    [Range(0.5f, 8f)] public float swingSpeed = 2.4f;
    public KeyCode toggleKey = KeyCode.E;

    [Header("Lighting & Smoke")]
    public Light torchLight;
    public ParticleSystem incenseSmoke;
    public bool lightingEnabled = true;
    [Range(0f, 2f)] public float flickerStrength = 0.8f;
    [Range(0.5f, 8f)] public float baseLightIntensity = 3.2f;
    [Range(0f, 2f)] public float windStrength = 0.15f;
    public Color warmTorchColor = new Color(1.0f, 0.58f, 0.24f);
    public Color emberTorchColor = new Color(1.0f, 0.36f, 0.10f);

    private float _currentOpen = 0f;
    private Vector3 _baseLightLocalPos;
    private float _seed;

    void Awake()
    {
        _seed = Random.Range(0f, 500f);
        _currentOpen = isOpen ? 1f : 0f;
        if (torchLight != null)
            _baseLightLocalPos = torchLight.transform.localPosition;
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
            ToggleDoor();

        float dt = Time.deltaTime;
        float t = Time.time;

        // Smooth heavy stone door swing around hinge pivots
        float target = isOpen ? 1f : 0f;
        _currentOpen = Mathf.Lerp(_currentOpen, target, 1f - Mathf.Exp(-swingSpeed * dt));

        if (leftDoorPivot != null)
            leftDoorPivot.localRotation = Quaternion.Euler(0f, _currentOpen * openAngle, 0f);
        if (rightDoorPivot != null)
            rightDoorPivot.localRotation = Quaternion.Euler(0f, -_currentOpen * openAngle, 0f);

        float n1 = Mathf.PerlinNoise(_seed, t * 2.9f);
        float n2 = Mathf.PerlinNoise(_seed + 17.3f, t * 7.4f);
        float flicker = 1f + ((n1 - 0.5f) * 0.38f + (n2 - 0.5f) * 0.14f) * flickerStrength;

        if (torchLight != null)
        {
            torchLight.enabled = lightingEnabled;
            torchLight.intensity = baseLightIntensity * flicker;
            torchLight.color = Color.Lerp(emberTorchColor, warmTorchColor, n1);
            torchLight.transform.localPosition = _baseLightLocalPos + new Vector3(
                Mathf.Sin(t * 0.8f) * 0.18f + windStrength * 0.12f,
                (n1 - 0.5f) * 0.08f,
                (n2 - 0.5f) * 0.05f
            );
        }

        if (incenseSmoke != null)
        {
            var vol = incenseSmoke.velocityOverLifetime;
            vol.enabled = true;
            vol.x = new ParticleSystem.MinMaxCurve(windStrength * 0.45f);
        }
    }

    public void ToggleDoor() => isOpen = !isOpen;
    public void OpenDoor() => isOpen = true;
    public void CloseDoor() => isOpen = false;
}
