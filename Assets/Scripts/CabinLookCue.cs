using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// #4 Guidance: right after the lakeshore note (E2) is read, the camera shows
// the way to the cabin, then hands control back. Plays once.
// Two styles:
//   Fly Along Path - the camera travels the walkable path to the cabin like a video,
//                    stops on the cabin, then fades back to the detective.
//   Zoom           - the camera turns (from the View Point) and zooms on the cabin.
// Put it on any object that stays active (e.g. GameFlowManager) and drag the cabin into "Look Target".
public class CabinLookCue : MonoBehaviour
{
    public enum Style { FlyAlongPath, Zoom }

    [SerializeField] private Style style = Style.FlyAlongPath;
    [SerializeField] private Transform lookTarget;          // the cabin
    [SerializeField] private float lookHeight = 1.5f;       // aim a little above the cabin's pivot
    [SerializeField] private float delayAfterNote = 0.4f;
    [SerializeField] private float holdSeconds = 2f;        // time spent looking at the cabin at the end

    [Header("Fly Along Path")]
    [Tooltip("Camera speed along the path (metres per second).")]
    [SerializeField] private float flySpeed = 22f;
    [Tooltip("Camera height above the path.")]
    [SerializeField] private float flyHeight = 3f;
    [Tooltip("The camera stops this far before the cabin.")]
    [SerializeField] private float stopBeforeCabin = 12f;
    [SerializeField] private float fadeSeconds = 0.4f;
    [Tooltip("The camera never goes closer than this to the ground, rocks or trees under it.")]
    [SerializeField] private float minGroundClearance = 2f;

    [Header("Zoom")]
    [Tooltip("Optional: an empty object placed where the cabin is clearly visible.")]
    [SerializeField] private Transform viewPoint;
    [SerializeField] private float riseHeight = 6f;
    [Tooltip("Camera Field of View during the shot. Smaller = closer. 0 = no zoom.")]
    [SerializeField] private float zoomFieldOfView = 22f;
    [SerializeField] private float turnSeconds = 1.5f;

    [Header("Cabin light during the shot")]
    [Tooltip("Lights that get brighter during the shot (e.g. CabinWindowGlow).")]
    [SerializeField] private Light[] shotLights;
    [SerializeField] private float shotBrightness = 4f;
    [Tooltip("Fog during the shot. 1 = no change, 0.35 = 35% of the fog.")]
    [SerializeField, Range(0f, 1f)] private float fogDuringShot = 0.35f;

    private CarClueInteraction clues;
    private InvestigatorController player;
    private bool done;
    private float fade;   // 0..1 black overlay

    private void Start()
    {
        clues = FindFirstObjectByType<CarClueInteraction>();
        player = FindFirstObjectByType<InvestigatorController>();
    }

    private void Update()
    {
        if (done || clues == null || lookTarget == null) return;
        if (!clues.HasEvidence("E2 - Lakeshore note")) return;
        if (LakeNoteInteraction.IsInspecting || clues.InteractionBusy || PauseMenu.Paused) return;
        done = true;
        StartCoroutine(Play());
    }

    // For testing: in Play mode, click the ⋮ on this component → "Test Cabin Shot".
    [ContextMenu("Test Cabin Shot")]
    private void TestShot()
    {
        if (!Application.isPlaying) return;
        if (player == null) player = FindFirstObjectByType<InvestigatorController>();
        StartCoroutine(Play());
    }

    private IEnumerator Play()
    {
        yield return new WaitForSeconds(delayAfterNote);

        Camera cam = Camera.main;
        if (cam == null) yield break;
        DetectiveCameraFollow follow = cam.GetComponent<DetectiveCameraFollow>();
        bool followWasOn = follow != null && follow.enabled;
        bool playerWasOn = player != null && player.enabled;

        if (player != null)
        {
            player.enabled = false;
            Animator anim = player.GetComponentInChildren<Animator>();
            if (anim != null) anim.SetFloat("Speed", 0f);
        }
        if (follow != null) follow.enabled = false;

        Vector3 startPos = cam.transform.position;
        Quaternion startRot = cam.transform.rotation;
        float startFov = cam.fieldOfView;

        StartLights();

        bool flew = false;
        if (style == Style.FlyAlongPath)
        {
            Vector3[] path = BuildPath();
            if (path != null) { flew = true; yield return Fly(cam, path); }
        }
        if (!flew) yield return Zoom(cam, startPos, startRot, startFov);

        // Back to the detective.
        if (flew) yield return Fade(1f);
        lightTarget = 0f;
        cam.transform.SetPositionAndRotation(startPos, startRot);
        cam.fieldOfView = startFov;
        if (follow != null) follow.enabled = followWasOn;
        if (player != null) player.enabled = playerWasOn;
        if (flew) yield return Fade(0f);
        StopLights();
    }

    // ---------- Fly Along Path ----------

    private Vector3[] BuildPath()
    {
        if (player == null) return null;
        if (!NavMesh.SamplePosition(player.transform.position, out NavMeshHit a, 4f, NavMesh.AllAreas)) return null;
        if (!NavMesh.SamplePosition(lookTarget.position, out NavMeshHit b, 15f, NavMesh.AllAreas)) return null;
        NavMeshPath path = new NavMeshPath();
        if (!NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) || path.corners.Length < 2) return null;
        return path.corners;
    }

    private IEnumerator Fly(Camera cam, Vector3[] corners)
    {
        // Cumulative distances along the path.
        float[] dist = new float[corners.Length];
        for (int i = 1; i < corners.Length; i++) dist[i] = dist[i - 1] + Vector3.Distance(corners[i - 1], corners[i]);
        float total = Mathf.Max(0f, dist[dist.Length - 1] - stopBeforeCabin);

        Vector3 cabin = lookTarget.position + Vector3.up * lookHeight;

        // Short blend from the follow camera onto the path.
        Vector3 fromPos = cam.transform.position;
        Quaternion fromRot = cam.transform.rotation;
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 0.6f);
            Vector3 p = PointAt(corners, dist, 0f) + Vector3.up * flyHeight;
            cam.transform.SetPositionAndRotation(Vector3.Lerp(fromPos, p, k),
                Quaternion.Slerp(fromRot, LookAhead(corners, dist, 0f, total, cabin), k));
            yield return null;
        }

        // Travel the path; ease in and out so it feels like a camera move.
        float duration = Mathf.Max(1f, total / Mathf.Max(1f, flySpeed));
        float smoothY = cam.transform.position.y;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float s = Mathf.SmoothStep(0f, 1f, t / duration) * total;
            Vector3 p = PointAt(corners, dist, s) + Vector3.up * flyHeight;
            // Follow the ground: the path only has corners, so between them the
            // terrain can rise above the camera. Keep it above the real ground.
            float ground = GroundHeight(p);
            float wantY = Mathf.Max(p.y, ground + flyHeight);
            smoothY = Mathf.Lerp(smoothY, wantY, 1f - Mathf.Exp(-6f * Time.deltaTime));
            p.y = Mathf.Max(smoothY, ground + minGroundClearance);
            Quaternion want = LookAhead(corners, dist, s, total, cabin);
            cam.transform.SetPositionAndRotation(p, Quaternion.Slerp(cam.transform.rotation, want, Time.deltaTime * 4f));
            yield return null;
        }

        // Settle on the cabin and hold.
        Quaternion onCabin = Quaternion.LookRotation(cabin - cam.transform.position, Vector3.up);
        Quaternion r0 = cam.transform.rotation;
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            cam.transform.rotation = Quaternion.Slerp(r0, onCabin, Mathf.SmoothStep(0f, 1f, t / 0.6f));
            yield return null;
        }
        yield return new WaitForSeconds(holdSeconds);
    }

    // Height of whatever is under this point (terrain, rocks, roofs).
    private float GroundHeight(Vector3 p)
    {
        float best = float.NegativeInfinity;
        if (Physics.Raycast(p + Vector3.up * 200f, Vector3.down, out RaycastHit hit, 400f, ~0, QueryTriggerInteraction.Ignore))
            best = hit.point.y;
        foreach (Terrain terrain in Terrain.activeTerrains)
        {
            Vector3 tp = terrain.transform.position, size = terrain.terrainData.size;
            if (p.x < tp.x || p.z < tp.z || p.x > tp.x + size.x || p.z > tp.z + size.z) continue;
            best = Mathf.Max(best, terrain.SampleHeight(p) + tp.y);
        }
        return float.IsNegativeInfinity(best) ? p.y - flyHeight : best;
    }

    private Vector3 PointAt(Vector3[] c, float[] d, float s)
    {
        for (int i = 1; i < c.Length; i++)
            if (s <= d[i]) return Vector3.Lerp(c[i - 1], c[i], (s - d[i - 1]) / Mathf.Max(0.001f, d[i] - d[i - 1]));
        return c[c.Length - 1];
    }

    // Look a little ahead along the path; near the end, turn towards the cabin.
    private Quaternion LookAhead(Vector3[] c, float[] d, float s, float total, Vector3 cabin)
    {
        Vector3 here = PointAt(c, d, s) + Vector3.up * flyHeight;
        Vector3 ahead = PointAt(c, d, s + 10f) + Vector3.up * (flyHeight * 0.6f);
        float nearEnd = Mathf.InverseLerp(total - 25f, total, s);
        Vector3 target = Vector3.Lerp(ahead, cabin, nearEnd);
        Vector3 dir = target - here;
        if (dir.sqrMagnitude < 0.01f) dir = cabin - here;
        return Quaternion.LookRotation(dir, Vector3.up);
    }

    // ---------- Zoom ----------

    private IEnumerator Zoom(Camera cam, Vector3 startPos, Quaternion startRot, float startFov)
    {
        Vector3 shotPos;
        if (viewPoint != null) shotPos = viewPoint.position;
        else
        {
            Vector3 basePos = player != null ? player.transform.position : startPos;
            Vector3 away = basePos - lookTarget.position; away.y = 0f;
            shotPos = basePos + Vector3.up * riseHeight + away.normalized * 2f;
        }
        Quaternion toCabin = Quaternion.LookRotation(lookTarget.position + Vector3.up * lookHeight - shotPos, Vector3.up);
        float shotFov = zoomFieldOfView > 0f ? zoomFieldOfView : startFov;

        yield return Move(cam, startPos, startRot, startFov, shotPos, toCabin, shotFov);
        yield return new WaitForSeconds(holdSeconds);
        lightTarget = 0f;
        yield return Move(cam, shotPos, toCabin, shotFov, startPos, startRot, startFov);
    }

    private IEnumerator Move(Camera cam, Vector3 fromPos, Quaternion fromRot, float fromFov,
                             Vector3 toPos, Quaternion toRot, float toFov)
    {
        for (float t = 0f; t < turnSeconds; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / turnSeconds);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(fromPos, toPos, k), Quaternion.Slerp(fromRot, toRot, k));
            cam.fieldOfView = Mathf.Lerp(fromFov, toFov, k);
            yield return null;
        }
        cam.transform.SetPositionAndRotation(toPos, toRot);
        cam.fieldOfView = toFov;
    }

    // ---------- Fade ----------

    private IEnumerator Fade(float to)
    {
        float from = fade;
        for (float t = 0f; t < fadeSeconds; t += Time.deltaTime)
        {
            fade = Mathf.Lerp(from, to, t / fadeSeconds);
            yield return null;
        }
        fade = to;
    }

    private void OnGUI()
    {
        if (fade <= 0f) return;
        GUI.depth = -1000;
        Color c = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, fade);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = c;
    }

    // ---------- Cabin lights + fog ----------

    private float[] baseIntensity, baseRange;
    private CabinLightFlicker[] flickers;
    private bool[] flickerWasOn;
    private float lightK, lightTarget, baseFog, baseFogEnd;
    private bool lightsBusy;

    private void StartLights()
    {
        int n = shotLights != null ? shotLights.Length : 0;
        baseIntensity = new float[n]; baseRange = new float[n];
        flickers = new CabinLightFlicker[n]; flickerWasOn = new bool[n];
        for (int i = 0; i < n; i++)
        {
            if (shotLights[i] == null) continue;
            baseIntensity[i] = shotLights[i].intensity;
            baseRange[i] = shotLights[i].range;
            flickers[i] = shotLights[i].GetComponent<CabinLightFlicker>();
            flickerWasOn[i] = flickers[i] != null && flickers[i].enabled;
            if (flickers[i] != null) flickers[i].enabled = false;
        }
        baseFog = RenderSettings.fogDensity;
        baseFogEnd = RenderSettings.fogEndDistance;
        lightK = 0f;
        lightTarget = 1f;
        lightsBusy = true;
        StartCoroutine(UpdateLights());
    }

    private IEnumerator UpdateLights()
    {
        while (lightsBusy)
        {
            lightK = Mathf.MoveTowards(lightK, lightTarget, Time.deltaTime / 1.2f);
            for (int i = 0; i < baseIntensity.Length; i++)
            {
                if (shotLights[i] == null) continue;
                shotLights[i].intensity = baseIntensity[i] * Mathf.Lerp(1f, shotBrightness, lightK);
                shotLights[i].range = baseRange[i] * Mathf.Lerp(1f, 1.5f, lightK);
            }
            float f = Mathf.Lerp(1f, fogDuringShot, lightK);
            RenderSettings.fogDensity = baseFog * f;
            if (f > 0.01f) RenderSettings.fogEndDistance = baseFogEnd / f;
            yield return null;
        }
    }

    private void StopLights()
    {
        lightsBusy = false;
        for (int i = 0; i < baseIntensity.Length; i++)
        {
            if (shotLights[i] == null) continue;
            shotLights[i].intensity = baseIntensity[i];
            shotLights[i].range = baseRange[i];
            if (flickers[i] != null) flickers[i].enabled = flickerWasOn[i];
        }
        RenderSettings.fogDensity = baseFog;
        RenderSettings.fogEndDistance = baseFogEnd;
    }
}
