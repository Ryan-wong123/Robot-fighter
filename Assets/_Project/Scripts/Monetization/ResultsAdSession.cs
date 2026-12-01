using System;
using WobbleBrawl.Core;

namespace WobbleBrawl.Monetization
{
    public sealed class ResultsAdSession : IDisposable
    {
        public const string RewardPlacement = "results_double_coins";
        public const string InterstitialPlacement = "results_interstitial";
        private const int ResultsBetweenInterstitials = 3;
        private const int InterstitialCooldownSeconds = 120;
        private const double ResultsGraceSeconds = 3;
        private const double PollSeconds = 0.25;
        private const double LoadRetrySeconds = 2;

        private sealed class Offer
        {
            internal readonly int Coins;
            internal bool Attempted;
            internal bool RewardConfirmed;
            internal bool Saved;
            internal string Message;

            internal Offer(int coins)
            {
                Coins = coins;
            }
        }

        private readonly IAdService _ads;
        private readonly ConsentService _consent;
        private readonly EconomyService _wallet;
        private Offer _offer;
        private double _nextPoll;
        private double _nextLoad;
        private double _interstitialDue;
        private bool _interstitialPending;
        private bool _rewardReady;

        public event Action Changed;
        public bool IsPresenting { get; private set; }
        public bool ShowsRewardOffer => _offer?.Coins > 0 && _consent.CanRequestAds;
        public bool CanClaim => !IsPresenting && ShowsRewardOffer && !_offer.Saved &&
            (_offer.RewardConfirmed || (!_offer.Attempted && _rewardReady));
        public string Message => _offer?.Message;
        public string RewardLabel => _offer?.Saved == true ? "Bonus collected" :
            _offer?.RewardConfirmed == true ? "Save bonus coins" :
            _offer?.Attempted == true ? "Ad closed" :
            _rewardReady ? "Watch ad · Double coins" : "Rewarded ad unavailable";

        public ResultsAdSession(IAdService ads, ConsentService consent, EconomyService wallet)
        {
            _ads = ads;
            _consent = consent;
            _wallet = wallet;
        }

        public void Enter(int baseCoins, double now, long utcSeconds)
        {
            _offer = new Offer(baseCoins);
            _rewardReady = false;
            _nextPoll = _nextLoad = now;
            _interstitialDue = now + ResultsGraceSeconds;
            _interstitialPending = _consent.CanRequestAds && !_wallet.HasRemovedAds &&
                _wallet.TryRecordAdResult(ResultsBetweenInterstitials) &&
                CanShowInterstitial(utcSeconds);
        }

        public void Leave()
        {
            // A reward callback still owns its original offer if it arrives after navigation.
            _offer = null;
            _interstitialPending = false;
            _rewardReady = false;
        }

        public void Tick(double now, long utcSeconds)
        {
            if (_offer == null || IsPresenting || !_consent.CanRequestAds || now < _nextPoll)
            {
                return;
            }

            _nextPoll = now + PollSeconds;
            if (now >= _nextLoad)
            {
                _nextLoad = now + LoadRetrySeconds;
                if (ShowsRewardOffer && !_offer.Attempted)
                {
                    _ads.TryLoad(AdFormat.Rewarded);
                }
                if (_interstitialPending)
                {
                    _ads.TryLoad(AdFormat.Interstitial);
                }
            }

            RefreshRewardReadiness();
            if (_interstitialPending && now >= _interstitialDue)
            {
                _interstitialPending = false;
                if (CanShowInterstitial(utcSeconds) && _ads.IsReady(AdFormat.Interstitial, InterstitialPlacement) &&
                    _wallet.TryReserveInterstitial(utcSeconds))
                {
                    IsPresenting = true;
                    if (!_ads.TryShow(AdFormat.Interstitial, InterstitialPlacement, _ => FinishShowing()))
                    {
                        IsPresenting = false;
                    }
                    Changed?.Invoke();
                }
            }
        }

        private bool CanShowInterstitial(long utcSeconds) =>
            _consent.CanRequestAds && !_wallet.HasRemovedAds &&
            _wallet.AdResultsSinceInterstitial >= ResultsBetweenInterstitials &&
            utcSeconds - _wallet.LastInterstitialAttemptUtc >= InterstitialCooldownSeconds;

        public void Claim()
        {
            if (!CanClaim)
            {
                return;
            }

            Offer offer = _offer;
            if (offer.RewardConfirmed)
            {
                SaveBonus(offer);
                return;
            }

            _interstitialPending = false;
            offer.Attempted = true;
            offer.Message = "Opening rewarded ad…";
            IsPresenting = true;
            if (!_ads.TryShow(AdFormat.Rewarded, RewardPlacement,
                outcome => CloseReward(offer, outcome), () => ConfirmReward(offer)))
            {
                CloseReward(offer, AdShowOutcome.Failed);
            }
            Changed?.Invoke();
        }

        private void CloseReward(Offer offer, AdShowOutcome outcome)
        {
            if (!offer.RewardConfirmed)
            {
                offer.Attempted = outcome == AdShowOutcome.Closed;
                offer.Message = offer.Attempted ? "Bonus applies after reward confirmation." : "Ad unavailable. Try again.";
            }

            FinishShowing();
        }

        private void ConfirmReward(Offer offer)
        {
            if (!offer.RewardConfirmed)
            {
                offer.RewardConfirmed = true;
                SaveBonus(offer);
            }
        }

        private void SaveBonus(Offer offer)
        {
            offer.Saved = _wallet.TryAwardBonusCoins(offer.Coins);
            offer.Message = offer.Saved ? $"+{offer.Coins} bonus coins" : "Reward confirmed. Retry saving your coins.";
            Changed?.Invoke();
        }

        private void RefreshRewardReadiness()
        {
            bool ready = ShowsRewardOffer && !_offer.Attempted && _ads.IsReady(AdFormat.Rewarded, RewardPlacement);
            if (_rewardReady != ready)
            {
                _rewardReady = ready;
                Changed?.Invoke();
            }
        }

        private void FinishShowing()
        {
            IsPresenting = false;
            if (_offer != null)
            {
                RefreshRewardReadiness();
            }
            Changed?.Invoke();
        }

        public void Dispose() => _ads.Dispose();
    }
}
