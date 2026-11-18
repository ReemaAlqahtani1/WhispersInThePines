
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

    // Called after the E3 transcript is closed.
    public void ArmCheckpoint()
    {
        isArmed = true;
        Debug.Log("Cabin exit checkpoint is armed.");
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!isArmed || checkpointSaved)
            return;

        if (!other.CompareTag("Player"))
            return;

        SaveCheckpoint(other.transform);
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
