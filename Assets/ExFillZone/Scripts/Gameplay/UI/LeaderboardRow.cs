using TMPro;
using UnityEngine;

namespace ExFillZone.Gameplay.UI
{
    public sealed class LeaderboardRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text rankText;
        [SerializeField] private TMP_Text usernameText;
        [SerializeField] private TMP_Text moneyText;

        public void Bind(int rank, string username, int money)
        {
            if (rankText != null) rankText.text = rank.ToString("00");
            if (usernameText != null) { usernameText.richText = false; usernameText.text = username; }
            if (moneyText != null) moneyText.text = $"${money:N0}";
        }
    }
}
