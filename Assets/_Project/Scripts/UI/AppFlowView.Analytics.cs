using UnityEngine;
using UnityEngine.UI;
using WobbleBrawl.Core;

namespace WobbleBrawl.UI
{
    public sealed partial class AppFlowView
    {
        private bool analyticsOpen;
        private RectTransform analyticsPanel;
        private Text analyticsDetails;
        private Button analyticsAllow;
        private Button analyticsDeny;
        private Button analyticsBack;
        private string analyticsSaveMessage;

        private void BuildAnalyticsControls()
        {
            var open = CreateButton("Usage Analytics", -100f, Cream, out var caption);
            open.transform.SetParent(settingsPanel.transform, false);
            var openRect = (RectTransform)open.transform;
            Place(openRect, 210f, 48f, -100f);
            openRect.anchoredPosition += Vector2.right * 405f;
            caption.fontSize = 22;
            caption.text = "Usage Analytics";
            open.onClick.AddListener(() =>
            {
                analyticsSaveMessage = null;
                analyticsOpen = true;
                Render();
            });

            analyticsPanel = (RectTransform)Child(panel.transform, "Usage Analytics Screen", typeof(RectTransform)).transform;
            Stretch(analyticsPanel, Vector2.zero, Vector2.one);
            Label(analyticsPanel, "Title", 48, 190f).text = "Usage Analytics";
            analyticsDetails = Label(analyticsPanel, "Details", 25, 92f);
            Place(analyticsDetails.rectTransform, 810f, 118f, 92f);
            analyticsAllow = CreateButton("Allow Analytics", -30f, Cream, out var allowCaption);
            analyticsAllow.transform.SetParent(analyticsPanel, false);
            Place((RectTransform)analyticsAllow.transform, 460f, 58f, -30f);
            allowCaption.text = "I am 18+ and allow analytics";
            analyticsAllow.onClick.AddListener(() => SetAnalyticsConsent(true));

            analyticsDeny = CreateButton("Turn Analytics Off", -105f, Green, out var denyCaption);
            analyticsDeny.transform.SetParent(analyticsPanel, false);
            denyCaption.text = "Turn analytics off";
            analyticsDeny.onClick.AddListener(() => SetAnalyticsConsent(false));

            analyticsBack = CreateButton("Close Analytics", -180f, Cream, out var backCaption);
            analyticsBack.transform.SetParent(analyticsPanel, false);
            backCaption.text = "Back";
            analyticsBack.onClick.AddListener(CloseAnalytics);

#if DEVELOPMENT_BUILD && WOBBLE_DIAGNOSTICS_TEST && !UNITY_EDITOR
            var probe = CreateButton("Diagnostics Test", -250f, Cream, out var probeCaption);
            probe.transform.SetParent(analyticsPanel, false);
            probeCaption.text = "Log test exception";
            probe.onClick.AddListener(() =>
                throw new System.InvalidOperationException("Wobble Brawl diagnostics test exception"));
#endif
            analyticsPanel.gameObject.SetActive(false);
        }

        private void SetAnalyticsConsent(bool allowed)
        {
            bool saved = GameSettings.Consent.SetAnalyticsAllowed(allowed, isAdult: allowed);
            analyticsSaveMessage = saved ? null : "Could not save your choice. Analytics are off for this session.";
            RenderAnalyticsSettings();
        }

        private void RenderAnalyticsSettings()
        {
            bool allowed = GameSettings.Consent.CanCollectAnalytics;
            string status = allowed ? "On" : "Off";
            analyticsDetails.text = analyticsSaveMessage ??
                $"Usage analytics: {status}\nShare match activity and Unity Analytics device data to help improve the game.";
            analyticsAllow.interactable = !allowed;
            analyticsDeny.interactable = allowed;
            input.SetSelectedGameObject(analyticsBack.gameObject);
        }

        private void CloseAnalytics()
        {
            analyticsOpen = false;
            Render();
        }
    }
}
