using System;

namespace WobbleBrawl.Core
{
    /// <summary>Stores the combined adult and personalized-ads choice without collecting a date of birth.</summary>
    public sealed class ConsentService
    {
        private readonly Func<AdPrivacyChoice, bool> _save;

        public AdPrivacyChoice Choice { get; private set; }
        public bool CanRequestAds => Choice == AdPrivacyChoice.AdultOptIn;
        public bool CanCollectAnalytics => false;
        public event Action Changed;

        public ConsentService(AdPrivacyChoice savedChoice, Func<AdPrivacyChoice, bool> save)
        {
            Choice = Enum.IsDefined(typeof(AdPrivacyChoice), savedChoice) ? savedChoice : AdPrivacyChoice.Unanswered;
            _save = save ?? throw new ArgumentNullException(nameof(save));
        }

        /// <summary>Enables ads only after an explicit adult opt-in has been saved.</summary>
        public bool AllowPersonalizedAds(bool isAdult)
        {
            return isAdult && SetChoice(AdPrivacyChoice.AdultOptIn);
        }

        /// <summary>Stops ad requests for this session even if the preference cannot be saved.</summary>
        public bool DeclineAds() => SetChoice(AdPrivacyChoice.NoAds);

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
