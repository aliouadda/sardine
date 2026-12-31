using System;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.Rendering;

#if UNITY_EDITOR
using UnityEditor;
#endif

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public class PerlinMapGenerator : MonoBehaviour
{
    [Serializable]
    public class PropRule
    {
        public string label = "Trees";
        public GameObject[] prefabs;
        [Min(0)] public int targetCount = 40;

        [Header("Placement Filters")]
        public float minAboveWater = 0.6f;
        public float maxAboveWater = 999f;
        [Range(0f, 90f)] public float maxSlopeAngle = 30f;
        [Min(0f)] public float minSpacing = 2.5f;
        public bool blocksOtherProps = true;

        [Header("Noise Clustering (Forests / Patches)")]
        public bool useNoiseClustering = true;
        [Min(1f)] public float clusterScale = 18f;
        [Range(0f, 1f)] public float clusterThreshold = 0.45f;

        [Header("Variation")]
        public Vector2 scaleRange = new Vector2(0.85f, 1.2f);
        public float ySinkOffset = -0.05f;
        public bool alignToNormal = false;
        [Range(0f, 15f)] public float randomTilt = 0f;
    }

    [Header("Seed & Timing")]
    [SerializeField] private int seed = 12345;
    [SerializeField] private bool generateOnStart = false;
    [SerializeField] private bool randomizeSeedOnStart = false;

    [Header("Map Size")]
    [Range(16, 180)] [SerializeField] private int width = 80;
    [Range(16, 180)] [SerializeField] private int depth = 80;
    [Min(0.5f)] [SerializeField] private float cellSize = 1.5f;

    [Header("Perlin Terrain Shape")]
    [Min(1f)] [SerializeField] private float noiseScale = 32f;
    [Range(1, 6)] [SerializeField] private int octaves = 4;
    [Range(0.1f, 0.9f)] [SerializeField] private float persistence = 0.5f;
    [Range(1f, 4f)] [SerializeField] private float lacunarity = 2.0f;
    [Min(0f)] [SerializeField] private float heightMultiplier = 11f;
    [SerializeField] private AnimationCurve heightCurve = new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(0.35f, 0.25f),
        new Keyframe(0.65f, 0.55f),
        new Keyframe(1f, 1f));
    [SerializeField] private bool islandFalloff = true;
    [Range(0.2f, 0.95f)] [SerializeField] private float islandFlatRadius = 0.55f;

    [Header("Biome Colors (Flat-Shaded Palette)")]
    [SerializeField] private bool spawnWaterPlane = true;
    [SerializeField] private bool waterCollider = false;
    [SerializeField] private float waterLevel = 1.8f;
    [SerializeField] private float shoreBandHeight = 0.9f;
    [SerializeField] private float highlandHeight = 4.2f;
    [SerializeField] private float peakHeight = 7.2f;
    [Range(10f, 70f)] [SerializeField] private float rockSlopeAngle = 32f;
    [SerializeField] private Color deepColor = new Color(0.24f, 0.45f, 0.55f);
    [SerializeField] private Color shoreColor = new Color(0.76f, 0.68f, 0.46f);
    [SerializeField] private Color grassColor = new Color(0.37f, 0.50f, 0.25f);
    [SerializeField] private Color highlandColor = new Color(0.41f, 0.44f, 0.24f);
    [SerializeField] private Color rockColor = new Color(0.46f, 0.47f, 0.48f);

    [Header("Player Spawn Safety")]
    [Min(0f)] [SerializeField] private float clearRadiusAtCenter = 5f;
    [SerializeField] private Transform playerToPlace;
    [SerializeField] private float playerSpawnClearance = 1.2f;

    [Header("Props")]
    [SerializeField] private PropRule[] propRules;

    private float[,] _heights;
    private Mesh _mesh;
    private Texture2D _paletteTexture;
    private Material _terrainMaterial;
    private Material _waterMaterial;
    private System.Random _rng;

    private void Start()
    {
        if (generateOnStart)
        {
            if (randomizeSeedOnStart)
                seed = UnityEngine.Random.Range(1, 999999);
            GenerateMap();
        }

        if (playerToPlace != null)
            PlacePlayerAtCenter();
    }

    public void RandomizeAndGenerate()
    {
        seed = UnityEngine.Random.Range(1, 999999);
        GenerateMap();
    }

    [ContextMenu("Generate Map")]
    public void GenerateMap()
    {
        _rng = new System.Random(seed);

        GenerateHeightData();
        BuildFlatShadedMesh();
        ApplyTerrainMaterial();
        UpdateWaterPlane();
        SpawnProps();

        if (Application.isPlaying)
            RebuildNavMesh();

        if (Application.isPlaying && playerToPlace != null)
            PlacePlayerAtCenter();
    }

    private void RebuildNavMesh()
    {
        
        NavMeshSurface surface = FindAnyObjectByType<NavMeshSurface>();
        if (surface == null) return;

        Physics.SyncTransforms();
        surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        surface.BuildNavMesh();
    }

    public void ClearProps()
    {
        Transform propsRoot = transform.Find("GeneratedProps");
        if (propsRoot == null) return;

        for (int i = propsRoot.childCount - 1; i >= 0; i--)
        {
            GameObject child = propsRoot.GetChild(i).gameObject;
            if (Application.isPlaying)
            {
                child.SetActive(false); // Destroy is deferred; keep old props out of the NavMesh bake
                Destroy(child);
            }
            else
                DestroyImmediate(child);
        }
    }

    private void GenerateHeightData()
    {
        _heights = new float[width + 1, depth + 1];

        Vector2[] octaveOffsets = new Vector2[octaves];
        float maxPossibleHeight = 0f;
        float amplitude = 1f;

        for (int i = 0; i < octaves; i++)
        {
            float ox = _rng.Next(-10000, 10000);
            float oz = _rng.Next(-10000, 10000);
            octaveOffsets[i] = new Vector2(ox, oz);
            maxPossibleHeight += amplitude;
            amplitude *= persistence;
        }

        float halfW = width * cellSize * 0.5f;
        float halfD = depth * cellSize * 0.5f;

        for (int z = 0; z <= depth; z++)
        {
            for (int x = 0; x <= width; x++)
            {
                float wx = x * cellSize - halfW;
                float wz = z * cellSize - halfD;

                float sampleAmplitude = 1f;
                float frequency = 1f;
                float noiseSum = 0f;

                for (int i = 0; i < octaves; i++)
                {
                    float sx = (wx / noiseScale) * frequency + octaveOffsets[i].x;
                    float sz = (wz / noiseScale) * frequency + octaveOffsets[i].y;
                    float perlin = Mathf.PerlinNoise(sx, sz) * 2f - 1f;
                    noiseSum += perlin * sampleAmplitude;

                    sampleAmplitude *= persistence;
                    frequency *= lacunarity;
                }

                float normalized = Mathf.InverseLerp(-maxPossibleHeight * 0.75f, maxPossibleHeight * 0.75f, noiseSum);

                if (islandFalloff)
                {
                    float nx = (x / (float)width) * 2f - 1f;
                    float nz = (z / (float)depth) * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx + nz * nz);
                    float edge = Mathf.InverseLerp(islandFlatRadius, 0.98f, dist);
                    normalized = Mathf.Clamp01(normalized - edge * edge * 1.15f);
                }

                _heights[x, z] = heightCurve.Evaluate(normalized) * heightMultiplier;
            }
        }
    }

    private void BuildFlatShadedMesh()
    {
        if (_mesh == null)
        {
            _mesh = new Mesh { name = "PerlinTerrainMesh" };
            _mesh.indexFormat = IndexFormat.UInt32;
        }
        else
        {
            _mesh.Clear();
            _mesh.indexFormat = IndexFormat.UInt32;
        }

        int triCount = width * depth * 2;
        int vertCount = triCount * 3;
        Vector3[] vertices = new Vector3[vertCount];
        Vector2[] uvs = new Vector2[vertCount];
        int[] triangles = new int[vertCount];

        float halfW = width * cellSize * 0.5f;
        float halfD = depth * cellSize * 0.5f;
        float rockNormalY = Mathf.Cos(rockSlopeAngle * Mathf.Deg2Rad);

        int vIndex = 0;
        for (int z = 0; z < depth; z++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector3 v00 = new Vector3(x * cellSize - halfW, _heights[x, z], z * cellSize - halfD);
                Vector3 v01 = new Vector3(x * cellSize - halfW, _heights[x, z + 1], (z + 1) * cellSize - halfD);
                Vector3 v10 = new Vector3((x + 1) * cellSize - halfW, _heights[x + 1, z], z * cellSize - halfD);
                Vector3 v11 = new Vector3((x + 1) * cellSize - halfW, _heights[x + 1, z + 1], (z + 1) * cellSize - halfD);

                // Winding order faces +Y in Unity
                AddFlatTriangle(v00, v01, v11, rockNormalY, vertices, uvs, triangles, ref vIndex);
                AddFlatTriangle(v00, v11, v10, rockNormalY, vertices, uvs, triangles, ref vIndex);
            }
        }

        _mesh.vertices = vertices;
        _mesh.uv = uvs;
        _mesh.triangles = triangles;
        _mesh.RecalculateNormals();
        _mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = _mesh;

        MeshCollider col = GetComponent<MeshCollider>();
        col.sharedMesh = null;
        col.sharedMesh = _mesh;
    }

    private void AddFlatTriangle(
        Vector3 a, Vector3 b, Vector3 c, float rockNormalY,
        Vector3[] vertices, Vector2[] uvs, int[] triangles, ref int vIndex)
    {
        Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
        float avgY = (a.y + b.y + c.y) / 3f;

        int band;
        if (avgY < waterLevel - 0.15f)
            band = 0;
        else if (avgY < waterLevel + shoreBandHeight)
            band = 1;
        else if (normal.y < rockNormalY || avgY >= waterLevel + peakHeight)
            band = 4;
        else if (avgY >= waterLevel + highlandHeight)
            band = 3;
        else
            band = 2;

        Vector2 swatchUv = new Vector2((band + 0.5f) / 5f, 0.5f);

        vertices[vIndex] = a;
        vertices[vIndex + 1] = b;
        vertices[vIndex + 2] = c;

        uvs[vIndex] = swatchUv;
        uvs[vIndex + 1] = swatchUv;
        uvs[vIndex + 2] = swatchUv;

        triangles[vIndex] = vIndex;
        triangles[vIndex + 1] = vIndex + 1;
        triangles[vIndex + 2] = vIndex + 2;

        vIndex += 3;
    }

    private void ApplyTerrainMaterial()
    {
        if (_paletteTexture == null)
        {
            _paletteTexture = new Texture2D(5, 1, TextureFormat.RGBA32, false)
            {
                name = "TerrainPalette",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        _paletteTexture.SetPixels(new[] { deepColor, shoreColor, grassColor, highlandColor, rockColor });
        _paletteTexture.Apply();

        if (_terrainMaterial == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            _terrainMaterial = new Material(shader) { name = "GeneratedTerrain_Mat" };
        }

        if (_terrainMaterial.HasProperty("_BaseMap"))
            _terrainMaterial.SetTexture("_BaseMap", _paletteTexture);
        if (_terrainMaterial.HasProperty("_MainTex"))
            _terrainMaterial.SetTexture("_MainTex", _paletteTexture);
        if (_terrainMaterial.HasProperty("_BaseColor"))
            _terrainMaterial.SetColor("_BaseColor", Color.white);
        if (_terrainMaterial.HasProperty("_Metallic"))
            _terrainMaterial.SetFloat("_Metallic", 0f);
        if (_terrainMaterial.HasProperty("_Smoothness"))
            _terrainMaterial.SetFloat("_Smoothness", 0.08f);

        GetComponent<MeshRenderer>().sharedMaterial = _terrainMaterial;
    }

    private void UpdateWaterPlane()
    {
        Transform waterT = transform.Find("GeneratedWater");

        if (!spawnWaterPlane)
        {
            if (waterT != null)
            {
                if (Application.isPlaying) Destroy(waterT.gameObject);
                else DestroyImmediate(waterT.gameObject);
            }
            return;
        }

        GameObject waterObj;
        if (waterT == null)
        {
            waterObj = GameObject.CreatePrimitive(PrimitiveType.Quad);
            waterObj.name = "GeneratedWater";
            waterObj.transform.SetParent(transform, false);
        }
        else
        {
            waterObj = waterT.gameObject;
        }

        waterObj.transform.localPosition = new Vector3(0f, waterLevel, 0f);
        waterObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        waterObj.transform.localScale = new Vector3(width * cellSize, depth * cellSize, 1f);

        if (waterObj.TryGetComponent<Collider>(out var col))
            col.enabled = waterCollider;

        if (_waterMaterial == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            _waterMaterial = new Material(shader) { name = "GeneratedWater_Mat" };
        }

        Color waterColor = new Color(0.18f, 0.44f, 0.58f, 1f);
        if (_waterMaterial.HasProperty("_BaseColor"))
            _waterMaterial.SetColor("_BaseColor", waterColor);
        if (_waterMaterial.HasProperty("_Color"))
            _waterMaterial.SetColor("_Color", waterColor);
        if (_waterMaterial.HasProperty("_Metallic"))
            _waterMaterial.SetFloat("_Metallic", 0f);
        if (_waterMaterial.HasProperty("_Smoothness"))
            _waterMaterial.SetFloat("_Smoothness", 0.35f);

        waterObj.GetComponent<MeshRenderer>().sharedMaterial = _waterMaterial;
    }

    private void SpawnProps()
    {
        Transform propsRoot = transform.Find("GeneratedProps");
        if (propsRoot == null)
        {
            GameObject go = new GameObject("GeneratedProps");
            go.transform.SetParent(transform, false);
            propsRoot = go.transform;
        }
        else
        {
            ClearProps();
        }

        if (propRules == null || propRules.Length == 0) return;

        float halfW = width * cellSize * 0.5f;
        float halfD = depth * cellSize * 0.5f;
        float margin = cellSize;

        // Tracks placed (localX, localZ, spacing) for solid objects
        List<Vector3> placedBlockers = new List<Vector3>();

        for (int r = 0; r < propRules.Length; r++)
        {
            PropRule rule = propRules[r];
            if (rule == null || rule.prefabs == null || rule.prefabs.Length == 0 || rule.targetCount <= 0)
                continue;

            float clusterOffsetX = _rng.Next(-10000, 10000);
            float clusterOffsetZ = _rng.Next(-10000, 10000);
            float minNormalY = Mathf.Cos(rule.maxSlopeAngle * Mathf.Deg2Rad);
            List<Vector2> placedInRule = new List<Vector2>();

            int spawned = 0;
            int maxAttempts = rule.targetCount * 20;

            for (int attempt = 0; attempt < maxAttempts && spawned < rule.targetCount; attempt++)
            {
                float lx = NextRange(-halfW + margin, halfW - margin);
                float lz = NextRange(-halfD + margin, halfD - margin);

                if (rule.blocksOtherProps && clearRadiusAtCenter > 0f)
                {
                    if (lx * lx + lz * lz < clearRadiusAtCenter * clearRadiusAtCenter)
                        continue;
                }

                if (!SampleLocalSurface(lx, lz, out float ly, out Vector3 localNormal))
                    continue;

                float aboveWater = ly - waterLevel;
                if (aboveWater < rule.minAboveWater || aboveWater > rule.maxAboveWater)
                    continue;

                if (localNormal.y < minNormalY)
                    continue;

                if (rule.useNoiseClustering)
                {
                    float cn = Mathf.PerlinNoise(lx / rule.clusterScale + clusterOffsetX, lz / rule.clusterScale + clusterOffsetZ);
                    if (cn < rule.clusterThreshold)
                        continue;
                }

                if (rule.minSpacing > 0f)
                {
                    if (rule.blocksOtherProps && TooCloseToAny(lx, lz, rule.minSpacing, placedBlockers))
                        continue;

                    if (!rule.blocksOtherProps && TooCloseToRule(lx, lz, rule.minSpacing, placedInRule))
                        continue;
                }

                GameObject prefab = rule.prefabs[_rng.Next(rule.prefabs.Length)];
                if (prefab == null) continue;

                Vector3 worldPos = transform.TransformPoint(new Vector3(lx, ly + rule.ySinkOffset, lz));
                float yaw = NextRange(0f, 360f);
                Quaternion rot;

                if (rule.alignToNormal)
                {
                    Vector3 worldNormal = transform.TransformDirection(localNormal).normalized;
                    rot = Quaternion.FromToRotation(Vector3.up, worldNormal) * Quaternion.Euler(0f, yaw, 0f);
                }
                else
                {
                    float tiltX = NextRange(-rule.randomTilt, rule.randomTilt);
                    float tiltZ = NextRange(-rule.randomTilt, rule.randomTilt);
                    rot = transform.rotation * Quaternion.Euler(tiltX, yaw, tiltZ);
                }

                GameObject instance = Instantiate(prefab, worldPos, rot, propsRoot);
                float scale = NextRange(rule.scaleRange.x, rule.scaleRange.y);
                instance.transform.localScale = prefab.transform.localScale * scale;

                if (rule.blocksOtherProps)
                    placedBlockers.Add(new Vector3(lx, lz, rule.minSpacing));
                else
                    placedInRule.Add(new Vector2(lx, lz));

                spawned++;
            }
        }
    }

    private bool SampleLocalSurface(float lx, float lz, out float ly, out Vector3 normal)
    {
        float halfW = width * cellSize * 0.5f;
        float halfD = depth * cellSize * 0.5f;

        float gx = (lx + halfW) / cellSize;
        float gz = (lz + halfD) / cellSize;

        int qx = Mathf.FloorToInt(gx);
        int qz = Mathf.FloorToInt(gz);

        if (qx < 0 || qx >= width || qz < 0 || qz >= depth)
        {
            ly = 0f;
            normal = Vector3.up;
            return false;
        }

        float fx = gx - qx;
        float fz = gz - qz;

        float h00 = _heights[qx, qz];
        float h01 = _heights[qx, qz + 1];
        float h10 = _heights[qx + 1, qz];
        float h11 = _heights[qx + 1, qz + 1];

        if (fz >= fx)
        {
            // Triangle (v00, v01, v11)
            ly = h00 + fz * (h01 - h00) + fx * (h11 - h01);
            normal = Vector3.Cross(
                new Vector3(0f, h01 - h00, cellSize),
                new Vector3(cellSize, h11 - h00, cellSize)).normalized;
        }
        else
        {
            // Triangle (v00, v11, v10)
            ly = h00 + fx * (h10 - h00) + fz * (h11 - h10);
            normal = Vector3.Cross(
                new Vector3(cellSize, h11 - h00, cellSize),
                new Vector3(cellSize, h10 - h00, 0f)).normalized;
        }

        return true;
    }

    private void PlacePlayerAtCenter()
    {
        if (_heights == null) return;
        if (!SampleLocalSurface(0f, 0f, out float ly, out _)) return;

        Vector3 spawnPos = transform.TransformPoint(new Vector3(0f, Mathf.Max(ly, waterLevel) + playerSpawnClearance, 0f));

        if (playerToPlace.TryGetComponent<CharacterController>(out var cc))
        {
            cc.enabled = false;
            playerToPlace.position = spawnPos;
            cc.enabled = true;
        }
        else
        {
            playerToPlace.position = spawnPos;
        }
    }

    private float NextRange(float min, float max)
    {
        return min + (float)_rng.NextDouble() * (max - min);
    }

    private static bool TooCloseToAny(float x, float z, float mySpacing, List<Vector3> existing)
    {
        for (int i = 0; i < existing.Count; i++)
        {
            float dx = x - existing[i].x;
            float dz = z - existing[i].y;
            float minDist = Mathf.Max(mySpacing, existing[i].z);
            if (dx * dx + dz * dz < minDist * minDist)
                return true;
        }
        return false;
    }

    private static bool TooCloseToRule(float x, float z, float minSpacing, List<Vector2> existing)
    {
        float sqr = minSpacing * minSpacing;
        for (int i = 0; i < existing.Count; i++)
        {
            float dx = x - existing[i].x;
            float dz = z - existing[i].y;
            if (dx * dx + dz * dz < sqr)
                return true;
        }
        return false;
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(PerlinMapGenerator))]
public class PerlinMapGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        PerlinMapGenerator generator = (PerlinMapGenerator)target;
        GUILayout.Space(8);

        if (GUILayout.Button("Generate Map", GUILayout.Height(30)))
            generator.GenerateMap();

        if (GUILayout.Button("Randomize Seed & Generate", GUILayout.Height(26)))
        {
            Undo.RecordObject(generator, "Randomize Map Seed");
            generator.RandomizeAndGenerate();
            EditorUtility.SetDirty(generator);
        }

        if (GUILayout.Button("Clear Generated Props"))
            generator.ClearProps();
    }
}
#endif
