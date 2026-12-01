using System;

namespace WobbleBrawl.Core
{
    /// <summary>Stores the combined adult and personalized-ads choice without collecting a date of birth.</summary>
    public sealed class ConsentService
    {
        private readonly Func<AdPrivacyChoice, bool> _save;
        private readonly Func<bool, bool> _saveAnalytics;

        public AdPrivacyChoice Choice { get; private set; }
        public bool CanRequestAds => Choice == AdPrivacyChoice.AdultOptIn;
        public bool CanCollectAnalytics { get; private set; }
        public event Action Changed;

        public ConsentService(AdPrivacyChoice savedChoice, Func<AdPrivacyChoice, bool> save,
            bool analyticsAllowed = false, Func<bool, bool> saveAnalytics = null)
        {
            Choice = Enum.IsDefined(typeof(AdPrivacyChoice), savedChoice) ? savedChoice : AdPrivacyChoice.Unanswered;
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _saveAnalytics = saveAnalytics;
            CanCollectAnalytics = analyticsAllowed && _saveAnalytics != null;
        }

        /// <summary>Enables ads only after an explicit adult opt-in has been saved.</summary>
        public bool AllowPersonalizedAds(bool isAdult)
        {
            return isAdult && SetChoice(AdPrivacyChoice.AdultOptIn);
        }

        /// <summary>Stops ad requests for this session even if the preference cannot be saved.</summary>
        public bool DeclineAds() => SetChoice(AdPrivacyChoice.NoAds);

        /// <summary>Updates the separate analytics choice and denies collection on a failed opt-in.</summary>
        public bool SetAnalyticsAllowed(bool allowed, bool isAdult)
        {
            if (_saveAnalytics == null || (allowed && !isAdult))
            {
                return false;
            }

            bool saved = _saveAnalytics(allowed);
            if (!saved && allowed)
            {
                return false;
            }

            if (CanCollectAnalytics != allowed)
            {
                CanCollectAnalytics = allowed;
                Changed?.Invoke();
            }

            return saved;
        }

        private bool SetChoice(AdPrivacyChoice choice)
        {
            bool saved = _save(choice);
            if (!saved && choice == AdPrivacyChoice.AdultOptIn)
            {
                return false;
            }

            if (Choice != choice)
            {
                Choice = choice;
                Changed?.Invoke();
            }

            return saved;
        }
    }
}
