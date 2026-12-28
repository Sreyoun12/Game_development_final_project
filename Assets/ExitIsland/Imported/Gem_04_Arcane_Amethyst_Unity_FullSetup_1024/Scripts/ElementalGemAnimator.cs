using UnityEngine;

namespace ElementalGems.Arcane
{
    /// <summary>
    /// Subtle floating levitation, slow majestic rotation, ribbon swirl,
    /// and soft emission breathing for Amethyst of Void (Arcane Amethyst).
    /// </summary>
    [DisallowMultipleComponent]
    public class ElementalGemAnimator : MonoBehaviour
    {
        [Header("Floating Motion")]
        [SerializeField] private float floatAmplitude = 0.08f;
        [SerializeField] private float floatFrequency = 1.6f;
        [SerializeField] private float spinSpeedDegrees = 22f;

        [Header("Energy Ribbon")]
        [SerializeField] private float ribbonSpinSpeed = 68f;
        [SerializeField] private float ribbonTiltWobble = 6f;

        [Header("Crystal Emission Pulse")]
        [SerializeField] private bool pulseEmission = true;
        [SerializeField] private float minEmissionIntensity = 1.0f;
        [SerializeField] private float maxEmissionIntensity = 1.85f;
        [SerializeField] private float pulseSpeed = 2.1f;

        private Vector3 _baseLocalPos;
        private Transform _ribbonPrimary;
        private Transform _ribbonSecondary;
        private Renderer[] _crystalRenderers;
        private MaterialPropertyBlock _propBlock;
        private Color _baseEmissionColor;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _baseLocalPos = transform.localPosition;
            _propBlock = new MaterialPropertyBlock();

            if (ColorUtility.TryParseHtmlString("#d030ff", out var parsed))
            {
                _baseEmissionColor = parsed;
            }
            else
            {
                _baseEmissionColor = Color.white;
            }

            // Locate orbiting energy ribbons and crystal meshes inside hierarchy
            var allTransforms = GetComponentsInChildren<Transform>(true);
            foreach (var t in allTransforms)
            {
                if (t.name.Contains("EnergyRibbonPrimary")) _ribbonPrimary = t;
                else if (t.name.Contains("EnergyRibbonSecondary")) _ribbonSecondary = t;
            }

            var renderers = GetComponentsInChildren<Renderer>(true);
            var list = new System.Collections.Generic.List<Renderer>();
            foreach (var r in renderers)
            {
                if (r.name.Contains("MainCrystal") || r.name.Contains("InnerCore") || r.name.Contains("InsetGem"))
                {
                    list.Add(r);
                }
            }
            _crystalRenderers = list.ToArray();
        }

        private void Update()
        {
            float t = Time.time;

            // Gentle hover bob + spin
            var pos = _baseLocalPos;
            pos.y += Mathf.Sin(t * floatFrequency) * floatAmplitude;
            transform.localPosition = pos;
            transform.Rotate(0f, spinSpeedDegrees * Time.deltaTime, 0f, Space.Self);

            // Energy ribbon swirl
            if (_ribbonPrimary != null)
            {
                _ribbonPrimary.Rotate(0f, ribbonSpinSpeed * Time.deltaTime, 0f, Space.Self);
                var e = _ribbonPrimary.localEulerAngles;
                e.z = -12f + Mathf.Sin(t * 1.4f) * ribbonTiltWobble;
                _ribbonPrimary.localEulerAngles = e;
            }
            if (_ribbonSecondary != null)
            {
                _ribbonSecondary.Rotate(0f, -ribbonSpinSpeed * 0.78f * Time.deltaTime, 0f, Space.Self);
            }

            // Subtle emission breathing
            if (pulseEmission && _crystalRenderers != null && _crystalRenderers.Length > 0)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(t * pulseSpeed);
                float intensity = Mathf.Lerp(minEmissionIntensity, maxEmissionIntensity, wave);
                Color hdr = _baseEmissionColor * intensity;
                _propBlock.SetColor(EmissionColorId, hdr);
                for (int i = 0; i < _crystalRenderers.Length; i++)
                {
                    if (_crystalRenderers[i] != null)
                        _crystalRenderers[i].SetPropertyBlock(_propBlock);
                }
            }
        }
    }
}
