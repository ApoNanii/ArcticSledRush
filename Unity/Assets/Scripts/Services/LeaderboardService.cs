using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using ArcticSledRush.Core;

namespace ArcticSledRush.Services
{
    [Serializable]
    public class LeaderboardEntry
    {
        public int rank;
        public string pseudo;
        public int score;
        public int distance;
    }

    [Serializable]
    public class LeaderboardResponse
    {
        public bool ok;
        public string period;
        public int total;
        public int playerRank;
        public LeaderboardEntry[] top;
    }

    [Serializable]
    public class ScorePayload
    {
        public string pseudo;
        public int score;
        public int distance;
    }

    /// <summary>
    /// Section 12: Cloudflare Pages Functions leaderboard client with offline queue + automatic retry.
    /// </summary>
    public class LeaderboardService : MonoBehaviour
    {
        public static LeaderboardService Instance { get; private set; }

        // Relative path works automatically on Cloudflare Pages; falls back cleanly offline.
        public string apiBaseUrl = "";

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private string GetBaseUrl()
        {
            if (!string.IsNullOrEmpty(apiBaseUrl)) return apiBaseUrl.TrimEnd('/');
#if UNITY_WEBGL && !UNITY_EDITOR
            return "";
#else
            return "http://localhost:8788";
#endif
        }

        public void SubmitScore(string pseudo, int score, int distance)
        {
            if (score <= 0) return;
            StartCoroutine(SubmitRoutine(pseudo, score, distance, true));
        }

        public void FlushPendingScores()
        {
            var save = SaveSystem.Load();
            if (save.pendingScores == null || save.pendingScores.Count == 0) return;
            var copy = new List<PendingScore>(save.pendingScores);
            save.pendingScores.Clear();
            SaveSystem.Save();
            for (int i = 0; i < copy.Count; i++)
                StartCoroutine(SubmitRoutine(copy[i].pseudo, copy[i].score, copy[i].distance, true));
        }

        public void FetchLeaderboard(string period, Action<LeaderboardResponse> onDone)
        {
            StartCoroutine(FetchRoutine(period, onDone));
        }

        private IEnumerator SubmitRoutine(string pseudo, int score, int distance, bool queueOnFail)
        {
            string url = GetBaseUrl() + "/api/score";
            string json = JsonUtility.ToJson(new ScorePayload { pseudo = pseudo, score = score, distance = distance });
            using var req = new UnityWebRequest(url, "POST");
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = 8;

            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success && queueOnFail)
            {
                var save = SaveSystem.Load();
                if (save.pendingScores.Count < 10)
                {
                    save.pendingScores.Add(new PendingScore { pseudo = pseudo, score = score, distance = distance });
                    SaveSystem.Save();
                }
            }
        }

        private IEnumerator FetchRoutine(string period, Action<LeaderboardResponse> onDone)
        {
            string pseudo = UnityWebRequest.EscapeURL(SaveSystem.Load().pseudo);
            string url = $"{GetBaseUrl()}/api/leaderboard?period={period}&pseudo={pseudo}";
            using var req = UnityWebRequest.Get(url);
            req.timeout = 8;
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    var resp = JsonUtility.FromJson<LeaderboardResponse>(req.downloadHandler.text);
                    if (resp != null && resp.ok)
                    {
                        onDone?.Invoke(resp);
                        yield break;
                    }
                }
                catch { }
            }

            // Clean offline fallback showing local player best score
            var save = SaveSystem.Load();
            onDone?.Invoke(new LeaderboardResponse
            {
                ok = true,
                period = period,
                total = 1,
                playerRank = 1,
                top = new[]
                {
                    new LeaderboardEntry { rank = 1, pseudo = save.pseudo, score = save.bestScore, distance = save.bestDistance }
                }
            });
        }
    }
}
