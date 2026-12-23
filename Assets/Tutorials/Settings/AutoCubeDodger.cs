using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class AutoCubeDodger : MonoBehaviour
{
    private static AutoCubeDodger instance;

    private class TrafficCarData
    {
        public GameObject obj;
        public BoxCollider col;
        public float speedMultiplier;
        public float targetLaneX;
        public float laneChangeZ;
        public bool willChangeLane;
        public bool hasStartedLaneChange;
    }

    private class PedestrianData
    {
        public GameObject obj;
        public Transform leftLeg;
        public Transform rightLeg;
        public float walkSpeed;
        public float walkPhase;
        public float walkDir;
    }

    [Header("Gameplay")]
    public float playerSpeed = 14f;
    public float jumpForce = 15f;
    public float gravity = -38f;
    public float baseTrafficSpeed = 20f;
    public float spawnInterval = 0.75f;
    public float trafficLaneChangeSpeed = 6.5f;

    [Header("Weather & Day Transition")]
    public float nightToMorningSeconds = 35f;

    [Header("Lighting")]
    public float playerHeadlightIntensity = 250f;
    public float playerHeadlightRange = 45f;
    public float trafficHeadlightIntensity = 90f;
    public float streetlightIntensity = 80f;

    [Header("Optional 3D Car Models (Drag Prefabs Here)")]
    public GameObject playerCarPrefab;
    public GameObject[] trafficCarPrefabs;

    [Header("Audio")]
    public AudioClip customCrashSound;
    public AudioClip customExhaustSound;
    [Range(0f, 1f)] public float exhaustVolume = 0.28f;

    [Header("Third-Person Camera")]
    public Vector3 cameraOffset = new Vector3(0f, 3.1f, -7.2f);
    public float cameraSmoothSpeed = 8f;

    private Camera mainCam;
    private Light sunLight;
    private GameObject sunVisual;
    private GameObject playerCar;
    private BoxCollider playerCollider;
    private AudioSource sfxSource;
    private AudioSource exhaustSource;
    private AudioClip generatedCrashClip;
    private AudioClip generatedExhaustClip;

    private List<TrafficCarData> trafficCars = new List<TrafficCarData>();
    private List<GameObject> laneDashes = new List<GameObject>();
    private List<GameObject> buildings = new List<GameObject>();
    private List<GameObject> trees = new List<GameObject>();
    private List<GameObject> streetlights = new List<GameObject>();
    private List<Light> streetlightBeams = new List<Light>();
    private List<Light> playerHeadlights = new List<Light>();
    private List<GameObject> clouds = new List<GameObject>();
    private List<Renderer> cloudRenderers = new List<Renderer>();
    private List<PedestrianData> pedestrians = new List<PedestrianData>();

    private float spawnTimer;
    private float score;
    private float highScore;
    private float timeOfDay; // 0 = Night, 0.5 = Sunrise, 1 = Morning
    private bool isGameOver;
    private readonly float roadBoundary = 5.4f;
    private readonly float[] lanePositions = { -4.4f, 0f, 4.4f };

    // Jump physics
    private float verticalVelocity;
    private bool isGrounded = true;
    private const float groundY = 0f;

    // Sky & City Palette
    private readonly Color nightSky = new Color(0.03f, 0.04f, 0.09f);
    private readonly Color sunriseSky = new Color(0.95f, 0.52f, 0.32f);
    private readonly Color morningSky = new Color(0.45f, 0.74f, 0.98f);

    private readonly Color roadColor = new Color(0.1f, 0.1f, 0.12f);
    private readonly Color footpathColor = new Color(0.28f, 0.28f, 0.3f);
    private readonly Color curbColor = new Color(0.45f, 0.45f, 0.48f);
    private readonly Color uiCyan = new Color(0.2f, 0.9f, 1f);
    private readonly Color uiYellow = new Color(1f, 0.88f, 0.2f);

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(this);
            return;
        }
        instance = this;
    }

    void Start()
    {
        highScore = PlayerPrefs.GetFloat("CyberHighScore", 0f);
        SetupAudio();
        SetupScene();
        UpdateWeatherAndTime(0f);
    }

    void SetupAudio()
    {
        sfxSource = GetComponent<AudioSource>();
        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
        }
        sfxSource.playOnAwake = false;
        generatedCrashClip = CreateCrashSound();

        exhaustSource = gameObject.AddComponent<AudioSource>();
        exhaustSource.loop = true;
        exhaustSource.playOnAwake = false;
        exhaustSource.volume = exhaustVolume;
        generatedExhaustClip = CreateExhaustSound();

        exhaustSource.clip = customExhaustSound != null ? customExhaustSound : generatedExhaustClip;
        exhaustSource.Play();
    }

    AudioClip CreateCrashSound()
    {
        int sampleRate = 44100;
        float duration = 0.55f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float envelope = Mathf.Exp(-t * 8f);
            float freq = Mathf.Lerp(110f, 35f, t / duration);
            float thud = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.65f;
            float crunch = (Random.value * 2f - 1f) * 0.55f;
            samples[i] = Mathf.Clamp((thud + crunch) * envelope, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("ProceduralCrash", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip CreateExhaustSound()
    {
        int sampleRate = 44100;
        int sampleCount = sampleRate;
        float[] samples = new float[sampleCount];
        float smoothNoise = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float baseTone = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.45f;
            float harmonic2 = Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.25f;
            float harmonic3 = Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.12f;
            float pulse = 0.78f + 0.22f * Mathf.Sin(2f * Mathf.PI * 18f * t);

            float white = Random.value * 2f - 1f;
            smoothNoise = Mathf.Lerp(smoothNoise, white, 0.08f);

            float wave = (baseTone + harmonic2 + harmonic3) * pulse + (smoothNoise * 0.25f);
            samples[i] = Mathf.Clamp(wave, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("ProceduralExhaust", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    void PlayCrashSound()
    {
        if (sfxSource == null) return;
        AudioClip clipToPlay = customCrashSound != null ? customCrashSound : generatedCrashClip;
        if (clipToPlay != null)
        {
            sfxSource.PlayOneShot(clipToPlay, 0.9f);
        }
    }

    void SetupScene()
    {
        mainCam = GetComponent<Camera>();
        if (mainCam != null)
        {
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = nightSky;
            mainCam.fieldOfView = 65f;
        }
        RenderSettings.fog = true;
        RenderSettings.fogColor = nightSky;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 32f;
        RenderSettings.fogEndDistance = 105f;

        // Find or create Directional Light for Sun/Moon
        Light[] allLights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (Light l in allLights)
        {
            if (l.type == LightType.Directional)
            {
                sunLight = l;
                break;
            }
        }
        if (sunLight == null)
        {
            GameObject lightObj = new GameObject("SunLight");
            sunLight = lightObj.AddComponent<Light>();
            sunLight.type = LightType.Directional;
        }

        // Visible Sun Disc in the sky
        sunVisual = CreatePart("SunDisc", PrimitiveType.Sphere, null,
            new Vector3(12f, -12f, 95f), new Vector3(11f, 11f, 11f),
            new Color(1f, 0.92f, 0.65f), 0f, 0.2f, new Color(1f, 0.85f, 0.45f) * 3f);

        // Fluffy Clouds high in the sky
        for (int i = 0; i < 12; i++)
        {
            float cx = Random.Range(-42f, 42f);
            float cy = Random.Range(24f, 36f);
            float cz = Random.Range(-10f, 95f);
            clouds.Add(CreateCloud(cx, cy, cz));
        }

        // Asphalt Road
        CreatePart("Road", PrimitiveType.Cube, null,
            new Vector3(0f, -0.5f, 25f), new Vector3(14f, 1f, 120f), roadColor, 0.08f, 0.6f, Color.black);

        // Concrete Footpaths
        CreatePart("LeftFootpath", PrimitiveType.Cube, null,
            new Vector3(-10.5f, -0.35f, 25f), new Vector3(7f, 1.3f, 120f), footpathColor, 0.05f, 0.2f, Color.black);
        CreatePart("RightFootpath", PrimitiveType.Cube, null,
            new Vector3(10.5f, -0.35f, 25f), new Vector3(7f, 1.3f, 120f), footpathColor, 0.05f, 0.2f, Color.black);

        // Raised Concrete Curbs
        CreatePart("LeftCurb", PrimitiveType.Cube, null,
            new Vector3(-7.1f, 0.16f, 25f), new Vector3(0.3f, 0.32f, 120f), curbColor, 0.05f, 0.25f, Color.black);
        CreatePart("RightCurb", PrimitiveType.Cube, null,
            new Vector3(7.1f, 0.16f, 25f), new Vector3(0.3f, 0.32f, 120f), curbColor, 0.05f, 0.25f, Color.black);

        // White Dashed Lane Markings
        Color laneWhite = new Color(0.85f, 0.85f, 0.85f);
        for (int i = 0; i < 16; i++)
        {
            float zPos = -15f + (i * 6f);
            laneDashes.Add(CreatePart("LaneDashL", PrimitiveType.Cube, null,
                new Vector3(-2.2f, 0.02f, zPos), new Vector3(0.18f, 0.04f, 2.6f), laneWhite, 0.05f, 0.4f, laneWhite * 0.2f));
            laneDashes.Add(CreatePart("LaneDashR", PrimitiveType.Cube, null,
                new Vector3(2.2f, 0.02f, zPos), new Vector3(0.18f, 0.04f, 2.6f), laneWhite, 0.05f, 0.4f, laneWhite * 0.2f));
        }

        // Normal City Buildings with lit & unlit windows
        for (int i = 0; i < 13; i++)
        {
            float zPos = -10f + (i * 8.2f);
            buildings.Add(CreateCityBuilding(-15.5f, zPos));
            buildings.Add(CreateCityBuilding(15.5f, zPos));
        }

        // Street Trees along both footpaths
        for (int i = 0; i < 10; i++)
        {
            float zPos = -8f + (i * 10.5f);
            trees.Add(CreateTree(-8.4f, zPos));
            trees.Add(CreateTree(8.4f, zPos + 5f));
        }

        // Streetlights along the footpath edges
        for (int i = 0; i < 6; i++)
        {
            float zPos = -4f + (i * 18f);
            streetlights.Add(CreateStreetlight(-7.5f, zPos));
            streetlights.Add(CreateStreetlight(7.5f, zPos + 9f));
        }

        // Walking Pedestrians on both footpaths
        for (int i = 0; i < 8; i++)
        {
            float zPos = -5f + (i * 12f);
            pedestrians.Add(CreatePedestrian(Random.Range(-11.2f, -9.6f), zPos));
            pedestrians.Add(CreatePedestrian(Random.Range(9.6f, 11.2f), zPos + 6f));
        }

        // Player Car
        if (playerCarPrefab != null)
        {
            playerCar = Instantiate(playerCarPrefab);
            playerCar.name = "PlayerCar";
            AddHeadlightBeams(playerCar, true);
        }
        else
        {
            playerCar = CreateRealisticCar("PlayerCar", new Color(0.05f, 0.45f, 0.75f), uiCyan, true);
        }

        playerCar.transform.position = new Vector3(0f, groundY, -8f);
        playerCollider = playerCar.GetComponent<BoxCollider>();
        if (playerCollider == null)
        {
            playerCollider = playerCar.AddComponent<BoxCollider>();
            playerCollider.center = new Vector3(0f, 0.65f, 0f);
            playerCollider.size = new Vector3(1.85f, 1.1f, 4.1f);
        }

        transform.position = playerCar.transform.position + cameraOffset;
        transform.LookAt(playerCar.transform.position + new Vector3(0f, 1.2f, 10f));
    }

    GameObject CreateCloud(float xPos, float yPos, float zPos)
    {
        GameObject cloud = new GameObject("Cloud");
        cloud.transform.position = new Vector3(xPos, yPos, zPos);

        Color baseCloud = new Color(0.2f, 0.22f, 0.3f);
        Vector3[] offsets = {
            new Vector3(0f, 0f, 0f),
            new Vector3(-2.8f, -0.4f, 0.4f),
            new Vector3(2.9f, -0.3f, -0.3f),
            new Vector3(0.8f, 0.9f, 0.2f)
        };
        Vector3[] scales = {
            new Vector3(5.5f, 2.4f, 3.6f),
            new Vector3(4.0f, 1.9f, 3.0f),
            new Vector3(4.2f, 2.0f, 3.1f),
            new Vector3(3.6f, 1.8f, 2.8f)
        };

        for (int i = 0; i < offsets.Length; i++)
        {
            GameObject puff = CreatePart("CloudPuff", PrimitiveType.Sphere, cloud.transform,
                offsets[i], scales[i], baseCloud, 0f, 0.05f, Color.black);
            cloudRenderers.Add(puff.GetComponent<Renderer>());
        }

        return cloud;
    }

    void UpdateWeatherAndTime(float t)
    {
        // t goes from 0 (Night) -> 0.5 (Sunrise) -> 1 (Morning)
        Color currentSky;
        Color currentSunColor;
        Color currentCloudColor;
        float currentSunIntensity;

        if (t < 0.5f)
        {
            float p = t / 0.5f;
            currentSky = Color.Lerp(nightSky, sunriseSky, p);
            currentSunColor = Color.Lerp(new Color(0.55f, 0.65f, 0.95f), new Color(1f, 0.68f, 0.38f), p);
            currentCloudColor = Color.Lerp(new Color(0.14f, 0.16f, 0.24f), new Color(1f, 0.72f, 0.58f), p);
            currentSunIntensity = Mathf.Lerp(0.25f, 0.9f, p);
        }
        else
        {
            float p = (t - 0.5f) / 0.5f;
            currentSky = Color.Lerp(sunriseSky, morningSky, p);
            currentSunColor = Color.Lerp(new Color(1f, 0.68f, 0.38f), new Color(1f, 0.97f, 0.88f), p);
            currentCloudColor = Color.Lerp(new Color(1f, 0.72f, 0.58f), Color.white, p);
            currentSunIntensity = Mathf.Lerp(0.9f, 1.4f, p);
        }

        if (mainCam != null) mainCam.backgroundColor = currentSky;
        RenderSettings.fogColor = currentSky;

        // Rise the sun disc from below the horizon into the morning sky
        if (sunVisual != null)
        {
            float sunY = Mathf.Lerp(-12f, 28f, t);
            float sunX = Mathf.Lerp(18f, -8f, t);
            sunVisual.transform.position = new Vector3(sunX, sunY, 96f);
        }

        // Update directional light angle & brightness
        if (sunLight != null)
        {
            sunLight.color = currentSunColor;
            sunLight.intensity = currentSunIntensity;
            float sunPitch = Mathf.Lerp(12f, 48f, t);
            sunLight.transform.rotation = Quaternion.Euler(sunPitch, -25f, 0f);
        }

        // Tint clouds to match time of day
        foreach (Renderer r in cloudRenderers)
        {
            if (r != null) r.material.color = currentCloudColor;
        }

        // Gradually dim streetlights & car headlights as morning arrives
        float nightFactor = Mathf.Clamp01(1f - ((t - 0.35f) / 0.45f));
        foreach (Light l in streetlightBeams)
        {
            if (l != null) l.intensity = streetlightIntensity * nightFactor;
        }
        foreach (Light l in playerHeadlights)
        {
            if (l != null) l.intensity = playerHeadlightIntensity * Mathf.Lerp(0.15f, 1f, nightFactor);
        }
    }

    GameObject CreateStreetlight(float xPos, float zPos)
    {
        GameObject lamp = new GameObject("Streetlight");
        lamp.transform.position = new Vector3(xPos, 0.3f, zPos);

        float inward = xPos < 0 ? 1f : -1f;
        Color poleMetal = new Color(0.18f, 0.19f, 0.22f);
        Color warmGlow = new Color(1f, 0.86f, 0.58f);

        CreatePart("Pole", PrimitiveType.Cylinder, lamp.transform,
            new Vector3(0f, 3.25f, 0f), new Vector3(0.16f, 3.25f, 0.16f), poleMetal, 0.7f, 0.5f, Color.black);
        CreatePart("Arm", PrimitiveType.Cube, lamp.transform,
            new Vector3(inward * 0.9f, 6.42f, 0f), new Vector3(1.85f, 0.12f, 0.12f), poleMetal, 0.7f, 0.5f, Color.black);
        CreatePart("LampFixture", PrimitiveType.Cube, lamp.transform,
            new Vector3(inward * 1.65f, 6.36f, 0f), new Vector3(0.6f, 0.12f, 0.32f), poleMetal, 0.6f, 0.4f, Color.black);
        CreatePart("Bulb", PrimitiveType.Cube, lamp.transform,
            new Vector3(inward * 1.65f, 6.28f, 0f), new Vector3(0.48f, 0.08f, 0.24f), warmGlow, 0.1f, 0.8f, warmGlow * 2.5f);

        Light beam = CreateSpotlight(lamp.transform, "StreetlightBeam", new Vector3(inward * 1.65f, 6.15f, 0f),
            Quaternion.Euler(90f, 0f, 0f), warmGlow, streetlightIntensity, 16f, 88f);
        streetlightBeams.Add(beam);

        return lamp;
    }

    GameObject CreateCityBuilding(float baseX, float zPos)
    {
        GameObject bldg = new GameObject("CityBuilding");
        float height = Random.Range(9f, 22f);
        float width = Random.Range(5.5f, 7.2f);
        float depth = Random.Range(5.5f, 7.2f);
        bldg.transform.position = new Vector3(baseX, 0.3f, zPos);

        Color[] wallColors = {
            new Color(0.24f, 0.25f, 0.28f),
            new Color(0.32f, 0.28f, 0.25f),
            new Color(0.28f, 0.22f, 0.2f),
            new Color(0.18f, 0.2f, 0.24f),
            new Color(0.35f, 0.35f, 0.36f)
        };
        Color wallColor = wallColors[Random.Range(0, wallColors.Length)];

        CreatePart("Walls", PrimitiveType.Cube, bldg.transform,
            new Vector3(0f, height / 2f, 0f), new Vector3(width, height, depth), wallColor, 0.08f, 0.25f, Color.black);
        CreatePart("RoofLedge", PrimitiveType.Cube, bldg.transform,
            new Vector3(0f, height + 0.15f, 0f), new Vector3(width + 0.25f, 0.3f, depth + 0.25f),
            wallColor * 0.7f, 0.05f, 0.2f, Color.black);

        float faceX = baseX < 0 ? (width / 2f + 0.03f) : -(width / 2f + 0.03f);
        int floors = Mathf.FloorToInt((height - 2f) / 2.2f);
        int cols = 3;

        Color windowOff = new Color(0.06f, 0.08f, 0.12f);
        Color warmLight = new Color(1f, 0.88f, 0.55f);
        Color coolLight = new Color(0.8f, 0.92f, 1f);

        for (int f = 0; f < floors; f++)
        {
            float y = 2.4f + (f * 2.2f);
            for (int c = 0; c < cols; c++)
            {
                float zOffset = (c - 1) * (depth * 0.28f);
                bool lightOn = Random.value < 0.42f;
                Color winColor = lightOn ? (Random.value < 0.7f ? warmLight : coolLight) : windowOff;
                Color winGlow = lightOn ? winColor * 1.4f : Color.black;

                CreatePart("Window", PrimitiveType.Cube, bldg.transform,
                    new Vector3(faceX, y, zOffset), new Vector3(0.06f, 1.1f, 1.05f),
                    winColor, 0.1f, 0.85f, winGlow);
            }
        }

        return bldg;
    }

    GameObject CreateTree(float xPos, float zPos)
    {
        GameObject tree = new GameObject("CityTree");
        tree.transform.position = new Vector3(xPos, 0.3f, zPos);

        Color barkColor = new Color(0.24f, 0.16f, 0.1f);
        Color leafDark = new Color(0.08f, 0.28f, 0.1f);
        Color leafLight = new Color(0.12f, 0.36f, 0.14f);

        float trunkHeight = Random.Range(2.0f, 2.8f);
        CreatePart("Trunk", PrimitiveType.Cylinder, tree.transform,
            new Vector3(0f, trunkHeight / 2f, 0f), new Vector3(0.35f, trunkHeight / 2f, 0.35f),
            barkColor, 0.02f, 0.1f, Color.black);
        CreatePart("FoliageBase", PrimitiveType.Sphere, tree.transform,
            new Vector3(0f, trunkHeight + 0.7f, 0f), new Vector3(2.2f, 2.0f, 2.2f),
            leafDark, 0.02f, 0.15f, Color.black);
        CreatePart("FoliageTop", PrimitiveType.Sphere, tree.transform,
            new Vector3(0.2f, trunkHeight + 1.5f, -0.15f), new Vector3(1.5f, 1.4f, 1.5f),
            leafLight, 0.02f, 0.15f, Color.black);

        return tree;
    }

    PedestrianData CreatePedestrian(float xPos, float zPos)
    {
        GameObject person = new GameObject("Pedestrian");
        person.transform.position = new Vector3(xPos, 0.3f, zPos);

        Color[] shirtColors = {
            new Color(0.75f, 0.18f, 0.18f),
            new Color(0.18f, 0.45f, 0.78f),
            new Color(0.85f, 0.75f, 0.2f),
            new Color(0.2f, 0.65f, 0.35f),
            new Color(0.85f, 0.85f, 0.88f)
        };
        Color shirt = shirtColors[Random.Range(0, shirtColors.Length)];
        Color pants = new Color(0.12f, 0.14f, 0.2f);
        Color skin = new Color(0.85f, 0.68f, 0.54f);

        CreatePart("Head", PrimitiveType.Sphere, person.transform,
            new Vector3(0f, 1.58f, 0f), new Vector3(0.32f, 0.32f, 0.32f), skin, 0.05f, 0.3f, Color.black);
        CreatePart("Torso", PrimitiveType.Cube, person.transform,
            new Vector3(0f, 1.12f, 0f), new Vector3(0.45f, 0.62f, 0.26f), shirt, 0.05f, 0.2f, Color.black);

        GameObject leftHip = new GameObject("LeftHip");
        leftHip.transform.SetParent(person.transform, false);
        leftHip.transform.localPosition = new Vector3(-0.12f, 0.8f, 0f);
        CreatePart("LeftLeg", PrimitiveType.Cube, leftHip.transform,
            new Vector3(0f, -0.4f, 0f), new Vector3(0.16f, 0.8f, 0.18f), pants, 0.05f, 0.2f, Color.black);

        GameObject rightHip = new GameObject("RightHip");
        rightHip.transform.SetParent(person.transform, false);
        rightHip.transform.localPosition = new Vector3(0.12f, 0.8f, 0f);
        CreatePart("RightLeg", PrimitiveType.Cube, rightHip.transform,
            new Vector3(0f, -0.4f, 0f), new Vector3(0.16f, 0.8f, 0.18f), pants, 0.05f, 0.2f, Color.black);

        float dir = Random.value < 0.5f ? 1f : -1f;
        if (dir < 0f) person.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

        return new PedestrianData
        {
            obj = person,
            leftLeg = leftHip.transform,
            rightLeg = rightHip.transform,
            walkSpeed = Random.Range(1.4f, 2.4f),
            walkPhase = Random.Range(0f, 6.28f),
            walkDir = dir
        };
    }

    void AddHeadlightBeams(GameObject car, bool isPlayer)
    {
        if (isPlayer)
        {
            Color beamColor = new Color(0.88f, 0.96f, 1f);
            Light l = CreateSpotlight(car.transform, "PlayerHeadlightL", new Vector3(-0.68f, 0.72f, 2.15f),
                Quaternion.Euler(14f, -3f, 0f), beamColor, playerHeadlightIntensity, playerHeadlightRange, 68f);
            Light r = CreateSpotlight(car.transform, "PlayerHeadlightR", new Vector3(0.68f, 0.72f, 2.15f),
                Quaternion.Euler(14f, 3f, 0f), beamColor, playerHeadlightIntensity, playerHeadlightRange, 68f);
            playerHeadlights.Add(l);
            playerHeadlights.Add(r);
        }
        else
        {
            Color beamColor = new Color(1f, 0.92f, 0.7f);
            float nightFactor = Mathf.Clamp01(1f - ((timeOfDay - 0.35f) / 0.45f));
            CreateSpotlight(car.transform, "TrafficHeadlightBeam", new Vector3(0f, 0.65f, -2.15f),
                Quaternion.Euler(12f, 180f, 0f), beamColor, trafficHeadlightIntensity * Mathf.Lerp(0.15f, 1f, nightFactor), 28f, 55f);
        }
    }

    Light CreateSpotlight(Transform parent, string lightName, Vector3 localPos, Quaternion localRot,
        Color color, float intensity, float range, float spotAngle)
    {
        GameObject lightObj = new GameObject(lightName);
        lightObj.transform.SetParent(parent, false);
        lightObj.transform.localPosition = localPos;
        lightObj.transform.localRotation = localRot;

        Light spot = lightObj.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.color = color;
        spot.intensity = intensity;
        spot.range = range;
        spot.spotAngle = spotAngle;
        spot.innerSpotAngle = spotAngle * 0.45f;
        spot.shadows = LightShadows.None;
        return spot;
    }

    GameObject CreateRealisticCar(string carName, Color paintColor, Color accentGlow, bool isPlayer)
    {
        GameObject car = new GameObject(carName);
        float dirSign = isPlayer ? 1f : -1f;

        Color carbonFiber = new Color(0.06f, 0.06f, 0.08f);
        Color darkGlass = new Color(0.03f, 0.05f, 0.09f);
        Color tireRubber = new Color(0.04f, 0.04f, 0.05f);
        Color alloySilver = new Color(0.75f, 0.78f, 0.85f);

        CreatePart("LowerSkirt", PrimitiveType.Cube, car.transform,
            new Vector3(0f, 0.28f, 0f), new Vector3(1.98f, 0.22f, 4.25f), carbonFiber, 0.4f, 0.6f, Color.black);
        CreatePart("MainBody", PrimitiveType.Cube, car.transform,
            new Vector3(0f, 0.52f, 0f), new Vector3(1.92f, 0.36f, 4.15f), paintColor, 0.85f, 0.9f, Color.black);

        GameObject hood = CreatePart("Hood", PrimitiveType.Cube, car.transform,
            new Vector3(0f, 0.68f, 1.25f * dirSign), new Vector3(1.78f, 0.18f, 1.55f), paintColor, 0.85f, 0.92f, Color.black);
        hood.transform.localRotation = Quaternion.Euler(8f * dirSign, 0f, 0f);

        CreatePart("Roof", PrimitiveType.Cube, car.transform,
            new Vector3(0f, 0.98f, -0.25f * dirSign), new Vector3(1.46f, 0.32f, 1.45f), paintColor, 0.85f, 0.9f, Color.black);

        GameObject windshield = CreatePart("Windshield", PrimitiveType.Cube, car.transform,
            new Vector3(0f, 0.88f, 0.62f * dirSign), new Vector3(1.48f, 0.36f, 0.75f), darkGlass, 0.3f, 0.98f, Color.black);
        windshield.transform.localRotation = Quaternion.Euler(32f * dirSign, 0f, 0f);

        GameObject rearWindow = CreatePart("RearWindow", PrimitiveType.Cube, car.transform,
            new Vector3(0f, 0.86f, -1.15f * dirSign), new Vector3(1.46f, 0.32f, 0.85f), darkGlass, 0.3f, 0.98f, Color.black);
        rearWindow.transform.localRotation = Quaternion.Euler(-26f * dirSign, 0f, 0f);

        CreatePart("MirrorL", PrimitiveType.Cube, car.transform,
            new Vector3(-1.02f, 0.78f, 0.45f * dirSign), new Vector3(0.22f, 0.11f, 0.18f), paintColor, 0.8f, 0.9f, Color.black);
        CreatePart("MirrorR", PrimitiveType.Cube, car.transform,
            new Vector3(1.02f, 0.78f, 0.45f * dirSign), new Vector3(0.22f, 0.11f, 0.18f), paintColor, 0.8f, 0.9f, Color.black);

        CreatePart("SpoilerStrutL", PrimitiveType.Cube, car.transform,
            new Vector3(-0.62f, 0.82f, -1.88f * dirSign), new Vector3(0.08f, 0.28f, 0.2f), carbonFiber, 0.5f, 0.6f, Color.black);
        CreatePart("SpoilerStrutR", PrimitiveType.Cube, car.transform,
            new Vector3(0.62f, 0.82f, -1.88f * dirSign), new Vector3(0.08f, 0.28f, 0.2f), carbonFiber, 0.5f, 0.6f, Color.black);
        CreatePart("SpoilerWing", PrimitiveType.Cube, car.transform,
            new Vector3(0f, 0.96f, -1.94f * dirSign), new Vector3(1.94f, 0.07f, 0.32f), carbonFiber, 0.5f, 0.75f, Color.black);

        GameObject exhL = CreatePart("ExhaustL", PrimitiveType.Cylinder, car.transform,
            new Vector3(-0.48f, 0.25f, -2.14f * dirSign), new Vector3(0.14f, 0.18f, 0.14f), alloySilver, 0.95f, 0.9f, Color.black);
        exhL.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        GameObject exhR = CreatePart("ExhaustR", PrimitiveType.Cylinder, car.transform,
            new Vector3(0.48f, 0.25f, -2.14f * dirSign), new Vector3(0.14f, 0.18f, 0.14f), alloySilver, 0.95f, 0.9f, Color.black);
        exhR.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        float[] wx = { -0.96f, 0.96f };
        float[] wz = { -1.28f, 1.28f };
        foreach (float x in wx)
        {
            foreach (float z in wz)
            {
                GameObject tire = CreatePart("Tire", PrimitiveType.Cylinder, car.transform,
                    new Vector3(x, 0.33f, z), new Vector3(0.66f, 0.22f, 0.66f), tireRubber, 0.05f, 0.2f, Color.black);
                tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

                GameObject rim = CreatePart("Rim", PrimitiveType.Cylinder, car.transform,
                    new Vector3(x + (Mathf.Sign(x) * 0.03f), 0.33f, z), new Vector3(0.42f, 0.21f, 0.42f), alloySilver, 0.95f, 0.95f, Color.black);
                rim.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
        }

        float frontZ = 2.08f * dirSign;
        float rearZ = -2.08f * dirSign;
        Color headColor = isPlayer ? new Color(0.88f, 0.96f, 1f) : new Color(1f, 0.95f, 0.75f);
        Color tailColor = new Color(1f, 0.08f, 0.12f);

        CreatePart("Grille", PrimitiveType.Cube, car.transform,
            new Vector3(0f, 0.36f, frontZ), new Vector3(1.1f, 0.2f, 0.08f), carbonFiber, 0.3f, 0.4f, Color.black);
        CreatePart("HeadlightL", PrimitiveType.Cube, car.transform,
            new Vector3(-0.68f, 0.54f, frontZ), new Vector3(0.46f, 0.11f, 0.08f), headColor, 0.1f, 0.9f, headColor * 2.8f);
        CreatePart("HeadlightR", PrimitiveType.Cube, car.transform,
            new Vector3(0.68f, 0.54f, frontZ), new Vector3(0.46f, 0.11f, 0.08f), headColor, 0.1f, 0.9f, headColor * 2.8f);
        CreatePart("TaillightBar", PrimitiveType.Cube, car.transform,
            new Vector3(0f, 0.56f, rearZ), new Vector3(1.78f, 0.11f, 0.08f), tailColor, 0.1f, 0.9f, tailColor * 2.6f);

        AddHeadlightBeams(car, isPlayer);

        return car;
    }

    GameObject CreatePart(string partName, PrimitiveType type, Transform parent,
        Vector3 localPos, Vector3 scale, Color baseColor, float metallic, float smoothness, Color emissionColor)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = partName;
        Destroy(obj.GetComponent<Collider>());
        if (parent != null) obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = scale;

        Material mat = obj.GetComponent<Renderer>().material;
        mat.color = baseColor;
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

        if (emissionColor != Color.black)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissionColor);
        }
        return obj;
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (isGameOver)
        {
            if (kb.rKey.wasPressedThisFrame) RestartGame();
            return;
        }

        // Advance Night -> Sunrise -> Morning transition
        if (timeOfDay < 1f && nightToMorningSeconds > 0f)
        {
            timeOfDay = Mathf.Clamp01(timeOfDay + (Time.deltaTime / nightToMorningSeconds));
            UpdateWeatherAndTime(timeOfDay);
        }

        // Steering
        float dir = 0f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) dir -= 1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) dir += 1f;

        Vector3 pos = playerCar.transform.position;
        pos.x = Mathf.Clamp(pos.x + (dir * playerSpeed * Time.deltaTime), -roadBoundary, roadBoundary);

        // Jump
        if (kb.spaceKey.wasPressedThisFrame && isGrounded)
        {
            verticalVelocity = jumpForce;
            isGrounded = false;
        }

        if (!isGrounded)
        {
            verticalVelocity += gravity * Time.deltaTime;
            pos.y += verticalVelocity * Time.deltaTime;
            if (pos.y <= groundY)
            {
                pos.y = groundY;
                verticalVelocity = 0f;
                isGrounded = true;
            }
        }

        playerCar.transform.position = pos;

        // Smooth car tilt & pitch
        float targetRoll = -dir * 8f;
        float targetPitch = isGrounded ? 0f : Mathf.Clamp(-verticalVelocity * 1.4f, -18f, 15f);
        Quaternion targetRot = Quaternion.Euler(targetPitch, dir * 6f, targetRoll);
        playerCar.transform.rotation = Quaternion.Lerp(playerCar.transform.rotation, targetRot, Time.deltaTime * 10f);

        // Score & Speed
        score += Time.deltaTime * 12f;
        float currentSpeed = baseTrafficSpeed + (score * 0.04f);

        // Dynamically rev exhaust pitch
        if (exhaustSource != null)
        {
            exhaustSource.volume = exhaustVolume;
            float speedPitch = Mathf.Clamp(0.85f + (score * 0.0012f), 0.85f, 1.55f);
            float jumpRev = isGrounded ? 0f : 0.2f;
            exhaustSource.pitch = Mathf.Lerp(exhaustSource.pitch, speedPitch + jumpRev, Time.deltaTime * 6f);
        }

        // Slowly drift clouds across the sky
        foreach (GameObject cloud in clouds)
        {
            cloud.transform.Translate(new Vector3(0.4f, 0f, -currentSpeed * 0.12f) * Time.deltaTime, Space.World);
            if (cloud.transform.position.z < -20f)
            {
                Vector3 p = cloud.transform.position;
                p.z += 115f;
                p.x = Random.Range(-42f, 42f);
                cloud.transform.position = p;
            }
        }

        // Scroll Lane Dashes
        foreach (GameObject dash in laneDashes)
        {
            dash.transform.Translate(Vector3.back * currentSpeed * Time.deltaTime, Space.World);
            if (dash.transform.position.z < -18f)
            {
                Vector3 p = dash.transform.position;
                p.z += 96f;
                dash.transform.position = p;
            }
        }

        // Scroll City Buildings
        foreach (GameObject bldg in buildings)
        {
            bldg.transform.Translate(Vector3.back * (currentSpeed * 0.85f) * Time.deltaTime, Space.World);
            if (bldg.transform.position.z < -22f)
            {
                Vector3 p = bldg.transform.position;
                p.z += 106.6f;
                bldg.transform.position = p;
            }
        }

        // Scroll Street Trees
        foreach (GameObject tree in trees)
        {
            tree.transform.Translate(Vector3.back * (currentSpeed * 0.85f) * Time.deltaTime, Space.World);
            if (tree.transform.position.z < -20f)
            {
                Vector3 p = tree.transform.position;
                p.z += 105f;
                tree.transform.position = p;
            }
        }

        // Scroll Streetlights
        foreach (GameObject lamp in streetlights)
        {
            lamp.transform.Translate(Vector3.back * (currentSpeed * 0.85f) * Time.deltaTime, Space.World);
            if (lamp.transform.position.z < -20f)
            {
                Vector3 p = lamp.transform.position;
                p.z += 108f;
                lamp.transform.position = p;
            }
        }

        // Move & Animate Walking Pedestrians
        foreach (PedestrianData ped in pedestrians)
        {
            float relativeSpeed = (currentSpeed * 0.85f) - (ped.walkDir * ped.walkSpeed);
            ped.obj.transform.Translate(Vector3.back * relativeSpeed * Time.deltaTime, Space.World);

            ped.walkPhase += Time.deltaTime * ped.walkSpeed * 5.5f;
            float legSwing = Mathf.Sin(ped.walkPhase) * 28f;
            ped.leftLeg.localRotation = Quaternion.Euler(legSwing, 0f, 0f);
            ped.rightLeg.localRotation = Quaternion.Euler(-legSwing, 0f, 0f);

            if (ped.obj.transform.position.z < -20f)
            {
                Vector3 p = ped.obj.transform.position;
                p.z += 105f;
                ped.obj.transform.position = p;
            }
        }

        // Spawn Oncoming Traffic Cars
        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval)
        {
            SpawnTrafficCar();
            spawnTimer = 0f;
        }

        // Move Traffic (forward + lane changing) & Check Collisions
        Bounds pBounds = playerCollider.bounds;
        for (int i = trafficCars.Count - 1; i >= 0; i--)
        {
            TrafficCarData data = trafficCars[i];
            Vector3 cPos = data.obj.transform.position;

            cPos.z -= currentSpeed * data.speedMultiplier * Time.deltaTime;

            float steerTilt = 0f;
            if (data.willChangeLane && cPos.z <= data.laneChangeZ)
            {
                data.hasStartedLaneChange = true;
            }

            if (data.hasStartedLaneChange)
            {
                float diff = data.targetLaneX - cPos.x;
                if (Mathf.Abs(diff) > 0.05f)
                {
                    float step = Mathf.Sign(diff) * trafficLaneChangeSpeed * Time.deltaTime;
                    if (Mathf.Abs(step) > Mathf.Abs(diff)) step = diff;
                    cPos.x += step;
                    steerTilt = Mathf.Sign(diff);
                }
                else
                {
                    cPos.x = data.targetLaneX;
                }
            }

            data.obj.transform.position = cPos;

            Quaternion trafficRot = Quaternion.Euler(0f, -steerTilt * 10f, steerTilt * 6f);
            data.obj.transform.rotation = Quaternion.Lerp(data.obj.transform.rotation, trafficRot, Time.deltaTime * 8f);

            if (data.col != null && pBounds.Intersects(data.col.bounds))
            {
                isGameOver = true;
                if (exhaustSource != null) exhaustSource.Stop();
                PlayCrashSound();

                if (score > highScore)
                {
                    highScore = score;
                    PlayerPrefs.SetFloat("CyberHighScore", highScore);
                }
                return;
            }

            if (cPos.z < -20f)
            {
                Destroy(data.obj);
                trafficCars.RemoveAt(i);
            }
        }
    }

    void LateUpdate()
    {
        if (playerCar == null) return;

        Vector3 desiredPos = playerCar.transform.position + cameraOffset;
        transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * cameraSmoothSpeed);

        Vector3 lookTarget = playerCar.transform.position + new Vector3(0f, 1.2f, 10f);
        Quaternion desiredRot = Quaternion.LookRotation(lookTarget - transform.position);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, Time.deltaTime * cameraSmoothSpeed);
    }

    void SpawnTrafficCar()
    {
        int startLaneIndex = Random.Range(0, lanePositions.Length);
        float startX = lanePositions[startLaneIndex];

        GameObject enemy;
        if (trafficCarPrefabs != null && trafficCarPrefabs.Length > 0)
        {
            GameObject prefab = trafficCarPrefabs[Random.Range(0, trafficCarPrefabs.Length)];
            enemy = Instantiate(prefab);
            enemy.name = "TrafficCar";
            AddHeadlightBeams(enemy, false);
        }
        else
        {
            Color[] paintPalette = {
                new Color(0.65f, 0.05f, 0.15f),
                new Color(0.75f, 0.25f, 0.02f),
                new Color(0.35f, 0.05f, 0.55f),
                new Color(0.75f, 0.6f, 0.05f),
                new Color(0.18f, 0.2f, 0.24f)
            };
            Color chosenPaint = paintPalette[Random.Range(0, paintPalette.Length)];
            enemy = CreateRealisticCar("TrafficCar", chosenPaint, uiYellow, false);
        }

        enemy.transform.position = new Vector3(startX, 0f, 75f);

        BoxCollider col = enemy.GetComponent<BoxCollider>();
        if (col == null)
        {
            col = enemy.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.65f, 0f);
            col.size = new Vector3(1.85f, 1.1f, 4.1f);
        }

        bool willSwitch = Random.value < 0.5f;
        int targetLaneIndex = startLaneIndex;
        if (willSwitch)
        {
            if (startLaneIndex == 0) targetLaneIndex = 1;
            else if (startLaneIndex == 2) targetLaneIndex = 1;
            else targetLaneIndex = Random.value < 0.5f ? 0 : 2;
        }

        TrafficCarData data = new TrafficCarData
        {
            obj = enemy,
            col = col,
            speedMultiplier = Random.Range(0.9f, 1.45f),
            targetLaneX = lanePositions[targetLaneIndex],
            laneChangeZ = Random.Range(18f, 45f),
            willChangeLane = willSwitch,
            hasStartedLaneChange = false
        };

        trafficCars.Add(data);
    }

    void RestartGame()
    {
        foreach (TrafficCarData data in trafficCars) Destroy(data.obj);
        trafficCars.Clear();

        playerCar.transform.position = new Vector3(0f, groundY, -8f);
        playerCar.transform.rotation = Quaternion.identity;
        transform.position = playerCar.transform.position + cameraOffset;
        verticalVelocity = 0f;
        isGrounded = true;
        score = 0f;
        spawnTimer = 0f;
        timeOfDay = 0f;
        UpdateWeatherAndTime(0f);
        isGameOver = false;

        if (exhaustSource != null)
        {
            exhaustSource.pitch = 0.85f;
            exhaustSource.Play();
        }
    }

    void OnGUI()
    {
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 26;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = uiCyan;
        GUI.Label(new Rect(20, 20, 350, 40), "SCORE: " + Mathf.FloorToInt(score), style);

        style.fontSize = 18;
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(20, 55, 350, 30), "BEST: " + Mathf.FloorToInt(highScore), style);

        if (isGameOver)
        {
            style.alignment = TextAnchor.MiddleCenter;
            style.fontSize = 38;
            style.normal.textColor = uiYellow;
            GUI.Label(
                new Rect(0, Screen.height / 2 - 70, Screen.width, 140),
                "WRECKED!\nFINAL SCORE: " + Mathf.FloorToInt(score) + "\nPRESS [R] TO RESTART",
                style
            );
        }
    }
}
