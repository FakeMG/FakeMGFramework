using System.Collections.Generic;
using System.Linq;
using Alchemy.Inspector;
using UnityEngine;

namespace FakeMG.Framework.Gacha
{
    public class GachaSystem : MonoBehaviour
    {
        [SerializeField, ValidateInput(nameof(ValidateProbabilities), "All probabilities must add up to 1.0")]
        private List<GachaRewardData> _rewards;

        public List<GachaRewardData> Rewards => _rewards;

        private bool ValidateProbabilities(List<GachaRewardData> rewards)
        {
            if (rewards == null || rewards.Count == 0) return true;

            float totalProbability = rewards.Sum(reward => reward.Probability);
            return Mathf.Approximately(totalProbability, 1f);
        }

        public int ChooseRandomReward()
        {
            float randomValue = Random.value;
            float cumulativeProbability = 0f;

            for (int i = 0; i < _rewards.Count; i++)
            {
                cumulativeProbability += _rewards[i].Probability;
                if (randomValue <= cumulativeProbability)
                {
                    Debug.Log($"Chosen reward index: {i}, Name: {_rewards[i].RewardObject.DisplayName}");
                    return i;
                }
            }

            // Fallback in case of rounding errors
            return _rewards.Count - 1;
        }
    }
}