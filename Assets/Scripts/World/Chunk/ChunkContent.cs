using System.Collections.Generic;
using UnityEngine;

public class ChunkContent : MonoBehaviour
{
    [Header("Content")]
    [SerializeField] private GameObject[] coins;
    [SerializeField] private GameObject[] obstacles;
    [SerializeField] private GameObject[] shields;
    [SerializeField] private GameObject[] speedPowerUps;

    // Alternates Shield vs Speed Boost cleanly across consecutive chunks while strictly capping to MAX 1 ability per chunk
    private static int s_abilityCycleIndex;

    public void ApplyDifficulty(
        int coinCount,
        int obstacleCount,
        int shieldCount,
        int speedPowerUpCount)
    {
        if (coinCount > 0)
            ActivateRandomObjects(coins, coinCount);
        else
            DisableAll(coins);

        ActivateBalancedObstacles(obstacleCount);
        ActivateAtMostOneAbility(shieldCount > 0, speedPowerUpCount > 0);
    }

    /// <summary>
    /// Guarantees every gameplay chunk has mines (never accidentally empty), keeps the Safe branch
    /// of Island Fork chunks 100% clear, and ensures both left & right corridor edges have guard mines
    /// on standard strait chunks so players cannot camp along the outer buoys.
    /// </summary>
    private void ActivateBalancedObstacles(int requestedCount)
    {
        DisableAll(obstacles);
        if (obstacles == null || obstacles.Length == 0)
            return;

        bool isForkChunk = transform.Find("CentralForkIsland") != null;
        List<GameObject> pool = new List<GameObject>(obstacles.Length);
        List<GameObject> leftEdge = new List<GameObject>();
        List<GameObject> rightEdge = new List<GameObject>();

        for (int i = 0; i < obstacles.Length; i++)
        {
            GameObject obs = obstacles[i];
            if (obs == null) continue;

            // In two-way Fork chunks, ALWAYS leave the safe branch completely free of mines!
            if (isForkChunk && obs.name.Contains("Safe"))
                continue;

            pool.Add(obs);

            float lx = obs.transform.localPosition.x;
            if (lx <= -6.8f) leftEdge.Add(obs);
            else if (lx >= 6.8f) rightEdge.Add(obs);
        }

        if (pool.Count == 0)
            return;

        int minGuaranteed = isForkChunk ? Mathf.Min(pool.Count, 4) : Mathf.Min(pool.Count, 5);
        int targetCount = Mathf.Clamp(Mathf.Max(requestedCount, minGuaranteed), 1, pool.Count);
        int activated = 0;

        // On non-fork chunks, guarantee at least 1 Left-Edge and 1 Right-Edge mine (anti-edge-camping!)
        if (!isForkChunk)
        {
            if (leftEdge.Count > 0 && activated < targetCount)
            {
                GameObject pickL = leftEdge[Random.Range(0, leftEdge.Count)];
                pickL.SetActive(true);
                pool.Remove(pickL);
                activated++;
            }
            if (rightEdge.Count > 0 && activated < targetCount)
            {
                GameObject pickR = rightEdge[Random.Range(0, rightEdge.Count)];
                pickR.SetActive(true);
                pool.Remove(pickR);
                activated++;
            }
        }

        while (activated < targetCount && pool.Count > 0)
        {
            int idx = Random.Range(0, pool.Count);
            pool[idx].SetActive(true);
            pool.RemoveAt(idx);
            activated++;
        }
    }

    /// <summary>
    /// Enforces a strict cap of AT MOST ONE power-up (either 1 Shield OR 1 Speed Boost, NEVER both)
    /// per chunk so abilities feel tactical and cleanly paced.
    /// </summary>
    private void ActivateAtMostOneAbility(bool allowShield, bool allowSpeed)
    {
        DisableAll(shields);
        DisableAll(speedPowerUps);

        bool hasShieldPool = allowShield && shields != null && shields.Length > 0;
        bool hasSpeedPool = allowSpeed && speedPowerUps != null && speedPowerUps.Length > 0;
        if (!hasShieldPool && !hasSpeedPool)
            return;

        bool spawnSpeed;
        if (hasShieldPool && hasSpeedPool)
        {
            // Balanced alternation (with mild randomness on first pick) across chunks
            if (s_abilityCycleIndex == 0)
                s_abilityCycleIndex = Random.value > 0.5f ? 1 : 2;
            spawnSpeed = (s_abilityCycleIndex % 2) == 1;
            s_abilityCycleIndex++;
        }
        else
        {
            spawnSpeed = hasSpeedPool;
        }

        GameObject[] chosenPool = spawnSpeed ? speedPowerUps : shields;
        List<GameObject> valid = new List<GameObject>(chosenPool.Length);
        for (int i = 0; i < chosenPool.Length; i++)
        {
            if (chosenPool[i] != null)
                valid.Add(chosenPool[i]);
        }

        if (valid.Count > 0)
        {
            valid[Random.Range(0, valid.Count)].SetActive(true);
        }
    }


    public void ApplyDifficulty(
        int coinCount,
        int obstacleCount,
        int shieldCount,
        bool hasSpeedPowerUp)
    {
        ApplyDifficulty(
            coinCount,
            obstacleCount,
            shieldCount,
            hasSpeedPowerUp ? 1 : 0
        );
    }


    public void ApplyDifficulty(
        int coinCount,
        int obstacleCount,
        bool hasShield,
        bool hasSpeedPowerUp)
    {
        ApplyDifficulty(
            coinCount,
            obstacleCount,
            hasShield ? 1 : 0,
            hasSpeedPowerUp
        );
    }


    public void DisableContent()
    {
        DisableAll(coins);
        DisableAll(obstacles);
        DisableAll(shields);
        DisableAll(speedPowerUps);
    }


    private void ActivateRandomObjects(
        GameObject[] objects,
        int amount)
    {
        if (objects == null ||
            objects.Length == 0)
            return;


        DisableAll(objects);


        amount =
            Mathf.Clamp(
                amount,
                0,
                objects.Length
            );


        int activated = 0;


        while (activated < amount)
        {
            int index =
                Random.Range(
                    0,
                    objects.Length
                );


            if (objects[index].activeSelf)
                continue;


            objects[index].SetActive(true);

            activated++;
        }
    }


    private void DisableAll(
        GameObject[] objects)
    {
        if (objects == null)
            return;


        foreach (GameObject obj in objects)
        {
            if (obj != null)
                obj.SetActive(false);
        }
    }
}