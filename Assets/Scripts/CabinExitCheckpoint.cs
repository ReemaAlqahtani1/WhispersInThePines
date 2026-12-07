
using UnityEngine;
using System;

public class CabinExitCheckpoint : MonoBehaviour
{
    public static event Action OnCheckpointSaved;

    public static bool HasCheckpoint { get; private set; }
    public static Vector3 SavedPlayerPosition { get; private set; }
    public static Quaternion SavedPlayerRotation { get; private set; }

    private bool isArmed;
    private bool checkpointSaved;
    private InvestigatorController trackedPlayer;
    private BoxCollider exitZone;
    private Vector3 armedPosition;

    private void Update()
    {
        if (!isArmed || checkpointSaved || trackedPlayer == null) return;
        // Check geometry directly as well as physics callbacks: a missed
        // trigger must not block the encounter and Retry forever.
        if (exitZone != null && exitZone.enabled)
        {
            Vector3 local = exitZone.transform.InverseTransformPoint(
                trackedPlayer.transform.position + Vector3.up) - exitZone.center;
            Vector3 half = exitZone.size * 0.5f;
            if (Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y
                && Mathf.Abs(local.z) <= half.z)
            {
                SaveCheckpoint(trackedPlayer.transform);
                return;
            }
        }
        Vector3 moved = trackedPlayer.transform.position - armedPosition;
        moved.y = 0f;
        if (moved.sqrMagnitude >= 144f)
        {
            Debug.Log("Exit trigger bypassed; saving return checkpoint after 12m of travel.", this);
            SaveCheckpoint(trackedPlayer.transform);
        }
    }

    private void Awake()
    {
        // A new scene must not inherit a checkpoint from a previous run.
        ResetCheckpoint();
    }

    // Called after the full recording, or when its transcript is closed.
    public void ArmCheckpoint()
    {
        if (checkpointSaved || isArmed) return;
        trackedPlayer = FindFirstObjectByType<InvestigatorController>();
        exitZone = GetComponent<BoxCollider>();
        if (trackedPlayer == null)
        {
            Debug.LogError("Cannot arm exit checkpoint: investigator is missing.", this);
            return;
        }
        armedPosition = trackedPlayer.transform.position;
        isArmed = true;
        Debug.Log("Cabin exit checkpoint is armed.");
    }

    private void OnTriggerEnter(Collider other) => TrySaveCheckpoint(other);

    // Also handles a player already overlapping the exit when E3 finishes.
    private void OnTriggerStay(Collider other) => TrySaveCheckpoint(other);

    private void TrySaveCheckpoint(Collider other)
    {
        if (!isArmed || checkpointSaved)
            return;

        InvestigatorController controller = other.GetComponentInParent<InvestigatorController>();
        if (controller == null || !controller.CompareTag("Player")) return;

        SaveCheckpoint(controller.transform);
    }

    private void SaveCheckpoint(Transform player)
    {
        SavedPlayerPosition = player.position;
        SavedPlayerRotation = player.rotation;
        HasCheckpoint = true;

        checkpointSaved = true;
        isArmed = false;

        Debug.Log("Cabin exit checkpoint saved!");

        // Notify the enemy system after the checkpoint is saved.
        OnCheckpointSaved?.Invoke();
    }

    public static void RestorePlayer(Transform player)
    {
        if (!HasCheckpoint || player == null)
            return;

        CharacterController controller =
            player.GetComponent<CharacterController>();

        if (controller != null)
            controller.enabled = false;

        player.SetPositionAndRotation(
            SavedPlayerPosition,
            SavedPlayerRotation
        );

        if (controller != null)
            controller.enabled = true;
    }

    // Call this when starting a completely fresh run.
    public static void ResetCheckpoint()
    {
        HasCheckpoint = false;
        SavedPlayerPosition = Vector3.zero;
        SavedPlayerRotation = Quaternion.identity;
    }
}
