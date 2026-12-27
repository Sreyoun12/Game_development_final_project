// Drop this script onto the "AngkorDancer" child GameObject inside Unity Hub!
using UnityEngine;

public class KhmerDancerMotion : MonoBehaviour
{
    public enum DanceStyle { Apsara, ChounPor, Royal }

    [Header("Khmer Classical Dance Settings")]
    public DanceStyle style = DanceStyle.Apsara;
    [Range(0.2f, 2.5f)] public float speed = 1.0f;
    [Range(0.2f, 2.0f)] public float intensity = 1.0f;
    public bool recomputeNormals = true;

    private Mesh _mesh;
    private Vector3[] _baseVerts;
    private Vector3[] _workVerts;
    private float[] _wFoot, _wHip, _wSkirt, _wTorso, _wArmL, _wArmR, _wHead, _wCrown;
    private Vector3 _basePos;
    private Quaternion _baseRot;
    private float _t;
    private float _worldH = 1.94f;
    private float _worldW = 0.85f;

    static float Smoothstep(float e0, float e1, float x)
    {
        float k = Mathf.Clamp01((x - e0) / (e1 - e0));
        return k * k * (3f - 2f * k);
    }

    void Start()
    {
        _basePos = transform.localPosition;
        _baseRot = transform.localRotation;

        var mf = GetComponentInChildren<MeshFilter>();
        if (mf == null) return;
        _mesh = mf.mesh;
        _baseVerts = _mesh.vertices;
        _workVerts = new Vector3[_baseVerts.Length];

        var b = _mesh.bounds;
        _worldH = Mathf.Max(0.1f, b.size.y);
        _worldW = Mathf.Max(0.1f, b.size.x);

        int n = _baseVerts.Length;
        _wFoot = new float[n]; _wHip = new float[n]; _wSkirt = new float[n]; _wTorso = new float[n];
        _wArmL = new float[n]; _wArmR = new float[n]; _wHead = new float[n]; _wCrown = new float[n];

        for (int i = 0; i < n; i++)
        {
            float nx = _baseVerts[i].x / _worldW;
            float ny = Mathf.Clamp01((_baseVerts[i].y - b.min.y) / _worldH);
            _wFoot[i] = Smoothstep(0.03f, 0.22f, ny);
            _wSkirt[i] = Smoothstep(0.08f, 0.26f, ny) * (1f - Smoothstep(0.46f, 0.62f, ny));
            _wHip[i] = Smoothstep(0.18f, 0.40f, ny) * (1f - Smoothstep(0.56f, 0.74f, ny));
            _wTorso[i] = Smoothstep(0.42f, 0.58f, ny);
            float bandArm = Smoothstep(0.36f, 0.48f, ny) * (1f - Smoothstep(0.68f, 0.76f, ny));
            _wArmL[i] = bandArm * Smoothstep(0.09f, 0.29f, nx);
            _wArmR[i] = bandArm * Smoothstep(-0.08f, -0.26f, nx);
            _wHead[i] = Smoothstep(0.62f, 0.71f, ny);
            _wCrown[i] = Smoothstep(0.76f, 0.98f, ny);
        }
    }

    float ShapeWave(float s)
    {
        if (style == DanceStyle.Royal)
            return (float)(System.Math.Tanh(Mathf.Sin(s) * 1.45) / System.Math.Tanh(1.45));
        return Mathf.Sin(s);
    }

    void Update()
    {
        if (_mesh == null) return;
        _t += Time.deltaTime * speed;

        float freq = style == DanceStyle.ChounPor ? 1.55f : style == DanceStyle.Royal ? 1.02f : 1.18f;
        float ph = _t * freq;

        float swayHip = ShapeWave(ph) * (style == DanceStyle.ChounPor ? 0.052f : style == DanceStyle.Royal ? 0.036f : 0.044f) * intensity;
        float swayTorso = -ShapeWave(ph - 0.55f) * (style == DanceStyle.Royal ? 0.046f : 0.038f) * intensity;
        float skirtLag = ShapeWave(ph - 0.95f) * (style == DanceStyle.ChounPor ? 0.056f : 0.045f) * intensity;
        float headTilt = Mathf.Sin(ph - 0.85f) * (style == DanceStyle.ChounPor ? 0.095f : style == DanceStyle.Royal ? 0.068f : 0.088f) * intensity;
        float headBob = Mathf.Sin(ph * 2f - 0.4f) * (style == DanceStyle.ChounPor ? 0.018f : 0.011f) * intensity;
        float plieDip = (Mathf.Sin(ph * 2f) * 0.5f + 0.5f) * (style == DanceStyle.ChounPor ? 0.058f : style == DanceStyle.Royal ? 0.022f : 0.034f) * intensity;
        float breathZ = Mathf.Sin(ph * 1.5f + 0.3f) * 0.028f * intensity;
        float armLLift = Mathf.Sin(ph - 0.35f) * (style == DanceStyle.ChounPor ? 0.055f : 0.038f) * intensity;
        float armLSweep = Mathf.Cos(ph - 0.25f) * 0.034f * intensity;
        float armRLift = Mathf.Sin(ph + 1.1f) * (style == DanceStyle.ChounPor ? 0.042f : 0.028f) * intensity;
        float armRSweep = Mathf.Cos(ph + 0.95f) * 0.026f * intensity;
        float twistYaw = Mathf.Sin(ph - 0.4f) * (style == DanceStyle.Royal ? 0.095f : style == DanceStyle.ChounPor ? 0.115f : 0.082f) * intensity;

        float cosT = Mathf.Cos(twistYaw), sinT = Mathf.Sin(twistYaw);
        float cosH = Mathf.Cos(headTilt), sinH = Mathf.Sin(headTilt);
        float headPivotY = _worldH * 0.64f;

        for (int i = 0; i < _baseVerts.Length; i++)
        {
            float x = _baseVerts[i].x, y = _baseVerts[i].y, z = _baseVerts[i].z;
            float wt = _wTorso[i], ws = _wSkirt[i], al = _wArmL[i], ar = _wArmR[i], whd = _wHead[i], wcr = _wCrown[i];

            if (wt > 0.001f) {
                float rx = x * cosT - z * sinT;
                float rz = x * sinT + z * cosT;
                x += (rx - x) * wt * 0.72f;
                z += (rz - z) * wt * 0.72f + breathZ * wt;
            }
            x += swayHip * _wHip[i] + swayTorso * wt + skirtLag * ws;
            if (ws > 0.001f) {
                z += Mathf.Sin(ph * 2.2f - y * 5f + x * 4.5f) * 0.016f * ws * intensity;
                x += Mathf.Sin(ph * 1.4f - y * 3.8f) * 0.012f * ws * intensity;
            }
            y -= plieDip * _wFoot[i];
            if (al > 0.001f) { y += armLLift * al; x += armLSweep * al; z += Mathf.Sin(ph - 0.6f) * 0.042f * al * intensity; }
            if (ar > 0.001f) { y += armRLift * ar; x -= armRSweep * ar; z -= Mathf.Sin(ph + 0.5f) * 0.032f * ar * intensity; }
            if (whd > 0.001f) {
                float dy = y - headPivotY;
                float hx = x * cosH - dy * sinH;
                float hy = x * sinH + dy * cosH + headPivotY + headBob;
                x += (hx - x) * whd;
                y += (hy - y) * whd;
            }
            if (wcr > 0.001f) {
                x += Mathf.Sin(ph - 1.35f) * 0.022f * wcr * intensity;
                z += Mathf.Cos(ph - 1.1f) * 0.014f * wcr * intensity;
            }
            _workVerts[i] = new Vector3(x, Mathf.Max(0f, y), z);
        }

        _mesh.vertices = _workVerts;
        if (recomputeNormals) _mesh.RecalculateNormals();

        transform.localPosition = _basePos + new Vector3(Mathf.Sin(ph * 0.5f) * (style == DanceStyle.ChounPor ? 0.065f : 0.038f) * intensity, 0f, Mathf.Sin(ph) * 0.025f * intensity);
        transform.localRotation = _baseRot * Quaternion.Euler(0f, Mathf.Rad2Deg * Mathf.Sin(ph * 0.5f - 0.3f) * (style == DanceStyle.Royal ? 0.14f : 0.11f) * intensity, 0f);
    }
}
