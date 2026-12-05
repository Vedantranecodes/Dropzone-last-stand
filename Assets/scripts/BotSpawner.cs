using System;
using UnityEngine;

// DROPZONE: LAST STAND - Spawns bots from configured entries and optionally respawns them.
public class BotSpawner : MonoBehaviour
{
    [Serializable]
    public struct SpawnSlot
    {
        public Vector3 position;
        public Quaternion rotation;
        public BotProfile profile;
    }

    [Header("Prefab & Target")]
    public GameObject botPrefab;
    public Transform playerTarget;
    public GameObject[] dropLootPrefabs;

    [Header("Respawn Settings")]
    public bool respawnDeadBots = false;
    public float respawnDelay = 10f;

    [Header("Spawn Slots")]
    public SpawnSlot[] spawnSlots;

    float[] respawnTimers;
    bool[] awaitingRespawn;

    void Start()
    {
        if (playerTarget == null)
        {
            PlayerHealth player = FindAnyObjectByType<PlayerHealth>();
            if (player != null)
                playerTarget = player.transform;
        }

        if (spawnSlots == null || spawnSlots.Length == 0)
            return;

        respawnTimers = new float[spawnSlots.Length];
        awaitingRespawn = new bool[spawnSlots.Length];

        for (int i = 0; i < spawnSlots.Length; i++)
            SpawnSlotAt(i);
    }

    void Update()
    {
        if (!respawnDeadBots || awaitingRespawn == null)
            return;

        for (int i = 0; i < awaitingRespawn.Length; i++)
        {
            if (!awaitingRespawn[i])
                continue;

            respawnTimers[i] -= Time.deltaTime;
            if (respawnTimers[i] <= 0f)
            {
                awaitingRespawn[i] = false;
                SpawnSlotAt(i);
            }
        }
    }

    void SpawnSlotAt(int index)
    {
        if (botPrefab == null || spawnSlots == null || index < 0 || index >= spawnSlots.Length)
            return;

        SpawnSlot slot = spawnSlots[index];
        GameObject botObj = Instantiate(botPrefab, slot.position, slot.rotation, transform);
        string profileName = slot.profile != null ? slot.profile.displayName : "Bot";
        botObj.name = $"Bot_{profileName}_{index + 1}";

        if (botObj.TryGetComponent(out BotBrain brain))
        {
            brain.dropLootPrefabs = dropLootPrefabs;
            brain.Initialize(slot.profile, playerTarget);

            if (respawnDeadBots)
            {
                int slotIndex = index;
                brain.OnBotDied += _ => ScheduleRespawn(slotIndex);
            }
        }
    }

    void ScheduleRespawn(int slotIndex)
    {
        if (!respawnDeadBots || awaitingRespawn == null || slotIndex < 0 || slotIndex >= awaitingRespawn.Length)
            return;

        awaitingRespawn[slotIndex] = true;
        respawnTimers[slotIndex] = respawnDelay;
    }
}
