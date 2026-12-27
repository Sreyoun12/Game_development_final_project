using UnityEngine;

namespace ExitIsland.Candles.CopiedAsset
{
/// <summary>
/// Attach to the root CrimsonCandle GameObject in Unity (Built-in, URP, or HDRP).
/// Drives Perlin-noise candle flame flickering, warm dynamic Point Light animation,
/// subsurface wax rim emission pulsing, wind sway, Lit/Extinguish transitions,
/// and curling smoke ParticleSystem emission rates.
/// </summary>
public class CandleFlameController : MonoBehaviour
{
    [Header("Lighting & Flame References")]
    public Light flamePointLight;
    public Transform flameTransform;
    public Renderer candleBodyRenderer;
    public Renderer meltPoolRenderer;
    public Renderer wickEmberRenderer;
    public ParticleSystem smokeParticles;

    [Header("Flame State")]
    public bool isLit = true;
    [Range(0f, 2f)] public float flickerStrength = 1.0f;
    [Range(0f, 2f)] public float windStrength = 0.15f;
    [Range(0.2f, 5f)] public float baseLightIntensity = 1.8f;
    public Color warmFlameColor = new Color(1.0f, 0.56f, 0.18f);
    public Color hotFlameColor = new Color(1.0f, 0.78f, 0.38f);

    [Header("Smoke Settings")]
    public float litSmokeRate = 3.5f;
    public float extinguishedSmokeSurgeRate = 26f;
    public float smokeCooldownSeconds = 7.5f;

    [Header("Emissive Subsurface Wax")]
    public Color waxEmissionColor = new Color(1.0f, 0.32f, 0.08f);
    public float baseBodyEmission = 1.1f;
    public float basePoolEmission = 1.8f;

    private float _noiseSeed;
    private float _currentIntensity = 1f;
    private float _extinguishTimer = 0f;
    private bool _wasLit = true;
    private Vector3 _flameBaseScale;
    private Quaternion _flameBaseRot;
    private Vector3 _lightBaseLocalPos;
    private MaterialPropertyBlock _mpbBody;
    private MaterialPropertyBlock _mpbPool;
    private MaterialPropertyBlock _mpbEmber;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    void Awake()
    {
        _noiseSeed = Random.Range(0f, 1000f);
        _wasLit = isLit;
        _currentIntensity = isLit ? 1f : 0f;

        if (flameTransform != null)
        {
            _flameBaseScale = flameTransform.localScale;
            _flameBaseRot = flameTransform.localRotation;
        }
        if (flamePointLight != null)
        {
            _lightBaseLocalPos = flamePointLight.transform.localPosition;
        }

        _mpbBody = new MaterialPropertyBlock();
        _mpbPool = new MaterialPropertyBlock();
        _mpbEmber = new MaterialPropertyBlock();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        float t = Time.time;

        // Detect extinguish event for dramatic smoke plume surge
        if (_wasLit && !isLit)
        {
            _extinguishTimer = smokeCooldownSeconds;
        }
        else if (!_wasLit && isLit)
        {
            _extinguishTimer = 0f;
        }
        _wasLit = isLit;

        float targetLit = isLit ? 1f : 0f;
        _currentIntensity = Mathf.MoveTowards(_currentIntensity, targetLit, dt * (isLit ? 6f : 5f));

        // Smooth Perlin-noise flicker + gentle high-frequency candle dance
        float n1 = Mathf.PerlinNoise(_noiseSeed, t * 3.8f);
        float n2 = Mathf.PerlinNoise(_noiseSeed + 41.7f, t * 9.5f);
        float flicker = 1f + ((n1 - 0.5f) * 0.42f + (n2 - 0.5f) * 0.18f) * flickerStrength;
        float swayX = ((n1 - 0.5f) * 14f + windStrength * 22f) * flickerStrength;
        float swayZ = (Mathf.PerlinNoise(_noiseSeed + 19.3f, t * 4.2f) - 0.5f) * 10f * flickerStrength;

        // Animate Flame Transform
        if (flameTransform != null)
        {
            flameTransform.gameObject.SetActive(_currentIntensity > 0.01f);
            float scaleY = _flameBaseScale.y * _currentIntensity * Mathf.Lerp(0.88f, 1.14f, n1);
            float scaleXZ = _flameBaseScale.x * Mathf.Lerp(0.3f, 1f, _currentIntensity);
            flameTransform.localScale = new Vector3(scaleXZ, scaleY, scaleXZ);
            flameTransform.localRotation = _flameBaseRot * Quaternion.Euler(swayZ, 0f, -swayX);
        }

        // Animate Dynamic Point Light
        if (flamePointLight != null)
        {
            flamePointLight.enabled = _currentIntensity > 0.01f;
            flamePointLight.intensity = baseLightIntensity * _currentIntensity * flicker;
            flamePointLight.color = Color.Lerp(warmFlameColor, hotFlameColor, n1);
            flamePointLight.transform.localPosition = _lightBaseLocalPos + new Vector3(
                (n1 - 0.5f) * 0.018f + windStrength * 0.02f,
                (n2 - 0.5f) * 0.012f,
                (Mathf.PerlinNoise(_noiseSeed + 8.1f, t * 5f) - 0.5f) * 0.018f
            );
        }

        // Animate Subsurface Wax Rim & Melt Pool Emission
        float emberHeat = 0f;
        if (isLit)
        {
            emberHeat = 1f;
        }
        else if (_extinguishTimer > 0f)
        {
            _extinguishTimer = Mathf.Max(0f, _extinguishTimer - dt);
            emberHeat = Mathf.Clamp01(_extinguishTimer / smokeCooldownSeconds);
        }

        if (candleBodyRenderer != null)
        {
            candleBodyRenderer.GetPropertyBlock(_mpbBody);
            _mpbBody.SetColor(EmissionColorId, waxEmissionColor * (baseBodyEmission * _currentIntensity * flicker));
            candleBodyRenderer.SetPropertyBlock(_mpbBody);
        }
        if (meltPoolRenderer != null)
        {
            meltPoolRenderer.GetPropertyBlock(_mpbPool);
            _mpbPool.SetColor(EmissionColorId, waxEmissionColor * (basePoolEmission * _currentIntensity * flicker));
            meltPoolRenderer.SetPropertyBlock(_mpbPool);
        }
        if (wickEmberRenderer != null)
        {
            wickEmberRenderer.GetPropertyBlock(_mpbEmber);
            _mpbEmber.SetColor(EmissionColorId, new Color(1f, 0.25f, 0.02f) * (3.2f * emberHeat));
            wickEmberRenderer.SetPropertyBlock(_mpbEmber);
        }

        // Drive Smoke ParticleSystem Emission Rate
        if (smokeParticles != null)
        {
            var emission = smokeParticles.emission;
            if (isLit)
            {
                emission.rateOverTime = litSmokeRate * Mathf.Lerp(0.8f, 1.4f, n2);
            }
            else
            {
                float surge = Mathf.Clamp01(_extinguishTimer / smokeCooldownSeconds);
                emission.rateOverTime = extinguishedSmokeSurgeRate * surge;
            }
        }
    }

    public void ToggleLit() => isLit = !isLit;
    public void Ignite() => isLit = true;
    public void Extinguish() => isLit = false;
}
}
