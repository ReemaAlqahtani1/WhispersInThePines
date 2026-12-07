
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

    private void Awake()
    {
        // A new scene must not inherit a checkpoint from a previous run.
        ResetCheckpoint();
    }

    // Called after the full recording, or when its transcript is closed.
    public void ArmCheckpoint()
    {
        if (checkpointSaved) return;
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
