using UnityEngine;
using UnityEngine.UI;

namespace WobbleBrawl.UI
{
    public sealed partial class AppFlowView
    {
        private Button rewardAdButton;
        private Text rewardAdCaption;
        private Text rewardAdStatus;

        private void BuildResultsAds()
        {
            rewardAdButton = CreateButton("Rewarded Match Bonus", -189f, Cream, out rewardAdCaption);
            Place((RectTransform)rewardAdButton.transform, 412f, 54f, -189f);
            rewardAdCaption.fontSize = 23;
            rewardAdButton.onClick.AddListener(app.ClaimResultsAdReward);

            rewardAdStatus = Label(safeContent, "Rewarded Match Bonus Status", 20, -243f);
            Place(rewardAdStatus.rectTransform, 650f, 44f, -243f);
            rewardAdButton.gameObject.SetActive(false);
            rewardAdStatus.gameObject.SetActive(false);
        }

        private void RenderResultsAds()
        {
            rewardAdButton.gameObject.SetActive(app.ShowsResultsAdOffer);
            rewardAdStatus.gameObject.SetActive(!string.IsNullOrEmpty(app.ResultsAdMessage));
            rewardAdStatus.text = app.ResultsAdMessage ?? "";
            rewardAdCaption.text = app.ResultsAdRewardLabel;
            rewardAdButton.interactable = app.CanClaimResultsAdReward;
            primary.interactable = secondary.interactable = !app.IsShowingResultsAd;
        }
    }
}
